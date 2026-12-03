using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Kiểm thử bổ sung vòng 2 cho chức năng in-phieu:
    /// 1. Đặt cọc từ <see cref="BookingEditDialog"/> qua sự kiện thật: Lưu &amp; In rồi đóng (Cancel) vẫn nạp lại cọc,
    ///    sửa số tiền rồi bấm Lưu &amp; In hoặc Lưu lần 2 trong cùng hộp hoặc mở lại cọc đều cập nhật đúng 1 phiếu duy nhất.
    /// 2. Hộp phiếu kho (<see cref="PurchaseEditDialog"/>, <see cref="StockDocumentEditDialog"/> Xuất &amp; Chuyển,
    ///    <see cref="StockTakeEditDialog"/>): mở phiếu đã lưu, sửa ghi chú, bấm Lưu &amp; In -> ghi chú mới vào CSDL,
    ///    in 1 lần, số dòng TDONHANG &amp; TDONHANGCHITIET và tồn kho không đổi.
    /// 3. Tạo mới thành công phiếu kho có dòng rồi bấm Lưu &amp; In hai lần liên tiếp -> chỉ tạo 1 phiếu, in 2 lần.
    /// </summary>
    public static partial class SelfTest
    {
        private static void TestVoucherStockPrintR2Ui(string db, UserSession adminSession, VoucherStockPrintFixture fx)
        {
            TestBookingDepositSavePrintNoDuplicateUi(db, adminSession, fx);
            TestStockDialogsEditNoteSavePrintUi(db, adminSession, fx);
            TestStockDialogNewDoubleSavePrintUi(db, adminSession, fx);
        }

        private static void OpenFormOffscreenR2(Form dlg)
        {
            dlg.WindowState = FormWindowState.Normal;
            dlg.StartPosition = FormStartPosition.Manual;
            dlg.ShowInTaskbar = false;
            dlg.Location = new Point(-20000, -20000);
            dlg.Show();
            Application.DoEvents();
        }

        private static void TestBookingDepositSavePrintNoDuplicateUi(string db, UserSession adminSession, VoucherStockPrintFixture fx)
        {
            string areaId = DbHelper.NewId();
            string roomId = DbHelper.NewId();
            var createdBookingIds = new List<string>();
            string bookingId = null;

            try
            {
                BookingExec(db,
                    "INSERT INTO \"DKHUVUC\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                    "@id", areaId, "@n", "Khu Cọc R2");
                BookingExec(db,
                    "INSERT INTO \"DBAN\" (\"ID\", \"NAME\", \"DKHUVUCID\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, @a, 30, 'selftest')",
                    "@id", roomId, "@n", "Phòng Cọc R2", "@a", areaId);

                DateTime day = new DateTime(2026, 12, 3);
                var bRow = new BookingRow
                {
                    Name = "DH26/IPR201",
                    Ngay = day,
                    GioDat = day.AddHours(9),
                    TuGio = day.AddHours(18),
                    DenGio = day.AddHours(21),
                    TuNgay = day,
                    DenNgay = day,
                    TenKhach = "Khách Đặt Cọc R2",
                    DiaChi = "99 Lê Lai",
                    DienThoai = "0909888777",
                    Note = "Đơn kiểm cọc R2",
                    TienHang = 200000m,
                    TongCong = 200000m,
                    Status = 30
                };
                var bookingRepo = new BookingRepository(db);
                BookingSaveResult bSaved = bookingRepo.SaveBooking(bRow, new List<BookingLine>(), new List<string> { roomId }, adminSession.UserId);
                bookingId = bSaved.SavedId;
                if (bSaved.Ok && bSaved.GroupIds != null)
                    createdBookingIds.AddRange(bSaved.GroupIds);

                bool pass1SameIdUpdated = false;
                bool labelsReloadedAfterCancel = false;
                bool pass2LoadedUpdatedAmount = false;
                string firstDepositId = null;
                int openerCalls = 0;
                var rec = new CapturingPrintOutputRecorder();

                if (!string.IsNullOrEmpty(bookingId))
                {
                    using (var bookingDlg = new BookingEditDialog(adminSession, bookingId, null))
                    {
                        bookingDlg.SuppressPopup = true;
                        OpenFormOffscreenR2(bookingDlg);
                        try
                        {
                            bookingDlg.DepositDialogOpenerForTest = delegate (PhieuThuDialog dlg)
                            {
                                openerCalls++;
                                dlg.SuppressPopup = true;
                                dlg.PrintOutputHandlerForTest = rec;
                                OpenFormOffscreenR2(dlg);
                                if (openerCalls == 1)
                                {
                                    // Lần 1: Lưu & In lần đầu, sửa số tiền rồi bấm Lưu & In lần hai trong cùng hộp, rồi đóng (Cancel).
                                    dlg.StoreComboForTest.SelectId(fx.StoreId);
                                    dlg.ReasonComboForTest.SelectId(fx.ReasonIncomeId);
                                    dlg.AmountBoxForTest.Value = 200000m;
                                    dlg.SavePrintButtonForTest.PerformClick();
                                    Application.DoEvents();
                                    firstDepositId = dlg.SavedId;

                                    dlg.AmountBoxForTest.Value = 250000m;
                                    dlg.SavePrintButtonForTest.PerformClick();
                                    Application.DoEvents();
                                    int cntMid = CountBookingDeposits(db, bookingId);
                                    decimal amtMid = ReadSingleBookingDepositAmount(db, bookingId);
                                    pass1SameIdUpdated = !string.IsNullOrEmpty(firstDepositId)
                                        && string.Equals(dlg.SavedId, firstDepositId, StringComparison.Ordinal)
                                        && cntMid == 1 && amtMid == 250000m;

                                    dlg.CloseButtonForTest.PerformClick();
                                    Application.DoEvents();
                                    return DialogResult.Cancel;
                                }
                                else
                                {
                                    // Lần 2: mở lại sau khi đóng (Cancel) phải nạp đúng phiếu cũ (250.000), bấm Lưu & In rồi sửa số tiền và bấm Lưu.
                                    pass2LoadedUpdatedAmount = dlg.AmountBoxForTest.Value == 250000m;
                                    dlg.SavePrintButtonForTest.PerformClick();
                                    Application.DoEvents();
                                    dlg.AmountBoxForTest.Value = 300000m;
                                    dlg.SaveButtonForTest.PerformClick();
                                    Application.DoEvents();
                                    return dlg.DialogResult;
                                }
                            };

                            // Bấm nút đặt cọc thật lần 1 -> Lưu & In -> Đóng (Cancel).
                            bookingDlg.DepositButtonForTest.PerformClick();
                            Application.DoEvents();
                            labelsReloadedAfterCancel = bookingDlg.DepositReceiptNoLabelForTest.Visible
                                && bookingDlg.DepositAmountLabelForTest.Visible
                                && bookingDlg.DepositAmountLabelForTest.Text.IndexOf("250", StringComparison.Ordinal) >= 0;

                            // Bấm nút đặt cọc thật lần 2 -> sửa và Lưu.
                            bookingDlg.DepositButtonForTest.PerformClick();
                            Application.DoEvents();
                        }
                        finally { bookingDlg.Close(); }
                    }
                }

                int finalDepositCount = string.IsNullOrEmpty(bookingId) ? -1 : CountBookingDeposits(db, bookingId);
                decimal finalDepositAmount = string.IsNullOrEmpty(bookingId) ? -1m : ReadSingleBookingDepositAmount(db, bookingId);
                bool ok = !string.IsNullOrEmpty(bookingId)
                    && openerCalls == 2
                    && pass1SameIdUpdated
                    && labelsReloadedAfterCancel
                    && pass2LoadedUpdatedAmount
                    && finalDepositCount == 1
                    && finalDepositAmount == 300000m
                    && rec.PrintCount == 3;

                Check("In phiếu UI R2 (Đặt cọc BookingEditDialog không tạo trùng): Lưu & In rồi đóng vẫn nạp cọc, mở lại & sửa cập nhật đúng 1 phiếu duy nhất",
                    ok,
                    SingleLineDetail("calls=" + openerCalls + ", p1=" + pass1SameIdUpdated + ", lbl=" + labelsReloadedAfterCancel
                        + ", p2=" + pass2LoadedUpdatedAmount + ", cnt=" + finalDepositCount + ", amt=" + finalDepositAmount + ", prt=" + rec.PrintCount));
            }
            finally
            {
                if (!string.IsNullOrEmpty(bookingId))
                {
                    try { BookingExec(db, "DELETE FROM \"TTHUCHI\" WHERE \"TDATHANGID\" = @id", "@id", bookingId); } catch { }
                }
                foreach (string bid in createdBookingIds)
                {
                    try { BookingExec(db, "DELETE FROM \"TDATHANGCHITIET\" WHERE \"TDATHANGID\" = @id", "@id", bid); } catch { }
                    try { BookingExec(db, "DELETE FROM \"TDATHANG\" WHERE \"ID\" = @id", "@id", bid); } catch { }
                }
                try { BookingExec(db, "DELETE FROM \"DBAN\" WHERE \"ID\" = @id", "@id", roomId); } catch { }
                try { BookingExec(db, "DELETE FROM \"DKHUVUC\" WHERE \"ID\" = @id", "@id", areaId); } catch { }
            }
        }

        private static void TestStockDialogsEditNoteSavePrintUi(string db, UserSession adminSession, VoucherStockPrintFixture fx)
        {
            string purchaseDetail;
            bool pOk = VerifyEditNoteSavePrintPurchase(db, adminSession, fx, "Ghi chú nhập sửa R2", out purchaseDetail);

            string exportDetail;
            bool eOk = VerifyEditNoteSavePrintStockDoc(db, adminSession, fx, StockDocumentKind.Export, fx.ExportId, "Ghi chú xuất sửa R2", out exportDetail);

            string transferDetail;
            bool tOk = VerifyEditNoteSavePrintStockDoc(db, adminSession, fx, StockDocumentKind.Transfer, fx.TransferId, "Ghi chú chuyển sửa R2", out transferDetail);

            string stockTakeDetail;
            bool kOk = VerifyEditNoteSavePrintStockTake(db, adminSession, fx, "Ghi chú kiểm kê sửa R2", out stockTakeDetail);

            Check("In phiếu UI R2 (4 hộp phiếu kho sửa ghi chú rồi Lưu & In): ghi chú mới vào CSDL, in 1 lần, số dòng TDONHANG/chi tiết và tồn kho không đổi",
                pOk && eOk && tOk && kOk,
                SingleLineDetail("nhap=" + purchaseDetail + " | xuat=" + exportDetail + " | chuyen=" + transferDetail + " | kk=" + stockTakeDetail));
        }

        private static bool VerifyEditNoteSavePrintPurchase(
            string db, UserSession adminSession, VoucherStockPrintFixture fx, string newNote, out string detail)
        {
            int ordersBefore = CountStockOrders(db);
            int linesBefore = CountStockOrderLines(db, fx.PurchaseId);
            string invBefore = SnapshotFixtureInventory(db, fx);

            var rec = new CapturingPrintOutputRecorder();
            bool openAfter = false;
            using (var dlg = new PurchaseEditDialog(adminSession, fx.PurchaseId, false))
            {
                dlg.SuppressPopup = true;
                OpenFormOffscreenR2(dlg);
                try
                {
                    dlg.PrintOutputHandlerForTest = rec;
                    dlg.NoteBoxForTest.Text = newNote;
                    Application.DoEvents();
                    dlg.SavePrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    openAfter = !dlg.IsDisposed && dlg.Visible;
                }
                finally { dlg.Close(); }
            }

            string savedNote = ReadStockOrderNote(db, fx.PurchaseId);
            int ordersAfter = CountStockOrders(db);
            int linesAfter = CountStockOrderLines(db, fx.PurchaseId);
            string invAfter = SnapshotFixtureInventory(db, fx);

            bool ok = savedNote == newNote && rec.PrintCount == 1 && openAfter
                && ordersAfter == ordersBefore && linesAfter == linesBefore && invAfter == invBefore;
            detail = "ok=" + ok + "(prt=" + rec.PrintCount + ",ord=" + (ordersAfter - ordersBefore)
                + ",ln=" + linesBefore + "->" + linesAfter + ",inv=" + (invAfter == invBefore) + ")";
            return ok;
        }

        private static bool VerifyEditNoteSavePrintStockDoc(
            string db, UserSession adminSession, VoucherStockPrintFixture fx,
            StockDocumentKind kind, string docId, string newNote, out string detail)
        {
            int ordersBefore = CountStockOrders(db);
            int linesBefore = CountStockOrderLines(db, docId);
            string invBefore = SnapshotFixtureInventory(db, fx);

            var rec = new CapturingPrintOutputRecorder();
            bool openAfter = false;
            using (var dlg = new StockDocumentEditDialog(adminSession, kind, docId, false))
            {
                dlg.SuppressPopup = true;
                OpenFormOffscreenR2(dlg);
                try
                {
                    dlg.PrintOutputHandlerForTest = rec;
                    dlg.NoteBoxForTest.Text = newNote;
                    Application.DoEvents();
                    dlg.SavePrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    openAfter = !dlg.IsDisposed && dlg.Visible;
                }
                finally { dlg.Close(); }
            }

            string savedNote = ReadStockOrderNote(db, docId);
            int ordersAfter = CountStockOrders(db);
            int linesAfter = CountStockOrderLines(db, docId);
            string invAfter = SnapshotFixtureInventory(db, fx);

            bool ok = savedNote == newNote && rec.PrintCount == 1 && openAfter
                && ordersAfter == ordersBefore && linesAfter == linesBefore && invAfter == invBefore;
            detail = "ok=" + ok + "(prt=" + rec.PrintCount + ",ord=" + (ordersAfter - ordersBefore)
                + ",ln=" + linesBefore + "->" + linesAfter + ",inv=" + (invAfter == invBefore) + ")";
            return ok;
        }

        private static bool VerifyEditNoteSavePrintStockTake(
            string db, UserSession adminSession, VoucherStockPrintFixture fx, string newNote, out string detail)
        {
            int ordersBefore = CountStockOrders(db);
            int linesBefore = CountStockOrderLines(db, fx.StockTakeId);
            string invBefore = SnapshotFixtureInventory(db, fx);

            var rec = new CapturingPrintOutputRecorder();
            bool openAfter = false;
            using (var dlg = new StockTakeEditDialog(adminSession, fx.StockTakeId, false))
            {
                dlg.SuppressPopup = true;
                OpenFormOffscreenR2(dlg);
                try
                {
                    dlg.PrintOutputHandlerForTest = rec;
                    dlg.NoteBoxForTest.Text = newNote;
                    Application.DoEvents();
                    dlg.SavePrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    openAfter = !dlg.IsDisposed && dlg.Visible;
                }
                finally { dlg.Close(); }
            }

            string savedNote = ReadStockOrderNote(db, fx.StockTakeId);
            int ordersAfter = CountStockOrders(db);
            int linesAfter = CountStockOrderLines(db, fx.StockTakeId);
            string invAfter = SnapshotFixtureInventory(db, fx);

            bool ok = savedNote == newNote && rec.PrintCount == 1 && openAfter
                && ordersAfter == ordersBefore && linesAfter == linesBefore && invAfter == invBefore;
            detail = "ok=" + ok + "(prt=" + rec.PrintCount + ",ord=" + (ordersAfter - ordersBefore)
                + ",ln=" + linesBefore + "->" + linesAfter + ",inv=" + (invAfter == invBefore) + ")";
            return ok;
        }

        private static void TestStockDialogNewDoubleSavePrintUi(string db, UserSession adminSession, VoucherStockPrintFixture fx)
        {
            int ordersBefore = CountStockOrders(db);
            string firstId = null;
            string secondId = null;
            var rec = new CapturingPrintOutputRecorder();

            using (var dlg = new PurchaseEditDialog(adminSession, null, false))
            {
                dlg.SuppressPopup = true;
                OpenFormOffscreenR2(dlg);
                try
                {
                    dlg.PrintOutputHandlerForTest = rec;
                    dlg.NumberBoxForTest.Text = "PN26/IPR2NEW";
                    dlg.WarehouseComboForTest.SelectId(fx.WhInId);
                    dlg.SupplierComboForTest.SelectId(fx.SupplierId);
                    dlg.NoteBoxForTest.Text = "Tạo mới Lưu & In 2 lần";

                    dlg.SearchBoxForTest.Text = "IP-1DVT";
                    Application.DoEvents();
                    if (dlg.ProductGridForTest.Rows.Count > 0)
                    {
                        dlg.ProductGridForTest.Rows[0].Selected = true;
                        dlg.ProductGridForTest.CurrentCell = dlg.ProductGridForTest.Rows[0].Cells[0];
                    }
                    dlg.QtyBoxForTest.Value = 3m;
                    dlg.AddProductButtonForTest.PerformClick();
                    Application.DoEvents();

                    dlg.SavePrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    firstId = dlg.SavedId;
                    if (!string.IsNullOrEmpty(firstId))
                        fx.ExtraOrderIds.Add(firstId);

                    dlg.SavePrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    secondId = dlg.SavedId;
                }
                finally { dlg.Close(); }
            }

            int ordersAfter = CountStockOrders(db);
            int linesCreated = string.IsNullOrEmpty(firstId) ? 0 : CountStockOrderLines(db, firstId);
            bool ok = !string.IsNullOrEmpty(firstId)
                && string.Equals(firstId, secondId, StringComparison.Ordinal)
                && ordersAfter == ordersBefore + 1
                && linesCreated == 1
                && rec.PrintCount == 2
                && PageTextsContain(rec.LastPageTexts, "PN26/IPR2NEW");

            Check("In phiếu UI R2 (Tạo mới phiếu nhập kho bấm Lưu & In 2 lần liên tiếp): chỉ tạo 1 phiếu trong CSDL, in đủ 2 lần",
                ok,
                SingleLineDetail("id1=" + (firstId ?? "") + ", sameId=" + string.Equals(firstId, secondId, StringComparison.Ordinal)
                    + ", ordDiff=" + (ordersAfter - ordersBefore) + ", ln=" + linesCreated + ", prt=" + rec.PrintCount));
        }

        private static int CountBookingDeposits(string db, string bookingId)
        {
            return DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM \"TTHUCHI\" WHERE \"TDATHANGID\" = @id AND \"STATUS\" = 30",
                "@id", bookingId)));
        }

        private static decimal ReadSingleBookingDepositAmount(string db, string bookingId)
        {
            return DbHelper.Read(db, conn => DbHelper.Dec(DbHelper.Scalar(conn, null,
                "SELECT FIRST 1 \"THU\" FROM \"TTHUCHI\" WHERE \"TDATHANGID\" = @id AND \"STATUS\" = 30 ORDER BY \"TIMECREATED\"",
                "@id", bookingId)));
        }

        private static int CountStockOrders(string db)
        {
            return DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM \"TDONHANG\"")));
        }

        private static int CountStockOrderLines(string db, string orderId)
        {
            return DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM \"TDONHANGCHITIET\" WHERE \"TDONHANGID\" = @id",
                "@id", orderId)));
        }

        private static string ReadStockOrderNote(string db, string orderId)
        {
            return DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT \"NOTE\" FROM \"TDONHANG\" WHERE \"ID\" = @id",
                "@id", orderId)) ?? "");
        }

        private static string SnapshotFixtureInventory(string db, VoucherStockPrintFixture fx)
        {
            var invRepo = new InventoryRepository(db);
            decimal in1 = invRepo.GetStockBalance(fx.ProdTwoUnitId, fx.WhInId);
            decimal in2 = invRepo.GetStockBalance(fx.ProdSingleId, fx.WhInId);
            decimal out1 = invRepo.GetStockBalance(fx.ProdTwoUnitId, fx.WhOutId);
            decimal out2 = invRepo.GetStockBalance(fx.ProdSingleId, fx.WhOutId);
            return in1.ToString(CultureInfo.InvariantCulture) + "|"
                + in2.ToString(CultureInfo.InvariantCulture) + "|"
                + out1.ToString(CultureInfo.InvariantCulture) + "|"
                + out2.ToString(CultureInfo.InvariantCulture);
        }
    }
}
