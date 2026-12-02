using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        // ------------------------------------------------------------------ Tiêu chí 5 & 6 (§3.3 #5, #6) + quyền xem giá vốn

        private static void ProductQuickAddCriterion5And6Tests(string db, UserSession adminSession, ProductQuickAddFixture fx)
        {
            ProductQuickAddCriterion5PermissionTests(db, adminSession, fx);
            ProductQuickAddCostPricePermissionTests(db, adminSession, fx);
            ProductQuickAddCriterion6ValidationTests(db, adminSession, fx);
        }

        private static void ProductQuickAddCriterion5PermissionTests(string db, UserSession adminSession, ProductQuickAddFixture fx)
        {
            var catRepo = new CatalogRepository(db);
            string prodDescId = catRepo.FindIdByTable("DMATHANG");
            string roomDescId = catRepo.FindIdByTable("DBAN");

            // 1. Người chỉ có quyền Xem (không có quyền Thêm) trên Danh mục mặt hàng.
            var viewPerms = new FunctionPermissions(false);
            viewPerms.Add("9bcaf32e-e0c6-4b62-8ab4-65afb965bd2e", ProductText.FunctionName, RoleModes.View);
            var viewSession = new UserSession
            {
                UserId = "pqa_view",
                UserName = "pqa_view",
                DisplayName = "Chỉ xem MH",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = viewPerms
            };

            int openerCalls = 0;
            bool btnDisabled = false;
            bool menuDisabled = false;
            bool serviceBlocked = false;

            AppSession.Current = viewSession;
            try
            {
                using (var host = new Form { StartPosition = FormStartPosition.Manual, ShowInTaskbar = false, Location = new Point(-20000, -20000), Size = new Size(900, 600) })
                using (var view = new CatalogView(db, prodDescId, "Danh mục mặt hàng") { Dock = DockStyle.Fill })
                {
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();

                    view.ProductQuickAddOpenerForTest = dlg => { openerCalls++; return DialogResult.Cancel; };
                    btnDisabled = !view.ExcelAddButtonForTest.Enabled;

                    // Kiểm tra mục "Thêm nhanh (excel)" trên menu chuột phải cũng bị khóa.
                    ContextMenuStrip menu = view.ProductGridMenuForTest;
                    if (menu != null)
                    {
                        menu.Show(view, new Point(10, 10));
                        Application.DoEvents();
                        foreach (ToolStripItem item in menu.Items)
                        {
                            if (item.Text == "Thêm nhanh (excel)")
                                menuDisabled = !item.Enabled;
                        }
                        menu.Close();
                    }

                    view.ExcelAddButtonForTest.PerformClick();
                    view.OpenProductQuickAddExcel();
                    Application.DoEvents();
                    host.Close();
                }

                // Kiểm chặn ngay ở tầng Services.
                ProductQuickAddSaveResult svcRes = ProductQuickAddService.SaveValidatedBatch(
                    db, new ProductQuickAddValidationResult(), viewSession.UserId, new ProductSaveOptions(), false, 7);
                serviceBlocked = !svcRes.Ok && svcRes.ErrorMessage == ProductQuickAddText.NoPermission;
            }
            finally
            {
                AppSession.Current = adminSession;
            }

            // 2. Chế độ Danh mục bàn (DBAN): bấm _btnExcelAdd vẫn báo chưa hỗ trợ, không mở hộp mặt hàng.
            bool roomModeKept = false;
            int roomOpenerCalls = 0;
            if (!string.IsNullOrEmpty(roomDescId))
            {
                Msg.LastTextForTest = null;
                using (var host = new Form { StartPosition = FormStartPosition.Manual, ShowInTaskbar = false, Location = new Point(-20000, -20000), Size = new Size(900, 600) })
                using (var roomView = new CatalogView(db, roomDescId, "Danh mục bàn") { Dock = DockStyle.Fill })
                {
                    host.Controls.Add(roomView);
                    host.Show();
                    Application.DoEvents();
                    roomView.ProductQuickAddOpenerForTest = dlg => { roomOpenerCalls++; return DialogResult.Cancel; };
                    roomView.ExcelAddButtonForTest.PerformClick();
                    Application.DoEvents();
                    roomModeKept = roomOpenerCalls == 0
                        && Msg.LastTextForTest == "Chức năng chưa hỗ trợ trong phiên bản này.";
                    host.Close();
                }
            }

            Check("Thêm nhanh mặt hàng Excel (§3.3 tiêu chí 5): người không có quyền Thêm bị khóa nút/menu và không mở được; chế độ bàn giữ nguyên báo chưa hỗ trợ",
                btnDisabled && menuDisabled && openerCalls == 0 && serviceBlocked && roomModeKept,
                PqaSingleLine("btnOff=" + btnDisabled + ", menuOff=" + menuDisabled + ", calls=" + openerCalls + ", svc=" + serviceBlocked + ", room=" + roomModeKept));
        }

        private static void ProductQuickAddCostPricePermissionTests(string db, UserSession adminSession, ProductQuickAddFixture fx)
        {
            // Người có quyền Thêm mặt hàng nhưng KHÔNG có quyền "Xem giá nhập":
            // Giá nhập & Giá vốn không xuất hiện trong mẫu, ghép cột, lưới, thuộc tính chung, và không ghi vào DB.
            var addNoCostPerms = new FunctionPermissions(false);
            addNoCostPerms.Add("9bcaf32e-e0c6-4b62-8ab4-65afb965bd2e", ProductText.FunctionName, RoleModes.View | RoleModes.Add);
            var staffSession = new UserSession
            {
                UserId = "pqa_nocost",
                UserName = "pqa_nocost",
                DisplayName = "Thêm không xem giá vốn",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = addNoCostPerms
            };

            string tag = Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
            string tplAll = Path.Combine(Path.GetTempPath(), "kazuko-pqa-nocost-all-" + tag + ".xls");
            string tplVis = Path.Combine(Path.GetTempPath(), "kazuko-pqa-nocost-vis-" + tag + ".xls");
            fx.TempFiles.Add(tplAll);
            fx.TempFiles.Add(tplVis);

            string importWithCosts = CreatePqaTempExcel(fx, ".xlsx",
                new[] { "Tên mặt hàng", "Nhóm mặt hàng", "Đơn vị tính", "Giá bán", "Giá nhập", "Giá vốn", "Loại mặt hàng" },
                new[] { new object[] { "Món Ẩn Giá Vốn " + tag, fx.GroupName, fx.UnitName, 28000, 99999, 88888, fx.Type0Name } });

            bool ok = false;
            string detail = "";
            AppSession.Current = staffSession;
            try
            {
                using (var dlg = OpenOffscreenPqaDialog(staffSession, new[] { "Tên mặt hàng", "Giá bán", "Giá nhập", "Loại mặt hàng" }))
                {
                    try
                    {
                        dlg.ExportTemplateToFile(true, tplAll);
                        dlg.ExportTemplateToFile(false, tplVis);
                        QuoteExcelSheetData allSheet = QuoteExcelReader.ReadFirstSheet(tplAll);
                        QuoteExcelSheetData visSheet = QuoteExcelReader.ReadFirstSheet(tplVis);

                        bool tplClean = !allSheet.Headers.Contains("Giá nhập") && !allSheet.Headers.Contains("Giá vốn")
                            && !visSheet.Headers.Contains("Giá nhập") && !visSheet.Headers.Contains("Giá vốn")
                            && !dlg.HasCommonBuyPriceControlForTest;

                        dlg.LoadExcelFile(importWithCosts, false);
                        bool gridClean = !dlg.PreviewGridForTest.Columns.Contains("col_" + ProductExcelField.BuyPrice)
                            && !dlg.PreviewGridForTest.Columns.Contains("col_" + ProductExcelField.CostPrice)
                            && !dlg.CurrentColumnMapForTest.ContainsKey(ProductExcelField.BuyPrice)
                            && !dlg.CurrentColumnMapForTest.ContainsKey(ProductExcelField.CostPrice);

                        dlg.AcceptButtonForTest.PerformClick();
                        Application.DoEvents();
                        TrackPqaSaved(fx, dlg.SaveResult);

                        ProductRow saved = dlg.SaveResult != null && dlg.SaveResult.Ok && dlg.SaveResult.SavedProductIds.Count == 1
                            ? new ProductRepository(db).LoadProduct(dlg.SaveResult.SavedProductIds[0])
                            : null;
                        bool dbClean = saved != null && saved.SellPrice == 28000m && saved.BuyPrice == 0m && saved.CostPrice == 0m;

                        ok = tplClean && gridClean && dbClean;
                        detail = "tpl=" + tplClean + ", grid=" + gridClean + ", db=" + dbClean
                            + (saved == null ? "" : (", buy=" + saved.BuyPrice + ", cost=" + saved.CostPrice));
                    }
                    finally { dlg.Close(); }
                }
            }
            finally
            {
                AppSession.Current = adminSession;
            }

            Check("Thêm nhanh mặt hàng Excel (quyền xem giá vốn): không có quyền Xem giá nhập thì ẩn Giá nhập/Giá vốn khỏi mẫu, lưới, thuộc tính chung và không ghi vào DB",
                ok, PqaSingleLine(detail));
        }

        private static void ProductQuickAddCriterion6ValidationTests(string db, UserSession adminSession, ProductQuickAddFixture fx)
        {
            string tag = Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
            string badFile = CreatePqaTempExcel(fx, ".xlsx",
                new[] { "Tên mặt hàng", "Nhóm mặt hàng", "Đơn vị tính", "Giá bán", "Loại mặt hàng", "Đối tác ký gửi" },
                new[]
                {
                    new object[] { "Món Lỗi Chữ " + tag, fx.GroupName, fx.UnitName, "abc", fx.Type0Name, "" },
                    new object[] { "Món Thiếu Loại " + tag, fx.GroupName, fx.UnitName, 20000, "", "" },
                    new object[] { "Món Giá Âm " + tag, fx.GroupName, fx.UnitName, -5000, fx.Type0Name, "" },
                    new object[] { "Món Loại Lạ " + tag, fx.GroupName, fx.UnitName, 20000, "Loại Không Tồn Tại", "" },
                    new object[] { "Món Ký Gửi Lạ " + tag, fx.GroupName, fx.UnitName, 20000, fx.Type0Name, "Đối Tác Không Có" },
                    new object[] { "Món Hợp Lệ Kèm " + tag, fx.GroupName, fx.UnitName, 20000, fx.Type0Name, "" }
                });

            int prodBefore = BookingCount(db, "SELECT COUNT(*) FROM \"DMATHANG\"");
            bool ok = false;
            string detail = "";

            using (var dlg = OpenOffscreenPqaDialog(adminSession))
            {
                try
                {
                    dlg.LoadExcelFile(badFile, false);
                    dlg.AcceptButtonForTest.PerformClick();
                    Application.DoEvents();

                    int prodAfter = BookingCount(db, "SELECT COUNT(*) FROM \"DMATHANG\"");
                    string warn = dlg.LastWarningForTest ?? "";
                    Color errBack = ProductQuickAddDialog.ErrorRowBackColor(ThemeManager.Current);
                    DataGridView g = dlg.PreviewGridForTest;

                    ok = prodAfter == prodBefore
                        && dlg.SaveResult == null
                        && dlg.LastValidationForTest.ErrorRowCount == 5
                        && warn.IndexOf("abc", StringComparison.Ordinal) >= 0
                        && warn.IndexOf(ProductQuickAddText.TypeEmpty, StringComparison.Ordinal) >= 0
                        && warn.IndexOf("không được âm", StringComparison.Ordinal) >= 0
                        && warn.IndexOf("Loại Không Tồn Tại", StringComparison.Ordinal) >= 0
                        && warn.IndexOf("Đối Tác Không Có", StringComparison.Ordinal) >= 0
                        && g.Rows.Count == 6
                        && g.Rows[0].DefaultCellStyle.BackColor == errBack
                        && g.Rows[1].DefaultCellStyle.BackColor == errBack
                        && g.Rows[2].DefaultCellStyle.BackColor == errBack
                        && g.Rows[3].DefaultCellStyle.BackColor == errBack
                        && g.Rows[4].DefaultCellStyle.BackColor == errBack
                        && g.Rows[5].DefaultCellStyle.BackColor != errBack;

                    detail = "errRows=" + dlg.LastValidationForTest.ErrorRowCount + ", dbSame=" + (prodAfter == prodBefore);
                }
                finally { dlg.Close(); }
            }

            Check("Thêm nhanh mặt hàng Excel (§3.3 tiêu chí 6): giá 'abc', thiếu Loại mặt hàng, giá âm, loại/đối tác ký gửi không khớp bị báo lỗi, tô màu lỗi và không ghi dòng nào",
                ok, PqaSingleLine(detail));
        }

        // ------------------------------------------------------------------ Kiểm thử giữ dấu tiếng Việt, tắt 2 ĐVT và giới hạn popup lỗi

        private static void ProductQuickAddRound2Tests(
            string db,
            UserSession adminSession,
            ConfigRepository configRepo,
            ProductQuickAddFixture fx)
        {
            ProductQuickAddAccentRuleTests(db, adminSession, fx);
            ProductQuickAddTwoUnitsOffTests(db, adminSession, configRepo, fx);
            ProductQuickAddErrorCapTests(adminSession, fx);
        }

        private static void ProductQuickAddAccentRuleTests(string db, UserSession adminSession, ProductQuickAddFixture fx)
        {
            var prodRepo = new ProductRepository(db);
            var groupRepo = new ProductGroupRepository(db);

            string prodNoAccent = "Ca phe PQA " + fx.Tag;
            string prodDiffCase = fx.ExistingProdName.ToUpperInvariant();
            string groupNoAccent = "Nhom PQA " + fx.Tag;
            string groupDiffCase = fx.GroupName.ToUpperInvariant();

            // (b) IsNameTaken phân biệt dấu tiếng Việt, không phân biệt hoa/thường.
            bool prodAccentFree = !prodRepo.IsNameTaken(prodNoAccent, "");
            bool prodCaseTaken = prodRepo.IsNameTaken(prodDiffCase, "");
            bool grpAccentFree = !groupRepo.IsNameTaken(groupNoAccent, "");
            bool grpCaseTaken = groupRepo.IsNameTaken(groupDiffCase, "");

            Check("Kiểm trùng tên repo (ProductRepository & ProductGroupRepository): khác dấu tiếng Việt trả false, chỉ khác hoa/thường trả true",
                prodAccentFree && prodCaseTaken && grpAccentFree && grpCaseTaken,
                PqaSingleLine("prodNoAcc=" + prodAccentFree + ", prodCase=" + prodCaseTaken + ", grpNoAcc=" + grpAccentFree + ", grpCase=" + grpCaseTaken));

            // (a) Tên mặt hàng chỉ khác dấu so với DB vẫn lưu được; (c) Tên nhóm chỉ khác dấu so với DB được coi là nhóm mới.
            string file = CreatePqaTempExcel(fx, ".xlsx",
                new[] { "Tên mặt hàng", "Nhóm mặt hàng", "Đơn vị tính", "Giá bán", "Loại mặt hàng" },
                new[] { new object[] { prodNoAccent, groupNoAccent, fx.UnitName, 21000, fx.Type0Name } });

            bool confirmAsked = false;
            bool ok = false;
            string detail = "";

            using (var dlg = OpenOffscreenPqaDialog(adminSession))
            {
                try
                {
                    dlg.LoadExcelFile(file, false);
                    bool validatedOk = !dlg.LastValidationForTest.HasErrors
                        && dlg.LastValidationForTest.NewGroupNames.Count == 1
                        && dlg.LastValidationForTest.NewGroupNames[0] == groupNoAccent;

                    dlg.ConfirmCreateMissingOverrideForTest = msg =>
                    {
                        confirmAsked = !string.IsNullOrEmpty(msg)
                            && msg.IndexOf(groupNoAccent, StringComparison.Ordinal) >= 0;
                        return true;
                    };
                    dlg.AcceptButtonForTest.PerformClick();
                    Application.DoEvents();
                    TrackPqaSaved(fx, dlg.SaveResult);

                    ProductRow saved = dlg.SaveResult != null && dlg.SaveResult.Ok && dlg.SaveResult.SavedProductIds.Count == 1
                        ? prodRepo.LoadProduct(dlg.SaveResult.SavedProductIds[0])
                        : null;

                    ok = validatedOk && confirmAsked
                        && dlg.SaveResult != null && dlg.SaveResult.Ok
                        && dlg.SaveResult.CreatedGroupIds.Count == 1
                        && saved != null
                        && saved.Name == prodNoAccent
                        && saved.Id != fx.ExistingProdId
                        && saved.GroupId == dlg.SaveResult.CreatedGroupIds[0]
                        && saved.GroupId != fx.GroupId;
                    detail = "valid=" + validatedOk + ", confirm=" + confirmAsked
                        + ", newGrp=" + (dlg.SaveResult == null ? -1 : dlg.SaveResult.CreatedGroupIds.Count)
                        + ", diffGrp=" + (saved != null && saved.GroupId != fx.GroupId);
                }
                finally { dlg.Close(); }
            }

            Check("Thêm nhanh mặt hàng Excel (giữ dấu tiếng Việt): mặt hàng chỉ khác dấu lưu được riêng và nhóm chỉ khác dấu được tạo thành nhóm mới",
                ok, PqaSingleLine(detail));
        }

        private static void ProductQuickAddTwoUnitsOffTests(
            string db,
            UserSession adminSession,
            ConfigRepository configRepo,
            ProductQuickAddFixture fx)
        {
            string tag = Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
            string tplAll = Path.Combine(Path.GetTempPath(), "kazuko-pqa-no2u-all-" + tag + ".xls");
            string tplVis = Path.Combine(Path.GetTempPath(), "kazuko-pqa-no2u-vis-" + tag + ".xls");
            fx.TempFiles.Add(tplAll);
            fx.TempFiles.Add(tplVis);

            string importFile = CreatePqaTempExcel(fx, ".xlsx",
                new[] { "Tên mặt hàng", "Nhóm mặt hàng", "Đơn vị tính", "Đơn vị tính chẵn", "Quy đổi", "Giá bán", "Giá bán chẵn", "Loại mặt hàng" },
                new[] { new object[] { "Món Tắt 2 ĐVT " + tag, fx.GroupName, fx.UnitName, "ThungBoQua_" + tag, 24, 29000, 590000, fx.Type0Name } });

            bool ok = false;
            string detail = "";
            SavePqaConfig(configRepo, db, false, false, false, false);
            try
            {
                using (var dlg = OpenOffscreenPqaDialog(adminSession,
                    new[] { "Tên mặt hàng", "Đơn vị tính", "Đơn vị tính chẵn", "Quy đổi", "Giá bán", "Giá bán chẵn", "Loại mặt hàng" }))
                {
                    try
                    {
                        dlg.ExportTemplateToFile(true, tplAll);
                        dlg.ExportTemplateToFile(false, tplVis);
                        QuoteExcelSheetData allSheet = QuoteExcelReader.ReadFirstSheet(tplAll);
                        QuoteExcelSheetData visSheet = QuoteExcelReader.ReadFirstSheet(tplVis);

                        bool tplClean = !allSheet.Headers.Contains("Đơn vị tính chẵn")
                            && !allSheet.Headers.Contains("Quy đổi")
                            && !allSheet.Headers.Contains("Giá bán chẵn")
                            && !visSheet.Headers.Contains("Đơn vị tính chẵn")
                            && !visSheet.Headers.Contains("Quy đổi")
                            && !visSheet.Headers.Contains("Giá bán chẵn");

                        bool commonDisabled = !dlg.CommonBigUnitCheckForTest.Enabled
                            && !dlg.CommonQuyDoiCheckForTest.Enabled
                            && !dlg.CommonBigSellPriceCheckForTest.Enabled;

                        bool mapClean = true;
                        using (var mapDlg = new ProductExcelColumnMapDialog(allSheet.Headers, null, true, false, false))
                        {
                            for (int i = 0; i < mapDlg.GridForTest.Rows.Count; i++)
                            {
                                object tagObj = mapDlg.GridForTest.Rows[i].Tag;
                                if (tagObj is ProductExcelField)
                                {
                                    var f = (ProductExcelField)tagObj;
                                    if (f == ProductExcelField.BigUnitName || f == ProductExcelField.QuyDoi || f == ProductExcelField.BigSellPrice)
                                        mapClean = false;
                                }
                            }
                        }

                        dlg.LoadExcelFile(importFile, false);
                        bool gridClean = !dlg.PreviewGridForTest.Columns.Contains("col_" + ProductExcelField.BigUnitName)
                            && !dlg.PreviewGridForTest.Columns.Contains("col_" + ProductExcelField.QuyDoi)
                            && !dlg.PreviewGridForTest.Columns.Contains("col_" + ProductExcelField.BigSellPrice)
                            && dlg.LastValidationForTest.NewUnitNames.Count == 0;

                        dlg.AcceptButtonForTest.PerformClick();
                        Application.DoEvents();
                        TrackPqaSaved(fx, dlg.SaveResult);

                        ProductRow saved = dlg.SaveResult != null && dlg.SaveResult.Ok && dlg.SaveResult.SavedProductIds.Count == 1
                            ? new ProductRepository(db).LoadProduct(dlg.SaveResult.SavedProductIds[0])
                            : null;
                        bool dbClean = saved != null && saved.SellPrice == 29000m
                            && saved.BigUnitId == null && saved.QuyDoi == null && saved.BigSellPrice == null
                            && dlg.SaveResult.CreatedUnitIds.Count == 0;

                        ok = tplClean && commonDisabled && mapClean && gridClean && dbClean;
                        detail = "tpl=" + tplClean + ", commonOff=" + commonDisabled + ", map=" + mapClean + ", grid=" + gridClean + ", db=" + dbClean;
                    }
                    finally { dlg.Close(); }
                }
            }
            finally
            {
                SavePqaConfig(configRepo, db, false, false, false, true);
            }

            Check("Thêm nhanh mặt hàng Excel (tắt SuDung2DonViTinh): ẩn ĐVT chẵn/Quy đổi/Giá bán chẵn ở mẫu, ghép cột, lưới, khóa thuộc tính chung và ghi NULL xuống DB",
                ok, PqaSingleLine(detail));
        }

        private static void ProductQuickAddErrorCapTests(UserSession adminSession, ProductQuickAddFixture fx)
        {
            var rows = new object[18][];
            for (int i = 0; i < 18; i++)
                rows[i] = new object[] { "", fx.GroupName, fx.UnitName, 10000, fx.Type0Name };

            string file = CreatePqaTempExcel(fx, ".xlsx",
                new[] { "Tên mặt hàng", "Nhóm mặt hàng", "Đơn vị tính", "Giá bán", "Loại mặt hàng" },
                rows);

            bool ok = false;
            string detail = "";
            using (var dlg = OpenOffscreenPqaDialog(adminSession))
            {
                try
                {
                    dlg.LoadExcelFile(file, false);
                    dlg.AcceptButtonForTest.PerformClick();
                    Application.DoEvents();

                    string warn = dlg.LastWarningForTest ?? "";
                    string[] lines = warn.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
                    bool popupCapped = lines.Length == 16 && lines[15] == "... và 3 lỗi khác";
                    bool gridHasAll = dlg.PreviewGridForTest.Rows.Count == 18
                        && Convert.ToString(dlg.PreviewGridForTest.Rows[17].Cells["colStatus"].Value) == ProductQuickAddText.NameEmpty;

                    ok = dlg.SaveResult == null
                        && dlg.LastValidationForTest.ErrorRowCount == 18
                        && popupCapped && gridHasAll;
                    detail = "lines=" + lines.Length + ", last=" + (lines.Length > 0 ? lines[lines.Length - 1] : "") + ", gridRows=" + dlg.PreviewGridForTest.Rows.Count;
                }
                finally { dlg.Close(); }
            }

            Check("Thêm nhanh mặt hàng Excel (giới hạn popup lỗi): 18 dòng lỗi chỉ hiện 15 lỗi đầu + '... và 3 lỗi khác' trên popup, lưới vẫn đủ 18 dòng chi tiết",
                ok, PqaSingleLine(detail));
        }
    }
}
