using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>Selftest tiêu chí F1–F3 cho chức năng Cập nhật nhanh mặt hàng từ Excel.</summary>
    public static partial class SelfTest
    {
        private static void Dem0412_TestF1_F2_F3_QuickUpdate(string db, string tag, string tempRoot)
        {
            UserSession savedSession = AppSession.Current;
            string groupId = DbHelper.NewId();
            string unitId = DbHelper.NewId();
            string bigUnitId = DbHelper.NewId();
            string prodF1Id = DbHelper.NewId();
            string prodF2AId = DbHelper.NewId();
            string prodF2BId = DbHelper.NewId();

            string prodF1Name = "PROD_F1_" + tag;
            string prodF2AName = "PROD_F2A_" + tag;
            string prodF2BName = "PROD_F2B_" + tag;

            try
            {
                var adminSession = new UserSession
                {
                    UserId = "selftest_f", UserName = "selftest_f", DisplayName = "Admin F",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = adminSession;

                BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", groupId, "@N", "Nhom F " + tag);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", unitId, "@N", "LyF_" + tag);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", bigUnitId, "@N", "ThungF_" + tag);

                DateTime createdAt = new DateTime(2025, 1, 10, 8, 0, 0);
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, TENTIENGANH, NOTE, GIANHAP, GIAVON, GIABAN, GIABAN2, GIABAN3, GIABAN4, " +
                    "TONTOITHIEU, TONTOIDA, BAOHANH, MASANCO, HOAHONG, DDONVITINHCHANID, GIABANCHAN, DNHOMMATHANGID, DDONVITINHID, " +
                    "QUYDOI, THEOCAN, DLOAIMATHANGID, TAMKHOA, GIATHEOTHOIGIA, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @C, @N, 'EngF1', 'GhiChuGocF1', 15000, 14000, 50000, 52000, 53000, 54000, " +
                    "5, 50, '12T', '893001', 1500, @BU, 480000, @G, @U, 12, 0, '0', 0, 30, 30, 'creator_f1', @TC)",
                    "@I", prodF1Id, "@C", "F1" + tag, "@N", prodF1Name, "@BU", bigUnitId, "@G", groupId, "@U", unitId, "@TC", createdAt);

                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, NOTE, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, 'OldNoteA', @G, @U, '0', 33000, 10000, 9000, 30, 'selftest')",
                    "@I", prodF2AId, "@C", "F2A" + tag, "@N", prodF2AName, "@G", groupId, "@U", unitId);
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, NOTE, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, 'OldNoteB', @G, @U, '0', 44000, 12000, 11000, 30, 'selftest')",
                    "@I", prodF2BId, "@C", "F2B" + tag, "@N", prodF2BName, "@G", groupId, "@U", unitId);

                // ---- F1: chỉ gán cột Giá bán -> đối chiếu MỌI cột của DMATHANG trước và sau.
                Dictionary<string, object> beforeRow = ReadFullProductRowSnapshot(db, prodF1Id);
                string f1Path = Path.Combine(tempRoot, "f1-price.xls");
                WriteRawXls(f1Path, new[] { "Tên mặt hàng", "Giá bán" }, new[]
                {
                    new object[] { prodF1Name, 99000 }
                });

                bool f1CommonOff = false;
                bool f1ConfirmOk = false;
                using (var dlg = new ProductQuickUpdateDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    f1CommonOff = !dlg.AnyCommonFieldCheckedForTest();
                    var map = new Dictionary<ProductQuickUpdateField, int>
                    {
                        { ProductQuickUpdateField.Name, 0 },
                        { ProductQuickUpdateField.SellPrice, 1 }
                    };
                    dlg.LoadExcelForTest(f1Path, map);
                    dlg.ConfirmSaveOverrideForTest = delegate (string msg)
                    {
                        f1ConfirmOk = msg.IndexOf("1 mặt hàng", StringComparison.Ordinal) >= 0
                            && msg.IndexOf("Giá bán", StringComparison.Ordinal) >= 0;
                        return true;
                    };
                    dlg.AcceptButtonForTest.PerformClick();
                }

                Dictionary<string, object> afterRow = ReadFullProductRowSnapshot(db, prodF1Id);
                var diffCols = new List<string>();
                foreach (KeyValuePair<string, object> kv in beforeRow)
                {
                    object afterVal;
                    afterRow.TryGetValue(kv.Key, out afterVal);
                    if (!DbValuesEqual(kv.Value, afterVal))
                        diffCols.Add(kv.Key);
                }
                bool f1OnlyExpectedDiff = diffCols.Count == 3
                    && diffCols.Contains("GIABAN")
                    && diffCols.Contains("USERMODIFIEDID")
                    && diffCols.Contains("TIMEMODIFIED")
                    && Convert.ToDecimal(afterRow["GIABAN"], CultureInfo.InvariantCulture) == 99000m
                    && Convert.ToString(afterRow["USERMODIFIEDID"], CultureInfo.InvariantCulture) == "selftest_f";
                Check("F1 Cập nhật nhanh: chỉ gán Giá bán -> thuộc tính chung mặc định tắt, chỉ GIABAN và USERMODIFIEDID/TIMEMODIFIED đổi, mọi cột khác giữ nguyên",
                    f1CommonOff && f1ConfirmOk && f1OnlyExpectedDiff,
                    SingleLine("commonOff=" + f1CommonOff + ", confirm=" + f1ConfirmOk + ", diffs=" + string.Join(",", diffCols.ToArray())));

                // ---- F2: ô trống giữ giá trị cũ; dòng lỗi chặn Chấp nhận; Xóa dữ liệu lỗi bỏ đúng dòng lỗi.
                string f2Path = Path.Combine(tempRoot, "f2-empty-err.xls");
                WriteRawXls(f2Path, new[] { "Tên mặt hàng", "Giá bán", "Ghi chú" }, new[]
                {
                    new object[] { prodF2AName, "", "NewNoteA_" + tag },
                    new object[] { "KHONG_TON_TAI_" + tag, 50000, "Err1" },
                    new object[] { prodF2BName, -100, "Err2" }
                });

                bool f2BlockedWithErrors = false;
                bool f2AfterRemoveErrorsOk = false;
                using (var dlg = new ProductQuickUpdateDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    dlg.LoadExcelForTest(f2Path, null);
                    f2BlockedWithErrors = dlg.LastValidationForTest.ErrorRowCount == 2 && !dlg.AcceptButtonForTest.Enabled;
                    dlg.RemoveErrorsButtonForTest.PerformClick();
                    f2AfterRemoveErrorsOk = dlg.GridForTest.Rows.Count == 1
                        && dlg.LastValidationForTest.ErrorRowCount == 0
                        && dlg.AcceptButtonForTest.Enabled;
                    dlg.ConfirmSaveOverrideForTest = msg => true;
                    dlg.AcceptButtonForTest.PerformClick();
                }

                var prodRepo = new ProductRepository(db);
                ProductRow f2aBack = prodRepo.LoadProduct(prodF2AId);
                ProductRow f2bBack = prodRepo.LoadProduct(prodF2BId);
                bool f2DbOk = f2aBack != null && f2bBack != null
                    && f2aBack.SellPrice == 33000m
                    && f2aBack.Note == "NewNoteA_" + tag
                    && f2bBack.SellPrice == 44000m && f2bBack.Note == "OldNoteB";
                Check("F2 Cập nhật nhanh: ô trống giữ giá trị cũ (33000), dòng lỗi chặn Chấp nhận, Xóa dữ liệu lỗi bỏ đúng 2 dòng lỗi và lưu dòng hợp lệ",
                    f2BlockedWithErrors && f2AfterRemoveErrorsOk && f2DbOk,
                    SingleLine("blocked=" + f2BlockedWithErrors + ", afterDel=" + f2AfterRemoveErrorsOk
                        + ", f2a=" + (f2aBack == null ? "null" : f2aBack.SellPrice + "/" + f2aBack.Note)));

                // ---- F3: thiếu quyền sửa -> không mở được; thiếu quyền xem giá nhập -> không có Giá nhập, Giá vốn.
                var permsViewOnly = new FunctionPermissions(false);
                permsViewOnly.Add("f_prod", ProductText.FunctionName, RoleModes.View);
                var viewOnlySession = new UserSession
                {
                    UserId = "staff_ro_f3", UserName = "staff_ro_f3", DisplayName = "NV Chỉ Xem",
                    IsAdmin = false, DatabasePath = db, Permissions = permsViewOnly
                };
                AppSession.Current = viewOnlySession;

                string prodDescId = new CatalogRepository(db).FindIdByTable("DMATHANG");
                bool f3BlockedNoEdit = false;
                using (var hostForm = new Form
                {
                    StartPosition = FormStartPosition.Manual,
                    ShowInTaskbar = false,
                    Location = new Point(-20000, -20000),
                    ClientSize = new Size(900, 600)
                })
                {
                    var view = new CatalogView(db, prodDescId, ProductText.FunctionName) { Dock = DockStyle.Fill };
                    hostForm.Controls.Add(view);
                    hostForm.Show();
                    Application.DoEvents();
                    try
                    {
                        bool openedQuickUpdate = false;
                        bool openedRecipeImport = false;
                        view.ProductQuickUpdateOpenerForTest = d => { openedQuickUpdate = true; return DialogResult.Cancel; };
                        view.RecipeImportOpenerForTest = d => { openedRecipeImport = true; return DialogResult.Cancel; };
                        view.OpenProductQuickUpdateExcel();
                        view.OpenRecipeImportExcel();

                        view.ProductGridMenuForTest.Show(view, new Point(10, 10));
                        Application.DoEvents();
                        ToolStripMenuItem miQuickUpd = FindMenuItem(view.ProductGridMenuForTest, "Cập nhật nhanh (excel)");
                        bool menuDisabled = miQuickUpd != null && !miQuickUpd.Enabled;
                        bool importBtnDisabled = !view.ExcelImportButtonForTest.Enabled;
                        view.ProductGridMenuForTest.Close();

                        f3BlockedNoEdit = !openedQuickUpdate && !openedRecipeImport && menuDisabled && importBtnDisabled
                            && !ProductQuickUpdateService.CanEdit(viewOnlySession)
                            && !RecipeImportService.CanImport(viewOnlySession);
                    }
                    finally { hostForm.Close(); }
                }

                var permsEditNoPrice = new FunctionPermissions(false);
                permsEditNoPrice.Add("f_prod", ProductText.FunctionName, RoleModes.View | RoleModes.Edit);
                var editNoPriceSession = new UserSession
                {
                    UserId = "staff_ed_f3", UserName = "staff_ed_f3", DisplayName = "NV Sửa Không Giá",
                    IsAdmin = false, DatabasePath = db, Permissions = permsEditNoPrice
                };
                AppSession.Current = editNoPriceSession;
                bool f3HidePriceFields = false;
                using (var dlgNoPrice = new ProductQuickUpdateDialog(editNoPriceSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlgNoPrice);
                    List<ProductQuickUpdateField> commonFields = dlgNoPrice.AvailableCommonFieldsForTest();
                    List<ProductQuickUpdateFieldSpec> schemaFields = ProductQuickUpdateSchema.GetAllFields(false);
                    f3HidePriceFields = !commonFields.Contains(ProductQuickUpdateField.BuyPrice)
                        && !commonFields.Contains(ProductQuickUpdateField.CostPrice)
                        && !schemaFields.Exists(x => x.Field == ProductQuickUpdateField.BuyPrice || x.Field == ProductQuickUpdateField.CostPrice);
                }

                Check("F3 Phân quyền: thiếu quyền sửa không mở được Cập nhật nhanh & Import định lượng; thiếu quyền Xem giá nhập không có Giá nhập & Giá vốn",
                    f3BlockedNoEdit && f3HidePriceFields,
                    SingleLine("noEdit=" + f3BlockedNoEdit + ", hidePrice=" + f3HidePriceFields));
            }
            finally
            {
                AppSession.Current = savedSession;
                BookingExec(db, "DELETE FROM TLUUVET WHERE USERCREATEDID = 'selftest_f'");
                BookingExec(db, "DELETE FROM DMATHANG WHERE ID IN (@A, @B, @C)", "@A", prodF1Id, "@B", prodF2AId, "@C", prodF2BId);
                BookingExec(db, "DELETE FROM DDONVITINH WHERE ID IN (@A, @B)", "@A", unitId, "@B", bigUnitId);
                BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", groupId);
            }
        }
    }
}
