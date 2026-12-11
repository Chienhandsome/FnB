using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.UI.CustomerDisplay;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Phần selftest tiêu chí 5..8 của chức năng Chuyển khoản và Coupon trong thanh toán cảm ứng
    /// (coupon nhập tay, tổ hợp nhiều hình thức, VietQR màn hình phụ, bố cục 1366x768 &amp; 1024x768).
    /// </summary>
    public static partial class SelfTest
    {
        private static void RunTcManualCombinedVietQrAndLayoutTests(
            string db, ConfigRepository cfgRepo, UserSession admin, TouchTransferCouponFixture fx)
        {
            var svc = new TableService(admin);

            // Tiêu chí 5: Tắt LuaChonVoucherTuDanhSach -> nhập tay bằng bàn phím số; coupon lớn hơn phải trả -> Trả lại theo desktop
            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanChuyenKhoan", 30);
            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanVoucher", 30);
            SetTcConfigInt(db, cfgRepo, fx, "LuaChonVoucherTuDanhSach", 0);

            ServiceOrderHeader bManDt = OpenTcBill(svc, fx, fx.TableCpManualDtId, 1m, null);
            ServiceOrderHeader bManTc = OpenTcBill(svc, fx, fx.TableCpManualTcId, 1m, null);

            decimal dtChangeNoCash = -1m;
            decimal dtChangeWithCash = -1m;
            PaymentExecutionResult dtManExec = null;
            using (var dtDlg = new PaymentDialog(svc, admin, svc.PreparePayment(bManDt.Id, fx.TableCpManualDtId)))
            {
                dtDlg.SuppressPopup = true;
                ShowFormOffscreen(dtDlg, dtDlg.Size);
                try
                {
                    dtDlg.VoucherBoxForTest.Value = 120000m;
                    Application.DoEvents();
                    dtChangeNoCash = dtDlg.ChangeBoxForTest.Value;
                    dtDlg.CashBoxForTest.Value = 50000m;
                    Application.DoEvents();
                    dtChangeWithCash = dtDlg.ChangeBoxForTest.Value;
                    dtDlg.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    dtManExec = dtDlg.ExecutionResult;
                }
                finally { if (!dtDlg.IsDisposed) dtDlg.Close(); }
            }

            bool manualEditOk = false;
            bool overDueChangeOk = false;
            PaymentExecutionResult tcManExec = null;
            using (var tcDlg = new TouchPaymentDialog(svc, admin, svc.PreparePayment(bManTc.Id, fx.TableCpManualTcId), false))
            {
                tcDlg.SuppressPopup = true;
                ShowFormOffscreen(tcDlg, new Size(1366, 768));
                try
                {
                    tcDlg.CouponFieldForTest.PerformClick();
                    tcDlg.KeyForTest("2").PerformClick();
                    tcDlg.KeyForTest("5").PerformClick();
                    tcDlg.KeyForTest("000").PerformClick();
                    bool after25k = tcDlg.CouponAmountForTest == 25000m && tcDlg.CashTenderedForTest == 75000m
                        && string.IsNullOrEmpty(tcDlg.VoucherIdForTest);
                    tcDlg.BackspaceButtonForTest.PerformClick();
                    bool afterBs = tcDlg.CouponAmountForTest == 2500m && tcDlg.CashTenderedForTest == 97500m;
                    manualEditOk = after25k && afterBs;

                    // Nhập coupon 120.000 > phải trả 100.000 -> Khách đưa gợi ý 0, Trả lại 0; khách đưa thêm 50.000 -> Trả lại 50.000 giống desktop
                    tcDlg.CouponFieldForTest.PerformClick();
                    tcDlg.DenomButtonForTest(100000m).PerformClick();
                    tcDlg.DenomButtonForTest(20000m).PerformClick();
                    bool noCashChg = tcDlg.CouponAmountForTest == 120000m && tcDlg.CashTenderedForTest == 0m
                        && tcDlg.ChangeLabelForTest.Text == "0" && dtChangeNoCash == 0m;
                    tcDlg.CashFieldForTest.PerformClick();
                    tcDlg.DenomButtonForTest(50000m).PerformClick();
                    overDueChangeOk = noCashChg && tcDlg.ChangeLabelForTest.Text == "50.000" && dtChangeWithCash == 50000m;

                    tcDlg.CloseNoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    tcManExec = tcDlg.ExecutionResult;
                }
                finally { if (!tcDlg.IsDisposed) tcDlg.Close(); }
            }

            string dtManDig = ReadTcPaidBillDigest(db, bManDt.Id, true, true);
            string tcManDig = ReadTcPaidBillDigest(db, bManTc.Id, true, true);
            Check("CK/Coupon (Tiêu chí 5): Tắt chọn từ danh sách nhập tay bằng bàn phím số trừ đúng; coupon lớn hơn phải trả tính Trả lại và ghi DB khớp desktop",
                manualEditOk && overDueChangeOk && dtManExec != null && dtManExec.Ok && tcManExec != null && tcManExec.Ok
                && dtManDig == tcManDig && !string.IsNullOrEmpty(tcManDig),
                "edit=" + manualEditOk + ", over=" + overDueChangeOk + ", same=" + (dtManDig == tcManDig));

            // Tiêu chí 6: Coupon (30k) + điểm (20k) + thẻ trả trước (40k) + chuyển khoản (60k) cùng lúc trên bill 200k -> gợi ý Khách đưa 50k, khớp desktop
            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanThe", 30);
            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanChuyenKhoan", 30);
            SetTcConfigInt(db, cfgRepo, fx, "CoThanhToanVoucher", 30);
            SetTcConfigInt(db, cfgRepo, fx, "LuaChonVoucherTuDanhSach", 30);
            SetTcConfigInt(db, cfgRepo, fx, "SuDungTheTraTruoc", 30);
            SetTcConfigInt(db, cfgRepo, fx, "SuDungDiemTichLuyDeThanhToan", 30);

            ServiceOrderHeader bCombDt = OpenTcBill(svc, fx, fx.TableComboDtId, 2m, fx.CustComboDtId);
            ServiceOrderHeader bCombTc = OpenTcBill(svc, fx, fx.TableComboTcId, 2m, fx.CustComboTcId);

            decimal dtSuggestedCash = -1m;
            PaymentExecutionResult dtCombExec = null;
            using (var dtDlg = new PaymentDialog(svc, admin, svc.PreparePayment(bCombDt.Id, fx.TableComboDtId)))
            {
                dtDlg.SuppressPopup = true;
                ShowFormOffscreen(dtDlg, dtDlg.Size);
                try
                {
                    SetDesktopVoucherIdForTest(dtDlg, fx.VoucherComboDtId);
                    dtDlg.VoucherBoxForTest.Value = 30000m;
                    dtDlg.PointsBoxForTest.Value = 20000m;
                    dtDlg.PrepaidBoxForTest.Value = 40000m;
                    dtDlg.TransferBoxForTest.Value = 60000m;
                    dtDlg.BankComboForTest.SelectId(fx.BankId);
                    Application.DoEvents();
                    dtSuggestedCash = dtDlg.CashBoxForTest.Value;
                    dtDlg.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    dtCombExec = dtDlg.ExecutionResult;
                }
                finally { if (!dtDlg.IsDisposed) dtDlg.Close(); }
            }

            bool comboStepsOk = false;
            PaymentExecutionResult tcCombExec = null;
            using (var tcDlg = new TouchPaymentDialog(svc, admin, svc.PreparePayment(bCombTc.Id, fx.TableComboTcId), false))
            {
                tcDlg.SuppressPopup = true;
                ShowFormOffscreen(tcDlg, new Size(1366, 768));
                try
                {
                    TouchCouponCodeDialog.PromptOverrideForTest = v => v(fx.VoucherComboTcCode);
                    tcDlg.CouponFieldForTest.PerformClick();
                    bool s1 = tcDlg.CashTenderedForTest == 170000m;

                    TouchRedeemPointsDialog.PromptOverrideForTest = (n, a, d, r) => new TouchRedeemPointsResult { UsedPoints = 20m, UsedMoney = 20000m };
                    tcDlg.PointsFieldForTest.PerformClick();
                    bool s2 = tcDlg.CashTenderedForTest == 150000m && tcDlg.CouponAmountForTest == 30000m;

                    TouchPrepaidCardDialog.PromptOverrideForTest = v => v(fx.CardComboTcCode);
                    tcDlg.PrepaidCaptionButtonForTest.PerformClick();
                    bool s3 = tcDlg.CashTenderedForTest == 110000m && tcDlg.PrepaidAmountForTest == 40000m;

                    tcDlg.TransferFieldForTest.PerformClick();
                    tcDlg.KeyForTest("6").PerformClick();
                    tcDlg.KeyForTest("0").PerformClick();
                    tcDlg.KeyForTest("000").PerformClick();
                    tcDlg.SelectBankAccountForTest(fx.BankId);
                    bool s4 = tcDlg.CashTenderedForTest == 50000m;

                    // Kiểm đường bỏ/áp lại thẻ trả trước và trừ điểm vẫn giữ đúng bộ số (coupon + chuyển khoản không bị rơi)
                    tcDlg.PrepaidClearButtonForTest.PerformClick();
                    bool s5 = tcDlg.CashTenderedForTest == 90000m && tcDlg.TransferAmountForTest == 60000m && tcDlg.CouponAmountForTest == 30000m;
                    tcDlg.PrepaidCaptionButtonForTest.PerformClick();
                    bool s6 = tcDlg.CashTenderedForTest == 50000m;
                    tcDlg.PointsClearButtonForTest.PerformClick();
                    bool s7 = tcDlg.CashTenderedForTest == 70000m && tcDlg.TransferAmountForTest == 60000m && tcDlg.CouponAmountForTest == 30000m;
                    tcDlg.PointsFieldForTest.PerformClick();
                    bool s8 = tcDlg.CashTenderedForTest == 50000m && dtSuggestedCash == 50000m;

                    comboStepsOk = s1 && s2 && s3 && s4 && s5 && s6 && s7 && s8;
                    tcDlg.CloseNoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    tcCombExec = tcDlg.ExecutionResult;
                }
                finally
                {
                    TouchCouponCodeDialog.PromptOverrideForTest = null;
                    TouchPrepaidCardDialog.PromptOverrideForTest = null;
                    TouchRedeemPointsDialog.PromptOverrideForTest = null;
                    if (!tcDlg.IsDisposed) tcDlg.Close();
                }
            }

            string dtCombDig = ReadTcPaidBillDigest(db, bCombDt.Id, false, false);
            string tcCombDig = ReadTcPaidBillDigest(db, bCombTc.Id, false, false);
            string dtCombFund = FormatBillFundDigest(db, bCombDt.Id);
            string tcCombFund = FormatBillFundDigest(db, bCombTc.Id);
            Check("CK/Coupon (Tiêu chí 6): Coupon + điểm + thẻ trả trước + chuyển khoản cùng lúc gợi ý Khách đưa 50.000, bỏ/áp lại không rơi số và ghi DB/quỹ khớp desktop",
                comboStepsOk && dtCombExec != null && dtCombExec.Ok && tcCombExec != null && tcCombExec.Ok
                && !string.IsNullOrEmpty(tcCombDig) && dtCombDig == tcCombDig && dtCombFund == tcCombFund,
                "steps=" + comboStepsOk + ", same=" + (dtCombDig == tcCombDig) + ", fund=" + tcCombFund);

            // Tiêu chí 7: VietQR trên màn hình phụ đúng số chuyển khoản (tạo, đổi số, về 0 thì mất)
            new VietQrAccountStore(db).Save(new[]
            {
                new VietQrAccountConfig { AccountId = fx.BankId, Bin = "970436", AccountNo = "0123456789" }
            });
            ServiceOrderHeader bQr = OpenTcBill(svc, fx, fx.TableQrId, 1m, null);
            PaymentDialogContext ctxQr = svc.PreparePayment(bQr.Id, fx.TableQrId);
            bool qrOnOk = false;
            bool qrUpdOk = false;
            bool qrOffOk = false;
            CustomerDisplayHub.Instance.ShowIdle();
            using (var dlgQr = new TouchPaymentDialog(svc, admin, ctxQr, false))
            using (CustomerDisplayPaymentBinder binder = CustomerDisplayPaymentBinder.Bind(dlgQr, ctxQr, new[] { bQr }, svc, db))
            {
                dlgQr.SuppressPopup = true;
                ShowFormOffscreen(dlgQr, new Size(1366, 768));
                try
                {
                    WaitForHubState(s => s.Mode == CustomerDisplayMode.Bill && s.Bill != null, 2000);
                    dlgQr.SelectBankAccountForTest(fx.BankId);
                    dlgQr.TransferFieldForTest.PerformClick();
                    dlgQr.KeyForTest("8").PerformClick();
                    dlgQr.KeyForTest("0").PerformClick();
                    dlgQr.KeyForTest("000").PerformClick();
                    CustomerDisplayState st1 = WaitForHubState(s => s.Bill != null && s.Bill.VietQr != null && s.Bill.VietQr.AmountVnd == 80000L, 2000);
                    qrOnOk = st1 != null && st1.Bill != null && st1.Bill.VietQr != null
                        && st1.Bill.VietQr.AmountVnd == 80000L && !string.IsNullOrEmpty(st1.Bill.VietQr.Payload);

                    dlgQr.TransferFieldForTest.PerformClick();
                    dlgQr.DenomButtonForTest(100000m).PerformClick();
                    CustomerDisplayState st2 = WaitForHubState(s => s.Bill != null && s.Bill.VietQr != null && s.Bill.VietQr.AmountVnd == 100000L, 2000);
                    qrUpdOk = st2 != null && st2.Bill != null && st2.Bill.VietQr != null && st2.Bill.VietQr.AmountVnd == 100000L;

                    dlgQr.TransferFieldForTest.PerformClick();
                    dlgQr.KeyForTest("0").PerformClick();
                    CustomerDisplayState st3 = WaitForHubState(s => s.Bill != null && s.Bill.VietQr == null, 2000);
                    qrOffOk = st3 != null && st3.Bill != null && st3.Bill.VietQr == null;
                }
                finally { if (!dlgQr.IsDisposed) dlgQr.Close(); }
            }
            Check("CK/Coupon (Tiêu chí 7): VietQR trên màn hình phụ cập nhật đúng số chuyển khoản (80.000 -> 100.000 -> 0 mất QR)",
                qrOnOk && qrUpdOk && qrOffOk,
                "on=" + qrOnOk + ", upd=" + qrUpdOk + ", off=" + qrOffOk);

            // Tiêu chí 8: Không cắt chữ và không scrollbar ở 1366x768 và 1024x768 khi mọi ô (và mọi nút phụ) cùng hiện
            ServiceOrderHeader bLay = OpenTcBill(svc, fx, fx.TableLayoutId, 2m, fx.CustComboTcId);
            PaymentDialogContext ctxLay = svc.PreparePayment(bLay.Id, fx.TableLayoutId);
            string clip1366 = "";
            string clip1024 = "";
            string clipCouponDlg = "";
            bool allSideBtnsVisible = false;
            bool noScroll = true;
            using (var dlgLay = new TouchPaymentDialog(svc, admin, ctxLay, false))
            {
                dlgLay.SuppressPopup = true;
                ShowFormOffscreen(dlgLay, new Size(1366, 768));
                try
                {
                    TouchCouponCodeDialog.PromptOverrideForTest = v => new VoucherInfo { Id = "layout-vc", Code = "LAYCP", Value = 30000m };
                    TouchPrepaidCardDialog.PromptOverrideForTest = v => new PrepaidCardInfo { Id = "layout-pc", Code = "LAYTT", Balance = 50000m };
                    TouchRedeemPointsDialog.PromptOverrideForTest = (n, a, d, r) => new TouchRedeemPointsResult { UsedPoints = 10m, UsedMoney = 10000m };
                    dlgLay.CouponFieldForTest.PerformClick();
                    dlgLay.PrepaidCaptionButtonForTest.PerformClick();
                    dlgLay.PointsFieldForTest.PerformClick();
                    dlgLay.TransferFieldForTest.PerformClick();
                    dlgLay.DenomButtonForTest(50000m).PerformClick();
                    Application.DoEvents();

                    allSideBtnsVisible = dlgLay.BankAccountButtonForTest.Visible
                        && dlgLay.CouponClearButtonForTest.Visible
                        && dlgLay.PrepaidClearButtonForTest.Visible
                        && dlgLay.PointsClearButtonForTest.Visible;
                    if (HasWindowsScrollBar(dlgLay)) noScroll = false;
                    clip1366 = FindClippedControls(dlgLay);

                    dlgLay.Size = new Size(1024, 768);
                    dlgLay.PerformLayout();
                    Application.DoEvents();
                    if (HasWindowsScrollBar(dlgLay)) noScroll = false;
                    clip1024 = FindClippedControls(dlgLay);
                }
                finally
                {
                    TouchCouponCodeDialog.PromptOverrideForTest = null;
                    TouchPrepaidCardDialog.PromptOverrideForTest = null;
                    TouchRedeemPointsDialog.PromptOverrideForTest = null;
                    dlgLay.Close();
                }
            }
            using (var cdLay = new TouchCouponCodeDialog(code => svc.ValidateVoucherCode(code, null)))
            {
                cdLay.SuppressPopup = true;
                ShowFormOffscreen(cdLay, cdLay.Size);
                try
                {
                    if (HasWindowsScrollBar(cdLay)) noScroll = false;
                    clipCouponDlg = FindClippedControls(cdLay);
                }
                finally { cdLay.Close(); }
            }
            Check("CK/Coupon (Tiêu chí 8): Không cắt chữ và không scrollbar ở 1366x768 và 1024x768 với mọi ô cùng hiện (kể cả hộp nhập mã coupon)",
                noScroll && allSideBtnsVisible && string.IsNullOrEmpty(clip1366) && string.IsNullOrEmpty(clip1024) && string.IsNullOrEmpty(clipCouponDlg),
                "noScr=" + noScroll + ", side=" + allSideBtnsVisible + ", 1366=" + OneLine(clip1366) + ", 1024=" + OneLine(clip1024) + ", cpDlg=" + OneLine(clipCouponDlg));
        }
    }
}
