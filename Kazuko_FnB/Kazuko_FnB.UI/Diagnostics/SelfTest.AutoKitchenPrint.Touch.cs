using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void TapTouchItem(TouchOrderForm form, string groupId, string productId)
        {
            int gIdx = form.FindGroupIndexForTest(groupId);
            if (gIdx >= 0)
            {
                form.GroupGridForTest.TapItemByIndexForTest(gIdx);
                Application.DoEvents();
            }
            int iIdx = form.FindItemVisibleIndexForTest(productId);
            if (iIdx >= 0)
            {
                form.ItemGridForTest.TapItemByIndexForTest(iIdx);
                Application.DoEvents();
            }
        }

        private static void AutoKitchenPrintTouchTests(string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 30);
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 30);

            var svc = new TableService(admin);
            var goodStore = new MemoryKitchenPrinterStore("FAKE-BEP-AUTO", "FAKE-BAR-AUTO");

            // 1. Tiêu chí 4a: Thêm món rồi bấm Đóng cửa sổ -> tự in, ghi TINCHEBIEN + TLUUVET; mở lại không có món mới -> im lặng.
            ServiceOpResult openClose = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openClose.Bill.Id);
            ServiceTableInfo tbl1 = svc.LoadTables().Find(t => t.Id == fx.Table1Id);
            var recClose = new ServicePrintOutputRecorder();
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openClose.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = goodStore;
                form.PrintOutputHandlerForTest = recClose;
                ShowFormOffscreen(form, new Size(1366, 768));
                TapTouchItem(form, fx.GroupFoodId, fx.ProdFoodId);
                form.CloseButtonForTest.PerformClick();
                Application.DoEvents();
            }
            bool closeBtnOk = recClose.PrintCalls.Count == 1
                && CountKitchenRows(db, openClose.Bill.Id) == 1
                && CountAutoPrintLogs(db, openClose.Bill.Id) >= 1;

            // Mở lại không thêm món -> bấm Đóng cửa sổ im lặng, không in thêm, không lỗi.
            var recSilent = new ServicePrintOutputRecorder();
            int silentErrDlgs = 0;
            string silentWarn = null;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openClose.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = goodStore;
                form.PrintOutputHandlerForTest = recSilent;
                ShowFormOffscreen(form, new Size(1366, 768));
                form.CloseButtonForTest.PerformClick();
                Application.DoEvents();
                silentErrDlgs = form.AutoKitchenErrorDialogCountForTest;
                silentWarn = form.LastWarningForTest;
            }
            bool noNewItemSilent = recSilent.PrintCalls.Count == 0 && silentErrDlgs == 0 && string.IsNullOrEmpty(silentWarn);

            // 2. Tiêu chí 4b: Thêm món rồi nhấn Esc -> tự in và đóng cửa sổ.
            var recEsc = new ServicePrintOutputRecorder();
            bool escClosed = false;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openClose.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = goodStore;
                form.PrintOutputHandlerForTest = recEsc;
                ShowFormOffscreen(form, new Size(1366, 768));
                TapTouchItem(form, fx.GroupDrinkId, fx.ProdDrinkId);
                form.PressEscapeForTest();
                Application.DoEvents();
                escClosed = form.IsDisposed || !form.Visible;
            }
            bool escOk = escClosed && recEsc.PrintCalls.Count == 1 && CountKitchenRows(db, openClose.Bill.Id) == 2;

            // 3. Tiêu chí 4c: Thanh toán -> tự in trước hộp xác nhận; hủy hộp thanh toán vẫn giữ phiếu đã in; hóa đơn đã thanh toán im lặng.
            var recPay = new ServicePrintOutputRecorder();
            int rowsWhenPayDialogOpened = -1;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openClose.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = goodStore;
                form.PrintOutputHandlerForTest = recPay;
                form.PaymentDialogOverrideForTest = delegate (PaymentDialogContext ctx, bool dateOk)
                {
                    rowsWhenPayDialogOpened = CountKitchenRows(db, openClose.Bill.Id);
                    return null; // Hủy ở hộp thanh toán
                };
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    TapTouchItem(form, fx.GroupFoodId, fx.ProdFoodId);
                    form.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }
            bool payBeforeDialogAndCancelKeeps = rowsWhenPayDialogOpened == 3
                && recPay.PrintCalls.Count == 1
                && CountKitchenRows(db, openClose.Bill.Id) == 3;

            // 3b. Hóa đơn ngày cũ: hủy ở TouchOldDateWarningDialog -> chưa tự in; đồng ý -> tự in SAU cảnh báo ngày cũ và TRƯỚC hộp thanh toán.
            SetPrintConfigInt(db, cfgRepo, fx, "CachChonNgayGiaoDich", 1);
            DateTime oldDay = new InvoiceNumberRepository(db).GetServerTimestamp().Date.AddDays(-1);
            BookingExec(db, "UPDATE TDONHANG SET NGAY = @D WHERE ID = @I", "@D", oldDay, "@I", openClose.Bill.Id);
            var recOldDate = new ServicePrintOutputRecorder();
            int callsAtOldDatePrompt = -1;
            int callsAtPayPromptAfterOldDate = -1;
            bool oldDateCancelDidNotPrint = false;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openClose.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = goodStore;
                form.PrintOutputHandlerForTest = recOldDate;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    TapTouchItem(form, fx.GroupDrinkId, fx.ProdDrinkId);
                    TouchOldDateWarningDialog.PromptOverrideForTest = (o, s) => false;
                    form.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    oldDateCancelDidNotPrint = recOldDate.PrintCalls.Count == 0;

                    TouchOldDateWarningDialog.PromptOverrideForTest = delegate (DateTime o, DateTime s)
                    {
                        callsAtOldDatePrompt = recOldDate.PrintCalls.Count;
                        return true;
                    };
                    form.PaymentDialogOverrideForTest = delegate (PaymentDialogContext ctx, bool dateOk)
                    {
                        callsAtPayPromptAfterOldDate = recOldDate.PrintCalls.Count;
                        return null;
                    };
                    form.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                }
                finally
                {
                    TouchOldDateWarningDialog.PromptOverrideForTest = null;
                    if (!form.IsDisposed) form.Close();
                }
            }
            SetPrintConfigInt(db, cfgRepo, fx, "CachChonNgayGiaoDich", 0);
            bool oldDateOrderOk = oldDateCancelDidNotPrint && callsAtOldDatePrompt == 0 && callsAtPayPromptAfterOldDate == 1;

            // Thanh toán xong -> mở với bill đã thanh toán, bấm Đóng phải im lặng.
            PaymentExecutionResult paidRes = svc.ExecutePayment(new PaymentRequest
            {
                PrimaryBillId = openClose.Bill.Id,
                PrimaryTableId = fx.Table1Id,
                CashTendered = 1000000m,
                PrintAfterClose = false
            });
            var recPaid = new ServicePrintOutputRecorder();
            int paidErrDlgs = 0;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openClose.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = goodStore;
                form.PrintOutputHandlerForTest = recPaid;
                ShowFormOffscreen(form, new Size(1366, 768));
                form.CloseButtonForTest.PerformClick();
                Application.DoEvents();
                paidErrDlgs = form.AutoKitchenErrorDialogCountForTest;
            }
            bool paidSilent = paidRes.Ok && recPaid.PrintCalls.Count == 0 && paidErrDlgs == 0;

            Check("Tự in chế biến [Nghiệm thu 4]: Cảm ứng Đóng/Esc tự in, Thanh toán in sau cảnh báo ngày cũ và trước hộp xác nhận (hủy vẫn giữ), không món mới và bill đã thanh toán im lặng",
                closeBtnOk && noNewItemSilent && escOk && payBeforeDialogAndCancelKeeps && oldDateOrderOk && paidSilent,
                "close=" + closeBtnOk + ", silent=" + noNewItemSilent + ", esc=" + escOk + ", pay=" + payBeforeDialogAndCancelKeeps + ", oldDate=" + oldDateOrderOk + ", paid=" + paidSilent);

            // 4. Tiêu chí 4-extra: Chuyển bàn & Hủy hóa đơn trên cảm ứng KHÔNG tự in.
            ServiceOpResult openMove = svc.OpenTable(fx.Table2Id, true, null);
            fx.CreatedBillIds.Add(openMove.Bill.Id);
            ServiceTableInfo tbl2 = svc.LoadTables().Find(t => t.Id == fx.Table2Id);
            ServiceTableInfo tbl3 = svc.LoadTables().Find(t => t.Id == fx.Table3Id);
            var recMoveCancel = new ServicePrintOutputRecorder();
            bool moveAndCancelNoAuto = false;
            using (var form = new TouchOrderForm(admin, svc, tbl2, svc.LoadBill(openMove.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = goodStore;
                form.PrintOutputHandlerForTest = recMoveCancel;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    TapTouchItem(form, fx.GroupFoodId, fx.ProdFoodId);
                    TouchTablePickerDialog.PromptOverrideForTest = (mode, srcId) => tbl3;
                    form.MoveTableButtonForTest.PerformClick();
                    Application.DoEvents();
                    int callsAfterMove = recMoveCancel.PrintCalls.Count;
                    form.CancelReasonOverrideForTest = () => "Hủy test";
                    form.CancelBillButtonForTest.PerformClick();
                    Application.DoEvents();
                    moveAndCancelNoAuto = callsAfterMove == 0 && recMoveCancel.PrintCalls.Count == 0 && form.BillCancelled;
                }
                finally
                {
                    TouchTablePickerDialog.PromptOverrideForTest = null;
                    if (!form.IsDisposed) form.Close();
                }
            }
            Check("Tự in chế biến [Nghiệm thu 4-phụ]: Cảm ứng Chuyển bàn và Hủy hóa đơn không tự in",
                moveAndCancelNoAuto, "ok=" + moveAndCancelNoAuto + ", calls=" + recMoveCancel.PrintCalls.Count);

            // 5. Tiêu chí 5 (Cảm ứng): Máy in lỗi -> không ghi TINCHEBIEN, mở TouchKitchenPrintDialog thật, thanh toán vẫn hoàn tất.
            ServiceOpResult openErr = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openErr.Bill.Id);
            ServiceTableInfo tblErr = svc.LoadTables().Find(t => t.Id == fx.Table1Id);
            var failRec = new ServicePrintOutputRecorder { ThrowOnPrint = true, ThrowMessage = "Lỗi máy in cảm ứng" };
            bool touchErrDlgVerified = false;
            int rowsWhenErrPayOpened = -1;
            bool touchErrPayCompleted = false;
            using (var form = new TouchOrderForm(admin, svc, tblErr, svc.LoadBill(openErr.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = new MemoryKitchenPrinterStore(); // Thiếu máy in
                form.PrintOutputHandlerForTest = failRec;
                form.KitchenErrorDialogOverrideForTest = delegate (string bid, IList<string> installed)
                {
                    // Mở thật TouchKitchenPrintDialog ngoài màn hình để xác nhận hiển thị đúng lỗi trạm.
                    using (var kDlg = new TouchKitchenPrintDialog(svc, admin, bid, installed, true))
                    {
                        ShowFormOffscreen(kDlg, kDlg.Size);
                        try
                        {
                            touchErrDlgVerified = kDlg.CurrentPlanForTest != null
                                && kDlg.CurrentPlanForTest.Batches.Count == 1
                                && kDlg.CurrentPlanForTest.Batches[0].PrinterMissing
                                && !kDlg.PrintButtonForTest.Enabled;
                        }
                        finally { if (!kDlg.IsDisposed) kDlg.Close(); }
                    }
                };
                form.PaymentDialogOverrideForTest = delegate (PaymentDialogContext ctx, bool dateOk)
                {
                    rowsWhenErrPayOpened = CountKitchenRows(db, openErr.Bill.Id);
                    return svc.ExecutePayment(new PaymentRequest
                    {
                        PrimaryBillId = openErr.Bill.Id,
                        PrimaryTableId = fx.Table1Id,
                        CashTendered = ctx.TotalBills,
                        PrintAfterClose = false
                    });
                };
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    TapTouchItem(form, fx.GroupFoodId, fx.ProdFoodId);
                    form.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    touchErrPayCompleted = form.BillPaid && form.AutoKitchenErrorDialogCountForTest == 1;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }
            // 5b. Máy in có cài nhưng in lỗi (ThrowOnPrint = true) lúc bấm Đóng cửa sổ -> mở hộp lỗi, không ghi TINCHEBIEN và cửa sổ vẫn đóng.
            ServiceOpResult openThrow = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openThrow.Bill.Id);
            ServiceTableInfo tblThrow = svc.LoadTables().Find(t => t.Id == fx.Table1Id);
            var throwRec = new ServicePrintOutputRecorder { ThrowOnPrint = true, ThrowMessage = "Lỗi máy in cảm ứng" };
            bool throwCloseOk = false;
            using (var form = new TouchOrderForm(admin, svc, tblThrow, svc.LoadBill(openThrow.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = goodStore;
                form.PrintOutputHandlerForTest = throwRec;
                int dlgCount = 0;
                form.KitchenErrorDialogOverrideForTest = delegate (string bid, IList<string> installed) { dlgCount++; };
                ShowFormOffscreen(form, new Size(1366, 768));
                TapTouchItem(form, fx.GroupFoodId, fx.ProdFoodId);
                form.CloseButtonForTest.PerformClick();
                Application.DoEvents();
                throwCloseOk = dlgCount == 1 && CountKitchenRows(db, openThrow.Bill.Id) == 0 && (form.IsDisposed || !form.Visible);
            }
            try { svc.CancelBill(new CancelBillRequest { BillId = openThrow.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn test 5b" }); } catch { }

            Check("Tự in chế biến [Nghiệm thu 5-Cảm ứng]: Máy in thiếu hoặc in lỗi không ghi TINCHEBIEN, mở TouchKitchenPrintDialog, thanh toán và đóng cửa sổ vẫn tiếp tục",
                touchErrDlgVerified && rowsWhenErrPayOpened == 0 && touchErrPayCompleted && throwCloseOk,
                "dlg=" + touchErrDlgVerified + ", rows=" + rowsWhenErrPayOpened + ", paid=" + touchErrPayCompleted + ", throwClose=" + throwCloseOk);

            // 6. Tiêu chí 6 (Cảm ứng): Bấm Chế biến bằng tay rồi bấm Đóng cửa sổ -> không in hai lần.
            ServiceOpResult openNoDup = svc.OpenTable(fx.Table2Id, true, null);
            fx.CreatedBillIds.Add(openNoDup.Bill.Id);
            ServiceTableInfo tblNoDup = svc.LoadTables().Find(t => t.Id == fx.Table2Id);
            var recNoDup = new ServicePrintOutputRecorder();
            using (var form = new TouchOrderForm(admin, svc, tblNoDup, svc.LoadBill(openNoDup.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = goodStore;
                form.PrintOutputHandlerForTest = recNoDup;
                ShowFormOffscreen(form, new Size(1366, 768));
                TapTouchItem(form, fx.GroupFoodId, fx.ProdFoodId);
                form.KitchenButtonForTest.PerformClick();
                Application.DoEvents();
                form.CloseButtonForTest.PerformClick();
                Application.DoEvents();
            }
            Check("Tự in chế biến [Nghiệm thu 6-Cảm ứng]: Bấm Chế biến bằng tay rồi Đóng cửa sổ chỉ in đúng 1 lần",
                recNoDup.PrintCalls.Count == 1 && CountKitchenRows(db, openNoDup.Bill.Id) == 1,
                "calls=" + recNoDup.PrintCalls.Count + ", rows=" + CountKitchenRows(db, openNoDup.Bill.Id));

            try { svc.CancelBill(new CancelBillRequest { BillId = openNoDup.Bill.Id, TableId = fx.Table2Id, Reason = "Dọn test 6" }); } catch { }
        }
    }
}
