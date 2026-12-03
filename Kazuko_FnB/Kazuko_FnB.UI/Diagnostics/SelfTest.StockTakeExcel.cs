using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Windows.Forms;
using Aspose.Cells;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng "Phiếu kiểm kê - Nhập từ excel" (docs/specs/nhap-excel-kiem-ke.md, B1–B5):
    /// tạo tệp Excel tạm cạnh DB selftest, đi qua nút thật trên <see cref="StockTakeEditDialog"/> và
    /// <see cref="StockTakeExcelImportDialog"/>, dọn sạch DB và thư mục tạm sau khi chạy.
    /// </summary>
    public static partial class SelfTest
    {
        private static void StockTakeExcelTests(string db)
        {
            UserSession savedSession = AppSession.Current;
            var cfgRepo = new ConfigRepository(db);
            bool oldUseCode = false;
            bool oldTwoUnits = false;
            bool hasCodeRow = false;
            bool hasTwoUnitRow = false;

            string tag = DbHelper.NewId().Substring(0, 8);
            string storeId = DbHelper.NewId();
            string whId = DbHelper.NewId();
            string unitOddId = DbHelper.NewId();
            string unitEvenId = DbHelper.NewId();
            string unitOtherId = DbHelper.NewId();
            string prod1Id = DbHelper.NewId();
            string prod2Id = DbHelper.NewId();
            var createdOrderIds = new List<string>();

            string dbDir = Path.GetDirectoryName(Path.GetFullPath(db)) ?? ".";
            string tempDir = Path.Combine(dbDir, "st-kkex-" + tag);

            try
            {
                Directory.CreateDirectory(tempDir);
                var adminSess = new UserSession
                {
                    UserId = "selftest_kkex",
                    UserName = "selftest_kkex",
                    DisplayName = "Selftest KK Excel",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true),
                    CurrentStore = new StoreRecord { Id = storeId, Name = "CH KKEX " + tag }
                };
                AppSession.Current = adminSess;
                SystemConfig.Reload(db);
                oldUseCode = SystemConfig.SuDungMaHang;
                oldTwoUnits = SystemConfig.SuDung2DonViTinh;
                hasCodeRow = BookingCount(db, "SELECT COUNT(*) FROM SCONFIG WHERE NAME = 'SuDungMaHang'") > 0;
                hasTwoUnitRow = BookingCount(db, "SELECT COUNT(*) FROM SCONFIG WHERE NAME = 'SuDung2DonViTinh'") > 0;

                DateTime now = DbHelper.Now();
                string uOddName = "LonKKEX" + tag;
                string uEvenName = "ThungKKEX" + tag;
                string uOtherName = "HopKKEX" + tag;
                string p1Code = "KKEX1-" + tag;
                string p1Name = "Sữa Tươi KKEX " + tag;
                string p2Code = "KKEX2-" + tag;
                string p2Name = "Bia Lon KKEX " + tag;

                BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_kkex')",
                    "@I", storeId, "@N", "CH KKEX " + tag);
                BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, CHOPHEPAMKHO, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @S, 30, 30, 'selftest_kkex', @T)",
                    "@I", whId, "@N", "Kho KKEX " + tag, "@S", storeId, "@T", now);
                BookingExec(db, "UPDATE DCUAHANG SET DKHOHANGID = @W WHERE ID = @I", "@W", whId, "@I", storeId);

                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_kkex')", "@I", unitOddId, "@N", uOddName);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_kkex')", "@I", unitEvenId, "@N", uEvenName);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_kkex')", "@I", unitOtherId, "@N", uOtherName);

                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DLOAIMATHANGID, DDONVITINHID, GIANHAP, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @C, @N, '2', @U1, 10000, 15000, 30, 'selftest_kkex', @T)",
                    "@I", prod1Id, "@C", p1Code, "@N", p1Name, "@U1", unitOddId, "@T", now);
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DLOAIMATHANGID, DDONVITINHID, DDONVITINHCHANID, QUYDOI, GIANHAP, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @C, @N, '0', @U1, @U2, 24, 240000, 300000, 30, 'selftest_kkex', @T)",
                    "@I", prod2Id, "@C", p2Code, "@N", p2Name, "@U1", unitOddId, "@U2", unitEvenId, "@T", now);

                // Tồn kho ban đầu: P1 = 10, P2 = 50.
                createdOrderIds.Add(InsertStockOrderLine(db, "PN-KKEX1-" + tag, 1, 30, 30, whId, null, storeId, prod1Id, unitOddId, 10m, 0m));
                createdOrderIds.Add(InsertStockOrderLine(db, "PN-KKEX2-" + tag, 1, 30, 30, whId, null, storeId, prod2Id, unitOddId, 50m, 0m));

                // B1: nhập theo mã & theo tên (hai trạng thái SuDungMaHang), có và không có cột ĐVT, làm tròn 2 số lẻ.
                StockTakeExcel_TestB1(db, adminSess, cfgRepo, hasCodeRow, hasTwoUnitRow, tempDir,
                    whId, prod1Id, p1Code, p1Name, prod2Id, p2Code, p2Name, unitOddId, uOddName, unitEvenId, uEvenName);

                // B2: hai dòng cùng mặt hàng thành hai dòng trên lưới (không gộp).
                StockTakeExcel_TestB2_NoMerge(db, adminSess, cfgRepo, hasCodeRow, hasTwoUnitRow, tempDir, whId, prod1Id, p1Code);

                // B3: lỗi mã lạ, đơn vị lạ, đơn vị không thuộc mặt hàng, số sai/âm/trống -> không thêm dòng nào, liệt kê đủ lỗi.
                StockTakeExcel_TestB3_ErrorsAbortAll(db, adminSess, cfgRepo, hasCodeRow, hasTwoUnitRow, tempDir,
                    whId, p1Code, uOtherName);

                // B4: trước khi bấm Lưu CSDL không đổi; sau Lưu chi tiết phiếu khớp lưới (gồm cả excludeOrderId khi sửa).
                string savedDocId = StockTakeExcel_TestB4_SaveAndExcludeSelf(db, adminSess, cfgRepo, hasCodeRow, hasTwoUnitRow, tempDir,
                    whId, tag, prod1Id, p1Code, prod2Id, p2Code, uEvenName);
                if (!string.IsNullOrEmpty(savedDocId))
                    createdOrderIds.Add(savedDocId);

                // B5: phiếu chỉ đọc bấm không làm gì; chưa chọn kho thì cảnh báo WarehouseRequired.
                StockTakeExcel_TestB5_ReadOnlyAndNoWarehouse(adminSess, savedDocId);
            }
            catch (Exception ex)
            {
                Check("KK-Excel: ngoại lệ không mong đợi", false, SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                var restore = new List<ConfigChange>();
                if (hasCodeRow) restore.Add(new ConfigChange { Name = "SuDungMaHang", DataType = 3, IntValue = oldUseCode ? 30 : 0 });
                if (hasTwoUnitRow) restore.Add(new ConfigChange { Name = "SuDung2DonViTinh", DataType = 3, IntValue = oldTwoUnits ? 30 : 0 });
                if (restore.Count > 0)
                    cfgRepo.Save(restore.ToArray(), "selftest_kkex");
                AppSession.Current = savedSession;
                SystemConfig.Reload(db);

                foreach (string oid in createdOrderIds)
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", oid);
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", oid);
                    SafeDeleteById(db, "TDONHANG", oid);
                }
                SafeDeleteById(db, "DMATHANG", prod1Id);
                SafeDeleteById(db, "DMATHANG", prod2Id);
                SafeDeleteById(db, "DDONVITINH", unitOddId);
                SafeDeleteById(db, "DDONVITINH", unitEvenId);
                SafeDeleteById(db, "DDONVITINH", unitOtherId);
                BookingExec(db, "UPDATE DCUAHANG SET DKHOHANGID = NULL WHERE ID = @I", "@I", storeId);
                SafeDeleteById(db, "DKHOHANG", whId);
                SafeDeleteById(db, "DCUAHANG", storeId);
                TryDeleteDirectoryRecursive(tempDir);
            }
        }

        private static void StockTakeExcel_TestB1(
            string db, UserSession sess, ConfigRepository cfgRepo, bool hasCodeRow, bool hasTwoUnitRow, string tempDir,
            string whId, string prod1Id, string p1Code, string p1Name,
            string prod2Id, string p2Code, string p2Name,
            string unitOddId, string uOddName, string unitEvenId, string uEvenName)
        {
            // 1a. Theo mã (SuDungMaHang=true) + có ĐVT (SuDung2DonViTinh=true):
            // dòng 1: P1, trống ĐVT (dùng cơ sở), SL = 7.236 (-> làm tròn 7.24, tồn 10 -> lệch -2.76)
            // dòng 2: P2, ĐVT chẵn (Thùng, quy đổi 24), SL = 2 (-> quy đổi 48, tồn 50 -> lệch -2)
            // dòng 3: trống mã -> bỏ qua
            SetStockTakeExcelConfig(cfgRepo, db, hasCodeRow, true, hasTwoUnitRow, true);
            string xlsByCode = WriteStockTakeExcelFile(tempDir, "b1-code.xlsx",
                new[] { "Mã hàng", "ĐVT", "Số lượng thực tế" },
                new[]
                {
                    new object[] { p1Code, "", 7.236d },
                    new object[] { p2Code, uEvenName, 2 },
                    new object[] { "", "", 99 }
                });

            bool byCodeOk = false;
            using (var dlg = new StockTakeEditDialog(sess, null, false))
            {
                dlg.SuppressPopup = true;
                ShowDialogOffscreen(dlg);
                try
                {
                    dlg.WarehouseComboForTest.SelectId(whId);
                    dlg.ExcelImportDialogOpenerForTest = impDlg => DriveStockTakeImportDialog(impDlg, xlsByCode);
                    dlg.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();
                    StockTakeLine l0 = dlg.LinesForTest.Count > 0 ? dlg.LinesForTest[0] : null;
                    StockTakeLine l1 = dlg.LinesForTest.Count > 1 ? dlg.LinesForTest[1] : null;
                    byCodeOk = dlg.LinesForTest.Count == 2 && dlg.DetailGridForTest.Rows.Count == 2
                        && l0 != null && l0.ProductId == prod1Id && l0.UnitId == unitOddId
                        && l0.RawActualQuantity == 7.24m && l0.ActualQuantityBase == 7.24m && l0.SystemQuantity == 10m && l0.Difference == -2.76m
                        && l1 != null && l1.ProductId == prod2Id && l1.UnitId == unitEvenId
                        && l1.RawActualQuantity == 2m && l1.ActualQuantityBase == 48m && l1.SystemQuantity == 50m && l1.Difference == -2m;
                }
                finally { dlg.Close(); }
            }

            // 1b. Theo tên (SuDungMaHang=false) + không cột ĐVT (SuDung2DonViTinh=false):
            SetStockTakeExcelConfig(cfgRepo, db, hasCodeRow, false, hasTwoUnitRow, false);
            string xlsByName = WriteStockTakeExcelFile(tempDir, "b1-name.xls",
                new[] { "Tên hàng", "Số lượng thực tế" },
                new[] { new object[] { p1Name, 12 }, new object[] { p2Name, 0 } });

            bool byNameOk = false;
            using (var dlg = new StockTakeEditDialog(sess, null, false))
            {
                dlg.SuppressPopup = true;
                ShowDialogOffscreen(dlg);
                try
                {
                    dlg.WarehouseComboForTest.SelectId(whId);
                    dlg.ExcelImportDialogOpenerForTest = impDlg => DriveStockTakeImportDialog(impDlg, xlsByName);
                    dlg.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();
                    StockTakeLine l0 = dlg.LinesForTest.Count > 0 ? dlg.LinesForTest[0] : null;
                    StockTakeLine l1 = dlg.LinesForTest.Count > 1 ? dlg.LinesForTest[1] : null;
                    byNameOk = dlg.LinesForTest.Count == 2
                        && l0 != null && l0.ProductId == prod1Id && l0.UnitName == uOddName && l0.ActualQuantityBase == 12m && l0.SystemQuantity == 10m && l0.Difference == 2m
                        && l1 != null && l1.ProductId == prod2Id && l1.UnitId == unitOddId && l1.ActualQuantityBase == 0m && l1.SystemQuantity == 50m && l1.Difference == -50m;
                }
                finally { dlg.Close(); }
            }

            Check("KK-Excel B1: nhập theo mã (.xlsx, có ĐVT chẵn quy đổi 24 & làm tròn 2 số lẻ) và theo tên (.xls, không cột ĐVT) đúng dòng, đơn vị, quy đổi, tồn hệ thống và chênh lệch",
                byCodeOk && byNameOk,
                SingleLine("byCode=" + byCodeOk + ", byName=" + byNameOk));
        }

        private static void StockTakeExcel_TestB2_NoMerge(
            string db, UserSession sess, ConfigRepository cfgRepo, bool hasCodeRow, bool hasTwoUnitRow,
            string tempDir, string whId, string prod1Id, string p1Code)
        {
            SetStockTakeExcelConfig(cfgRepo, db, hasCodeRow, true, hasTwoUnitRow, false);
            string xlsDup = WriteStockTakeExcelFile(tempDir, "b2-dup.xlsx",
                new[] { "Mã hàng", "Số lượng thực tế" },
                new[]
                {
                    new object[] { p1Code, 4 },
                    new object[] { p1Code, 6 }
                });

            bool ok = false;
            int lineCount = -1, gridCount = -1;
            using (var dlg = new StockTakeEditDialog(sess, null, false))
            {
                dlg.SuppressPopup = true;
                ShowDialogOffscreen(dlg);
                try
                {
                    dlg.WarehouseComboForTest.SelectId(whId);
                    dlg.ExcelImportDialogOpenerForTest = impDlg => DriveStockTakeImportDialog(impDlg, xlsDup);
                    dlg.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();

                    lineCount = dlg.LinesForTest.Count;
                    gridCount = dlg.DetailGridForTest.Rows.Count;
                    ok = lineCount == 2 && gridCount == 2
                        && dlg.LinesForTest[0].ProductId == prod1Id && dlg.LinesForTest[0].RawActualQuantity == 4m
                        && dlg.LinesForTest[1].ProductId == prod1Id && dlg.LinesForTest[1].RawActualQuantity == 6m;
                }
                finally { dlg.Close(); }
            }

            Check("KK-Excel B2: hai dòng cùng mặt hàng trong tệp Excel thành hai dòng riêng trên lưới (không gộp)",
                ok, SingleLine("lines=" + lineCount + ", grid=" + gridCount));
        }

        private static void StockTakeExcel_TestB3_ErrorsAbortAll(
            string db, UserSession sess, ConfigRepository cfgRepo, bool hasCodeRow, bool hasTwoUnitRow,
            string tempDir, string whId, string p1Code, string uOtherName)
        {
            SetStockTakeExcelConfig(cfgRepo, db, hasCodeRow, true, hasTwoUnitRow, true);
            string xlsErr = WriteStockTakeExcelFile(tempDir, "b3-err.xlsx",
                new[] { "Mã hàng", "ĐVT", "Số lượng thực tế" },
                new[]
                {
                    new object[] { p1Code, "", 5 },                   // dòng hợp lệ -> vẫn phải hủy hết!
                    new object[] { "MA-LA-999", "", 3 },              // lỗi mã lạ
                    new object[] { p1Code, "DVT-LA", 3 },             // lỗi đơn vị lạ
                    new object[] { p1Code, uOtherName, 3 },           // lỗi đơn vị không thuộc mặt hàng
                    new object[] { p1Code, "", "abc" },               // lỗi không phải số
                    new object[] { p1Code, "", -2 },                  // lỗi số âm
                    new object[] { p1Code, "", "" }                   // lỗi trống số lượng
                });

            string warnText = "";
            int rowsAfter = -1;
            using (var dlg = new StockTakeEditDialog(sess, null, false))
            {
                dlg.SuppressPopup = true;
                ShowDialogOffscreen(dlg);
                try
                {
                    dlg.WarehouseComboForTest.SelectId(whId);
                    dlg.ExcelImportDialogOpenerForTest = impDlg =>
                    {
                        DialogResult dr = DriveStockTakeImportDialog(impDlg, xlsErr);
                        warnText = impDlg.LastWarningMessageForTest ?? "";
                        return dr;
                    };
                    dlg.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();
                    rowsAfter = dlg.LinesForTest.Count;
                }
                finally { dlg.Close(); }
            }

            bool hasAllErrors = warnText.IndexOf("Mã hàng 'MA-LA-999' không tồn tại trong hệ thống", StringComparison.Ordinal) >= 0
                && warnText.IndexOf("Đơn vị tính 'DVT-LA' ở mặt hàng '" + p1Code + "' không tồn tại trong hệ thống", StringComparison.Ordinal) >= 0
                && warnText.IndexOf("Mặt hàng '" + p1Code + "' không có đơn vị tính '" + uOtherName + "'", StringComparison.Ordinal) >= 0
                && warnText.IndexOf("'abc'", StringComparison.Ordinal) >= 0
                && warnText.IndexOf("-2", StringComparison.Ordinal) >= 0
                && warnText.IndexOf("không được để trống", StringComparison.Ordinal) >= 0;

            Check("KK-Excel B3: tệp có dòng lỗi (mã lạ, ĐVT lạ, ĐVT không thuộc hàng, số sai/âm/trống) không thêm dòng nào và liệt kê đủ mọi lỗi",
                rowsAfter == 0 && hasAllErrors,
                SingleLine("rowsAfter=" + rowsAfter + ", hasAll=" + hasAllErrors + ", warn=" + warnText));
        }

        private static string StockTakeExcel_TestB4_SaveAndExcludeSelf(
            string db, UserSession sess, ConfigRepository cfgRepo, bool hasCodeRow, bool hasTwoUnitRow,
            string tempDir, string whId, string tag, string prod1Id, string p1Code, string prod2Id, string p2Code, string uEvenName)
        {
            SetStockTakeExcelConfig(cfgRepo, db, hasCodeRow, true, hasTwoUnitRow, true);
            string xlsOk = WriteStockTakeExcelFile(tempDir, "b4-save.xlsx",
                new[] { "Mã hàng", "ĐVT", "Số lượng thực tế" },
                new[]
                {
                    new object[] { p1Code, "", 7 },
                    new object[] { p2Code, uEvenName, 2 }
                });

            string docNum = "KK-EXB4-" + tag;
            string savedId = null;
            bool dbUnchangedBeforeSave = false;
            bool dbMatchesAfterSave = false;
            bool editExcludesSelfOk = false;

            using (var dlg = new StockTakeEditDialog(sess, null, false))
            {
                dlg.SuppressPopup = true;
                ShowDialogOffscreen(dlg);
                try
                {
                    dlg.NumberBoxForTest.Text = docNum;
                    dlg.WarehouseComboForTest.SelectId(whId);
                    dlg.ExcelImportDialogOpenerForTest = impDlg => DriveStockTakeImportDialog(impDlg, xlsOk);
                    dlg.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();

                    // Trước khi bấm Lưu: CSDL không có phiếu này.
                    dbUnchangedBeforeSave = BookingCount(db, "SELECT COUNT(*) FROM TDONHANG WHERE NAME = @N", "@N", docNum) == 0;

                    // Bấm Lưu -> kiểm chi tiết DB khớp lưới.
                    dlg.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                    savedId = dlg.SavedId;
                    if (!string.IsNullOrEmpty(savedId))
                    {
                        DataTable dt = ReadStockTakeDetailRows(db, savedId);
                        dbMatchesAfterSave = dt.Rows.Count == 2
                            && MatchDetailRow(dt, prod1Id, 10m, 7m, 0m, 0m, 3m, 3m)
                            && MatchDetailRow(dt, prod2Id, 50m, 48m, 0m, 0m, 2m, 2m);
                    }
                }
                finally { dlg.Close(); }
            }

            // Mở sửa phiếu vừa lưu, xóa dòng rồi nhập lại Excel cho P1 -> tồn hệ thống phải là 10 (loại trừ chính phiếu đang sửa, không phải 7!).
            if (!string.IsNullOrEmpty(savedId))
            {
                string xlsReimport = WriteStockTakeExcelFile(tempDir, "b4-edit.xlsx",
                    new[] { "Mã hàng", "Số lượng thực tế" },
                    new[] { new object[] { p1Code, 9 } });
                using (var editDlg = new StockTakeEditDialog(sess, savedId, false))
                {
                    editDlg.SuppressPopup = true;
                    ShowDialogOffscreen(editDlg);
                    try
                    {
                        editDlg.LinesForTest.Clear();
                        editDlg.ExcelImportDialogOpenerForTest = impDlg => DriveStockTakeImportDialog(impDlg, xlsReimport);
                        editDlg.ImportExcelButtonForTest.PerformClick();
                        Application.DoEvents();
                        editExcludesSelfOk = editDlg.LinesForTest.Count == 1
                            && editDlg.LinesForTest[0].SystemQuantity == 10m
                            && editDlg.LinesForTest[0].Difference == -1m;
                    }
                    finally { editDlg.Close(); }
                }
            }

            Check("KK-Excel B4: trước Lưu CSDL không đổi; sau Lưu chi tiết khớp lưới; sửa phiếu nhập Excel loại trừ chính phiếu (excludeOrderId)",
                dbUnchangedBeforeSave && dbMatchesAfterSave && editExcludesSelfOk,
                SingleLine("before=" + dbUnchangedBeforeSave + ", after=" + dbMatchesAfterSave + ", excl=" + editExcludesSelfOk));
            return savedId;
        }

        private static void StockTakeExcel_TestB5_ReadOnlyAndNoWarehouse(UserSession sess, string existingDocId)
        {
            // 1. Phiếu chỉ đọc: nút tắt và bấm/gọi không mở hộp.
            bool readOnlyOk = false;
            int roOpenCount = 0;
            using (var roDlg = new StockTakeEditDialog(sess, existingDocId, true))
            {
                roDlg.SuppressPopup = true;
                ShowDialogOffscreen(roDlg);
                try
                {
                    roDlg.ExcelImportDialogOpenerForTest = delegate { roOpenCount++; return DialogResult.Cancel; };
                    bool btnDisabled = !roDlg.ImportExcelButtonForTest.Enabled;
                    roDlg.ImportExcelButtonForTest.PerformClick();
                    roDlg.ImportExcel();
                    Application.DoEvents();
                    readOnlyOk = btnDisabled && roOpenCount == 0;
                }
                finally { roDlg.Close(); }
            }
            // 2. Chưa chọn kho: bấm nút hiện cảnh báo WarehouseRequired và không mở hộp.
            bool noWhOk = false;
            int noWhOpenCount = 0;
            using (var newDlg = new StockTakeEditDialog(sess, null, false))
            {
                newDlg.SuppressPopup = true;
                ShowDialogOffscreen(newDlg);
                try
                {
                    newDlg.WarehouseComboForTest.SelectedIndex = -1;
                    newDlg.ExcelImportDialogOpenerForTest = delegate { noWhOpenCount++; return DialogResult.Cancel; };
                    newDlg.ImportExcelButtonForTest.PerformClick();
                    Application.DoEvents();
                    noWhOk = noWhOpenCount == 0 && newDlg.LastWarningMessageForTest == StockTakeConstants.WarehouseRequired;
                }
                finally { newDlg.Close(); }
            }

            Check("KK-Excel B5: phiếu chỉ đọc tắt nút & bấm không làm gì; chưa chọn kho cảnh báo WarehouseRequired",
                readOnlyOk && noWhOk,
                SingleLine("ro=" + readOnlyOk + ", noWh=" + noWhOk));
        }

        private static DialogResult DriveStockTakeImportDialog(StockTakeExcelImportDialog impDlg, string filePath)
        {
            impDlg.SuppressPopup = true;
            ShowDialogOffscreen(impDlg);
            try
            {
                impDlg.LoadExcelFile(filePath);
                Application.DoEvents();
                impDlg.ImportButtonForTest.PerformClick();
                Application.DoEvents();
                return impDlg.DialogResult;
            }
            finally
            {
                if (!impDlg.IsDisposed && impDlg.Visible)
                    impDlg.Close();
            }
        }

        private static string WriteStockTakeExcelFile(string dir, string fileName, string[] headers, object[][] rows)
        {
            string path = Path.Combine(dir, fileName);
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
                    if (v == null) continue;
                    if (v is double) cells[r + 1, c].PutValue((double)v);
                    else if (v is int) cells[r + 1, c].PutValue((int)v);
                    else if (v is decimal) cells[r + 1, c].PutValue((double)(decimal)v);
                    else cells[r + 1, c].PutValue(Convert.ToString(v) ?? "");
                }
            }
            wb.Save(path, path.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
                ? FileFormatType.Excel2007Xlsx
                : FileFormatType.Excel97To2003);
            return path;
        }

        private static void SetStockTakeExcelConfig(
            ConfigRepository cfgRepo, string db, bool hasCodeRow, bool useCode, bool hasTwoUnitRow, bool useTwoUnits)
        {
            var changes = new List<ConfigChange>();
            if (hasCodeRow) changes.Add(new ConfigChange { Name = "SuDungMaHang", DataType = 3, IntValue = useCode ? 30 : 0 });
            if (hasTwoUnitRow) changes.Add(new ConfigChange { Name = "SuDung2DonViTinh", DataType = 3, IntValue = useTwoUnits ? 30 : 0 });
            if (changes.Count > 0)
                cfgRepo.Save(changes.ToArray(), "selftest_kkex");
            SystemConfig.Reload(db);
        }

        private static void TryDeleteDirectoryRecursive(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                return;
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
