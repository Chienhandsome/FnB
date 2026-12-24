using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void TouchPosPaymentParityAndControlsTests(
            string db, UserSession admin, UserSession limited, UserSession otherUser, TouchPayFixture fx)
        {
            var svc = new TableService(admin);
            var otherSvc = new TableService(otherUser);

            // 1. Tạo 2 hóa đơn y hệt nhau (Phở 50k x2 + Trà 30k x1 = 130k, giảm giá nhóm Đồ ăn 10% -> 90k + 30k = 120k),
            //    khách đưa 150k -> trả lại 30k. Thanh toán 1 đơn qua PaymentDialog desktop, 1 đơn qua TouchPaymentDialog.
            ServiceOrderHeader dtBill = OpenSeededTouchPayBill(svc, fx, fx.TablePayDtId, fx.ProdFoodId, 2m);
            svc.AddItem(dtBill.Id, fx.TablePayDtId, fx.ProdDrinkId, 1m);
            svc.ApplyGroupDiscount(dtBill.Id, fx.TablePayDtId, new GroupDiscountInput { FoodRate = 10m });
            BookingExec(db, "UPDATE TDONHANG SET DKHACHHANGID = @K WHERE ID = @I", "@K", fx.CustomerId, "@I", dtBill.Id);

            ServiceOrderHeader tcBill = OpenSeededTouchPayBill(svc, fx, fx.TablePayTcId, fx.ProdFoodId, 2m);
            svc.AddItem(tcBill.Id, fx.TablePayTcId, fx.ProdDrinkId, 1m);
            svc.ApplyGroupDiscount(tcBill.Id, fx.TablePayTcId, new GroupDiscountInput { FoodRate = 10m });
            BookingExec(db, "UPDATE TDONHANG SET DKHACHHANGID = @K WHERE ID = @I", "@K", fx.CustomerId, "@I", tcBill.Id);

            // Đường desktop: PaymentDialog thật
            PaymentDialogContext dtCtx = svc.PreparePayment(dtBill.Id, fx.TablePayDtId);
            PaymentExecutionResult dtExec = null;
            using (var dtDlg = new PaymentDialog(svc, admin, dtCtx))
            {
                dtDlg.SuppressPopup = true;
                ShowFormOffscreen(dtDlg, dtDlg.Size);
                try
                {
                    dtDlg.CashBoxForTest.Value = 150000m;
                    dtDlg.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    dtExec = dtDlg.ExecutionResult;
                }
                finally { if (!dtDlg.IsDisposed) dtDlg.Close(); }
            }

            // Đường cảm ứng: kiểm mệnh giá cộng dồn, bàn phím số, xóa lùi, Thẻ trả trước, thẻ thiếu TK, hủy giữa chừng không đổi DB
            PaymentDialogContext tcCtx = svc.PreparePayment(tcBill.Id, fx.TablePayTcId);
            bool denomAndNumpadOk = false;
            bool prepaidMsgOk = false;
            bool cardNeedBankOk = false;
            bool cancelNoChangeOk = false;
            using (var dlg = new TouchPaymentDialog(svc, admin, tcCtx, false))
            {
                dlg.SuppressPopup = true;
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    // Bấm 100.000 (thay giá trị mặc định) -> bấm 50.000 (cộng dồn thành 150.000) -> trả lại 30.000
                    dlg.DenomButtonForTest(100000m).PerformClick();
                    dlg.DenomButtonForTest(50000m).PerformClick();
                    bool accOk = dlg.CashTenderedForTest == 150000m && dlg.ChangeLabelForTest.Text == "30,000";

                    // Xóa lùi 150.000 -> 15.000, bấm 0 -> 150.000
                    dlg.BackspaceButtonForTest.PerformClick();
                    bool bsOk = dlg.CashTenderedForTest == 15000m;
                    dlg.KeyForTest("0").PerformClick();
                    denomAndNumpadOk = accOk && bsOk && dlg.CashTenderedForTest == 150000m;

                    // Mốc 2: Thẻ trả trước đã nối hộp nhập mã (khi bật cấu hình không còn báo Chức năng đang làm; tắt thì ẩn hàng).
                    if (dlg.PrepaidRowVisibleForTest)
                    {
                        bool prepaidPromptCalled = false;
                        TouchPrepaidCardDialog.PromptOverrideForTest = v => { prepaidPromptCalled = true; return null; };
                        try { dlg.PrepaidFieldForTest.PerformClick(); }
                        finally { TouchPrepaidCardDialog.PromptOverrideForTest = null; }
                        prepaidMsgOk = prepaidPromptCalled && dlg.LastInfoForTest != TouchModeRunner.FeatureInProgressMessage;
                    }
                    else
                    {
                        prepaidMsgOk = !dlg.PrepaidFieldForTest.Visible && dlg.LastInfoForTest != TouchModeRunner.FeatureInProgressMessage;
                    }

                    // Nhập thẻ ATM mà chưa chọn tài khoản -> chặn đúng FundText.AccountRequired
                    dlg.CardFieldForTest.PerformClick();
                    dlg.DenomButtonForTest(20000m).PerformClick();
                    dlg.CloseNoPrintButtonForTest.PerformClick();
                    cardNeedBankOk = dlg.LastWarningForTest == FundText.AccountRequired && dlg.ExecutionResult == null;

                    // Hủy bỏ không đổi dữ liệu DB
                    dlg.CancelButtonForTest.PerformClick();
                    cancelNoChangeOk = dlg.DialogResult == DialogResult.Cancel
                        && ReadPaidFlag(db, tcBill.Id) == 0;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            // Kiểm thiếu quyền bị chặn trên TouchPaymentDialog, ReLogin thành công + không thanh toán hai lần
            // Tài khoản khác vào bàn: máy trước phải nhả bàn (may-chu-may-con/nghiep-vu.md §3).
            svc.UnlockTable(fx.TablePayTcId);
            var limSvc = new TableService(limited);
            PaymentDialogContext limCtx = limSvc.PreparePayment(tcBill.Id, fx.TablePayTcId);
            bool noPermPayBlocked = false;
            bool doubleSubmitBlocked = false;
            PaymentExecutionResult tcExec = null;
            using (var dlg = new TouchPaymentDialog(limSvc, limited, limCtx, false))
            {
                dlg.SuppressPopup = true;
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    dlg.DenomButtonForTest(100000m).PerformClick();
                    dlg.DenomButtonForTest(50000m).PerformClick();

                    // Không có quyền FuncThanhToan -> bị chặn, DB chưa đóng
                    dlg.CloseNoPrintButtonForTest.PerformClick();
                    noPermPayBlocked = dlg.LastWarningForTest == ServiceOrderConstants.NoPermission
                        && ReadPaidFlag(db, tcBill.Id) == 0;

                    // Có ReLogin admin -> thanh toán thành công; bấm đóng bill lần 2 không chạy ExecutePayment thêm lần nào
                    dlg.ReLoginOverrideForTest = (fn, title) => admin;
                    int attemptsBefore = dlg.ExecuteAttemptsForTest;
                    dlg.CloseNoPrintButtonForTest.PerformClick();
                    if (!dlg.IsDisposed)
                    {
                        dlg.CloseNoPrintButtonForTest.PerformClick();
                        dlg.CloseAndPrintButtonForTest.PerformClick();
                    }
                    dlg.TriggerSubmitForTest(false);
                    dlg.TriggerSubmitForTest(true);
                    Application.DoEvents();
                    tcExec = dlg.ExecutionResult;
                    // 1 lần NeedsReLogin + 1 lần với overrideUser = 2 lời gọi ExecutePayment; không có lần thứ 3
                    doubleSubmitBlocked = tcExec != null && tcExec.Ok
                        && (dlg.ExecuteAttemptsForTest - attemptsBefore) == 2
                        && CountDongBanLogs(db, tcBill.Id) == 1;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            bool tableUnlockedAfterPay = otherSvc.SelectTable(fx.TablePayTcId).Ok;
            otherSvc.UnlockTable(fx.TablePayTcId);

            // So từng cột tiền & thanh toán giữa hóa đơn desktop và hóa đơn cảm ứng trên TDONHANG
            string dtRow = ReadPaidBillColumnDigest(db, dtBill.Id);
            string tcRow = ReadPaidBillColumnDigest(db, tcBill.Id);
            bool columnParityOk = dtExec != null && dtExec.Ok && tcExec != null && tcExec.Ok
                && dtRow == tcRow && !string.IsNullOrEmpty(dtRow);

            Check("POS Cảm ứng §7 P3 G8 Thanh toán cùng đơn cho cùng tổng, tiền giảm, trả lại và khớp từng cột TDONHANG với desktop",
                columnParityOk && tableUnlockedAfterPay,
                "same=" + (dtRow == tcRow) + ", dt=" + dtRow + ", tc=" + tcRow);

            Check("POS Cảm ứng §7 P3 G8 Mệnh giá cộng dồn, xóa lùi, Thẻ trả trước mốc 2, thẻ thiếu TK chặn, hủy không đổi DB, thiếu quyền chặn và không thanh toán hai lần",
                denomAndNumpadOk && prepaidMsgOk && cardNeedBankOk && cancelNoChangeOk && noPermPayBlocked && doubleSubmitBlocked,
                "denom=" + denomAndNumpadOk + ", prep=" + prepaidMsgOk + ", bank=" + cardNeedBankOk
                + ", cancel=" + cancelNoChangeOk + ", perm=" + noPermPayBlocked + ", noDbl=" + doubleSubmitBlocked);
        }

        private static void TouchPosPaymentPrintAndOldDateTests(
            string db, ConfigRepository cfgRepo, UserSession admin, TouchPayFixture fx)
        {
            var svc = new TableService(admin);

            // 1. In tạm tính trên G8 (giả lập): tăng SOLANINTAMTINH, bàn chuyển TempPrinted (tím), in "PHIẾU TẠM TÍNH";
            //    BatBuocInKhiThanhToan = 30 tắt "Đóng bill không in"; Đóng bill và in giả lập in "HÓA ĐƠN THANH TOÁN".
            ServiceOrderHeader bPrint = OpenSeededTouchPayBill(svc, fx, fx.TablePayExtra1Id, fx.ProdFoodId, 2m);
            var tempRec = new ServicePrintOutputRecorder();
            var payRec = new ServicePrintOutputRecorder();
            var prnStore = new MemoryKitchenPrinterStore("MAY-IN-QUAY-TP");

            cfgRepo.Save(new[] { new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = 30 } }, "selftest");
            SystemConfig.Reload(db);

            bool noPrintDisabledWhenRequired = false;
            bool tempPrintOk = false;
            bool closeAndPrintOk = false;

            PaymentDialogContext ctxPrint = svc.PreparePayment(bPrint.Id, fx.TablePayExtra1Id);
            using (var dlg = new TouchPaymentDialog(svc, admin, ctxPrint, false))
            {
                dlg.SuppressPopup = true;
                dlg.PrintOutputHandlerForTest = tempRec;
                dlg.KitchenPrinterStoreForTest = prnStore;
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    noPrintDisabledWhenRequired = !dlg.CloseNoPrintButtonForTest.Enabled;
                    dlg.TempPrintButtonForTest.PerformClick();
                    Application.DoEvents();

                    int tmpCnt = DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                        "SELECT COALESCE(SOLANINTAMTINH, 0) FROM TDONHANG WHERE ID = @I", "@I", bPrint.Id)));
                    ServiceTableInfo cardAfterTemp = svc.LoadTables().Find(t => t.Id == fx.TablePayExtra1Id);
                    tempPrintOk = dlg.TempPrinted && tmpCnt == 1
                        && cardAfterTemp != null && cardAfterTemp.Status == TableStatus.TempPrinted
                        && TouchPalette.ResolveTableBackColor(cardAfterTemp.Status) == TouchPalette.TableTempPrintedBack
                        && tempRec.PrintCalls.Count == 1
                        && PageTextsContain(tempRec.PrintCalls[0].PageTexts, ServicePrintConstants.InvoiceTitleTemp);

                    dlg.CloseAndPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    if (dlg.ExecutionResult != null && dlg.ExecutionResult.Ok)
                    {
                        var coord = new ServiceInvoicePrintCoordinator();
                        bool printed = coord.PrintPaidBills(
                            null, null, db, admin, svc,
                            dlg.ExecutionResult, prnStore, payRec, null, null);
                        closeAndPrintOk = printed && ReadPaidFlag(db, bPrint.Id) == 30
                            && payRec.PrintCalls.Count == 1
                            && PageTextsContain(payRec.PrintCalls[0].PageTexts, ServicePrintConstants.InvoiceTitleOfficial);
                    }
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            cfgRepo.Save(new[] { new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = 0 } }, "selftest");
            SystemConfig.Reload(db);

            Check("POS Cảm ứng §7 P3 In tạm tính (PHIẾU TẠM TÍNH, bàn tím), BatBuocInKhiThanhToan tắt Đóng không in, Đóng bill và in (HÓA ĐƠN THANH TOÁN) giả lập",
                noPrintDisabledWhenRequired && tempPrintOk && closeAndPrintOk,
                "noPrnOff=" + noPrintDisabledWhenRequired + ", temp=" + tempPrintOk + ", paidPrn=" + closeAndPrintOk);

            // 2. Hóa đơn mở từ ngày cũ theo đúng luật OrderCalculator.ResolveBusinessDateForPayment:
            //    - Mode 0 (ByOpenDate): không cảnh báo, giữ nguyên NGAY cũ.
            //    - Mode 1 (ByPaymentDate): hiện cảnh báo ngày cũ; từ chối không đổi DB; đồng ý chuyển NGAY sang hôm nay.
            DateTime serverToday = new InvoiceNumberRepository(db).GetServerTimestamp().Date;
            DateTime oldDate = serverToday.AddDays(-2);

            ServiceOrderHeader bOld0 = OpenSeededTouchPayBill(svc, fx, fx.TableOldDate0Id, fx.ProdDrinkId, 1m);
            ServiceOrderHeader bOld1 = OpenSeededTouchPayBill(svc, fx, fx.TableOldDate1Id, fx.ProdDrinkId, 1m);
            BookingExec(db, "UPDATE TDONHANG SET NGAY = @D WHERE ID = @I", "@D", oldDate, "@I", bOld0.Id);
            BookingExec(db, "UPDATE TDONHANG SET NGAY = @D WHERE ID = @I", "@D", oldDate, "@I", bOld1.Id);

            // Mode 0: giữ ngày cũ, không cảnh báo
            cfgRepo.Save(new[] { new ConfigChange { Name = "CachChonNgayGiaoDich", DataType = 3, IntValue = (int)BusinessDateMode.ByOpenDate } }, "selftest");
            SystemConfig.Reload(db);
            bool mode0Warned = false;
            bool mode0KeptOldDate = false;
            ServiceTableInfo tOld0 = svc.LoadTables().Find(t => t.Id == fx.TableOldDate0Id);
            using (var form0 = new TouchOrderForm(admin, svc, tOld0, svc.LoadBill(bOld0.Id)))
            {
                form0.SuppressPopup = true;
                ShowFormOffscreen(form0, new Size(1366, 768));
                try
                {
                    TouchOldDateWarningDialog.PromptOverrideForTest = (o, c) => { mode0Warned = true; return true; };
                    form0.PaymentDialogOverrideForTest = (ctx, confirmed) =>
                        svc.ExecutePayment(new PaymentRequest
                        {
                            PrimaryBillId = ctx.PrimaryBillId,
                            PrimaryTableId = ctx.PrimaryTableId,
                            CashTendered = ctx.TotalBills,
                            PrintAfterClose = false,
                            ConfirmDateTransfer = confirmed
                        });
                    form0.PayButtonForTest.PerformClick();
                    DateTime savedDate0 = ReadBillDate(db, bOld0.Id);
                    mode0KeptOldDate = !mode0Warned && form0.BillPaid && savedDate0 == oldDate;
                }
                finally
                {
                    ResetTouchPayTestHooks();
                    if (!form0.IsDisposed) form0.Close();
                }
            }

            // Mode 1: cảnh báo ngày cũ; từ chối giữ nguyên chưa thanh toán; đồng ý chuyển sang serverToday
            cfgRepo.Save(new[] { new ConfigChange { Name = "CachChonNgayGiaoDich", DataType = 3, IntValue = (int)BusinessDateMode.ByPaymentDate } }, "selftest");
            SystemConfig.Reload(db);
            bool mode1DeclineUnchanged = false;
            bool mode1ConfirmMovedToday = false;
            ServiceTableInfo tOld1 = svc.LoadTables().Find(t => t.Id == fx.TableOldDate1Id);
            using (var form1 = new TouchOrderForm(admin, svc, tOld1, svc.LoadBill(bOld1.Id)))
            {
                form1.SuppressPopup = true;
                ShowFormOffscreen(form1, new Size(1366, 768));
                try
                {
                    bool sawWarning = false;
                    TouchOldDateWarningDialog.PromptOverrideForTest = (o, c) => { sawWarning = o.Date == oldDate && c.Date == serverToday; return false; };
                    form1.PayButtonForTest.PerformClick();
                    mode1DeclineUnchanged = sawWarning && !form1.BillPaid && ReadPaidFlag(db, bOld1.Id) == 0 && ReadBillDate(db, bOld1.Id) == oldDate;

                    TouchOldDateWarningDialog.PromptOverrideForTest = (o, c) => true;
                    form1.PaymentDialogOverrideForTest = (ctx, confirmed) =>
                        svc.ExecutePayment(new PaymentRequest
                        {
                            PrimaryBillId = ctx.PrimaryBillId,
                            PrimaryTableId = ctx.PrimaryTableId,
                            CashTendered = ctx.TotalBills,
                            PrintAfterClose = false,
                            ConfirmDateTransfer = confirmed
                        });
                    form1.PayButtonForTest.PerformClick();
                    mode1ConfirmMovedToday = form1.BillPaid && ReadPaidFlag(db, bOld1.Id) == 30 && ReadBillDate(db, bOld1.Id) == serverToday;
                }
                finally
                {
                    ResetTouchPayTestHooks();
                    if (!form1.IsDisposed) form1.Close();
                }
            }

            Check("POS Cảm ứng §7 P3 Hóa đơn ngày cũ theo OrderCalculator.ResolveBusinessDateForPayment (mode 0 giữ ngày cũ không cảnh báo; mode 1 cảnh báo và chuyển sang hôm nay)",
                mode0KeptOldDate && mode1DeclineUnchanged && mode1ConfirmMovedToday,
                "m0=" + mode0KeptOldDate + ", m1Decl=" + mode1DeclineUnchanged + ", m1Ok=" + mode1ConfirmMovedToday);
        }

        private static int ReadPaidFlag(string db, string billId)
        {
            return DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                "SELECT COALESCE(DATHANHTOAN, 0) FROM TDONHANG WHERE ID = @I", "@I", billId)));
        }

        private static DateTime ReadBillDate(string db, string billId)
        {
            return DbHelper.Read(db, conn => Convert.ToDateTime(DbHelper.Scalar(conn, null,
                "SELECT NGAY FROM TDONHANG WHERE ID = @I", "@I", billId)).Date);
        }

        private static int CountDongBanLogs(string db, string billId)
        {
            return DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM TLUUVET WHERE SODONHANG = @I AND PHANLOAI = @K",
                "@I", billId, "@K", (int)ActivityKind.DongBan)));
        }

        private static string ReadPaidBillColumnDigest(string db, string billId)
        {
            return DbHelper.Read(db, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT DATHANHTOAN, COALESCE(TIENHANG, 0) AS TIENHANG, COALESCE(GIAMGIAMATHANG, 0) AS GGMH, " +
                    "COALESCE(TILEGIAMGIA, 0) AS TLGG, COALESCE(TIENGIAMGIA, 0) AS TGG, " +
                    "COALESCE(PHIDICHVU, 0) AS PDV, COALESCE(TIENTHUE, 0) AS THUE, COALESCE(TONGCONG, 0) AS TONGCONG, " +
                    "COALESCE(NOCU, 0) AS NOCU, COALESCE(DATTRUOC, 0) AS DT, " +
                    "COALESCE(TIENMAT, 0) AS TM, COALESCE(THE, 0) AS THE, COALESCE(CHUYENKHOAN, 0) AS CK, " +
                    "COALESCE(KHACHDUA, 0) AS KD, COALESCE(TRALAI, 0) AS TL, COALESCE(TIENTHANHTOAN, 0) AS TTT, " +
                    "COALESCE(CONLAI, 0) AS CL, COALESCE(CONGNO, 0) AS CN, COALESCE(CONNO, 0) AS CNF, " +
                    "COALESCE(DIEM, 0) AS DIEM, COALESCE(DKHACHHANGID, '') AS KH " +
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
                    DbHelper.Dec(r["KD"]).ToString("0.##"),
                    DbHelper.Dec(r["TL"]).ToString("0.##"),
                    DbHelper.Dec(r["TTT"]).ToString("0.##"),
                    DbHelper.Dec(r["CL"]).ToString("0.##"),
                    DbHelper.Dec(r["CN"]).ToString("0.##"),
                    DbHelper.Int(r["CNF"]).ToString(),
                    DbHelper.Dec(r["DIEM"]).ToString("0.##"),
                    DbHelper.Str(r["KH"]) ?? ""
                });
            });
        }
    }
}
