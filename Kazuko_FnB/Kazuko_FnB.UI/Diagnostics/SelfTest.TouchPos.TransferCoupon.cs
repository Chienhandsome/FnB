using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Kiểm thử tự động cho chức năng Chuyển khoản và Coupon trong thanh toán cảm ứng
    /// (docs/specs/pos-cam-ung/chuyen-khoan-coupon.md — tiêu chí 1..4; tiêu chí 5..8 ở file .Combo.cs).
    /// </summary>
    public static partial class SelfTest
    {
        private static void TouchPosTransferCouponTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            bool oldCard = SystemConfig.CoThanhToanThe;
            bool oldTransfer = SystemConfig.CoThanhToanChuyenKhoan;
            bool oldVoucher = SystemConfig.CoThanhToanVoucher;
            bool oldVoucherList = SystemConfig.LuaChonVoucherTuDanhSach;
            bool oldPrepaid = SystemConfig.SuDungTheTraTruoc;
            bool oldPoints = SystemConfig.SuDungDiemTichLuyDeThanhToan;
            decimal oldPtRate = SystemConfig.QuyDoi1DiemSangTien;
            int oldPtMode = SystemConfig.CachTinhDiem;
            int oldRevPerPt = SystemConfig.DoanhSoTuongUngVoi1Diem;
            bool oldMustPrint = SystemConfig.BatBuocInKhiThanhToan;
            bool oldNegStock = (SystemConfig.GetInt("ChoPhepAmKho") != 0);
            bool oldEmpReq = SystemConfig.BatBuocNhapNhanVienBanHang;
            bool oldOrderCtrl = SystemConfig.BatChucNangKiemSoatOrder;

            string qrFile = VietQrAccountStore.ResolveFilePath(db);
            bool qrExisted = File.Exists(qrFile);
            byte[] qrBackup = qrExisted ? File.ReadAllBytes(qrFile) : null;

            var admin = new UserSession
            {
                UserId = "selftest-ckcp-admin",
                UserName = "ckcp_admin",
                DisplayName = "Thu ngân CK/CP",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            TouchTransferCouponFixture fx = SeedTouchTransferCouponFixture(db);
            try
            {
                SetTcConfigInt(db, cfgRepo, fx, "BatBuocInKhiThanhToan", 0);
                SetTcConfigInt(db, cfgRepo, fx, "ChoPhepAmKho", 30);
                SetTcConfigInt(db, cfgRepo, fx, "BatBuocNhapNhanVienBanHang", 0);
                SetTcConfigInt(db, cfgRepo, fx, "BatChucNangKiemSoatOrder", 0);
                SetTcConfigInt(db, cfgRepo, fx, "CachTinhDiem", 1);
                SetTcConfigInt(db, cfgRepo, fx, "DoanhSoTuongUngVoi1Diem", 20000);
                SetTcConfigDec(db, cfgRepo, fx, "QuyDoi1DiemSangTien", 1000m);

                RunTcOffAndTransferTests(db, cfgRepo, admin, fx);
                RunTcCouponCodeTests(db, cfgRepo, admin, fx);
                RunTcManualCombinedVietQrAndLayoutTests(db, cfgRepo, admin, fx);
            }
            finally
            {
                TouchCouponCodeDialog.PromptOverrideForTest = null;
                TouchPrepaidCardDialog.PromptOverrideForTest = null;
                TouchRedeemPointsDialog.PromptOverrideForTest = null;
                try { CustomerDisplayHub.Instance.ShowIdle(); } catch { }
                try
                {
                    if (qrExisted && qrBackup != null) File.WriteAllBytes(qrFile, qrBackup);
                    else if (!qrExisted && File.Exists(qrFile)) File.Delete(qrFile);
                }
                catch { }

                CleanupTouchTransferCouponFixture(db, fx);
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "CoThanhToanThe", DataType = 3, IntValue = oldCard ? 30 : 0 },
                    new ConfigChange { Name = "CoThanhToanChuyenKhoan", DataType = 3, IntValue = oldTransfer ? 30 : 0 },
                    new ConfigChange { Name = "CoThanhToanVoucher", DataType = 3, IntValue = oldVoucher ? 30 : 0 },
                    new ConfigChange { Name = "LuaChonVoucherTuDanhSach", DataType = 3, IntValue = oldVoucherList ? 30 : 0 },
                    new ConfigChange { Name = "SuDungTheTraTruoc", DataType = 3, IntValue = oldPrepaid ? 30 : 0 },
                    new ConfigChange { Name = "SuDungDiemTichLuyDeThanhToan", DataType = 3, IntValue = oldPoints ? 30 : 0 },
                    new ConfigChange { Name = "QuyDoi1DiemSangTien", DataType = 2, IntValue = (int)oldPtRate, DecimalValue = oldPtRate },
                    new ConfigChange { Name = "CachTinhDiem", DataType = 2, IntValue = oldPtMode, DecimalValue = oldPtMode },
                    new ConfigChange { Name = "DoanhSoTuongUngVoi1Diem", DataType = 2, IntValue = oldRevPerPt, DecimalValue = oldRevPerPt },
                    new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = oldMustPrint ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepAmKho", DataType = 3, IntValue = oldNegStock ? 30 : 0 },
                    new ConfigChange { Name = "BatBuocNhapNhanVienBanHang", DataType = 3, IntValue = oldEmpReq ? 30 : 0 },
                    new ConfigChange { Name = "BatChucNangKiemSoatOrder", DataType = 3, IntValue = oldOrderCtrl ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }

        private static void RunTcOffAndTransferTests(
            string db, ConfigRepository cfgRepo, UserSession admin, TouchTransferCouponFixture fx)
        {
            var svc = new TableService(admin);

            // Tiêu chí 1: Tắt cấu hình Chuyển khoản và Coupon -> không thấy hai ô, bố cục không đổi; nút Tài khoản hiện khi bật 1 trong 2 (Thẻ/CK)
            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanThe", 30);
            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanChuyenKhoan", 0);
            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanVoucher", 0);
            SetTcConfigInt(db, cfgRepo, fx, "SuDungTheTraTruoc", 0);
            SetTcConfigInt(db, cfgRepo, fx, "SuDungDiemTichLuyDeThanhToan", 0);

            ServiceOrderHeader billOff = OpenTcBill(svc, fx, fx.TableOffId, 1m, null);
            PaymentDialogContext ctxOff = svc.PreparePayment(billOff.Id, fx.TableOffId);
            bool offLayoutOk = false;
            using (var dlg = new TouchPaymentDialog(svc, admin, ctxOff, false))
            {
                dlg.SuppressPopup = true;
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    int gapCashCard = dlg.CardFieldForTest.Top - dlg.CashFieldForTest.Bottom;
                    int gapCardChange = dlg.ChangeLabelForTest.Top - dlg.CardFieldForTest.Bottom;
                    offLayoutOk = !dlg.TransferRowVisibleForTest && !dlg.TransferFieldForTest.Visible && !dlg.TransferCaptionLabelForTest.Visible
                        && !dlg.CouponRowVisibleForTest && !dlg.CouponFieldForTest.Visible && !dlg.CouponCaptionLabelForTest.Visible
                        && !dlg.CouponClearButtonForTest.Visible
                        && dlg.BankAccountButtonForTest.Visible
                        && Math.Abs(gapCardChange - gapCashCard) <= 4
                        && string.IsNullOrEmpty(FindClippedControls(dlg));
                }
                finally { dlg.Close(); }
            }

            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanThe", 0);
            bool bankHiddenWhenBothOff = false;
            using (var dlgNoBank = new TouchPaymentDialog(svc, admin, ctxOff, false))
            {
                dlgNoBank.SuppressPopup = true;
                ShowFormOffscreen(dlgNoBank, new Size(1366, 768));
                try { bankHiddenWhenBothOff = !dlgNoBank.BankAccountButtonForTest.Visible; }
                finally { dlgNoBank.Close(); }
            }

            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanChuyenKhoan", 30);
            bool bankShownTransferOnly = false;
            using (var dlgTrOnly = new TouchPaymentDialog(svc, admin, ctxOff, false))
            {
                dlgTrOnly.SuppressPopup = true;
                ShowFormOffscreen(dlgTrOnly, new Size(1366, 768));
                try { bankShownTransferOnly = dlgTrOnly.TransferRowVisibleForTest && dlgTrOnly.TransferFieldForTest.Visible && dlgTrOnly.BankAccountButtonForTest.Visible; }
                finally { dlgTrOnly.Close(); }
            }

            Check("CK/Coupon (Tiêu chí 1): Tắt cấu hình ẩn cả Chuyển khoản và Coupon, bố cục không đổi; nút Tài khoản ẩn khi tắt cả Thẻ/CK và hiện khi bật một trong hai",
                offLayoutOk && bankHiddenWhenBothOff && bankShownTransferOnly,
                "off=" + offLayoutOk + ", noBank=" + bankHiddenWhenBothOff + ", trOnly=" + bankShownTransferOnly);

            // Tiêu chí 2: Phải trả 100.000, chuyển khoản 100.000 có tài khoản: Khách đưa 0, Trả lại 0; DB và quỹ khớp desktop PaymentDialog
            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanThe", 30);
            ServiceOrderHeader bTrDt = OpenTcBill(svc, fx, fx.TableTrDtId, 1m, null);
            ServiceOrderHeader bTrTc = OpenTcBill(svc, fx, fx.TableTrTcId, 1m, null);

            PaymentExecutionResult dtTrExec = null;
            using (var dtDlg = new PaymentDialog(svc, admin, svc.PreparePayment(bTrDt.Id, fx.TableTrDtId)))
            {
                dtDlg.SuppressPopup = true;
                ShowFormOffscreen(dtDlg, dtDlg.Size);
                try
                {
                    dtDlg.TransferBoxForTest.Value = 100000m;
                    dtDlg.BankComboForTest.SelectId(fx.BankId);
                    Application.DoEvents();
                    dtDlg.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    dtTrExec = dtDlg.ExecutionResult;
                }
                finally { if (!dtDlg.IsDisposed) dtDlg.Close(); }
            }

            bool tcTrUiOk = false;
            PaymentExecutionResult tcTrExec = null;
            using (var tcDlg = new TouchPaymentDialog(svc, admin, svc.PreparePayment(bTrTc.Id, fx.TableTrTcId), false))
            {
                tcDlg.SuppressPopup = true;
                ShowFormOffscreen(tcDlg, new Size(1366, 768));
                try
                {
                    tcDlg.TransferFieldForTest.PerformClick();
                    tcDlg.KeyForTest("1").PerformClick();
                    tcDlg.KeyForTest("0").PerformClick();
                    tcDlg.KeyForTest("0").PerformClick();
                    tcDlg.KeyForTest("000").PerformClick();
                    tcDlg.SelectBankAccountForTest(fx.BankId);
                    Application.DoEvents();
                    tcTrUiOk = tcDlg.TransferAmountForTest == 100000m
                        && tcDlg.CashTenderedForTest == 0m
                        && tcDlg.CashFieldForTest.Text == "0"
                        && tcDlg.ChangeLabelForTest.Text == "0";
                    tcDlg.CloseNoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    tcTrExec = tcDlg.ExecutionResult;
                }
                finally { if (!tcDlg.IsDisposed) tcDlg.Close(); }
            }

            string dtTrDigest = ReadTcPaidBillDigest(db, bTrDt.Id, true, true);
            string tcTrDigest = ReadTcPaidBillDigest(db, bTrTc.Id, true, true);
            string dtTrFund = FormatBillFundDigest(db, bTrDt.Id);
            string tcTrFund = FormatBillFundDigest(db, bTrTc.Id);
            Check("CK/Coupon (Tiêu chí 2): Bill 100.000 chuyển khoản 100.000 có TK -> Khách đưa 0, Trả lại 0; CHUYENKHOAN, TK, quỹ khớp hệt desktop PaymentDialog",
                tcTrUiOk && dtTrExec != null && dtTrExec.Ok && tcTrExec != null && tcTrExec.Ok
                && !string.IsNullOrEmpty(tcTrDigest) && dtTrDigest == tcTrDigest && dtTrFund == tcTrFund
                && tcTrDigest.Contains("|CK=100000|TK=" + fx.BankId + "|"),
                "ui=" + tcTrUiOk + ", same=" + (dtTrDigest == tcTrDigest) + ", fund=" + tcTrFund);

            // Tiêu chí 3: Chuyển khoản > 0 chưa chọn tài khoản -> bị chặn đúng FundText.AccountRequired, bill chưa đóng
            ServiceOrderHeader bNoBank = OpenTcBill(svc, fx, fx.TableTrNoBankId, 1m, null);
            bool blockedNoBankOk = false;
            using (var dlgNb = new TouchPaymentDialog(svc, admin, svc.PreparePayment(bNoBank.Id, fx.TableTrNoBankId), false))
            {
                dlgNb.SuppressPopup = true;
                ShowFormOffscreen(dlgNb, new Size(1366, 768));
                try
                {
                    dlgNb.TransferFieldForTest.PerformClick();
                    dlgNb.DenomButtonForTest(100000m).PerformClick();
                    bool statusWarn = dlgNb.StatusLabelForTest.Text == FundText.AccountRequired;
                    dlgNb.CloseNoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    blockedNoBankOk = statusWarn
                        && dlgNb.LastWarningForTest == FundText.AccountRequired
                        && dlgNb.ExecutionResult == null
                        && !dlgNb.IsDisposed
                        && ReadPaidFlag(db, bNoBank.Id) == 0;
                }
                finally { if (!dlgNb.IsDisposed) dlgNb.Close(); }
            }
            Check("CK/Coupon (Tiêu chí 3): Chuyển khoản > 0 chưa chọn tài khoản bị chặn đúng thông báo desktop và bill chưa đóng",
                blockedNoBankOk);
        }

        private static void RunTcCouponCodeTests(
            string db, ConfigRepository cfgRepo, UserSession admin, TouchTransferCouponFixture fx)
        {
            var svc = new TableService(admin);
            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanChuyenKhoan", 30);
            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanVoucher", 30);
            SetTcConfigInt(db, cfgRepo, fx, "LuaChonVoucherTuDanhSach", 30);

            // Seed 1 bill đã dùng fx.VoucherUsedId để kiểm tra chặn mã đã sử dụng
            ServiceOrderHeader bUsed = OpenTcBill(svc, fx, fx.TableCpUsedSeedId, 1m, null);
            svc.ExecutePayment(new PaymentRequest
            {
                PrimaryBillId = bUsed.Id,
                PrimaryTableId = fx.TableCpUsedSeedId,
                Voucher = 30000m,
                VoucherId = fx.VoucherUsedId,
                CashTendered = 70000m
            });

            // Tiêu chí 4a: Hộp TouchCouponCodeDialog kiểm mã rỗng, sai, quá hạn, đã dùng, phím Đóng QWERTY = Hủy, mã hợp lệ
            var excludeNone = new List<string>();
            bool qwCloseCancelOk = false;
            bool invalidCodesOk = false;
            bool validCodeOk = false;

            using (var cd = new TouchCouponCodeDialog(code => svc.ValidateVoucherCode(code, excludeNone)))
            {
                cd.SuppressPopup = true;
                ShowFormOffscreen(cd, cd.Size);
                try
                {
                    cd.CodeBoxForTest.Text = fx.VoucherValidTcCode;
                    cd.KeyboardForTest.FindKeyForTest("Đóng").PerformClick();
                    qwCloseCancelOk = cd.DialogResult == DialogResult.Cancel && cd.SelectedVoucher == null;
                }
                finally { if (!cd.IsDisposed) cd.Close(); }
            }

            using (var cd = new TouchCouponCodeDialog(code => svc.ValidateVoucherCode(code, excludeNone)))
            {
                cd.SuppressPopup = true;
                ShowFormOffscreen(cd, cd.Size);
                try
                {
                    cd.CodeBoxForTest.Text = "";
                    cd.OkButtonForTest.PerformClick();
                    bool emptyErr = cd.LastWarningForTest == ServicePaymentConstants.VoucherCodeEmpty;

                    string badCode = "CP-KHONG-CO-" + fx.Tag;
                    cd.CodeBoxForTest.Text = badCode;
                    cd.OkButtonForTest.PerformClick();
                    bool notFoundErr = cd.LastWarningForTest == ServicePaymentConstants.VoucherNotFound(badCode);

                    cd.CodeBoxForTest.Text = fx.VoucherExpiredCode;
                    cd.OkButtonForTest.PerformClick();
                    bool expErr = cd.LastWarningForTest == ServicePaymentConstants.VoucherExpired;

                    cd.CodeBoxForTest.Text = fx.VoucherUsedCode;
                    cd.OkButtonForTest.PerformClick();
                    bool usedErr = cd.LastWarningForTest == ServicePaymentConstants.VoucherAlreadyUsed;

                    invalidCodesOk = emptyErr && notFoundErr && expErr && usedErr && !cd.IsDisposed;

                    cd.CodeBoxForTest.Text = fx.VoucherValidTcCode;
                    cd.OkButtonForTest.PerformClick();
                    validCodeOk = cd.DialogResult == DialogResult.OK && cd.SelectedVoucher != null
                        && cd.SelectedVoucher.Id == fx.VoucherValidTcId && cd.SelectedVoucher.Value == 30000m;
                }
                finally { if (!cd.IsDisposed) cd.Close(); }
            }

            // Tiêu chí 4b: Áp mã hợp lệ, thử mã sai không đổi, bấm Bỏ coupon về 0 & bỏ ID, đóng bill khớp desktop VOUCHER & DVOUCHERID
            ServiceOrderHeader bCpDt = OpenTcBill(svc, fx, fx.TableCpCodeDtId, 1m, null);
            ServiceOrderHeader bCpTc = OpenTcBill(svc, fx, fx.TableCpCodeTcId, 1m, null);

            PaymentExecutionResult dtCpExec = null;
            using (var dtDlg = new PaymentDialog(svc, admin, svc.PreparePayment(bCpDt.Id, fx.TableCpCodeDtId)))
            {
                dtDlg.SuppressPopup = true;
                ShowFormOffscreen(dtDlg, dtDlg.Size);
                try
                {
                    SetDesktopVoucherIdForTest(dtDlg, fx.VoucherValidDtId);
                    dtDlg.VoucherBoxForTest.Value = 30000m;
                    Application.DoEvents();
                    dtDlg.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    dtCpExec = dtDlg.ExecutionResult;
                }
                finally { if (!dtDlg.IsDisposed) dtDlg.Close(); }
            }

            bool applyAndClearOk = false;
            bool badLeavesUnchangedOk = false;
            PaymentExecutionResult tcCpExec = null;
            using (var tcDlg = new TouchPaymentDialog(svc, admin, svc.PreparePayment(bCpTc.Id, fx.TableCpCodeTcId), false))
            {
                tcDlg.SuppressPopup = true;
                ShowFormOffscreen(tcDlg, new Size(1366, 768));
                try
                {
                    TouchCouponCodeDialog.PromptOverrideForTest = v => v(fx.VoucherValidTcCode);
                    tcDlg.CouponFieldForTest.PerformClick();
                    bool applied = tcDlg.CouponAmountForTest == 30000m && tcDlg.VoucherIdForTest == fx.VoucherValidTcId
                        && tcDlg.CashTenderedForTest == 70000m && tcDlg.CouponClearButtonForTest.Visible;

                    TouchCouponCodeDialog.PromptOverrideForTest = v => v(fx.VoucherExpiredCode);
                    tcDlg.CouponFieldForTest.PerformClick();
                    badLeavesUnchangedOk = tcDlg.LastWarningForTest == ServicePaymentConstants.VoucherExpired
                        && tcDlg.CouponAmountForTest == 30000m && tcDlg.VoucherIdForTest == fx.VoucherValidTcId
                        && tcDlg.CashTenderedForTest == 70000m;

                    tcDlg.CouponClearButtonForTest.PerformClick();
                    bool cleared = tcDlg.CouponAmountForTest == 0m && string.IsNullOrEmpty(tcDlg.VoucherIdForTest)
                        && tcDlg.CashTenderedForTest == 100000m && !tcDlg.CouponClearButtonForTest.Visible;
                    applyAndClearOk = applied && cleared;

                    TouchCouponCodeDialog.PromptOverrideForTest = v => v(fx.VoucherValidTcCode);
                    tcDlg.CouponFieldForTest.PerformClick();
                    tcDlg.CloseNoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    tcCpExec = tcDlg.ExecutionResult;
                }
                finally
                {
                    TouchCouponCodeDialog.PromptOverrideForTest = null;
                    if (!tcDlg.IsDisposed) tcDlg.Close();
                }
            }

            string dtCpDig = ReadTcPaidBillDigest(db, bCpDt.Id, false, true);
            string tcCpDig = ReadTcPaidBillDigest(db, bCpTc.Id, false, true);
            string tcVouIdInDb = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT DVOUCHERID FROM TDONHANG WHERE ID = @I", "@I", bCpTc.Id)));
            string dtVouIdInDb = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT DVOUCHERID FROM TDONHANG WHERE ID = @I", "@I", bCpDt.Id)));
            bool cpCodeParityOk = dtCpExec != null && dtCpExec.Ok && tcCpExec != null && tcCpExec.Ok
                && dtCpDig == tcCpDig && !string.IsNullOrEmpty(tcCpDig)
                && tcVouIdInDb == fx.VoucherValidTcId && dtVouIdInDb == fx.VoucherValidDtId
                && FormatBillFundDigest(db, bCpDt.Id) == FormatBillFundDigest(db, bCpTc.Id);

            Check("CK/Coupon (Tiêu chí 4): Coupon bằng mã hợp lệ ghi VOUCHER/DVOUCHERID khớp desktop; mã rỗng/sai/quá hạn/đã dùng báo đúng câu không đổi; nút Bỏ coupon về 0",
                qwCloseCancelOk && invalidCodesOk && validCodeOk && applyAndClearOk && badLeavesUnchangedOk && cpCodeParityOk,
                "qw=" + qwCloseCancelOk + ", inv=" + invalidCodesOk + ", ok=" + validCodeOk
                + ", clr=" + applyAndClearOk + ", unchg=" + badLeavesUnchangedOk + ", parity=" + cpCodeParityOk);
        }
    }
}
