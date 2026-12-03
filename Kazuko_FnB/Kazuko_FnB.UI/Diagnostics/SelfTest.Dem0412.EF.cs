using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Aspose.Cells;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest tiêu chí E1–E3 và F1–F3 của docs/specs/cap-nhat-nhanh-va-dinh-luong.md:
    /// E1: xuất file mẫu + import định lượng + kiểm giá nhập/giá vốn của mặt hàng & mặt hàng cha tính tay;
    /// E2: tệp có dòng lỗi (chọn Không giữ nguyên DB; chọn Có chỉ ghi dòng đúng);
    /// E3: lỗi ghi giữa chừng rollback toàn bộ;
    /// F1: chỉ gán cột Giá bán -> chỉ đổi GIABAN + USERMODIFIEDID/TIMEMODIFIED, giữ nguyên mọi cột khác;
    /// F2: ô trống giữ giá trị cũ, dòng lỗi chặn Chấp nhận, Xóa dữ liệu lỗi bỏ đúng dòng lỗi;
    /// F3: thiếu quyền sửa không mở được, thiếu quyền xem giá nhập không có Giá nhập/Giá vốn.
    /// </summary>
    public static partial class SelfTest
    {
        private static void Dem0412ImportVaCapNhatNhanhTests(string db)
        {
            string tag = Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
            string dbDir = Path.GetDirectoryName(Path.GetFullPath(db)) ?? ".";
            string tempRoot = Path.Combine(dbDir, "st-dem0412-ef-" + tag);

            try
            {
                Directory.CreateDirectory(tempRoot);
                Dem0412_TestE1_E2_E3_RecipeImport(db, tag, tempRoot);
                Dem0412_TestF1_F2_F3_QuickUpdate(db, tag, tempRoot);
                Dem0412_TestF4_F5_F6_QuickUpdate(db, tag, tempRoot);
            }
            catch (Exception ex)
            {
                Check("Đêm 04/12 E1–F3: ngoại lệ không mong đợi", false, SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                TryDeleteDirectoryRecursive(tempRoot);
            }
        }

        private static void Dem0412_TestE1_E2_E3_RecipeImport(string db, string tag, string tempRoot)
        {
            UserSession savedSession = AppSession.Current;
            var cfgRepo = new ConfigRepository(db);
            int oldUseCode = SystemConfig.GetInt("SuDungMaHang");

            string groupId = DbHelper.NewId();
            string unitId = DbHelper.NewId();
            string bigUnitId = DbHelper.NewId();
            string mat1Id = DbHelper.NewId();
            string mat2Id = DbHelper.NewId();
            string subProdId = DbHelper.NewId();
            string parentProdId = DbHelper.NewId();
            string parentRecId = DbHelper.NewId();
            string prodE2Id = DbHelper.NewId();
            string prodE3AId = DbHelper.NewId();
            string prodE3BId = DbHelper.NewId();

            string mat1Name = "NL1_E_" + tag;
            string mat2Name = "NL2_E_" + tag;
            string subProdName = "SUB_E1_" + tag;
            string parentProdName = "PARENT_E1_" + tag;
            string prodE2Name = "PROD_E2_" + tag;
            string prodE3AName = "PROD_E3A_" + tag;
            string prodE3BName = "PROD_E3B_" + tag;

            try
            {
                cfgRepo.Save(new[] { new ConfigChange { Name = "SuDungMaHang", DataType = 3, IntValue = 0 } }, "selftest");
                SystemConfig.Reload(db);

                var adminSession = new UserSession
                {
                    UserId = "selftest_ef", UserName = "selftest_ef", DisplayName = "Admin EF",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = adminSession;

                BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", groupId, "@N", "Nhom EF " + tag);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", unitId, "@N", "LyEF_" + tag);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", bigUnitId, "@N", "ThungEF_" + tag);

                // Mat1: loại '2', giá nhập 120000 / quy đổi 10 = 12000, giá vốn 11000.
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DDONVITINHCHANID, QUYDOI, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, @BU, 10, '2', 0, 120000, 11000, 30, 'selftest')",
                    "@I", mat1Id, "@C", "M1E" + tag, "@N", mat1Name, "@G", groupId, "@U", unitId, "@BU", bigUnitId);
                // Mat2: loại '0' (kiêm vật tư), giá nhập 8000 (không ĐVT chẵn), giá vốn 7500.
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, '0', 10000, 8000, 7500, 30, 'selftest')",
                    "@I", mat2Id, "@C", "M2E" + tag, "@N", mat2Name, "@G", groupId, "@U", unitId);
                // SubProd: ban đầu loại '0', chưa có định lượng.
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, '0', 40000, 1000, 1000, 30, 'selftest')",
                    "@I", subProdId, "@C", "SUBE" + tag, "@N", subProdName, "@G", groupId, "@U", unitId);
                // ParentProd: loại '1', chứa SubProd với SL = 3.
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, '1', 120000, 3000, 3000, 30, 'selftest')",
                    "@I", parentProdId, "@C", "PARE" + tag, "@N", parentProdName, "@G", groupId, "@U", unitId);
                BookingExec(db,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest', @T, @P, 3, @M)",
                    "@I", parentRecId, "@T", DbHelper.Now(), "@P", parentProdId, "@M", subProdId);
                // Các mặt hàng cho E2 và E3.
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, '0', 25000, 1000, 1000, 30, 'selftest')",
                    "@I", prodE2Id, "@C", "E2" + tag, "@N", prodE2Name, "@G", groupId, "@U", unitId);
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, '0', 25000, 1000, 1000, 30, 'selftest')",
                    "@I", prodE3AId, "@C", "E3A" + tag, "@N", prodE3AName, "@G", groupId, "@U", unitId);
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, '0', 25000, 1000, 1000, 30, 'selftest')",
                    "@I", prodE3BId, "@C", "E3B" + tag, "@N", prodE3BName, "@G", groupId, "@U", unitId);

                // ---- E1: xuất file mẫu -> điền dữ liệu -> import qua hộp thoại thật -> kiểm tra DB & giá tính tay.
                string e1Path = Path.Combine(tempRoot, "e1-template.xls");
                bool e1TemplateOk = false, e1PreviewGroupOk = false;
                using (var dlg = new RecipeImportChoiceDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    e1TemplateOk = dlg.ExportTemplateToPathForTest(e1Path);
                    XlsSheetSnapshot tplSnap = ReadFirstXlsSheet(e1Path);
                    e1TemplateOk = e1TemplateOk && tplSnap.ColCount == 3
                        && tplSnap.Rows[0][0].StringValue == "Tên hàng"
                        && tplSnap.Rows[0][1].StringValue == "Tên nguyên liệu"
                        && tplSnap.Rows[0][2].StringValue == "Số lượng";

                    // Ghi thêm 2 dòng vào đúng file mẫu vừa xuất: SubProd dùng Mat1 (2) + Mat2 (0.5).
                    var wb = new Workbook();
                    wb.Open(e1Path);
                    Cells cells = wb.Worksheets[0].Cells;
                    cells[1, 0].PutValue(subProdName); cells[1, 1].PutValue(mat1Name); cells[1, 2].PutValue(2.0);
                    cells[2, 0].PutValue(subProdName); cells[2, 1].PutValue(mat2Name); cells[2, 2].PutValue(0.5);
                    wb.Save(e1Path, FileFormatType.Excel97To2003);

                    dlg.LoadFileForTest(e1Path);
                    dlg.PreviewOpenerForTest = delegate (RecipeImportPreviewDialog pv)
                    {
                        ShowDialogOffscreen(pv);
                        pv.ConfirmSaveOverrideForTest = msg => msg == RecipeImportText.ConfirmSave;
                        // Tên mặt hàng chỉ hiện một lần ở dòng đầu của nhóm
                        e1PreviewGroupOk = pv.GridForTest.Rows.Count == 2
                            && Convert.ToString(pv.GridForTest.Rows[0].Cells["colProduct"].Value) == subProdName
                            && Convert.ToString(pv.GridForTest.Rows[1].Cells["colProduct"].Value) == "";
                        pv.AcceptButtonForTest.PerformClick();
                        return pv.DialogResult;
                    };
                    dlg.ContinueButtonForTest.PerformClick();
                }

                // Kiểm tra DB sau E1: SubProd: buy = 2*(120000/10) + 0.5*8000 = 28000, cost = 2*11000 + 0.5*7500 = 25750.
                // ParentProd (3 * SubProd): buy = 84000, cost = 77250.
                ProductRepository prodRepo = new ProductRepository(db);
                ProductRow subBack = prodRepo.LoadProduct(subProdId);
                ProductRow parBack = prodRepo.LoadProduct(parentProdId);
                List<RecipeLine> subLines = prodRepo.LoadRecipeLines(subProdId);
                bool e1DbOk = subBack != null && parBack != null
                    && subBack.EffectiveTypeId == ProductTypeIds.Brew
                    && subLines.Count == 2
                    && subBack.BuyPrice == 28000m && subBack.CostPrice == 25750m
                    && parBack.BuyPrice == 84000m && parBack.CostPrice == 77250m;
                Check("E1 Import định lượng: xuất mẫu + nhập lại đúng định lượng + tính đúng giá nhập/vốn của mặt hàng (28000/25750) và mặt hàng cha (84000/77250)",
                    e1TemplateOk && e1PreviewGroupOk && e1DbOk,
                    SingleLine("tpl=" + e1TemplateOk + ", grp=" + e1PreviewGroupOk + ", sub=" + (subBack == null ? "null" : subBack.BuyPrice + "/" + subBack.CostPrice)
                        + ", par=" + (parBack == null ? "null" : parBack.BuyPrice + "/" + parBack.CostPrice)));

                // ---- E2: tệp có 1 dòng đúng + 3 dòng lỗi (SL chữ, không tồn tại, nguyên liệu sai loại '1').
                string e2Path = Path.Combine(tempRoot, "e2-errors.xls");
                WriteRawXls(e2Path, new[] { "Tên hàng", "Tên nguyên liệu", "Số lượng" }, new[]
                {
                    new object[] { prodE2Name, mat1Name, 1.5 },
                    new object[] { prodE2Name, mat2Name, "abc" },
                    new object[] { prodE2Name, "KHONG_CO_" + tag, 1.0 },
                    new object[] { prodE2Name, parentProdName, 1.0 }
                });

                bool e2NoPreview = true;
                int e2CountAfterNo = -1;
                using (var dlgNo = new RecipeImportChoiceDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlgNo);
                    dlgNo.LoadFileForTest(e2Path);
                    dlgNo.ConfirmSkipErrorsOverrideForTest = msg => false;
                    dlgNo.PreviewOpenerForTest = pv => { e2NoPreview = false; return DialogResult.Cancel; };
                    dlgNo.ContinueButtonForTest.PerformClick();
                    e2CountAfterNo = BookingCount(db, "SELECT COUNT(*) FROM DDINHLUONG WHERE DMATHANGID = @P", "@P", prodE2Id);
                }

                int e2PreviewRows = -1;
                using (var dlgYes = new RecipeImportChoiceDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlgYes);
                    dlgYes.LoadFileForTest(e2Path);
                    dlgYes.ConfirmSkipErrorsOverrideForTest = msg => true;
                    dlgYes.PreviewOpenerForTest = delegate (RecipeImportPreviewDialog pv)
                    {
                        ShowDialogOffscreen(pv);
                        e2PreviewRows = pv.GridForTest.Rows.Count;
                        pv.ConfirmSaveOverrideForTest = msg => true;
                        pv.AcceptButtonForTest.PerformClick();
                        return pv.DialogResult;
                    };
                    dlgYes.ContinueButtonForTest.PerformClick();
                }
                List<RecipeLine> e2Lines = prodRepo.LoadRecipeLines(prodE2Id);
                Check("E2 Import định lượng tệp có lỗi: chọn Không giữ nguyên DB; chọn Có bỏ dòng lỗi và chỉ ghi dòng đúng (SL 1.5)",
                    e2NoPreview && e2CountAfterNo == 0 && e2PreviewRows == 1 && e2Lines.Count == 1 && e2Lines[0].Quantity == 1.5m,
                    SingleLine("noPrev=" + e2NoPreview + ", afterNo=" + e2CountAfterNo + ", prevRows=" + e2PreviewRows + ", dbLines=" + e2Lines.Count));

                // ---- E3: lỗi ghi giữa chừng sau mặt hàng đầu -> rollback cả 2 mặt hàng.
                string e3Path = Path.Combine(tempRoot, "e3-rollback.xls");
                WriteRawXls(e3Path, new[] { "Tên hàng", "Tên nguyên liệu", "Số lượng" }, new[]
                {
                    new object[] { prodE3AName, mat1Name, 1.0 },
                    new object[] { prodE3BName, mat2Name, 2.0 }
                });

                bool e3SaveFailed = false;
                using (var dlgE3 = new RecipeImportChoiceDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlgE3);
                    dlgE3.LoadFileForTest(e3Path);
                    dlgE3.PreviewOpenerForTest = delegate (RecipeImportPreviewDialog pv)
                    {
                        ShowDialogOffscreen(pv);
                        pv.FaultAfterProductIndexForTest = 0;
                        pv.ConfirmSaveOverrideForTest = msg => true;
                        pv.AcceptButtonForTest.PerformClick();
                        e3SaveFailed = pv.SaveResult != null && !pv.SaveResult.Ok;
                        return DialogResult.Cancel;
                    };
                    dlgE3.ContinueButtonForTest.PerformClick();
                }
                ProductRow e3aBack = prodRepo.LoadProduct(prodE3AId);
                ProductRow e3bBack = prodRepo.LoadProduct(prodE3BId);
                int e3LinesTotal = BookingCount(db, "SELECT COUNT(*) FROM DDINHLUONG WHERE DMATHANGID IN (@A, @B)", "@A", prodE3AId, "@B", prodE3BId);
                Check("E3 Import định lượng lỗi ghi giữa chừng: rollback toàn bộ, không mặt hàng nào đổi loại/giá/định lượng",
                    e3SaveFailed && e3LinesTotal == 0
                    && e3aBack != null && e3aBack.EffectiveTypeId == ProductTypeIds.Dual && e3aBack.BuyPrice == 1000m
                    && e3bBack != null && e3bBack.EffectiveTypeId == ProductTypeIds.Dual && e3bBack.BuyPrice == 1000m,
                    SingleLine("fail=" + e3SaveFailed + ", lines=" + e3LinesTotal + ", aType=" + (e3aBack == null ? "" : e3aBack.EffectiveTypeId)));
            }
            finally
            {
                AppSession.Current = savedSession;
                cfgRepo.Save(new[] { new ConfigChange { Name = "SuDungMaHang", DataType = 3, IntValue = oldUseCode } }, "selftest");
                SystemConfig.Reload(db);

                BookingExec(db, "DELETE FROM DDINHLUONG WHERE DMATHANGID IN (@A, @B, @C, @D, @E)",
                    "@A", parentProdId, "@B", subProdId, "@C", prodE2Id, "@D", prodE3AId, "@E", prodE3BId);
                BookingExec(db, "DELETE FROM DMATHANG WHERE ID IN (@A, @B, @C, @D, @E, @F, @G)",
                    "@A", parentProdId, "@B", subProdId, "@C", prodE2Id, "@D", prodE3AId, "@E", prodE3BId, "@F", mat1Id, "@G", mat2Id);
                BookingExec(db, "DELETE FROM DDONVITINH WHERE ID IN (@A, @B)", "@A", unitId, "@B", bigUnitId);
                BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", groupId);
            }
        }

        private static void WriteRawXls(string path, string[] headers, object[][] rows)
        {
            var wb = new Workbook();
            Cells cells = wb.Worksheets[0].Cells;
            for (int c = 0; c < headers.Length; c++)
                cells[0, c].PutValue(headers[c]);
            for (int r = 0; r < rows.Length; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    object v = rows[r][c];
                    if (v is double) cells[r + 1, c].PutValue((double)v);
                    else if (v is int) cells[r + 1, c].PutValue((int)v);
                    else cells[r + 1, c].PutValue(Convert.ToString(v, CultureInfo.InvariantCulture) ?? "");
                }
            }
            wb.Save(path, FileFormatType.Excel97To2003);
        }

        private static Dictionary<string, object> ReadFullProductRowSnapshot(string db, string productId)
        {
            return DbHelper.Read(db, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null, "SELECT * FROM DMATHANG WHERE ID = @I", "@I", productId);
                var snap = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                if (dt.Rows.Count == 0)
                    return snap;
                DataRow r = dt.Rows[0];
                foreach (DataColumn col in dt.Columns)
                    snap[col.ColumnName] = r[col];
                return snap;
            });
        }

        private static bool DbValuesEqual(object a, object b)
        {
            bool aNull = a == null || a is DBNull;
            bool bNull = b == null || b is DBNull;
            if (aNull && bNull)
                return true;
            if (aNull || bNull)
                return false;
            if (a is byte[] && b is byte[])
                return Equal((byte[])a, (byte[])b);
            return Equals(a, b);
        }
    }
}
