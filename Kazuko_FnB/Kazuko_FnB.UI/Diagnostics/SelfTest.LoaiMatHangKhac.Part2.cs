using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng "Ô Khác trong hộp mặt hàng + danh mục Loại mặt hàng" (Phần 2):
    /// TC5: Danh mục Loại mặt hàng (thêm GUID + 3 cờ, trùng tên bị chặn, xóa vào thùng rác -> khôi phục,
    /// xóa vĩnh viễn loại đang có mặt hàng dùng bị chặn, Giá trị mặc định lưu STABLEDESC.DEFAULTID).
    /// TC6: Cập nhật nhanh mặt hàng (đổi mặt hàng có định lượng sang Combo qua được; không định lượng / có NVL bị lỗi dòng).
    /// </summary>
    public static partial class SelfTest
    {
        private static void LoaiMatHangKhac_Test5_CatalogCrudTrashAndDefault(string db, UserSession admin, string tag)
        {
            var repo = new ProductTypeRepository(db);
            string origDefaultId = repo.LoadDefaultId();
            string createdId = null;
            string groupId = DbHelper.NewId();
            string unitId = DbHelper.NewId();
            string linkedProductId = DbHelper.NewId();
            string typeName = "Loại Mới ST5 " + tag;
            try
            {
                // (a) Hộp thêm mới: 3 ô tick mặc định trống; lưu tạo GUID và ghi đúng 3 cờ 30/0.
                bool defaultsUnchecked = false;
                bool titleAddOk = false;
                using (var dlg = new ProductTypeEditDialog(admin, null))
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        titleAddOk = dlg.HeaderDisplayTitleForTest == "LOẠI MẶT HÀNG - THÊM MỚI";
                        defaultsUnchecked = !dlg.CanSellCheckForTest.Checked
                            && !dlg.HasStockCheckForTest.Checked
                            && !dlg.HasRecipeCheckForTest.Checked;
                        dlg.NameBoxForTest.Text = typeName;
                        dlg.CanSellCheckForTest.Checked = true;
                        dlg.HasStockCheckForTest.Checked = false;
                        dlg.HasRecipeCheckForTest.Checked = true;
                        dlg.SaveButtonForTest.PerformClick();
                        createdId = dlg.SavedId;
                    }
                    finally { dlg.Close(); }
                }

                Guid parsedGuid;
                ProductTypeRow loaded = createdId == null ? null : repo.Load(createdId);
                bool addSavedOk = !string.IsNullOrEmpty(createdId) && Guid.TryParse(createdId, out parsedGuid)
                    && loaded != null && loaded.Name == typeName
                    && loaded.CanSell && !loaded.HasStock && loaded.HasRecipe;

                // (b) Trùng tên (không phân biệt hoa/thường) bị chặn đúng câu báo.
                bool dupBlocked = false;
                using (var dlgDup = new ProductTypeEditDialog(admin, null))
                {
                    ShowDialogOffscreen(dlgDup);
                    try
                    {
                        Msg.LastTextForTest = null;
                        dlgDup.NameBoxForTest.Text = typeName.ToUpperInvariant();
                        dlgDup.SaveButtonForTest.PerformClick();
                        dupBlocked = dlgDup.SavedId == null
                            && Msg.LastTextForTest == ProductTypeText.NameDuplicate(typeName.ToUpperInvariant());
                    }
                    finally { dlgDup.Close(); }
                }

                // (c) Mở sửa loại có sẵn Combo ('4'): hiện đúng tiêu đề SỬA và 3 cờ.
                ProductTypeRow comboRow = repo.Load(ProductTypeIds.Combo);
                bool editBuiltInOk = false;
                if (comboRow != null)
                {
                    using (var dlgEdit = new ProductTypeEditDialog(admin, comboRow))
                    {
                        ShowDialogOffscreen(dlgEdit);
                        try
                        {
                            editBuiltInOk = dlgEdit.HeaderDisplayTitleForTest == "LOẠI MẶT HÀNG - SỬA"
                                && dlgEdit.NameBoxForTest.Text == comboRow.Name
                                && dlgEdit.CanSellCheckForTest.Checked == comboRow.CanSell
                                && dlgEdit.HasStockCheckForTest.Checked == comboRow.HasStock
                                && dlgEdit.HasRecipeCheckForTest.Checked == comboRow.HasRecipe;
                        }
                        finally { dlgEdit.Close(); }
                    }
                }

                // (d) Giá trị mặc định lưu đúng STABLEDESC.DEFAULTID của bảng DLOAIMATHANG.
                bool defaultSavedOk = false;
                bool moveTrashUiOk = false;
                bool restoreOk = false;
                using (var host = MakeOffscreenHost())
                {
                    var view = new ProductTypeCatalogView(admin) { Dock = DockStyle.Fill, SuppressPopupForTest = true };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        SelectDefaultComboAndCommit(view.DefaultComboForTest, createdId);
                        string dbDefault = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                            "SELECT DEFAULTID FROM STABLEDESC WHERE ID = @I", "@I", ProductTypeText.StableDescId)));
                        defaultSavedOk = string.Equals(dbDefault, createdId, StringComparison.Ordinal);

                        // Chọn dòng vừa tạo trên lưới rồi bấm Xóa (vào thùng rác).
                        foreach (DataGridViewRow r in view.GridForTest.Rows)
                        {
                            if (string.Equals(r.Tag as string, createdId, StringComparison.Ordinal))
                            {
                                view.GridForTest.CurrentCell = r.Cells[1];
                                break;
                            }
                        }
                        view.RemoveButtonForTest.PerformClick();
                        Application.DoEvents();
                        int? stTrash = ReadRowStatus(db, ProductTypeText.TableName, createdId);
                        bool inTrashDlg = false;
                        using (RecycleBinDialog trashDlg = view.CreateTrashDialogForTest())
                        {
                            ShowDialogOffscreen(trashDlg);
                            try
                            {
                                foreach (DataGridViewRow r in trashDlg.GridForTest.Rows)
                                    if (string.Equals(r.Tag as string, createdId, StringComparison.Ordinal))
                                        inTrashDlg = true;
                            }
                            finally { trashDlg.Close(); }
                        }
                        moveTrashUiOk = stTrash == RecycleBin.RecycledStatus && inTrashDlg
                            && !repo.LoadAll().Exists(x => x.Id == createdId);

                        string restErr = repo.Restore(createdId, admin.UserId);
                        restoreOk = restErr == null
                            && ReadRowStatus(db, ProductTypeText.TableName, createdId) == RecycleBin.ActiveStatus
                            && repo.LoadAll().Exists(x => x.Id == createdId);
                    }
                    finally { host.Close(); }
                }

                // (e) Xóa vĩnh viễn loại đang có mặt hàng dùng bị chặn; gỡ mặt hàng thì xóa vĩnh viễn được.
                BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", groupId, "@N", "Nhóm LMK5 " + tag);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", unitId, "@N", "LyLMK5_" + tag);
                BookingExec(db, "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) VALUES (@I, @C, @N, @G, @U, @T, 10000, 5000, 5000, 30, 'selftest')",
                    "@I", linkedProductId, "@C", "LK5" + tag, "@N", "MH_DungLoai_" + tag, "@G", groupId, "@U", unitId, "@T", createdId);

                repo.MoveToRecycle(createdId, admin.UserId, null);
                string blockedErr = repo.DeletePermanently(createdId, null);
                bool permDeleteBlocked = blockedErr == ProductTypeText.Blocked(typeName, 1)
                    && repo.Load(createdId) != null;

                BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", linkedProductId);
                string permOkErr = repo.DeletePermanently(createdId, null);
                bool permDeleteOk = permOkErr == null && repo.Load(createdId) == null;
                if (permDeleteOk)
                    createdId = null;

                Check("Loại mặt hàng Khác [TC5]: thêm mới GUID+3 cờ, chặn trùng tên, xóa thùng rác/khôi phục, chặn xóa vĩnh viễn khi đang dùng, lưu STABLEDESC.DEFAULTID",
                    titleAddOk && defaultsUnchecked && addSavedOk && dupBlocked && editBuiltInOk
                    && defaultSavedOk && moveTrashUiOk && restoreOk && permDeleteBlocked && permDeleteOk,
                    SingleLine("add=" + addSavedOk + ", def0=" + defaultsUnchecked + ", dup=" + dupBlocked
                        + ", edit4=" + editBuiltInOk + ", defId=" + defaultSavedOk + ", trash=" + moveTrashUiOk
                        + ", rest=" + restoreOk + ", blk=" + permDeleteBlocked + ", del=" + permDeleteOk));
            }
            finally
            {
                repo.SaveDefaultId(origDefaultId);
                BookingExec(db, "DELETE FROM TLUUVET WHERE USERCREATEDID = @U", "@U", admin.UserId);
                BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", linkedProductId);
                if (!string.IsNullOrEmpty(createdId))
                    BookingExec(db, "DELETE FROM DLOAIMATHANG WHERE ID = @I", "@I", createdId);
                BookingExec(db, "DELETE FROM DDONVITINH WHERE ID = @I", "@I", unitId);
                BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", groupId);
            }
        }

        private static void LoaiMatHangKhac_Test6_QuickUpdateCombo(string db, UserSession admin, string tag)
        {
            var prodRepo = new ProductRepository(db);
            string tempDir = Path.Combine(Path.GetTempPath(), "kazuko-st-lmk-" + tag);
            string groupId = DbHelper.NewId();
            string unitId = DbHelper.NewId();
            string dualMatId = DbHelper.NewId();
            string rawMatId = DbHelper.NewId();
            string prodWithRecId = DbHelper.NewId();
            string prodNoRecId = DbHelper.NewId();
            string prodWithRawId = DbHelper.NewId();
            string rec1Id = DbHelper.NewId();
            string rec2Id = DbHelper.NewId();
            string prodWithRecName = "QU_CoDL_" + tag;
            string prodNoRecName = "QU_KhongDL_" + tag;
            string prodWithRawName = "QU_CoNVL_" + tag;
            try
            {
                Directory.CreateDirectory(tempDir);
                BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", groupId, "@N", "Nhóm LMK6 " + tag);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", unitId, "@N", "LyLMK6_" + tag);
                BookingExec(db, "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) VALUES (@I, @C, @N, @G, @U, '0', 30000, 10000, 10000, 30, 'selftest')",
                    "@I", dualMatId, "@C", "DM6" + tag, "@N", "DualMat6_" + tag, "@G", groupId, "@U", unitId);
                BookingExec(db, "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) VALUES (@I, @C, @N, @G, @U, '2', 0, 5000, 5000, 30, 'selftest')",
                    "@I", rawMatId, "@C", "RM6" + tag, "@N", "RawMat6_" + tag, "@G", groupId, "@U", unitId);

                BookingExec(db, "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) VALUES (@I, @C, @N, @G, @U, '1', 60000, 10000, 10000, 30, 'selftest')",
                    "@I", prodWithRecId, "@C", "PR6" + tag, "@N", prodWithRecName, "@G", groupId, "@U", unitId);
                BookingExec(db, "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest', @T, @P, 1, @M)",
                    "@I", rec1Id, "@T", DbHelper.Now(), "@P", prodWithRecId, "@M", dualMatId);

                BookingExec(db, "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) VALUES (@I, @C, @N, @G, @U, '0', 40000, 10000, 10000, 30, 'selftest')",
                    "@I", prodNoRecId, "@C", "PN6" + tag, "@N", prodNoRecName, "@G", groupId, "@U", unitId);

                BookingExec(db, "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) VALUES (@I, @C, @N, @G, @U, '1', 50000, 5000, 5000, 30, 'selftest')",
                    "@I", prodWithRawId, "@C", "PW6" + tag, "@N", prodWithRawName, "@G", groupId, "@U", unitId);
                BookingExec(db, "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest', @T, @P, 1, @M)",
                    "@I", rec2Id, "@T", DbHelper.Now(), "@P", prodWithRawId, "@M", rawMatId);

                ProductTypeInfo comboInfo = prodRepo.LoadTypes().Find(t => t.Id == ProductTypeIds.Combo);
                string comboName = comboInfo == null ? "Combo" : comboInfo.Name;

                // 1. Thuộc tính chung Loại mặt hàng chọn được Combo; đổi mặt hàng có định lượng hợp lệ sang Combo QUA ĐƯỢC và ghi vào DB.
                string okFile = Path.Combine(tempDir, "qu-combo-ok.xls");
                WriteRawXls(okFile, new[] { "Tên mặt hàng", "Loại mặt hàng" }, new[]
                {
                    new object[] { prodWithRecName, comboName }
                });
                string nameOnlyFile = Path.Combine(tempDir, "qu-combo-common.xls");
                WriteRawXls(nameOnlyFile, new[] { "Tên mặt hàng" }, new[]
                {
                    new object[] { prodWithRecName }
                });
                bool comboPassAndSaved = false;
                bool commonComboHasCombo = false;
                using (var dlg = new ProductQuickUpdateDialog(admin) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        dlg.LoadExcelForTest(nameOnlyFile, null);
                        dlg.SetCommonPropertyForTest(ProductQuickUpdateField.Type, true, ProductTypeIds.Combo);
                        commonComboHasCombo = !dlg.LastValidationForTest.HasErrors
                            && dlg.LastValidationForTest.Rows.Count == 1
                            && dlg.LastValidationForTest.Rows[0].ResolvedChanges.ContainsKey(ProductQuickUpdateField.Type)
                            && string.Equals(Convert.ToString(dlg.LastValidationForTest.Rows[0].ResolvedChanges[ProductQuickUpdateField.Type]), ProductTypeIds.Combo, StringComparison.Ordinal);
                        dlg.SetCommonPropertyForTest(ProductQuickUpdateField.Type, false, null);

                        dlg.LoadExcelForTest(okFile, null);
                        bool valid = !dlg.LastValidationForTest.HasErrors && dlg.AcceptButtonForTest.Enabled;
                        dlg.ConfirmSaveOverrideForTest = msg => true;
                        dlg.AcceptButtonForTest.PerformClick();
                        ProductRow back = prodRepo.LoadProduct(prodWithRecId);
                        comboPassAndSaved = valid && back != null && back.TypeId == ProductTypeIds.Combo;
                    }
                    finally { dlg.Close(); }
                }

                // 2. Không có định lượng -> đổi sang Combo bị lỗi dòng RecipeRequired.
                string noRecFile = Path.Combine(tempDir, "qu-combo-norec.xls");
                WriteRawXls(noRecFile, new[] { "Tên mặt hàng", "Loại mặt hàng" }, new[]
                {
                    new object[] { prodNoRecName, comboName }
                });
                bool noRecBlocked = false;
                using (var dlg = new ProductQuickUpdateDialog(admin) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        dlg.LoadExcelForTest(noRecFile, null);
                        string errText = dlg.LastValidationForTest.Rows.Count > 0 ? dlg.LastValidationForTest.Rows[0].ErrorText : "";
                        noRecBlocked = dlg.LastValidationForTest.HasErrors
                            && !dlg.AcceptButtonForTest.Enabled
                            && errText.IndexOf(ProductText.RecipeRequired, StringComparison.Ordinal) >= 0;
                    }
                    finally { dlg.Close(); }
                }

                // 3. Có định lượng chứa NVL -> đổi sang Combo bị lỗi dòng ComboNoMaterial.
                string rawFile = Path.Combine(tempDir, "qu-combo-raw.xls");
                WriteRawXls(rawFile, new[] { "Tên mặt hàng", "Loại mặt hàng" }, new[]
                {
                    new object[] { prodWithRawName, comboName }
                });
                bool rawBlocked = false;
                using (var dlg = new ProductQuickUpdateDialog(admin) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        dlg.LoadExcelForTest(rawFile, null);
                        string errText = dlg.LastValidationForTest.Rows.Count > 0 ? dlg.LastValidationForTest.Rows[0].ErrorText : "";
                        rawBlocked = dlg.LastValidationForTest.HasErrors
                            && !dlg.AcceptButtonForTest.Enabled
                            && errText.IndexOf(ProductText.ComboNoMaterial, StringComparison.Ordinal) >= 0;
                    }
                    finally { dlg.Close(); }
                }

                Check("Loại mặt hàng Khác [TC6]: Cập nhật nhanh đổi mặt hàng có định lượng sang Combo qua được; không định lượng / chứa NVL bị lỗi dòng",
                    commonComboHasCombo && comboPassAndSaved && noRecBlocked && rawBlocked,
                    SingleLine("common=" + commonComboHasCombo + ", pass=" + comboPassAndSaved
                        + ", noRecBlk=" + noRecBlocked + ", rawBlk=" + rawBlocked));
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
                BookingExec(db, "DELETE FROM TLUUVET WHERE USERCREATEDID = @U", "@U", admin.UserId);
                BookingExec(db, "DELETE FROM DDINHLUONG WHERE ID IN (@A, @B)", "@A", rec1Id, "@B", rec2Id);
                BookingExec(db, "DELETE FROM DMATHANG WHERE ID IN (@A, @B, @C, @D, @E)",
                    "@A", prodWithRecId, "@B", prodNoRecId, "@C", prodWithRawId, "@D", dualMatId, "@E", rawMatId);
                BookingExec(db, "DELETE FROM DDONVITINH WHERE ID = @I", "@I", unitId);
                BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", groupId);
            }
        }
    }
}
