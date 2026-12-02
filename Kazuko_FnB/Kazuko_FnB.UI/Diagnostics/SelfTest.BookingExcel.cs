using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Aspose.Cells;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private sealed class BookingExcelFixture
        {
            public string GroupId;
            public string AreaId;
            public string RoomId;
            public string RoomName;
            public string UnitOddId;
            public string UnitOddName;
            public string UnitEvenId;
            public string UnitEvenName;
            public string Prod1Id;
            public string Prod1Code;
            public string Prod1Name;
            public string Prod2Id;
            public string Prod2Code;
            public string Prod2Name;
            public List<string> CreatedBookingIds = new List<string>();
            public List<string> TempFiles = new List<string>();
        }

        private static void BookingExcelTests(string db)
        {
            var configRepo = new ConfigRepository(db);
            UserSession savedSession = AppSession.Current;
            bool oldCodeCfg = false;
            bool oldTwoUnitCfg = false;
            bool oldMultiRowCfg = false;
            bool configChanged = false;

            var fx = new BookingExcelFixture
            {
                GroupId = DbHelper.NewId(),
                AreaId = DbHelper.NewId(),
                RoomId = DbHelper.NewId(),
                RoomName = "Bàn BEX 01",
                UnitOddId = DbHelper.NewId(),
                UnitOddName = "LonBEX",
                UnitEvenId = DbHelper.NewId(),
                UnitEvenName = "ThùngBEX",
                Prod1Id = DbHelper.NewId(),
                Prod1Code = "BEX01",
                Prod1Name = "Cà phê đặt hàng BEX",
                Prod2Id = DbHelper.NewId(),
                Prod2Code = "BEX02",
                Prod2Name = "Bia đặt hàng BEX"
            };

            try
            {
                var adminSession = new UserSession
                {
                    UserId = "selftest",
                    UserName = "selftest",
                    DisplayName = "Quản trị",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = adminSession;
                SystemConfig.Reload(db);
                oldCodeCfg = SystemConfig.SuDungMaHang;
                oldTwoUnitCfg = SystemConfig.SuDung2DonViTinh;
                oldMultiRowCfg = SystemConfig.NhapMotMatHangNhieuLanTrongPhieu;

                SeedBookingExcelFixture(db, fx);

                configChanged = true;
                SaveBookingExcelConfig(configRepo, db, false, true, false);

                BookingExcelCriterion1Tests(db, adminSession, configRepo, fx);
                SaveBookingExcelConfig(configRepo, db, false, true, false);
                BookingExcelCriterion2Tests(adminSession, fx);
                BookingExcelCriterion3Tests(adminSession, fx);
                BookingExcelCriterion4And5AndSaveTests(db, adminSession, fx);
            }
            finally
            {
                for (int i = 0; i < fx.TempFiles.Count; i++)
                    SafeDeleteFile(fx.TempFiles[i]);
                if (configChanged)
                    SaveBookingExcelConfig(configRepo, db, oldCodeCfg, oldTwoUnitCfg, oldMultiRowCfg);
                AppSession.Current = savedSession;
                SystemConfig.Reload(db);
                CleanupBookingExcelFixture(db, fx);
            }
        }

        private static void SeedBookingExcelFixture(string db, BookingExcelFixture fx)
        {
            BookingExec(db,
                "INSERT INTO \"DKHUVUC\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                "@id", fx.AreaId, "@n", "Khu vực thử BEX");
            BookingExec(db,
                "INSERT INTO \"DBAN\" (\"ID\", \"NAME\", \"DKHUVUCID\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, @a, 30, 'selftest')",
                "@id", fx.RoomId, "@n", fx.RoomName, "@a", fx.AreaId);
            BookingExec(db,
                "INSERT INTO \"DNHOMMATHANG\" (\"ID\", \"NAME\", \"CODE\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, @c, 30, 'selftest')",
                "@id", fx.GroupId, "@n", "NHÓM THỬ ĐH EXCEL", "@c", "BEXGRP");
            BookingExec(db,
                "INSERT INTO \"DDONVITINH\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                "@id", fx.UnitOddId, "@n", fx.UnitOddName);
            BookingExec(db,
                "INSERT INTO \"DDONVITINH\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                "@id", fx.UnitEvenId, "@n", fx.UnitEvenName);
            BookingExec(db,
                "INSERT INTO \"DMATHANG\" (\"ID\", \"CODE\", \"NAME\", \"DNHOMMATHANGID\", \"DDONVITINHID\", \"GIABAN\", \"STATUS\", \"USERCREATEDID\") " +
                "VALUES (@id, @c, @n, @g, @u, @p, 30, 'selftest')",
                "@id", fx.Prod1Id, "@c", fx.Prod1Code, "@n", fx.Prod1Name, "@g", fx.GroupId, "@u", fx.UnitOddId, "@p", 25000m);
            BookingExec(db,
                "INSERT INTO \"DMATHANG\" (\"ID\", \"CODE\", \"NAME\", \"DNHOMMATHANGID\", \"DDONVITINHID\", \"DDONVITINHCHANID\", \"QUYDOI\", \"GIABAN\", \"GIABANCHAN\", \"STATUS\", \"USERCREATEDID\") " +
                "VALUES (@id, @c, @n, @g, @u1, @u2, 24, @p1, @p2, 30, 'selftest')",
                "@id", fx.Prod2Id, "@c", fx.Prod2Code, "@n", fx.Prod2Name, "@g", fx.GroupId,
                "@u1", fx.UnitOddId, "@u2", fx.UnitEvenId, "@p1", 15000m, "@p2", 340000m);
        }

        private static void CleanupBookingExcelFixture(string db, BookingExcelFixture fx)
        {
            for (int i = 0; i < fx.CreatedBookingIds.Count; i++)
            {
                string id = fx.CreatedBookingIds[i];
                if (string.IsNullOrEmpty(id))
                    continue;
                BookingExec(db, "DELETE FROM \"TDATHANGCHITIET\" WHERE \"TDATHANGID\" = @id", "@id", id);
                BookingExec(db, "DELETE FROM \"TDATHANG\" WHERE \"ID\" = @id", "@id", id);
            }
            BookingExec(db, "DELETE FROM \"DMATHANG\" WHERE \"ID\" IN (@a, @b)", "@a", fx.Prod1Id, "@b", fx.Prod2Id);
            BookingExec(db, "DELETE FROM \"DNHOMMATHANG\" WHERE \"ID\" = @id", "@id", fx.GroupId);
            BookingExec(db, "DELETE FROM \"DDONVITINH\" WHERE \"ID\" IN (@a, @b)", "@a", fx.UnitOddId, "@b", fx.UnitEvenId);
            BookingExec(db, "DELETE FROM \"DBAN\" WHERE \"ID\" = @id", "@id", fx.RoomId);
            BookingExec(db, "DELETE FROM \"DKHUVUC\" WHERE \"ID\" = @id", "@id", fx.AreaId);
        }

        private static void SaveBookingExcelConfig(ConfigRepository configRepo, string db, bool useCode, bool useTwoUnits, bool allowMultiRow)
        {
            configRepo.Save(new[]
            {
                new ConfigChange { Name = "SuDungMaHang", DataType = 3, IntValue = useCode ? 30 : 0 },
                new ConfigChange { Name = "SuDung2DonViTinh", DataType = 3, IntValue = useTwoUnits ? 30 : 0 },
                new ConfigChange { Name = "NhapMotMatHangNhieuLanTrongPhieu", DataType = 3, IntValue = allowMultiRow ? 30 : 0 }
            }, "selftest");
            SystemConfig.Reload(db);
        }

        private static string CreateTempExcelFile(BookingExcelFixture fx, string ext, string[] headers, object[][] rows)
        {
            string path = Path.Combine(Path.GetTempPath(), "kazuko-booking-excel-" + Guid.NewGuid().ToString("N") + ext);
            fx.TempFiles.Add(path);
            var wb = new Workbook();
            Cells cells = wb.Worksheets[0].Cells;
            for (int c = 0; c < headers.Length; c++)
                cells[0, c].PutValue(headers[c] ?? "");
            for (int r = 0; r < rows.Length; r++)
            {
                object[] row = rows[r];
                for (int c = 0; c < row.Length; c++)
                {
                    object v = row[c];
                    if (v == null)
                        continue;
                    if (v is double) cells[r + 1, c].PutValue((double)v);
                    else if (v is int) cells[r + 1, c].PutValue((int)v);
                    else if (v is decimal) cells[r + 1, c].PutValue((double)(decimal)v);
                    else cells[r + 1, c].PutValue(Convert.ToString(v) ?? "");
                }
            }
            wb.Save(path, ext.Equals(".xlsx", StringComparison.OrdinalIgnoreCase)
                ? FileFormatType.Excel2007Xlsx
                : FileFormatType.Excel97To2003);
            return path;
        }

        private static QuoteExcelImportResult RunRealExcelImportDialog(
            IList<QuoteSaleItem> items,
            IList<LookupItem> units,
            bool useProductCode,
            bool useTwoUnits,
            string filePath,
            out string warningMessage,
            out int[] detectedCols)
        {
            warningMessage = null;
            detectedCols = new[] { -1, -1, -1, -1, -1 };
            using (var dlg = new QuoteExcelImportDialog(items, units, useProductCode, useTwoUnits, "Chọn tệp Excel đặt hàng"))
            {
                dlg.SuppressPopup = true;
                dlg.StartPosition = FormStartPosition.Manual;
                dlg.ShowInTaskbar = false;
                dlg.Location = new Point(-20000, -20000);
                dlg.Show();
                Application.DoEvents();
                try
                {
                    dlg.LoadExcelFile(filePath);
                    detectedCols[0] = dlg.ItemColumnComboForTest.SelectedIndex - 1;
                    detectedCols[1] = dlg.QuantityColumnComboForTest.SelectedIndex - 1;
                    detectedCols[2] = useTwoUnits ? dlg.UnitColumnComboForTest.SelectedIndex - 1 : -1;
                    detectedCols[3] = dlg.PriceColumnComboForTest.SelectedIndex - 1;
                    detectedCols[4] = dlg.DiscountColumnComboForTest.SelectedIndex - 1;
                    dlg.ImportButtonForTest.PerformClick();
                    Application.DoEvents();
                    warningMessage = dlg.LastWarningMessageForTest;
                    return dlg.Result;
                }
                finally
                {
                    dlg.Close();
                }
            }
        }

        // ------------------------------------------------------------------ Tiêu chí 1 (§2.3 #1) + SuDungMaHang=30

        private static void BookingExcelCriterion1Tests(string db, UserSession adminSession, ConfigRepository configRepo, BookingExcelFixture fx)
        {
            string exportedXls = Path.Combine(Path.GetTempPath(), "kazuko-booking-export-" + Guid.NewGuid().ToString("N") + ".xls");
            fx.TempFiles.Add(exportedXls);

            // Bước 1: xuất file .xls thật từ nút "Xuất excel" trên BookingEditDialog có cả hàng 1 ĐVT (% giảm) và 2 ĐVT (lẻ + chẵn).
            using (var dlgExp = OpenOffscreenBookingDialog(adminSession))
            {
                try
                {
                    SelectBookingProductRow(dlgExp.ProductGridForTest, fx.Prod1Id);
                    dlgExp.QtyBoxForTest.Value = 2m;
                    dlgExp.AddProductButtonForTest.PerformClick();
                    string ignored;
                    EditDetailCellReal(dlgExp.DetailGridForTest, 0, "d_price", "22000", out ignored);
                    EditDetailCellReal(dlgExp.DetailGridForTest, 0, "d_disc", "10", out ignored);

                    SelectBookingProductRow(dlgExp.ProductGridForTest, fx.Prod2Id);
                    dlgExp.QtyBoxForTest.Value = 3m;
                    dlgExp.QuantityPromptOverrideForTest = (it, q) => new BookingQuantityPromptResult
                    {
                        Confirmed = true, OddQuantity = 3m, EvenQuantity = 1m
                    };
                    dlgExp.AddProductButtonForTest.PerformClick();
                    Application.DoEvents();

                    var rec = new GridExportOutputRecorder { NextSavePath = exportedXls, ConfirmOpenResult = false };
                    dlgExp.GridExportOutputForTest = rec;
                    dlgExp.ExportExcelButtonForTest.PerformClick();
                    Application.DoEvents();
                }
                finally { dlgExp.Close(); }
            }

            XlsSheetSnapshot snap = File.Exists(exportedXls) ? ReadFirstXlsSheet(exportedXls) : null;
            var expectedHeaders = new List<string> { "Mặt hàng", "ĐVT", "Số lượng", "Đơn giá", "Giảm giá %", "Thành tiền" };
            bool exportedOk = snap != null && HeadersMatch(snap, expectedHeaders) && snap.RowCount == 4;

            // Bước 2: mở hộp BookingEditDialog mới, bấm nút "Nhập từ excel" thật -> QuoteExcelImportDialog tự gán cột và nhập lại đúng 3 dòng.
            string warn1 = null;
            int[] cols1 = null;
            bool reimportedOk = false;
            string detail1 = "";
            using (var dlgImp = OpenOffscreenBookingDialog(adminSession))
            {
                try
                {
                    dlgImp.ExcelImportOverrideForTest = (items, units, useCode, useTwo) =>
                        RunRealExcelImportDialog(items, units, useCode, useTwo, exportedXls, out warn1, out cols1);
                    dlgImp.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();

                    DataGridView g = dlgImp.DetailGridForTest;
                    bool colsAutoOk = cols1 != null && cols1[0] == 0 && cols1[1] == 2 && cols1[2] == 1 && cols1[3] == 3 && cols1[4] == 4;
                    bool linesOk = g.Rows.Count == 3 && dlgImp.LinesForTest.Count == 3
                        && dlgImp.LinesForTest[0].ProductId == fx.Prod1Id && dlgImp.LinesForTest[0].UnitId == fx.UnitOddId
                        && dlgImp.LinesForTest[0].Quantity == 2m && dlgImp.LinesForTest[0].Price == 22000m
                        && dlgImp.LinesForTest[0].DiscountPct == 10m && dlgImp.LinesForTest[0].Amount == 39600m
                        && dlgImp.LinesForTest[1].ProductId == fx.Prod2Id && dlgImp.LinesForTest[1].UnitId == fx.UnitOddId
                        && dlgImp.LinesForTest[1].Quantity == 3m && dlgImp.LinesForTest[1].Price == 15000m && dlgImp.LinesForTest[1].DiscountPct == 0m
                        && dlgImp.LinesForTest[2].ProductId == fx.Prod2Id && dlgImp.LinesForTest[2].UnitId == fx.UnitEvenId
                        && dlgImp.LinesForTest[2].Quantity == 1m && dlgImp.LinesForTest[2].Price == 340000m && dlgImp.LinesForTest[2].DiscountPct == 0m
                        && dlgImp.TongCongBoxForTest.Value == 424600m && dlgImp.DirtyForTest;
                    reimportedOk = exportedOk && warn1 == null && colsAutoOk && linesOk;
                    detail1 = "exp=" + exportedOk + ", cols=" + (cols1 == null ? "null" : string.Join("/", Array.ConvertAll(cols1, x => x.ToString())))
                        + ", rows=" + g.Rows.Count + ", tc=" + dlgImp.TongCongBoxForTest.Value;
                }
                finally { dlgImp.Close(); }
            }
            Check("Nhập Excel đặt hàng (§2.3 tiêu chí 1): file từ Xuất excel của lưới nhập lại tự gán cột đúng số dòng, SL, đơn giá, % giảm và ĐVT",
                reimportedOk, SingleLineDetail(detail1));

            // Khi bật SuDungMaHang = 30: cột bắt buộc là Mã hàng; file có Mã hàng tự gán và khớp theo Code; file không có Mã hàng báo chọn cột Mã hàng.
            SaveBookingExcelConfig(configRepo, db, true, true, false);
            string codeXlsx = CreateTempExcelFile(fx, ".xlsx",
                new[] { "Mã hàng", "ĐVT", "Số lượng", "Đơn giá", "Giảm giá %" },
                new[]
                {
                    new object[] { "bex01", "", 2, 20000, 5 },
                    new object[] { "BEX02", fx.UnitEvenName, 1, 340000, 0 }
                });

            string warnMissingCode = null;
            int[] colsMissing = null;
            string warnCodeOk = null;
            int[] colsCodeOk = null;
            bool codeModeOk = false;
            using (var dlgCode = OpenOffscreenBookingDialog(adminSession))
            {
                try
                {
                    dlgCode.ExcelImportOverrideForTest = (items, units, useCode, useTwo) =>
                        RunRealExcelImportDialog(items, units, useCode, useTwo, exportedXls, out warnMissingCode, out colsMissing);
                    dlgCode.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool blockedNoCode = warnMissingCode == QuoteText.SelectColumnCode
                        && colsMissing != null && colsMissing[0] == -1 && dlgCode.LinesForTest.Count == 0;

                    dlgCode.ExcelImportOverrideForTest = (items, units, useCode, useTwo) =>
                        RunRealExcelImportDialog(items, units, useCode, useTwo, codeXlsx, out warnCodeOk, out colsCodeOk);
                    dlgCode.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool importedByCode = warnCodeOk == null && colsCodeOk != null && colsCodeOk[0] == 0
                        && dlgCode.LinesForTest.Count == 2
                        && dlgCode.LinesForTest[0].ProductId == fx.Prod1Id && dlgCode.LinesForTest[0].Quantity == 2m && dlgCode.LinesForTest[0].DiscountPct == 5m
                        && dlgCode.LinesForTest[1].ProductId == fx.Prod2Id && dlgCode.LinesForTest[1].UnitId == fx.UnitEvenId;
                    codeModeOk = blockedNoCode && importedByCode
                        && BookingExcelImporter.ValidateMapping(new QuoteExcelColumnMap { ItemCol = -1, QuantityCol = 1 }, true) == QuoteText.SelectColumnCode;
                }
                finally { dlgCode.Close(); }
            }
            Check("Nhập Excel đặt hàng (§2.3 tiêu chí 1, bật SuDungMaHang=30): cột bắt buộc là Mã hàng, tự gán và khớp đúng theo mã",
                codeModeOk, SingleLineDetail("warnNoCode=" + (warnMissingCode ?? "") + ", warnOk=" + (warnCodeOk ?? "")));
        }

        // ------------------------------------------------------------------ Tiêu chí 2 (§2.3 #2): ví dụ §2.1

        private static void BookingExcelCriterion2Tests(UserSession adminSession, BookingExcelFixture fx)
        {
            string exampleXlsx = CreateTempExcelFile(fx, ".xlsx",
                new[] { "Mặt hàng", "Số lượng", "Đơn giá", "Giảm giá %", "Ghi chú" },
                new[]
                {
                    new object[] { fx.Prod1Name, 2, 999, 10, "Ghi chú không lấy 1" },
                    new object[] { fx.Prod1Name, 1, 999, 0, "Ghi chú không lấy 2" },
                    new object[] { fx.Prod2Name, 1, "", 0, "Ghi chú không lấy 3" }
                });

            string warn = null;
            int[] cols = null;
            using (var dlg = OpenOffscreenBookingDialog(adminSession))
            {
                try
                {
                    dlg.ExcelImportOverrideForTest = (items, units, useCode, useTwo) =>
                        RunRealExcelImportDialog(items, units, useCode, useTwo, exampleXlsx, out warn, out cols);
                    dlg.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();

                    DataGridView g = dlg.DetailGridForTest;
                    decimal expected0 = BookingRules.CalcLineAmount(2m, 999m, 10m); // 1798.2m
                    decimal expected1 = BookingRules.CalcLineAmount(1m, 999m, 0m);  // 999m
                    decimal expected2 = BookingRules.CalcLineAmount(1m, 0m, 0m);    // 0m
                    BookingRules.BookingTotals expectedTotals = BookingRules.CalcTotals(
                        dlg.LinesForTest, 0m, 0m, false, 0m, 0m, SystemConfig.LamTronTien);

                    string fmt0 = g.Rows.Count > 0 ? Convert.ToString(g.Rows[0].Cells["d_amount"].FormattedValue) : "";
                    string fmt1 = g.Rows.Count > 1 ? Convert.ToString(g.Rows[1].Cells["d_amount"].FormattedValue) : "";
                    string fmt2 = g.Rows.Count > 2 ? Convert.ToString(g.Rows[2].Cells["d_amount"].FormattedValue) : "";
                    string fmtTotalN0 = dlg.TongCongBoxForTest.Value.ToString("N0", NumberInput.ViFormat);

                    bool ok = warn == null && cols != null && cols[0] == 0 && g.Rows.Count == 3 && dlg.LinesForTest.Count == 3
                        && dlg.LinesForTest[0].Amount == expected0 && expected0 == 1798.2m && fmt0 == "1.798"
                        && dlg.LinesForTest[1].Amount == expected1 && expected1 == 999m && fmt1 == "999"
                        && dlg.LinesForTest[2].Price == 0m && dlg.LinesForTest[2].Amount == expected2 && fmt2 == "0"
                        && string.IsNullOrEmpty(dlg.LinesForTest[0].Note)
                        && string.IsNullOrEmpty(dlg.LinesForTest[1].Note)
                        && string.IsNullOrEmpty(dlg.LinesForTest[2].Note)
                        && dlg.TienHangBoxForTest.Value == expectedTotals.TienHang
                        && dlg.TongCongBoxForTest.Value == expectedTotals.TongCong
                        && dlg.TongCongBoxForTest.Value == 2797.2m && fmtTotalN0 == "2.797";

                    Check("Nhập Excel đặt hàng (§2.3 tiêu chí 2): ví dụ §2.1 ra đúng 1.798, 999, 0 (đơn giá trống=0, ghi chú trống) và tổng 2.797 theo BookingRules",
                        ok, SingleLineDetail("fmt=" + fmt0 + "/" + fmt1 + "/" + fmt2 + ", tc=" + dlg.TongCongBoxForTest.Value + ", n0=" + fmtTotalN0));
                }
                finally { dlg.Close(); }
            }
        }

        // ------------------------------------------------------------------ Tiêu chí 3 (§2.3 #3): mặt hàng không tồn tại & lỗi số hủy cả đợt

        private static void BookingExcelCriterion3Tests(UserSession adminSession, BookingExcelFixture fx)
        {
            string missingItemXlsx = CreateTempExcelFile(fx, ".xlsx",
                new[] { "Mặt hàng", "Số lượng", "Đơn giá", "Giảm giá %" },
                new[]
                {
                    new object[] { fx.Prod1Name, 3, 25000, 0 },
                    new object[] { "KHONG CO", 1, 10000, 0 }
                });
            string badValuesXlsx = CreateTempExcelFile(fx, ".xlsx",
                new[] { "Mặt hàng", "Số lượng", "Đơn giá", "Giảm giá %" },
                new[]
                {
                    new object[] { fx.Prod1Name, 1, "abc", 0 },
                    new object[] { fx.Prod1Name, 1, -500, 120 }
                });

            string warnMissing = null;
            string warnBad = null;
            int[] cols = null;
            using (var dlg = OpenOffscreenBookingDialog(adminSession))
            {
                try
                {
                    SelectBookingProductRow(dlg.ProductGridForTest, fx.Prod1Id);
                    dlg.QtyBoxForTest.Value = 2m;
                    dlg.AddProductButtonForTest.PerformClick();
                    Application.DoEvents();

                    dlg.ExcelImportOverrideForTest = (items, units, useCode, useTwo) =>
                        RunRealExcelImportDialog(items, units, useCode, useTwo, missingItemXlsx, out warnMissing, out cols);
                    dlg.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();

                    bool missingOk = warnMissing == QuoteText.ItemNotFound("KHONG CO")
                        && cols != null && cols[0] == 0
                        && dlg.DetailGridForTest.Rows.Count == 1
                        && dlg.LinesForTest.Count == 1 && dlg.LinesForTest[0].Quantity == 2m
                        && dlg.TongCongBoxForTest.Value == 50000m;

                    dlg.ExcelImportOverrideForTest = (items, units, useCode, useTwo) =>
                        RunRealExcelImportDialog(items, units, useCode, useTwo, badValuesXlsx, out warnBad, out cols);
                    dlg.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();

                    bool badOk = !string.IsNullOrEmpty(warnBad)
                        && cols != null && cols[0] == 0
                        && warnBad.IndexOf("abc", StringComparison.Ordinal) >= 0
                        && warnBad.IndexOf("-500", StringComparison.Ordinal) >= 0
                        && warnBad.IndexOf("120", StringComparison.Ordinal) >= 0
                        && dlg.DetailGridForTest.Rows.Count == 1
                        && dlg.LinesForTest[0].Quantity == 2m && dlg.TongCongBoxForTest.Value == 50000m;

                    Check("Nhập Excel đặt hàng (§2.3 tiêu chí 3): mặt hàng không tồn tại và số/giá âm/% giảm sai báo lỗi, hủy cả đợt, lưới không đổi",
                        missingOk && badOk, SingleLineDetail("w1=" + (warnMissing ?? "") + "; w2=" + (warnBad ?? "")));
                }
                finally { dlg.Close(); }
            }
        }
    }
}
