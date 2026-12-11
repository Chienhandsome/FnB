using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Phần selftest Trừ tích lũy (§6.4–§6.8) và đối chiếu desktop PaymentDialog
    /// (TRUTICHLUY, DIEMGIAM, quỹ, thanh toán gộp nhóm Q18).
    /// </summary>
    public static partial class SelfTest
    {
        private static void TouchRedeemPointsUiAndParityTests(
            string db, ConfigRepository cfgRepo, UserSession admin, TouchCustPointsFixture fx)
        {
            var svc = new TableService(admin);

            ServiceOrderHeader billOff = OpenCpBill(svc, fx, fx.TablePayOffId, 1m, fx.CustPts50Id);
            ServiceOrderHeader billNoCust = OpenCpBill(svc, fx, fx.TablePayNoCustId, 1m, null);
            ServiceOrderHeader bill50 = OpenCpBill(svc, fx, fx.TablePay50Id, 1m, fx.CustPts50Id); // 20.000đ

            // §6.4: Tắt cấu hình SuDungDiemTichLuyDeThanhToan -> ẩn ô Trừ tích lũy, bố cục giống trước
            SetCpConfigInt(db, cfgRepo, fx, "SuDungDiemTichLuyDeThanhToan", 0);
            bool hiddenWhenOffOk = false;
            PaymentDialogContext ctxOff = svc.PreparePayment(billOff.Id, fx.TablePayOffId);
            using (var dlgOff = new TouchPaymentDialog(svc, admin, ctxOff, false))
            {
                dlgOff.SuppressPopup = true;
                ShowFormOffscreen(dlgOff, new Size(1366, 768));
                try
                {
                    int gapCashCard = dlgOff.CardFieldForTest.Top - dlgOff.CashFieldForTest.Bottom;
                    int gapCardChange = dlgOff.ChangeLabelForTest.Top - dlgOff.CardFieldForTest.Bottom;
                    hiddenWhenOffOk = !dlgOff.PointsRowVisibleForTest
                        && !dlgOff.PointsFieldForTest.Visible
                        && !dlgOff.PointsCaptionLabelForTest.Visible
                        && Math.Abs(gapCardChange - gapCashCard) <= 4
                        && string.IsNullOrEmpty(FindClippedControls(dlgOff));
                }
                finally { dlgOff.Close(); }
            }
            Check("KH Trừ điểm (§6.4 ẩn khi tắt cấu hình): SuDungDiemTichLuyDeThanhToan=0 ẩn ô Trừ tích lũy, bố cục không đổi và không cắt chữ",
                hiddenWhenOffOk);

            SetCpConfigInt(db, cfgRepo, fx, "SuDungDiemTichLuyDeThanhToan", 30);

            // §6.5: Chưa chọn khách -> báo đúng "Vui lòng chọn khách hàng trước", không mở hộp
            bool noCustBlockedOk = false;
            int redeemOpenCalls = 0;
            PaymentDialogContext ctxNoCust = svc.PreparePayment(billNoCust.Id, fx.TablePayNoCustId);
            using (var dlgNoCust = new TouchPaymentDialog(svc, admin, ctxNoCust, false))
            {
                dlgNoCust.SuppressPopup = true;
                ShowFormOffscreen(dlgNoCust, new Size(1366, 768));
                try
                {
                    TouchRedeemPointsDialog.PromptOverrideForTest = (n, a, d, r) => { redeemOpenCalls++; return null; };
                    dlgNoCust.PointsFieldForTest.PerformClick();
                    Application.DoEvents();
                    noCustBlockedOk = dlgNoCust.PointsRowVisibleForTest
                        && dlgNoCust.PointsFieldForTest.Visible
                        && dlgNoCust.LastWarningForTest == TouchPaymentDialog.PointsRequireCustomerMessage
                        && redeemOpenCalls == 0
                        && dlgNoCust.PointsMoneyForTest == 0m;
                }
                finally
                {
                    TouchRedeemPointsDialog.PromptOverrideForTest = null;
                    dlgNoCust.Close();
                }
            }
            Check("KH Trừ điểm (§6.5 chưa chọn khách): báo đúng câu 'Vui lòng chọn khách hàng trước' và không mở hộp Trừ tích lũy",
                noCustBlockedOk, "calls=" + redeemOpenCalls);

            // §6.6: Khách 50 điểm, bill 20.000, quy đổi 1.000: đồng bộ 2 chiều, tối đa 2 số lẻ điểm, Sử dụng hết -> 20.000 (20đ), Khách đưa 0, Trả lại 0
            bool redeemDialog2WayAndUseAllOk = false;
            TouchRedeemPointsResult useAllRes = null;
            using (var rp = new TouchRedeemPointsDialog(fx.CustPts50Name, 50m, 20000m, 1000m))
            {
                rp.SuppressPopup = true;
                ShowFormOffscreen(rp, new Size(1366, 768));
                try
                {
                    bool headerAndRoOk = rp.CustomerLabelForTest.Text == "KHÁCH HÀNG: " + fx.CustPts50Name
                        && rp.AvailPointsLabelForTest.Text == "50"
                        && rp.AvailMoneyLabelForTest.Text == "50.000"
                        && string.IsNullOrEmpty(FindClippedControls(rp));

                    // Nhập qua bàn phím số cảm ứng: tối đa 2 số lẻ điểm ("12,345" -> chỉ nhận "12,34")
                    rp.KeyForTest("1").PerformClick();
                    rp.KeyForTest("2").PerformClick();
                    rp.KeyForTest(".").PerformClick();
                    rp.KeyForTest("3").PerformClick();
                    rp.KeyForTest("4").PerformClick();
                    rp.KeyForTest("5").PerformClick();
                    Application.DoEvents();
                    bool max2DecOk = rp.UsePointsBoxForTest.Text == "12,34"
                        && rp.UsedPoints == 12.34m && rp.UsedMoney == 12340m;

                    rp.UseMoneyBoxForTest.Text = "15000";
                    Application.DoEvents();
                    bool moneyToPts = rp.UsedMoney == 15000m && rp.UsedPoints == 15m && rp.UsePointsBoxForTest.Text == "15";

                    rp.UseAllButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool useAllOk = rp.DialogResult == DialogResult.OK && rp.UsedPoints == 20m && rp.UsedMoney == 20000m;
                    if (useAllOk)
                        useAllRes = new TouchRedeemPointsResult { UsedPoints = rp.UsedPoints, UsedMoney = rp.UsedMoney };

                    redeemDialog2WayAndUseAllOk = headerAndRoOk && max2DecOk && moneyToPts && useAllOk;
                }
                finally { if (!rp.IsDisposed) rp.Close(); }
            }

            bool applyUseAllOnPaymentOk = false;
            bool cancelLeavesUnchangedOk = false;
            PaymentDialogContext ctx50 = svc.PreparePayment(bill50.Id, fx.TablePay50Id);
            using (var dlg50 = new TouchPaymentDialog(svc, admin, ctx50, false))
            {
                dlg50.SuppressPopup = true;
                ShowFormOffscreen(dlg50, new Size(1366, 768));
                try
                {
                    TouchRedeemPointsDialog.PromptOverrideForTest = (n, a, d, r) => useAllRes;
                    dlg50.PointsFieldForTest.PerformClick();
                    Application.DoEvents();
                    applyUseAllOnPaymentOk = ctx50.InitialCustomerState != null
                        && ctx50.InitialCustomerState.AvailablePoints == 50m
                        && dlg50.PointsMoneyForTest == 20000m
                        && dlg50.PointsFieldForTest.Text == "20.000"
                        && dlg50.CashTenderedForTest == 0m
                        && dlg50.CashFieldForTest.Text == "0"
                        && dlg50.ChangeLabelForTest.Text == "0";

                    TouchRedeemPointsDialog.PromptOverrideForTest = (n, a, d, r) => null;
                    dlg50.PointsFieldForTest.PerformClick();
                    Application.DoEvents();
                    cancelLeavesUnchangedOk = dlg50.PointsMoneyForTest == 20000m
                        && dlg50.CashTenderedForTest == 0m
                        && dlg50.ChangeLabelForTest.Text == "0";
                }
                finally
                {
                    TouchRedeemPointsDialog.PromptOverrideForTest = null;
                    dlg50.Close();
                }
            }
            Check("KH Trừ điểm (§6.6 Sử dụng hết 50 điểm / bill 20.000 / quy đổi 1.000): trừ 20.000 (20 điểm), Khách đưa 0, Trả lại 0, đồng bộ 2 chiều tối đa 2 số lẻ",
                redeemDialog2WayAndUseAllOk && applyUseAllOnPaymentOk,
                "dlg=" + redeemDialog2WayAndUseAllOk + ", pay=" + applyUseAllOnPaymentOk);

            // §6.7: Nhập quá điểm, <= 0, chưa cấu hình quy đổi bị chặn; Hủy bỏ không đổi gì
            bool overZeroRateBlockedOk = false;
            using (var rpBlk = new TouchRedeemPointsDialog(fx.CustPts50Name, 50m, 100000m, 1000m))
            {
                rpBlk.SuppressPopup = true;
                ShowFormOffscreen(rpBlk, new Size(1366, 768));
                try
                {
                    rpBlk.UsePointsBoxForTest.Text = "0";
                    rpBlk.AcceptButtonForTest.PerformClick();
                    bool zeroBlocked = rpBlk.LastWarningForTest == ServicePaymentConstants.PointsRangeWarning(50m) && !rpBlk.IsDisposed;

                    rpBlk.UsePointsBoxForTest.Text = "60";
                    rpBlk.AcceptButtonForTest.PerformClick();
                    bool overBlocked = rpBlk.LastWarningForTest == ServicePaymentConstants.PointsRangeWarning(50m) && !rpBlk.IsDisposed;

                    rpBlk.UsePointsBoxForTest.Text = "20";
                    rpBlk.CancelButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool cancelOk = rpBlk.DialogResult == DialogResult.Cancel;

                    overZeroRateBlockedOk = zeroBlocked && overBlocked && cancelOk;
                }
                finally { if (!rpBlk.IsDisposed) rpBlk.Close(); }
            }
            bool rateZeroBlockedOk = false;
            using (var rpRate0 = new TouchRedeemPointsDialog(fx.CustPts50Name, 50m, 20000m, 0m))
            {
                rpRate0.SuppressPopup = true;
                ShowFormOffscreen(rpRate0, new Size(1366, 768));
                try
                {
                    rpRate0.UseAllButtonForTest.PerformClick();
                    rateZeroBlockedOk = rpRate0.LastWarningForTest == ServicePaymentConstants.PointRateNotConfigured && !rpRate0.IsDisposed;
                }
                finally { if (!rpRate0.IsDisposed) rpRate0.Close(); }
            }
            Check("KH Trừ điểm (§6.7 chặn nhập <= 0, quá điểm đang có, chưa cấu hình quy đổi & Hủy bỏ không đổi gì)",
                overZeroRateBlockedOk && rateZeroBlockedOk && cancelLeavesUnchangedOk,
                "blk=" + overZeroRateBlockedOk + ", rate0=" + rateZeroBlockedOk + ", cancel=" + cancelLeavesUnchangedOk);

            // §6.8: Đóng bill: TRUTICHLUY, DIEMGIAM, quỹ giống hệt desktop PaymentDialog + thanh toán gộp nhóm lấp từ bill đầu (Q18)
            ServiceOrderHeader billDt = OpenCpBill(svc, fx, fx.TablePayDtId, 3m, fx.CustPayDtId); // 60.000đ
            ServiceOrderHeader billTc = OpenCpBill(svc, fx, fx.TablePayTcId, 3m, fx.CustPayTcId); // 60.000đ

            PaymentDialogContext dtCtx = svc.PreparePayment(billDt.Id, fx.TablePayDtId);
            PaymentExecutionResult dtExec = null;
            using (var dtDlg = new PaymentDialog(svc, admin, dtCtx))
            {
                dtDlg.SuppressPopup = true;
                ShowFormOffscreen(dtDlg, dtDlg.Size);
                try
                {
                    dtDlg.PointsBoxForTest.Value = 20000m;
                    dtDlg.CashBoxForTest.Value = 50000m;
                    dtDlg.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    dtExec = dtDlg.ExecutionResult;
                }
                finally { if (!dtDlg.IsDisposed) dtDlg.Close(); }
            }

            PaymentDialogContext tcCtx = svc.PreparePayment(billTc.Id, fx.TablePayTcId);
            PaymentExecutionResult tcExec = null;
            using (var tcDlg = new TouchPaymentDialog(svc, admin, tcCtx, false))
            {
                tcDlg.SuppressPopup = true;
                ShowFormOffscreen(tcDlg, new Size(1366, 768));
                try
                {
                    TouchRedeemPointsDialog.PromptOverrideForTest = (n, a, d, r) =>
                        new TouchRedeemPointsResult { UsedPoints = 20m, UsedMoney = 20000m };
                    tcDlg.PointsFieldForTest.PerformClick();
                    Application.DoEvents();
                    tcDlg.DenomButtonForTest(50000m).PerformClick();
                    Application.DoEvents();
                    tcDlg.CloseNoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    tcExec = tcDlg.ExecutionResult;
                }
                finally
                {
                    TouchRedeemPointsDialog.PromptOverrideForTest = null;
                    if (!tcDlg.IsDisposed) tcDlg.Close();
                }
            }

            string dtDigest = ReadPaidBillPointsDigest(db, billDt.Id);
            string tcDigest = ReadPaidBillPointsDigest(db, billTc.Id);
            string dtFund = FormatBillFundDigest(db, billDt.Id);
            string tcFund = FormatBillFundDigest(db, billTc.Id);
            bool singleParityOk = dtExec != null && dtExec.Ok && tcExec != null && tcExec.Ok
                && !string.IsNullOrEmpty(tcDigest) && dtDigest == tcDigest && dtFund == tcFund
                && tcDigest.Contains("|TTL=20000|DG=20|")
                && tcFund == "TM +40000";

            // Thanh toán gộp nhóm Q18: bill 1 = 20.000, bill 2 = 40.000, trừ 30.000 điểm -> bill 1 lấy 20.000 (20đ), bill 2 lấy 10.000 (10đ)
            ServiceOrderHeader bG1 = OpenCpBill(svc, fx, fx.TableGrp1Id, 1m, fx.CustGrpId);
            ServiceOrderHeader bG2 = OpenCpBill(svc, fx, fx.TableGrp2Id, 2m, fx.CustGrpId);
            BookingExec(db, "UPDATE TDONHANG SET BATDAU = @T WHERE ID = @I", "@T", bG1.BatDau.AddMinutes(-5), "@I", bG1.Id);
            GroupAssignResult grpAssign = svc.AssignPaymentGroup(new[] { bG1.Id, bG2.Id });
            PaymentDialogContext grpCtx = svc.PreparePayment(bG1.Id, fx.TableGrp1Id);
            PaymentExecutionResult grpExec = null;
            using (var grpDlg = new TouchPaymentDialog(svc, admin, grpCtx, false))
            {
                grpDlg.SuppressPopup = true;
                ShowFormOffscreen(grpDlg, new Size(1366, 768));
                try
                {
                    TouchRedeemPointsDialog.PromptOverrideForTest = (n, a, d, r) =>
                        new TouchRedeemPointsResult { UsedPoints = 30m, UsedMoney = 30000m };
                    grpDlg.PointsFieldForTest.PerformClick();
                    Application.DoEvents();
                    grpDlg.CloseNoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    grpExec = grpDlg.ExecutionResult;
                }
                finally
                {
                    TouchRedeemPointsDialog.PromptOverrideForTest = null;
                    if (!grpDlg.IsDisposed) grpDlg.Close();
                }
            }
            string g1Digest = ReadPaidBillPointsDigest(db, bG1.Id);
            string g2Digest = ReadPaidBillPointsDigest(db, bG2.Id);
            bool groupQ18Ok = grpAssign.Ok && grpExec != null && grpExec.Ok
                && g1Digest.Contains("|TTL=20000|DG=20|")
                && g2Digest.Contains("|TTL=10000|DG=10|");

            Check("KH Trừ điểm (§6.8 đóng bill khớp desktop & gộp nhóm Q18): TRUTICHLUY, DIEMGIAM, quỹ khớp PaymentDialog desktop và nhóm lấp từ bill đầu",
                singleParityOk && groupQ18Ok,
                "single=" + singleParityOk + ", group=" + groupQ18Ok + ", tc=" + tcFund);
        }
    }
}
