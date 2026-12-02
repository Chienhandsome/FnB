using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void BookingExcelCriterion4And5AndSaveTests(string db, UserSession adminSession, BookingExcelFixture fx)
        {
            BookingExcelCriterion4And5Tests(db, adminSession, fx);
            BookingExcelReadOnlyAndSaveCompareTests(db, adminSession, fx);
        }

        // ------------------------------------------------------------------ Tiêu chí 4 & 5 (§2.3 #4, #5)

        private static void BookingExcelCriterion4And5Tests(string db, UserSession adminSession, BookingExcelFixture fx)
        {
            string multiXlsx = CreateTempExcelFile(fx, ".xlsx",
                new[] { "Mặt hàng", "Số lượng", "Đơn giá", "Giảm giá %" },
                new[]
                {
                    new object[] { fx.Prod1Name, 2, 20000, 0 },
                    new object[] { fx.Prod1Name, 3, 21000, 5 },
                    new object[] { "", 5, 10000, 0 },
                    new object[] { fx.Prod2Name, "", 10000, 0 },
                    new object[] { fx.Prod2Name, 0, 10000, 0 },
                    new object[] { fx.Prod2Name, -2, 10000, 0 }
                });

            int bookingCountBefore = BookingCount(db, "SELECT COUNT(*) FROM \"TDATHANG\"");
            int lineCountBefore = BookingCount(db, "SELECT COUNT(*) FROM \"TDATHANGCHITIET\"");

            string warn = null;
            int[] cols = null;
            bool crit4Ok = false;
            bool dbUnchangedDuringOpen = false;
            string detail4 = "";

            using (var dlg = OpenOffscreenBookingDialog(adminSession))
            {
                try
                {
                    // Thêm sẵn 1 dòng (SL 4, giá 25000 = 100000).
                    SelectBookingProductRow(dlg.ProductGridForTest, fx.Prod1Id);
                    dlg.QtyBoxForTest.Value = 4m;
                    dlg.AddProductButtonForTest.PerformClick();
                    Application.DoEvents();

                    // Nhập Excel 2 dòng cùng Prod1 + dòng thiếu tên / SL trống / SL 0 / SL âm.
                    dlg.ExcelImportOverrideForTest = (items, units, useCode, useTwo) =>
                        RunRealExcelImportDialog(items, units, useCode, useTwo, multiXlsx, out warn, out cols);
                    dlg.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();

                    DataGridView g = dlg.DetailGridForTest;
                    crit4Ok = warn == null && cols != null && cols[0] == 0 && g.Rows.Count == 3 && dlg.LinesForTest.Count == 3
                        && dlg.LinesForTest[0].ProductId == fx.Prod1Id && dlg.LinesForTest[0].Quantity == 4m
                        && dlg.LinesForTest[0].Price == 25000m && dlg.LinesForTest[0].DiscountPct == 0m && dlg.LinesForTest[0].Amount == 100000m
                        && dlg.LinesForTest[1].ProductId == fx.Prod1Id && dlg.LinesForTest[1].Quantity == 2m
                        && dlg.LinesForTest[1].Price == 20000m && dlg.LinesForTest[1].DiscountPct == 0m && dlg.LinesForTest[1].Amount == 40000m
                        && dlg.LinesForTest[2].ProductId == fx.Prod1Id && dlg.LinesForTest[2].Quantity == 3m
                        && dlg.LinesForTest[2].Price == 21000m && dlg.LinesForTest[2].DiscountPct == 5m && dlg.LinesForTest[2].Amount == 59850m
                        && dlg.TongCongBoxForTest.Value == 199850m
                        && dlg.LastInfoForTest == QuoteText.SkippedNegativeNotice(1);

                    dbUnchangedDuringOpen = BookingCount(db, "SELECT COUNT(*) FROM \"TDATHANG\"") == bookingCountBefore
                        && BookingCount(db, "SELECT COUNT(*) FROM \"TDATHANGCHITIET\"") == lineCountBefore;

                    detail4 = "rows=" + g.Rows.Count + ", tc=" + dlg.TongCongBoxForTest.Value + ", info=" + (dlg.LastInfoForTest ?? "");
                }
                finally { dlg.Close(); }
            }

            Check("Nhập Excel đặt hàng (§2.3 tiêu chí 4): hai dòng cùng mặt hàng giữ nguyên 2 dòng, không gộp với dòng có sẵn, bỏ SL trống/0/âm",
                crit4Ok, SingleLineDetail(detail4));

            bool dbUnchangedAfterClose = BookingCount(db, "SELECT COUNT(*) FROM \"TDATHANG\"") == bookingCountBefore
                && BookingCount(db, "SELECT COUNT(*) FROM \"TDATHANGCHITIET\"") == lineCountBefore;

            // Kiểm tra thêm với phiếu đã lưu mở lên sửa rồi nhập Excel nhưng KHÔNG bấm Lưu -> CSDL giữ nguyên bản cũ.
            var repo = new BookingRepository(db);
            var existingLines = new List<BookingLine>
            {
                new BookingLine
                {
                    ProductId = fx.Prod1Id, ProductName = fx.Prod1Name,
                    UnitId = fx.UnitOddId, UnitName = fx.UnitOddName,
                    Quantity = 1m, Price = 25000m, DiscountPct = 0m, Amount = 25000m
                }
            };
            string tag = Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
            BookingSaveResult seeded = repo.SaveBooking(
                NewTestBooking("DH26/BEX5" + tag, null, null, null, existingLines),
                existingLines, new List<string> { fx.RoomId }, "selftest");
            if (seeded.Ok && !string.IsNullOrEmpty(seeded.SavedId))
                fx.CreatedBookingIds.Add(seeded.SavedId);

            bool editUnsavedUnchanged = false;
            if (seeded.Ok)
            {
                using (var dlgEdit = OpenOffscreenBookingDialog(adminSession, seeded.SavedId))
                {
                    try
                    {
                        dlgEdit.ExcelImportOverrideForTest = (items, units, useCode, useTwo) =>
                            RunRealExcelImportDialog(items, units, useCode, useTwo, multiXlsx, out warn, out cols);
                        dlgEdit.ImportExcelButtonForTest.PerformClick();
                        Application.DoEvents();
                        bool uiHas3 = dlgEdit.LinesForTest.Count == 3 && dlgEdit.DirtyForTest;
                        BookingRow dbStill1 = repo.LoadBooking(seeded.SavedId);
                        editUnsavedUnchanged = uiHas3 && dbStill1 != null
                            && dbStill1.Lines != null && dbStill1.Lines.Count == 1
                            && dbStill1.TongCong == 25000m;
                    }
                    finally { dlgEdit.Close(); }
                }
            }

            Check("Nhập Excel đặt hàng (§2.3 tiêu chí 5): chưa bấm Lưu (cả phiếu mới và phiếu đang sửa) thì CSDL không đổi",
                dbUnchangedDuringOpen && dbUnchangedAfterClose && editUnsavedUnchanged,
                SingleLineDetail("open=" + dbUnchangedDuringOpen + ", close=" + dbUnchangedAfterClose + ", edit=" + editUnsavedUnchanged));
        }

        // ------------------------------------------------------------------ Chỉ đọc + Lưu thật xuống DB so từng trường với thêm tay

        private static void BookingExcelReadOnlyAndSaveCompareTests(string db, UserSession adminSession, BookingExcelFixture fx)
        {
            // 1. Chế độ chỉ đọc (_readOnly = true): bấm nút Nhập từ excel không làm gì.
            var viewPerms = new FunctionPermissions(false);
            viewPerms.Add(BookingText.FunctionId, BookingText.FunctionName, RoleModes.View);
            var viewSession = new UserSession
            {
                UserId = "bex_view", UserName = "bex_view", DisplayName = "Chỉ xem",
                IsAdmin = false, DatabasePath = db, Permissions = viewPerms
            };
            AppSession.Current = viewSession;
            int roCalls = 0;
            bool readOnlyOk = false;
            try
            {
                using (var dlgRo = OpenOffscreenBookingDialog(viewSession))
                {
                    try
                    {
                        dlgRo.ExcelImportOverrideForTest = (items, units, useCode, useTwo) =>
                        {
                            roCalls++;
                            return new QuoteExcelImportResult { Ok = true };
                        };
                        dlgRo.ImportExcelButtonForTest.PerformClick();
                        Application.DoEvents();
                        readOnlyOk = roCalls == 0 && dlgRo.LinesForTest.Count == 0 && !dlgRo.DirtyForTest;
                    }
                    finally { dlgRo.Close(); }
                }
            }
            finally
            {
                AppSession.Current = adminSession;
            }
            Check("Nhập Excel đặt hàng (chỉ đọc): hộp chỉ đọc bấm Nhập từ excel không mở hộp và không đổi lưới",
                readOnlyOk, "calls=" + roCalls);

            // 2. Lưu thật 2 phiếu xuống DB (1 thêm tay, 1 nhập Excel cùng 3 dòng gồm 1 ĐVT + 2 ĐVT lẻ & chẵn), đọc lại so từng trường.
            string saveXlsx = CreateTempExcelFile(fx, ".xlsx",
                new[] { "Mặt hàng", "ĐVT", "Số lượng", "Đơn giá", "Giảm giá %" },
                new[]
                {
                    new object[] { fx.Prod1Name, "", 2, 25000, 0 },
                    new object[] { fx.Prod2Name, fx.UnitOddName, 3, 15000, 0 },
                    new object[] { fx.Prod2Name, fx.UnitEvenName, 1, 340000, 0 }
                });

            string tag = Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
            string manualId = null;
            using (var dlgManual = OpenOffscreenBookingDialog(adminSession))
            {
                try
                {
                    dlgManual.SetRoomsForTest(new List<string> { fx.RoomId }, new List<string> { fx.RoomName });
                    dlgManual.NumberBoxForTest.Text = "DH26/BEXM" + tag;
                    dlgManual.TenKhachBoxForTest.Text = "Khách thử tay BEX";

                    SelectBookingProductRow(dlgManual.ProductGridForTest, fx.Prod1Id);
                    dlgManual.QtyBoxForTest.Value = 2m;
                    dlgManual.AddProductButtonForTest.PerformClick();

                    SelectBookingProductRow(dlgManual.ProductGridForTest, fx.Prod2Id);
                    dlgManual.QtyBoxForTest.Value = 3m;
                    dlgManual.QuantityPromptOverrideForTest = (it, q) => new BookingQuantityPromptResult
                    {
                        Confirmed = true, OddQuantity = 3m, EvenQuantity = 1m
                    };
                    dlgManual.AddProductButtonForTest.PerformClick();
                    Application.DoEvents();

                    dlgManual.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                    manualId = dlgManual.SavedId;
                    if (!string.IsNullOrEmpty(manualId))
                        fx.CreatedBookingIds.Add(manualId);
                }
                finally { dlgManual.Close(); }
            }

            string excelId = null;
            string warnSave = null;
            int[] colsSave = null;
            using (var dlgExcel = OpenOffscreenBookingDialog(adminSession))
            {
                try
                {
                    dlgExcel.SetRoomsForTest(new List<string> { fx.RoomId }, new List<string> { fx.RoomName });
                    dlgExcel.NumberBoxForTest.Text = "DH26/BEXI" + tag;
                    dlgExcel.TenKhachBoxForTest.Text = "Khách thử excel BEX";

                    dlgExcel.ExcelImportOverrideForTest = (items, units, useCode, useTwo) =>
                        RunRealExcelImportDialog(items, units, useCode, useTwo, saveXlsx, out warnSave, out colsSave);
                    dlgExcel.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();

                    dlgExcel.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                    excelId = dlgExcel.SavedId;
                    if (!string.IsNullOrEmpty(excelId))
                        fx.CreatedBookingIds.Add(excelId);
                }
                finally { dlgExcel.Close(); }
            }

            var repo = new BookingRepository(db);
            BookingRow manualRow = string.IsNullOrEmpty(manualId) ? null : repo.LoadBooking(manualId);
            BookingRow excelRow = string.IsNullOrEmpty(excelId) ? null : repo.LoadBooking(excelId);

            bool matchAllFields = manualRow != null && excelRow != null
                && warnSave == null && colsSave != null && colsSave[0] == 0
                && manualRow.Lines != null && excelRow.Lines != null
                && manualRow.Lines.Count == 3 && excelRow.Lines.Count == 3
                && manualRow.TienHang == excelRow.TienHang
                && manualRow.TongCong == excelRow.TongCong
                && manualRow.TongCong == 435000m;

            string diff = "";
            if (matchAllFields)
            {
                List<BookingLine> sortedManual = SortBookingLines(manualRow.Lines);
                List<BookingLine> sortedExcel = SortBookingLines(excelRow.Lines);
                for (int i = 0; i < 3; i++)
                {
                    BookingLine m = sortedManual[i];
                    BookingLine e = sortedExcel[i];
                    if (!BookingLinesEqual(m, e))
                    {
                        matchAllFields = false;
                        diff = "line[" + i + "] manual=" + m.ProductId + "/" + m.UnitId + "/" + m.Quantity + "/" + m.Price + "/" + m.DiscountPct + "/" + m.Amount + "/" + (m.Note ?? "<null>")
                            + " excel=" + e.ProductId + "/" + e.UnitId + "/" + e.Quantity + "/" + e.Price + "/" + e.DiscountPct + "/" + e.Amount + "/" + (e.Note ?? "<null>");
                        break;
                    }
                }
            }
            else
            {
                diff = "mId=" + (manualId ?? "null") + ", eId=" + (excelId ?? "null") + ", warn=" + (warnSave ?? "");
            }

            Check("Nhập Excel đặt hàng (lưu DB thật, 1 ĐVT + 2 ĐVT lẻ/chẵn): đọc lại từ DB khớp từng trường với dòng thêm tay tương đương",
                matchAllFields, SingleLineDetail(diff));
        }

        private static List<BookingLine> SortBookingLines(List<BookingLine> lines)
        {
            var copy = new List<BookingLine>(lines);
            copy.Sort(delegate (BookingLine a, BookingLine b)
            {
                int cmp = string.CompareOrdinal(a.ProductId ?? "", b.ProductId ?? "");
                if (cmp != 0) return cmp;
                cmp = string.CompareOrdinal(a.UnitId ?? "", b.UnitId ?? "");
                if (cmp != 0) return cmp;
                cmp = a.Quantity.CompareTo(b.Quantity);
                if (cmp != 0) return cmp;
                cmp = a.Price.CompareTo(b.Price);
                if (cmp != 0) return cmp;
                return a.DiscountPct.CompareTo(b.DiscountPct);
            });
            return copy;
        }

        private static bool BookingLinesEqual(BookingLine a, BookingLine b)
        {
            return string.Equals(a.ProductId, b.ProductId, StringComparison.Ordinal)
                && string.Equals(a.ProductName, b.ProductName, StringComparison.Ordinal)
                && string.Equals(a.UnitId, b.UnitId, StringComparison.Ordinal)
                && string.Equals(a.UnitName, b.UnitName, StringComparison.Ordinal)
                && a.Quantity == b.Quantity
                && a.Price == b.Price
                && a.DiscountPct == b.DiscountPct
                && a.Amount == b.Amount
                && string.Equals(a.Note, b.Note, StringComparison.Ordinal);
        }
    }
}
