using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void TouchPosMoc2PrepaidCardTests(
            string db, ConfigRepository cfgRepo, UserSession admin, TouchMoc2Fixture fx)
        {
            var svc = new TableService(admin);

            // Tạo 2 bill y hệt nhau 130.000đ (2 Phở 50k + 1 Trà 30k) cho Desktop PaymentDialog vs TouchPaymentDialog; 1 bill gắn khách có thẻ liên kết
            ServiceOrderHeader dtBill = OpenMoc2Bill(svc, fx, fx.TablePayDtId, fx.ProdFoodId, 2m);
            svc.AddItem(dtBill.Id, fx.TablePayDtId, fx.ProdDrinkId, 1m);
            BookingExec(db, "UPDATE TDONHANG SET DKHACHHANGID = @K WHERE ID = @I", "@K", fx.CustomerDtId, "@I", dtBill.Id);

            ServiceOrderHeader tcBill = OpenMoc2Bill(svc, fx, fx.TablePayTcId, fx.ProdFoodId, 2m);
            svc.AddItem(tcBill.Id, fx.TablePayTcId, fx.ProdDrinkId, 1m);

            ServiceOrderHeader linkedBill = OpenMoc2Bill(svc, fx, fx.TablePayLinkedId, fx.ProdFoodId, 2m);
            BookingExec(db, "UPDATE TDONHANG SET DKHACHHANGID = @K WHERE ID = @I", "@K", fx.CustomerLinkedId, "@I", linkedBill.Id);

            // 1. Tắt cấu hình SuDungTheTraTruoc -> ẩn hàng THẺ TRẢ TRƯỚC, các hàng khác dồn lại, không cắt chữ
            cfgRepo.Save(new[] { new ConfigChange { Name = "SuDungTheTraTruoc", DataType = 3, IntValue = 0 } }, "selftest");
            SystemConfig.Reload(db);

            bool hiddenWhenOffOk = false;
            PaymentDialogContext ctxOff = svc.PreparePayment(tcBill.Id, fx.TablePayTcId);
            using (var dlgOff = new TouchPaymentDialog(svc, admin, ctxOff, false))
            {
                dlgOff.SuppressPopup = true;
                ShowFormOffscreen(dlgOff, new Size(1366, 768));
                try
                {
                    int gapCardToChange = dlgOff.ChangeLabelForTest.Top - dlgOff.CardFieldForTest.Bottom;
                    int gapCashToCard = dlgOff.CardFieldForTest.Top - dlgOff.CashFieldForTest.Bottom;
                    hiddenWhenOffOk = !dlgOff.PrepaidRowVisibleForTest
                        && !dlgOff.PrepaidFieldForTest.Visible
                        && !dlgOff.PrepaidCaptionButtonForTest.Visible
                        && Math.Abs(gapCardToChange - gapCashToCard) <= 4
                        && string.IsNullOrEmpty(FindClippedControls(dlgOff));
                }
                finally { dlgOff.Close(); }
            }

            // Bật lại SuDungTheTraTruoc = 30
            cfgRepo.Save(new[] { new ConfigChange { Name = "SuDungTheTraTruoc", DataType = 3, IntValue = 30 } }, "selftest");
            SystemConfig.Reload(db);

            // 2. KHÔNG tự điền thẻ gắn hồ sơ khách trên TouchPaymentDialog
            bool noAutoFillLinkedOk = false;
            PaymentDialogContext ctxLinked = svc.PreparePayment(linkedBill.Id, fx.TablePayLinkedId);
            using (var dlgLinked = new TouchPaymentDialog(svc, admin, ctxLinked, false))
            {
                dlgLinked.SuppressPopup = true;
                ShowFormOffscreen(dlgLinked, new Size(1366, 768));
                try
                {
                    noAutoFillLinkedOk = ctxLinked.InitialCustomerState != null
                        && ctxLinked.InitialCustomerState.LinkedPrepaidCard != null
                        && dlgLinked.PrepaidRowVisibleForTest
                        && dlgLinked.PrepaidAmountForTest == 0m
                        && string.IsNullOrEmpty(dlgLinked.PrepaidCardIdForTest)
                        && dlgLinked.CashTenderedForTest == 100000m;
                }
                finally { dlgLinked.Close(); }
            }

            // 3. Hộp nhập mã thẻ cảm ứng (TouchPrepaidCardDialog): phím Đóng QWERTY = Hủy; chặn mã rỗng, không tồn tại, thẻ khóa, thẻ hết hạn, thẻ hết tiền; thẻ hợp lệ trả đúng số dư T1 (100k - 20k = 80k)
            var excludeIds = new List<string> { tcBill.Id };
            bool qwertyCloseCancelOk = false;
            bool invalidCardsBlockedOk = false;
            bool validCardT1Ok = false;

            using (var cd = new TouchPrepaidCardDialog(code => svc.ValidatePrepaidCardCode(code, excludeIds)))
            {
                cd.SuppressPopup = true;
                ShowFormOffscreen(cd, cd.Size);
                try
                {
                    cd.CodeBoxForTest.Text = fx.CardValidTcCode;
                    cd.KeyboardForTest.FindKeyForTest("Đóng").PerformClick();
                    qwertyCloseCancelOk = cd.DialogResult == DialogResult.Cancel && cd.SelectedCard == null;
                }
                finally { if (!cd.IsDisposed) cd.Close(); }
            }

            using (var cd = new TouchPrepaidCardDialog(code => svc.ValidatePrepaidCardCode(code, excludeIds)))
            {
                cd.SuppressPopup = true;
                ShowFormOffscreen(cd, cd.Size);
                try
                {
                    cd.CodeBoxForTest.Text = "";
                    cd.OkButtonForTest.PerformClick();
                    bool emptyErr = cd.LastWarningForTest == ServicePaymentConstants.PrepaidCodeEmpty;

                    cd.CodeBoxForTest.Text = "KHONG-TON-TAI-" + fx.Tag;
                    cd.OkButtonForTest.PerformClick();
                    bool notFoundErr = cd.LastWarningForTest == ServicePaymentConstants.PrepaidNotFound("KHONG-TON-TAI-" + fx.Tag);

                    cd.CodeBoxForTest.Text = fx.CardLockedCode;
                    cd.OkButtonForTest.PerformClick();
                    bool lockedErr = cd.LastWarningForTest == ServicePaymentConstants.PrepaidLocked;

                    cd.CodeBoxForTest.Text = fx.CardExpiredCode;
                    cd.OkButtonForTest.PerformClick();
                    bool expiredErr = cd.LastWarningForTest == ServicePaymentConstants.PrepaidExpired;

                    cd.CodeBoxForTest.Text = fx.CardZeroCode;
                    cd.OkButtonForTest.PerformClick();
                    bool zeroErr = cd.LastWarningForTest == ServicePaymentConstants.PrepaidEmptyBalance;

                    invalidCardsBlockedOk = emptyErr && notFoundErr && lockedErr && expiredErr && zeroErr && !cd.IsDisposed;

                    cd.CodeBoxForTest.Text = fx.CardValidTcCode;
                    cd.OkButtonForTest.PerformClick();
                    validCardT1Ok = cd.DialogResult == DialogResult.OK && cd.SelectedCard != null
                        && cd.SelectedCard.Id == fx.CardValidTcId && cd.SelectedCard.Balance == 80000m;
                }
                finally { if (!cd.IsDisposed) cd.Close(); }
            }

            // 4. Thanh toán bằng thẻ trả trước: Desktop PaymentDialog thật vs TouchPaymentDialog thật (trừ 60k từ thẻ 80k + tiền mặt 100k -> trả lại 30k)
            PaymentDialogContext dtCtx = svc.PreparePayment(dtBill.Id, fx.TablePayDtId);
            PaymentExecutionResult dtExec = null;
            using (var dtDlg = new PaymentDialog(svc, admin, dtCtx))
            {
                dtDlg.SuppressPopup = true;
                ShowFormOffscreen(dtDlg, dtDlg.Size);
                try
                {
                    dtDlg.PrepaidBoxForTest.Value = 60000m;
                    dtDlg.CashBoxForTest.Value = 100000m;
                    dtDlg.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    dtExec = dtDlg.ExecutionResult;
                }
                finally { if (!dtDlg.IsDisposed) dtDlg.Close(); }
            }

            // Đường cảm ứng trên TouchPaymentDialog: áp thẻ -> kiểm gợi ý 80k & tiền mặt 50k -> thử sửa vượt 80k bị chặn đúng câu -> sửa thành 60k -> tiền mặt gợi ý 70k -> đưa 100k -> trả lại 30k -> đóng bill
            PaymentDialogContext tcCtx = svc.PreparePayment(tcBill.Id, fx.TablePayTcId);
            bool applyDefaultOk = false;
            bool overBalanceBlockedOk = false;
            bool editAndRecalcOk = false;
            PaymentExecutionResult tcExec = null;

            using (var dlg = new TouchPaymentDialog(svc, admin, tcCtx, false))
            {
                dlg.SuppressPopup = true;
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    TouchPrepaidCardDialog.PromptOverrideForTest = validator => validator(fx.CardValidTcCode);
                    dlg.PrepaidCaptionButtonForTest.PerformClick();
                    applyDefaultOk = dlg.PrepaidCardIdForTest == fx.CardValidTcId
                        && dlg.PrepaidAmountForTest == 80000m
                        && dlg.CashTenderedForTest == 50000m
                        && dlg.ChangeLabelForTest.Text == "0";

                    // Chọn ô thẻ trả trước để sửa; bấm mệnh giá 100.000 (> 80.000) -> chặn đúng câu thông báo gốc và giữ nguyên 80.000
                    dlg.PrepaidFieldForTest.PerformClick();
                    dlg.DenomButtonForTest(100000m).PerformClick();
                    string expectedOverMsg = "THẺ TRẢ TRƯỚC CHỈ CÒN 80.000, KHÔNG THỂ TRẢ QUÁ SỐ TIỀN CÒN LẠI";
                    overBalanceBlockedOk = dlg.LastWarningForTest == expectedOverMsg
                        && dlg.PrepaidAmountForTest == 80000m;

                    // Sửa thành 60.000 bằng bàn phím số -> tiền mặt gợi ý tự tính lại 70.000; chọn ô tiền mặt đưa 100.000 -> trả lại 30.000
                    dlg.KeyForTest("6").PerformClick();
                    dlg.KeyForTest("0").PerformClick();
                    dlg.KeyForTest("000").PerformClick();
                    bool after60k = dlg.PrepaidAmountForTest == 60000m && dlg.CashTenderedForTest == 70000m;
                    dlg.CashFieldForTest.PerformClick();
                    dlg.DenomButtonForTest(100000m).PerformClick();
                    editAndRecalcOk = after60k && dlg.CashTenderedForTest == 100000m && dlg.ChangeLabelForTest.Text == "30.000";

                    dlg.CloseNoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    tcExec = dlg.ExecutionResult;
                }
                finally
                {
                    TouchPrepaidCardDialog.PromptOverrideForTest = null;
                    if (!dlg.IsDisposed) dlg.Close();
                }
            }

            // So từng cột tiền & thanh toán TDONHANG giữa PaymentDialog desktop và TouchPaymentDialog + xác nhận DTHETRATRUOCID & số dư giảm 80k -> 20k
            string dtDigest = ReadPaidBillMoneyDigestForPrepaid(db, dtBill.Id);
            string tcDigest = ReadPaidBillMoneyDigestForPrepaid(db, tcBill.Id);
            string tcCardIdInDb = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT DTHETRATRUOCID FROM TDONHANG WHERE ID = @I", "@I", tcBill.Id)));
            PrepaidCardInfo afterPayCard = svc.ValidatePrepaidCardCode(fx.CardValidTcCode, null);
            bool parityAndBalanceOk = dtExec != null && dtExec.Ok && tcExec != null && tcExec.Ok
                && dtDigest == tcDigest && !string.IsNullOrEmpty(tcDigest)
                && tcCardIdInDb == fx.CardValidTcId
                && afterPayCard != null && afterPayCard.IsValid && afterPayCard.Balance == 20000m;

            Check("POS Cảm ứng Mốc 2 G8 Thẻ trả trước: ẩn khi tắt cấu hình, không tự điền thẻ khách, chặn thẻ khóa/hết hạn/hết tiền/vượt số dư, Đóng QWERTY=Hủy, khớp TDONHANG PaymentDialog desktop và trừ số dư đúng (T1)",
                hiddenWhenOffOk && noAutoFillLinkedOk && qwertyCloseCancelOk && invalidCardsBlockedOk && validCardT1Ok
                && applyDefaultOk && overBalanceBlockedOk && editAndRecalcOk && parityAndBalanceOk,
                "off=" + hiddenWhenOffOk + ", noAuto=" + noAutoFillLinkedOk + ", qwClose=" + qwertyCloseCancelOk
                + ", inv=" + invalidCardsBlockedOk + ", t1=" + validCardT1Ok + ", def=" + applyDefaultOk
                + ", over=" + overBalanceBlockedOk + ", edit=" + editAndRecalcOk + ", parity=" + parityAndBalanceOk);
        }

        private static string ReadPaidBillMoneyDigestForPrepaid(string db, string billId)
        {
            return DbHelper.Read(db, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT DATHANHTOAN, COALESCE(TIENHANG, 0) AS TIENHANG, COALESCE(GIAMGIAMATHANG, 0) AS GGMH, " +
                    "COALESCE(TILEGIAMGIA, 0) AS TLGG, COALESCE(TIENGIAMGIA, 0) AS TGG, " +
                    "COALESCE(PHIDICHVU, 0) AS PDV, COALESCE(TIENTHUE, 0) AS THUE, COALESCE(TONGCONG, 0) AS TONGCONG, " +
                    "COALESCE(NOCU, 0) AS NOCU, COALESCE(DATTRUOC, 0) AS DT, " +
                    "COALESCE(TIENMAT, 0) AS TM, COALESCE(THE, 0) AS THE, COALESCE(CHUYENKHOAN, 0) AS CK, " +
                    "COALESCE(THETRATRUOC, 0) AS TTT_THE, COALESCE(VOUCHER, 0) AS VC, COALESCE(TRUTICHLUY, 0) AS TTL, " +
                    "COALESCE(KHACHDUA, 0) AS KD, COALESCE(TRALAI, 0) AS TL, COALESCE(TIENTHANHTOAN, 0) AS TTT, " +
                    "COALESCE(CONLAI, 0) AS CL, COALESCE(CONGNO, 0) AS CN, COALESCE(CONNO, 0) AS CNF, COALESCE(DIEM, 0) AS DIEM " +
                    "FROM TDONHANG WHERE ID = @I",
                    "@I", billId);
                if (dt.Rows.Count == 0)
                    return "";
                DataRow r = dt.Rows[0];
                return string.Join("|", new[]
                {
                    DbHelper.Int(r["DATHANHTOAN"]).ToString(),
                    DbHelper.Dec(r["TIENHANG"]).ToString("0.##"),
                    DbHelper.Dec(r["GGMH"]).ToString("0.##"),
                    DbHelper.Dec(r["TLGG"]).ToString("0.##"),
                    DbHelper.Dec(r["TGG"]).ToString("0.##"),
                    DbHelper.Dec(r["PDV"]).ToString("0.##"),
                    DbHelper.Dec(r["THUE"]).ToString("0.##"),
                    DbHelper.Dec(r["TONGCONG"]).ToString("0.##"),
                    DbHelper.Dec(r["NOCU"]).ToString("0.##"),
                    DbHelper.Dec(r["DT"]).ToString("0.##"),
                    DbHelper.Dec(r["TM"]).ToString("0.##"),
                    DbHelper.Dec(r["THE"]).ToString("0.##"),
                    DbHelper.Dec(r["CK"]).ToString("0.##"),
                    DbHelper.Dec(r["TTT_THE"]).ToString("0.##"),
                    DbHelper.Dec(r["VC"]).ToString("0.##"),
                    DbHelper.Dec(r["TTL"]).ToString("0.##"),
                    DbHelper.Dec(r["KD"]).ToString("0.##"),
                    DbHelper.Dec(r["TL"]).ToString("0.##"),
                    DbHelper.Dec(r["TTT"]).ToString("0.##"),
                    DbHelper.Dec(r["CL"]).ToString("0.##"),
                    DbHelper.Dec(r["CN"]).ToString("0.##"),
                    DbHelper.Int(r["CNF"]).ToString(),
                    DbHelper.Dec(r["DIEM"]).ToString("0.##")
                });
            });
        }
    }
}
