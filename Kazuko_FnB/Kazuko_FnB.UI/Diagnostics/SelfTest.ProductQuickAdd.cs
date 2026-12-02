using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Aspose.Cells;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private sealed class ProductQuickAddFixture
        {
            public string Tag;
            public string GroupId;
            public string GroupName;
            public string GroupCode;
            public string UnitId;
            public string UnitName;
            public string BigUnitId;
            public string BigUnitName;
            public string ExistingProdId;
            public string ExistingProdName;
            public string ConsignmentId;
            public string ConsignmentName;
            public bool HasConsignmentTable;
            public string Type0Name;
            public string Type2Name;
            public List<string> CreatedProductIds = new List<string>();
            public List<string> CreatedGroupIds = new List<string>();
            public List<string> CreatedUnitIds = new List<string>();
            public List<string> TempFiles = new List<string>();
        }

        private static void ProductQuickAddTests(string db)
        {
            var configRepo = new ConfigRepository(db);
            UserSession savedSession = AppSession.Current;
            bool oldDupName = false;
            bool oldUseCode = false;
            bool oldAutoCode = false;
            bool oldTwoUnit = false;
            bool configChanged = false;

            string tag = Guid.NewGuid().ToString("N").Substring(0, 5).ToUpperInvariant();
            var fx = new ProductQuickAddFixture
            {
                Tag = tag,
                GroupId = DbHelper.NewId(),
                GroupName = "Nhóm PQA " + tag,
                GroupCode = "PQ",
                UnitId = DbHelper.NewId(),
                UnitName = "LyPQA_" + tag,
                BigUnitId = DbHelper.NewId(),
                BigUnitName = "ThungPQA_" + tag,
                ExistingProdId = DbHelper.NewId(),
                ExistingProdName = "Cà phê PQA " + tag,
                ConsignmentId = DbHelper.NewId(),
                ConsignmentName = "DoiTacPQA_" + tag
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

                oldDupName = SystemConfig.ChoPhepTrungTenMatHang;
                oldUseCode = SystemConfig.SuDungMaHang;
                oldAutoCode = SystemConfig.TuDongSinhMaVach;
                oldTwoUnit = SystemConfig.SuDung2DonViTinh;

                SavePqaConfig(configRepo, db, false, false, false, true);
                configChanged = true;

                SeedPqaFixture(db, fx);

                ProductQuickAddCriterion1Tests(adminSession, fx);
                ProductQuickAddCriterion2Tests(db, adminSession, fx);
                ProductQuickAddCriterion3Tests(db, adminSession, fx);
                ProductQuickAddCriterion4Tests(db, adminSession, configRepo, fx);
                ProductQuickAddCriterion5And6Tests(db, adminSession, fx);
                ProductQuickAddRound2Tests(db, adminSession, configRepo, fx);
            }
            finally
            {
                for (int i = 0; i < fx.TempFiles.Count; i++)
                    SafeDeleteFile(fx.TempFiles[i]);
                if (configChanged)
                    SavePqaConfig(configRepo, db, oldDupName, oldUseCode, oldAutoCode, oldTwoUnit);
                AppSession.Current = savedSession;
                SystemConfig.Reload(db);
                CleanupPqaFixture(db, fx);
            }
        }

        private static void SeedPqaFixture(string db, ProductQuickAddFixture fx)
        {
            var prodRepo = new ProductRepository(db);
            List<ProductTypeInfo> types = prodRepo.LoadTypes();
            fx.Type0Name = "Mặt hàng kiêm vật tư";
            fx.Type2Name = "Nguyên vật liệu";
            for (int i = 0; i < types.Count; i++)
            {
                if (types[i].Id == "0") fx.Type0Name = types[i].Name;
                else if (types[i].Id == "2") fx.Type2Name = types[i].Name;
            }

            BookingExec(db,
                "INSERT INTO \"DNHOMMATHANG\" (\"ID\", \"NAME\", \"CODE\", \"DLOAIDOID\", \"PARENTID\", \"PARENTDIR\", \"SORTORDER\", \"AUTOID\", \"STATUS\", \"USERCREATEDID\") " +
                "VALUES (@id, @n, @c, '1', '', '', 'ZZZZ', 99901, 30, 'selftest')",
                "@id", fx.GroupId, "@n", fx.GroupName, "@c", fx.GroupCode);
            BookingExec(db,
                "INSERT INTO \"DDONVITINH\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                "@id", fx.UnitId, "@n", fx.UnitName);
            BookingExec(db,
                "INSERT INTO \"DDONVITINH\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                "@id", fx.BigUnitId, "@n", fx.BigUnitName);
            BookingExec(db,
                "INSERT INTO \"DMATHANG\" (\"ID\", \"CODE\", \"NAME\", \"DNHOMMATHANGID\", \"DDONVITINHID\", \"DLOAIMATHANGID\", \"GIABAN\", \"STATUS\", \"USERCREATEDID\") " +
                "VALUES (@id, '', @n, @g, @u, '0', 10000, 30, 'selftest')",
                "@id", fx.ExistingProdId, "@n", fx.ExistingProdName, "@g", fx.GroupId, "@u", fx.UnitId);

            fx.HasConsignmentTable = new ProductQuickAddRepository(db).HasConsignmentTable();
            if (fx.HasConsignmentTable)
            {
                BookingExec(db,
                    "INSERT INTO \"DDOITACKYGUI\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                    "@id", fx.ConsignmentId, "@n", fx.ConsignmentName);
            }
        }

        private static void CleanupPqaFixture(string db, ProductQuickAddFixture fx)
        {
            for (int i = 0; i < fx.CreatedProductIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(fx.CreatedProductIds[i]))
                    BookingExec(db, "DELETE FROM \"DMATHANG\" WHERE \"ID\" = @id", "@id", fx.CreatedProductIds[i]);
            }
            BookingExec(db, "DELETE FROM \"DMATHANG\" WHERE \"ID\" = @id", "@id", fx.ExistingProdId);

            for (int i = 0; i < fx.CreatedGroupIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(fx.CreatedGroupIds[i]))
                    BookingExec(db, "DELETE FROM \"DNHOMMATHANG\" WHERE \"ID\" = @id", "@id", fx.CreatedGroupIds[i]);
            }
            BookingExec(db, "DELETE FROM \"DNHOMMATHANG\" WHERE \"ID\" = @id", "@id", fx.GroupId);

            for (int i = 0; i < fx.CreatedUnitIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(fx.CreatedUnitIds[i]))
                    BookingExec(db, "DELETE FROM \"DDONVITINH\" WHERE \"ID\" = @id", "@id", fx.CreatedUnitIds[i]);
            }
            BookingExec(db, "DELETE FROM \"DDONVITINH\" WHERE \"ID\" IN (@a, @b)", "@a", fx.UnitId, "@b", fx.BigUnitId);

            if (fx.HasConsignmentTable)
                BookingExec(db, "DELETE FROM \"DDOITACKYGUI\" WHERE \"ID\" = @id", "@id", fx.ConsignmentId);
        }

        private static void SavePqaConfig(ConfigRepository repo, string db, bool dupName, bool useCode, bool autoCode, bool twoUnits)
        {
            repo.Save(new[]
            {
                new ConfigChange { Name = "ChoPhepTrungTenMatHang", DataType = 3, IntValue = dupName ? 30 : 0 },
                new ConfigChange { Name = "SuDungMaHang", DataType = 3, IntValue = useCode ? 30 : 0 },
                new ConfigChange { Name = "TuDongSinhMaVach", DataType = 3, IntValue = autoCode ? 30 : 0 },
                new ConfigChange { Name = "SuDung2DonViTinh", DataType = 3, IntValue = twoUnits ? 30 : 0 }
            }, "selftest");
            SystemConfig.Reload(db);
        }

        private static string CreatePqaTempExcel(ProductQuickAddFixture fx, string ext, string[] headers, object[][] rows)
        {
            string path = Path.Combine(Path.GetTempPath(), "kazuko-pqa-" + Guid.NewGuid().ToString("N") + ext);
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
                    if (v == null) continue;
                    if (v is double) cells[r + 1, c].PutValue((double)v);
                    else if (v is int) cells[r + 1, c].PutValue((int)v);
                    else if (v is decimal) cells[r + 1, c].PutValue((double)(decimal)v);
                    else if (v is bool) cells[r + 1, c].PutValue((bool)v);
                    else cells[r + 1, c].PutValue(Convert.ToString(v) ?? "");
                }
            }
            wb.Save(path, ext.Equals(".xlsx", StringComparison.OrdinalIgnoreCase)
                ? FileFormatType.Excel2007Xlsx
                : FileFormatType.Excel97To2003);
            return path;
        }

        private static ProductQuickAddDialog OpenOffscreenPqaDialog(UserSession session, IList<string> visibleHeaders = null)
        {
            var dlg = new ProductQuickAddDialog(session, visibleHeaders);
            dlg.SuppressPopup = true;
            dlg.StartPosition = FormStartPosition.Manual;
            dlg.ShowInTaskbar = false;
            dlg.Location = new Point(-20000, -20000);
            dlg.Show();
            Application.DoEvents();
            return dlg;
        }

        private static string PqaSingleLine(string text)
        {
            return (text ?? "").Replace("\r", " ").Replace("\n", " | ");
        }

        private static void TrackPqaSaved(ProductQuickAddFixture fx, ProductQuickAddSaveResult res)
        {
            if (res == null) return;
            if (res.SavedProductIds != null) fx.CreatedProductIds.AddRange(res.SavedProductIds);
            if (res.CreatedGroupIds != null) fx.CreatedGroupIds.AddRange(res.CreatedGroupIds);
            if (res.CreatedUnitIds != null) fx.CreatedUnitIds.AddRange(res.CreatedUnitIds);
        }

        // ------------------------------------------------------------------ Tiêu chí 1 (§3.3 #1): file mẫu & tự ghép cột

        private static void ProductQuickAddCriterion1Tests(UserSession adminSession, ProductQuickAddFixture fx)
        {
            string allPath = Path.Combine(Path.GetTempPath(), "kazuko-pqa-all-" + Guid.NewGuid().ToString("N") + ".xls");
            string visPath = Path.Combine(Path.GetTempPath(), "kazuko-pqa-vis-" + Guid.NewGuid().ToString("N") + ".xls");
            fx.TempFiles.Add(allPath);
            fx.TempFiles.Add(visPath);

            var expectedAll = new[]
            {
                "Ghi chú", "Tên mặt hàng", "Nhóm mặt hàng", "Giá bán", "Đơn vị tính",
                "Giá nhập", "Tồn tối thiểu", "Tồn tối đa", "Hoa hồng", "Giá vốn",
                "Đơn vị tính chẵn", "Quy đổi", "Giá bán chẵn", "Đối tác ký gửi",
                "Mặc định giảm giá", "Mặc định giảm tiền", "Tạm khóa", "Loại mặt hàng", "Giá theo thời giá"
            };
            var visibleCols = new List<string>
            {
                "Tên mặt hàng", "Nhóm mặt hàng", "Loại mặt hàng", "Đơn vị tính", "Giá bán",
                "Giá nhập", "Đơn vị tính chẵn", "Quy đổi", "Giá bán chẵn", "Tạm khóa", "Giá theo thời giá"
            };

            bool expAllOk = false;
            bool expVisOk = false;
            bool autoMapAllOk = false;
            bool manualMapChangeOk = false;
            string detail = "";

            using (var dlg = OpenOffscreenPqaDialog(adminSession, visibleCols))
            {
                try
                {
                    expAllOk = dlg.ExportTemplateToFile(true, allPath);
                    expVisOk = dlg.ExportTemplateToFile(false, visPath);

                    QuoteExcelSheetData allSheet = QuoteExcelReader.ReadFirstSheet(allPath);
                    QuoteExcelSheetData visSheet = QuoteExcelReader.ReadFirstSheet(visPath);

                    bool allHeadersExact = allSheet.Headers.Count == expectedAll.Length;
                    for (int i = 0; allHeadersExact && i < expectedAll.Length; i++)
                    {
                        if (allSheet.Headers[i] != expectedAll[i])
                            allHeadersExact = false;
                    }
                    bool noImageCol = !allSheet.Headers.Contains("Ảnh");

                    bool visHeadersExact = visSheet.Headers.Count == visibleCols.Count;
                    for (int i = 0; visHeadersExact && i < visibleCols.Count; i++)
                    {
                        if (visSheet.Headers[i] != visibleCols[i])
                            visHeadersExact = false;
                    }

                    // Nạp lại file mẫu (có 1 dòng dữ liệu) qua hộp ghép cột thật ProductExcelColumnMapDialog.
                    string filledAll = CreatePqaTempExcel(fx, ".xls", expectedAll, new[]
                    {
                        new object[]
                        {
                            "Ghi chú mẫu", "Mặt hàng ghép cột", fx.GroupName, 25000, fx.UnitName,
                            12000, 2, 100, 500, 11000,
                            fx.BigUnitName, 24, 580000, fx.HasConsignmentTable ? fx.ConsignmentName : "",
                            5, 1000, "Không", fx.Type0Name, "Có"
                        }
                    });

                    int mappedCount = 0;
                    dlg.ColumnMapOverrideForTest = (headers, initial) =>
                    {
                        using (var mapDlg = new ProductExcelColumnMapDialog(headers, initial, true, false, true))
                        {
                            mapDlg.StartPosition = FormStartPosition.Manual;
                            mapDlg.ShowInTaskbar = false;
                            mapDlg.Location = new Point(-20000, -20000);
                            mapDlg.Show();
                            Application.DoEvents();
                            try
                            {
                                mapDlg.AcceptButtonForTest.PerformClick();
                                Application.DoEvents();
                                return mapDlg.ColumnMap;
                            }
                            finally { mapDlg.Close(); }
                        }
                    };
                    bool loaded = dlg.LoadExcelFile(filledAll, true);
                    for (int i = 0; i < expectedAll.Length; i++)
                    {
                        foreach (KeyValuePair<ProductExcelField, int> kv in dlg.CurrentColumnMapForTest)
                        {
                            if (kv.Value == i) { mappedCount++; break; }
                        }
                    }
                    autoMapAllOk = loaded && allHeadersExact && noImageCol && visHeadersExact
                        && mappedCount == expectedAll.Length
                        && dlg.LastValidationForTest.Rows.Count == 1
                        && !dlg.LastValidationForTest.HasErrors;

                    // Kiểm người dùng sửa ghép cột (đổi Ghi chú sang cột Tên mặt hàng rồi Chấp nhận).
                    dlg.ColumnMapOverrideForTest = (headers, initial) =>
                    {
                        using (var mapDlg = new ProductExcelColumnMapDialog(headers, initial, true, false, true))
                        {
                            mapDlg.StartPosition = FormStartPosition.Manual;
                            mapDlg.ShowInTaskbar = false;
                            mapDlg.Location = new Point(-20000, -20000);
                            mapDlg.Show();
                            Application.DoEvents();
                            try
                            {
                                mapDlg.SetFieldColumnForTest(ProductExcelField.Note, 1);
                                mapDlg.AcceptButtonForTest.PerformClick();
                                Application.DoEvents();
                                return mapDlg.ColumnMap;
                            }
                            finally { mapDlg.Close(); }
                        }
                    };
                    dlg.MapColumnsButtonForTest.PerformClick();
                    Application.DoEvents();
                    int noteCol = -1;
                    dlg.CurrentColumnMapForTest.TryGetValue(ProductExcelField.Note, out noteCol);
                    manualMapChangeOk = noteCol == 1
                        && dlg.LastValidationForTest.Rows.Count == 1
                        && dlg.LastValidationForTest.Rows[0].Product.Note == "Mặt hàng ghép cột";

                    detail = "all=" + allHeadersExact + "/" + allSheet.Headers.Count + ", vis=" + visHeadersExact
                        + ", mapped=" + mappedCount + ", editNoteCol=" + noteCol;
                }
                finally { dlg.Close(); }
            }

            Check("Thêm nhanh mặt hàng Excel (§3.3 tiêu chí 1): xuất mẫu (đang hiển thị & tất cả cột bỏ Ảnh) đúng tiêu đề, nhập lại tự ghép đủ 19 cột và sửa ghép cột được",
                expAllOk && expVisOk && autoMapAllOk && manualMapChangeOk, PqaSingleLine(detail));
        }

        // ------------------------------------------------------------------ Tiêu chí 2 (§3.3 #2): tên trống, trùng DB/file, màu lỗi thật, xóa lỗi rồi lưu

        private static void ProductQuickAddCriterion2Tests(string db, UserSession adminSession, ProductQuickAddFixture fx)
        {
            string tag = Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
            string dupDbCaseName = fx.ExistingProdName.ToUpperInvariant(); // khác hoa/thường, giữ nguyên dấu tiếng Việt
            string validName1 = "Trà đào PQA " + tag;
            string dupFileName = "TRÀ ĐÀO PQA " + tag; // trùng trong file khác hoa/thường, giữ nguyên dấu
            string validName2 = "Cà phê sữa PQA " + tag;

            string file = CreatePqaTempExcel(fx, ".xlsx",
                new[] { "Tên mặt hàng", "Nhóm mặt hàng", "Đơn vị tính", "Giá bán", "Loại mặt hàng" },
                new[]
                {
                    new object[] { "", fx.GroupName, fx.UnitName, 15000, fx.Type0Name },
                    new object[] { dupDbCaseName, fx.GroupName, fx.UnitName, 18000, fx.Type0Name },
                    new object[] { validName1, fx.GroupName, fx.UnitName, 25000, fx.Type0Name },
                    new object[] { dupFileName, fx.GroupName, fx.UnitName, 26000, fx.Type0Name },
                    new object[] { validName2, fx.GroupName, fx.UnitName, 22000, fx.Type0Name }
                });

            int countBefore = BookingCount(db, "SELECT COUNT(*) FROM \"DMATHANG\"");
            bool errorsBlockedOk = false;
            bool colorsOk = false;
            bool deleteThenSaveOk = false;
            string detail = "";

            using (var dlg = OpenOffscreenPqaDialog(adminSession))
            {
                try
                {
                    dlg.LoadExcelFile(file, false);
                    dlg.AcceptButtonForTest.PerformClick();
                    Application.DoEvents();

                    int countAfterError = BookingCount(db, "SELECT COUNT(*) FROM \"DMATHANG\"");
                    string warn = dlg.LastWarningForTest ?? "";
                    errorsBlockedOk = countAfterError == countBefore
                        && warn.IndexOf(ProductQuickAddText.NameEmpty, StringComparison.Ordinal) >= 0
                        && warn.IndexOf(ProductQuickAddText.NameExists(dupDbCaseName), StringComparison.Ordinal) >= 0
                        && warn.IndexOf(ProductQuickAddText.NameDuplicateInFile(dupFileName), StringComparison.Ordinal) >= 0
                        && dlg.LastValidationForTest.ErrorRowCount == 3
                        && dlg.DeleteErrorButtonForTest.Enabled;

                    // Kiểm màu thật trên lưới (tô dòng lỗi từ theme, dòng hợp lệ không tô nền lỗi).
                    ThemeTokens t = ThemeManager.Current;
                    Color expectedErrBack = ProductQuickAddDialog.ErrorRowBackColor(t);
                    DataGridView g = dlg.PreviewGridForTest;
                    colorsOk = g.Rows.Count == 5
                        && g.Rows[0].DefaultCellStyle.BackColor == expectedErrBack
                        && g.Rows[1].DefaultCellStyle.BackColor == expectedErrBack
                        && g.Rows[3].DefaultCellStyle.BackColor == expectedErrBack
                        && g.Rows[0].Cells["colStatus"].Style.ForeColor == t.Danger
                        && g.Rows[2].DefaultCellStyle.BackColor != expectedErrBack
                        && g.Rows[4].DefaultCellStyle.BackColor != expectedErrBack;

                    // Bấm Xóa dữ liệu lỗi -> còn 2 dòng hợp lệ -> bấm Chấp nhận lưu được.
                    dlg.DeleteErrorButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool afterDel = g.Rows.Count == 2 && !dlg.LastValidationForTest.HasErrors && !dlg.DeleteErrorButtonForTest.Enabled;

                    dlg.AcceptButtonForTest.PerformClick();
                    Application.DoEvents();
                    TrackPqaSaved(fx, dlg.SaveResult);

                    int countAfterSave = BookingCount(db, "SELECT COUNT(*) FROM \"DMATHANG\"");
                    deleteThenSaveOk = afterDel && dlg.SaveResult != null && dlg.SaveResult.Ok
                        && dlg.SaveResult.SavedProductIds.Count == 2
                        && countAfterSave == countBefore + 2;

                    detail = "blocked=" + errorsBlockedOk + ", colors=" + colorsOk + ", save=" + deleteThenSaveOk
                        + ", cnt=" + countBefore + "->" + countAfterError + "->" + countAfterSave;
                }
                finally { dlg.Close(); }
            }

            Check("Thêm nhanh mặt hàng Excel (§3.3 tiêu chí 2): tên trống/trùng DB/trùng file (không phân biệt hoa/thường, giữ dấu) báo đúng chữ, tô màu lỗi thật từ theme, không ghi gì; xóa lỗi rồi lưu được",
                errorsBlockedOk && colorsOk && deleteThenSaveOk, PqaSingleLine(detail));
        }
    }
}
