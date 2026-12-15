using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng "Ô Khác trong hộp mặt hàng + danh mục Loại mặt hàng" (docs/specs/loai-mat-hang-khac.md §4):
    /// Phần 1: hộp mặt hàng (5 radio, ẩn/hiện ô Khác, lưu Combo/Combo mở/Khác+trống, CODINHLUONG loại tự thêm,
    /// chân Thêm/Tải/Danh mục, bố cục 100%/125% DPI và 5 bảng màu).
    /// Phần 2 (<c>SelfTest.LoaiMatHangKhac.Part2.cs</c>): danh mục Loại mặt hàng (CRUD/trùng/thùng rác/mặc định) và Cập nhật nhanh.
    /// </summary>
    public static partial class SelfTest
    {
        private static void LoaiMatHangKhacTests(string db)
        {
            UserSession savedSession = AppSession.Current;
            ThemeTokens savedTheme = ThemeManager.Current;
            var admin = CreateReportB0AdminSession(db);
            AppSession.Current = admin;
            string tag = DbHelper.NewId().Substring(0, 8);
            try
            {
                LoaiMatHangKhac_Test1_ProductDialogRadiosAndCombo(db, admin, tag);
                LoaiMatHangKhac_Test2_SaveComboAndBlankAndCustomFlag(db, admin, tag);
                LoaiMatHangKhac_Test3_FooterAddReloadAndCatalog(db, admin, tag);
                LoaiMatHangKhac_Test4_LayoutAndFiveThemes(admin);
                LoaiMatHangKhac_Test5_CatalogCrudTrashAndDefault(db, admin, tag);
                LoaiMatHangKhac_Test6_QuickUpdateCombo(db, admin, tag);
            }
            finally
            {
                AppSession.Current = savedSession;
                if (savedTheme != null && !ReferenceEquals(ThemeManager.Current, savedTheme))
                    ThemeManager.Apply(savedTheme);
            }
        }

        private static void LoaiMatHangKhac_Test1_ProductDialogRadiosAndCombo(string db, UserSession admin, string tag)
        {
            var typeRepo = new ProductTypeRepository(db);
            string customTypeId = null;
            try
            {
                string err;
                customTypeId = typeRepo.Save(new ProductTypeRow { Name = "Loại tự thêm ST1 " + tag, CanSell = true }, "selftest", out err, null);
                using (var dlg = new ProductEditDialog(admin, null, null, null) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        bool hasFiveRadios = dlg.BrewRadioForTest != null && dlg.DualRadioForTest != null
                            && dlg.MaterialRadioForTest != null && dlg.OpenRadioForTest != null
                            && dlg.OtherRadioForTest != null && dlg.OtherRadioForTest.Text == "Khác";
                        bool hiddenByDefault = dlg.DualRadioForTest.Checked && !dlg.OtherRadioForTest.Checked
                            && !dlg.OtherTypeComboForTest.Visible;

                        dlg.OtherRadioForTest.Checked = true;
                        Application.DoEvents();
                        bool shownOnOther = dlg.OtherTypeComboForTest.Visible;

                        ComboBox.ObjectCollection items = dlg.OtherTypeComboForTest.Items;
                        bool firstBlank = items.Count > 0 && ((LookupItem)items[0]).Id == "" && ((LookupItem)items[0]).Name == "";
                        bool has4To7 = HasLookupId(items, "4") && HasLookupId(items, "5")
                            && HasLookupId(items, "6") && HasLookupId(items, "7");
                        bool hasCustom = !string.IsNullOrEmpty(customTypeId) && HasLookupId(items, customTypeId);
                        bool no0To3 = !HasLookupId(items, "0") && !HasLookupId(items, "1")
                            && !HasLookupId(items, "2") && !HasLookupId(items, "3");

                        dlg.OpenRadioForTest.Checked = true;
                        Application.DoEvents();
                        bool hiddenAgain = !dlg.OtherTypeComboForTest.Visible;

                        Check("Loại mặt hàng Khác [TC1]: hộp mặt hàng đủ 5 radio, tick Khác hiện ô (trống + 4..7 + tự thêm, không 0..3), bỏ tick ẩn ô",
                            hasFiveRadios && hiddenByDefault && shownOnOther && firstBlank && has4To7 && hasCustom && no0To3 && hiddenAgain,
                            SingleLine("5r=" + hasFiveRadios + ", defHide=" + hiddenByDefault + ", show=" + shownOnOther
                                + ", blank=" + firstBlank + ", 4..7=" + has4To7 + ", cust=" + hasCustom
                                + ", no0..3=" + no0To3 + ", hideAgain=" + hiddenAgain));
                    }
                    finally { dlg.Close(); }
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(customTypeId))
                    BookingExec(db, "DELETE FROM DLOAIMATHANG WHERE ID = @I", "@I", customTypeId);
            }
        }

        private static void LoaiMatHangKhac_Test2_SaveComboAndBlankAndCustomFlag(string db, UserSession admin, string tag)
        {
            var prodRepo = new ProductRepository(db);
            var typeRepo = new ProductTypeRepository(db);
            string groupId = DbHelper.NewId();
            string unitId = DbHelper.NewId();
            string dualItemId = DbHelper.NewId();
            string rawMatId = DbHelper.NewId();
            string customRecTypeId = null;
            string customNoRecTypeId = null;
            string comboId = null;
            string comboOpenId = null;
            string blankTypeProdId = null;
            try
            {
                BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", groupId, "@N", "Nhóm LMK2 " + tag);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", unitId, "@N", "LyLMK2_" + tag);
                BookingExec(db, "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) VALUES (@I, @C, @N, @G, @U, '0', 25000, 10000, 10000, 30, 'selftest')",
                    "@I", dualItemId, "@C", "DL2" + tag, "@N", "MonKiemVT_" + tag, "@G", groupId, "@U", unitId);
                BookingExec(db, "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) VALUES (@I, @C, @N, @G, @U, '2', 0, 5000, 5000, 30, 'selftest')",
                    "@I", rawMatId, "@C", "NV2" + tag, "@N", "NguyenLieu_" + tag, "@G", groupId, "@U", unitId);

                string err;
                customRecTypeId = typeRepo.Save(new ProductTypeRow { Name = "CustomRec_" + tag, CanSell = true, HasRecipe = true }, "selftest", out err, null);
                customNoRecTypeId = typeRepo.Save(new ProductTypeRow { Name = "CustomNoRec_" + tag, CanSell = true, HasRecipe = false }, "selftest", out err, null);

                // (a) Combo qua hộp thật: thiếu định lượng chặn; chứa NVL chặn; chứa mặt hàng loại 0 lưu được; mở lại chọn đúng Khác + Combo.
                bool blockedNoRecipe = false;
                bool blockedRawMat = false;
                bool savedComboOk = false;
                using (var dlg = new ProductEditDialog(admin, null, groupId, null) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        dlg.CodeBoxForTest.Text = "CMB" + tag;
                        dlg.NameBoxForTest.Text = "ComboTest_" + tag;
                        dlg.UnitComboForTest.SelectId(unitId);
                        dlg.OtherRadioForTest.Checked = true;
                        dlg.OtherTypeComboForTest.SelectId(ProductTypeIds.Combo);
                        Application.DoEvents();

                        Msg.LastTextForTest = null;
                        dlg.SaveButtonForTest.PerformClick();
                        blockedNoRecipe = dlg.SavedId == null && Msg.LastTextForTest == ProductText.RecipeRequired;

                        dlg.TabsForTest.SelectedTab = dlg.RecipeTabForTest;
                        Application.DoEvents();
                        dlg.AddRecipeLineButtonForTest.PerformClick();
                        dlg.RecipeGridForTest.Rows[0].Cells["colMat"].Value = rawMatId;
                        dlg.RecipeGridForTest.Rows[0].Cells["colQty"].Value = 1m;
                        dlg.RecipeGridForTest.EndEdit();
                        Application.DoEvents();
                        Msg.LastTextForTest = null;
                        dlg.SaveButtonForTest.PerformClick();
                        blockedRawMat = dlg.SavedId == null && Msg.LastTextForTest == ProductText.ComboNoMaterial;

                        dlg.TabsForTest.SelectedTab = dlg.RecipeTabForTest;
                        Application.DoEvents();
                        dlg.RecipeGridForTest.Rows[0].Cells["colMat"].Value = dualItemId;
                        dlg.RecipeGridForTest.EndEdit();
                        Application.DoEvents();
                        dlg.SaveButtonForTest.PerformClick();
                        comboId = dlg.SavedId;
                        savedComboOk = !string.IsNullOrEmpty(comboId);
                    }
                    finally { dlg.Close(); }
                }

                bool reopenComboOk = false;
                if (comboId != null)
                {
                    ProductRow back = prodRepo.LoadProduct(comboId);
                    using (var dlgReopen = new ProductEditDialog(admin, comboId, null, null) { SuppressPopup = true })
                    {
                        ShowDialogOffscreen(dlgReopen);
                        try
                        {
                            reopenComboOk = back != null && back.TypeId == ProductTypeIds.Combo
                                && dlgReopen.OtherRadioForTest.Checked
                                && dlgReopen.OtherTypeComboForTest.Visible
                                && dlgReopen.OtherTypeComboForTest.SelectedId == ProductTypeIds.Combo;
                        }
                        finally { dlgReopen.Close(); }
                    }
                }

                // (b) Combo mở qua hộp thật: cảnh báo ProductText.ComboOpen nhưng vẫn lưu được.
                bool comboOpenWarnAndSaved = false;
                using (var dlg = new ProductEditDialog(admin, null, groupId, null) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        dlg.CodeBoxForTest.Text = "CBO" + tag;
                        dlg.NameBoxForTest.Text = "ComboOpenTest_" + tag;
                        dlg.UnitComboForTest.SelectId(unitId);
                        dlg.OtherRadioForTest.Checked = true;
                        dlg.OtherTypeComboForTest.SelectId(ProductTypeIds.ComboOpen);
                        dlg.TabsForTest.SelectedTab = dlg.RecipeTabForTest;
                        Application.DoEvents();
                        dlg.AddRecipeLineButtonForTest.PerformClick();
                        dlg.RecipeGridForTest.Rows[0].Cells["colMat"].Value = dualItemId;
                        dlg.RecipeGridForTest.Rows[0].Cells["colQty"].Value = 1m;
                        dlg.RecipeGridForTest.EndEdit();
                        Application.DoEvents();

                        Msg.LastTextForTest = null;
                        dlg.SaveButtonForTest.PerformClick();
                        comboOpenId = dlg.SavedId;
                        ProductRow back = comboOpenId == null ? null : prodRepo.LoadProduct(comboOpenId);
                        comboOpenWarnAndSaved = Msg.LastTextForTest == ProductText.ComboOpen
                            && !string.IsNullOrEmpty(comboOpenId)
                            && back != null && back.TypeId == ProductTypeIds.ComboOpen;
                    }
                    finally { dlg.Close(); }
                }

                Check("Loại mặt hàng Khác [TC2]: Combo chặn thiếu định lượng & NVL, lưu được khi hợp lệ, mở lại tick Khác+Combo; Combo mở cảnh báo vẫn lưu",
                    blockedNoRecipe && blockedRawMat && savedComboOk && reopenComboOk && comboOpenWarnAndSaved,
                    SingleLine("noRec=" + blockedNoRecipe + ", noNVL=" + blockedRawMat + ", saved=" + savedComboOk
                        + ", reopen=" + reopenComboOk + ", open=" + comboOpenWarnAndSaved));

                // (c) Khác + ô trống: lưu được, DB ghi '', lưới cột Loại trống (TypeName == null), mở lại coi như '0'.
                bool blankSavedOk = false;
                using (var dlg = new ProductEditDialog(admin, null, groupId, null) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        dlg.CodeBoxForTest.Text = "KTR" + tag;
                        dlg.NameBoxForTest.Text = "KhacTrongTest_" + tag;
                        dlg.UnitComboForTest.SelectId(unitId);
                        dlg.OtherRadioForTest.Checked = true;
                        dlg.OtherTypeComboForTest.SelectedIndex = 0;
                        Application.DoEvents();
                        dlg.SaveButtonForTest.PerformClick();
                        blankTypeProdId = dlg.SavedId;
                    }
                    finally { dlg.Close(); }
                }
                if (blankTypeProdId != null)
                {
                    object rawDbVal = DbHelper.Read(db, conn => DbHelper.Scalar(conn, null,
                        "SELECT DLOAIMATHANGID FROM DMATHANG WHERE ID = @I", "@I", blankTypeProdId));
                    ProductRow gridRow = prodRepo.LoadProducts().Find(p => p.Id == blankTypeProdId);
                    bool reopenAsDual = false;
                    using (var dlgBlankReopen = new ProductEditDialog(admin, blankTypeProdId, null, null) { SuppressPopup = true })
                    {
                        ShowDialogOffscreen(dlgBlankReopen);
                        try
                        {
                            reopenAsDual = dlgBlankReopen.DualRadioForTest.Checked
                                && !dlgBlankReopen.OtherRadioForTest.Checked
                                && !dlgBlankReopen.OtherTypeComboForTest.Visible;
                        }
                        finally { dlgBlankReopen.Close(); }
                    }
                    blankSavedOk = rawDbVal is string && ((string)rawDbVal) == ""
                        && gridRow != null && string.IsNullOrEmpty(gridRow.TypeName) && reopenAsDual;
                }

                // (d) Luật tự chuyển sang pha chế đọc cờ CODINHLUONG của loại tự thêm.
                bool customFlagOk = false;
                using (var dlg = new ProductEditDialog(admin, null, groupId, null) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        dlg.OtherRadioForTest.Checked = true;
                        dlg.OtherTypeComboForTest.SelectId(customRecTypeId);
                        dlg.TabsForTest.SelectedTab = dlg.RecipeTabForTest;
                        Application.DoEvents();
                        dlg.AddRecipeLineButtonForTest.PerformClick();
                        dlg.TabsForTest.SelectedTab = dlg.InfoTabForTest;
                        Application.DoEvents();
                        bool keptCustomRec = dlg.OtherRadioForTest.Checked
                            && dlg.OtherTypeComboForTest.Visible
                            && dlg.OtherTypeComboForTest.SelectedId == customRecTypeId;

                        dlg.OtherRadioForTest.Checked = true;
                        dlg.OtherTypeComboForTest.SelectId(customNoRecTypeId);
                        dlg.TabsForTest.SelectedTab = dlg.RecipeTabForTest;
                        Application.DoEvents();
                        dlg.AddRecipeLineButtonForTest.PerformClick();
                        dlg.TabsForTest.SelectedTab = dlg.InfoTabForTest;
                        Application.DoEvents();
                        bool switchedToBrew = dlg.BrewRadioForTest.Checked
                            && !dlg.OtherRadioForTest.Checked
                            && !dlg.OtherTypeComboForTest.Visible;
                        customFlagOk = keptCustomRec && switchedToBrew;
                    }
                    finally { dlg.Close(); }
                }

                Check("Loại mặt hàng Khác [TC3]: Khác+trống lưu được DB='', cột Loại trống, mở lại coi như '0'; luật tự chuyển pha chế đọc CODINHLUONG loại tự thêm",
                    blankSavedOk && customFlagOk,
                    SingleLine("blank=" + blankSavedOk + ", customFlag=" + customFlagOk));
            }
            finally
            {
                foreach (string pid in new[] { comboId, comboOpenId, blankTypeProdId, dualItemId, rawMatId })
                {
                    if (string.IsNullOrEmpty(pid))
                        continue;
                    BookingExec(db, "DELETE FROM DDINHLUONG WHERE DMATHANGID = @P", "@P", pid);
                    BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", pid);
                }
                if (!string.IsNullOrEmpty(customRecTypeId))
                    BookingExec(db, "DELETE FROM DLOAIMATHANG WHERE ID = @I", "@I", customRecTypeId);
                if (!string.IsNullOrEmpty(customNoRecTypeId))
                    BookingExec(db, "DELETE FROM DLOAIMATHANG WHERE ID = @I", "@I", customNoRecTypeId);
                BookingExec(db, "DELETE FROM DDONVITINH WHERE ID = @I", "@I", unitId);
                BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", groupId);
            }
        }

        private static void LoaiMatHangKhac_Test3_FooterAddReloadAndCatalog(string db, UserSession admin, string tag)
        {
            var typeRepo = new ProductTypeRepository(db);
            string addedByFooterId = null;
            string addedDirectId = null;
            try
            {
                bool footerAddOk = false;
                bool footerReloadOk = false;
                bool linkPermsOk = false;
                using (var dlg = new ProductEditDialog(admin, null, null, null) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        dlg.OtherRadioForTest.Checked = true;
                        Application.DoEvents();
                        LookupCombo combo = dlg.OtherTypeComboForTest;
                        LookupCatalogLink link = combo.CatalogLink;
                        linkPermsOk = link != null && link.CatalogKey == ProductTypeText.TableName
                            && link.LoadItems != null && link.OpenAdd != null && link.OpenCatalog != null
                            && link.ResolveCanAdd() && link.ResolveCanView();

                        // Giả lập bấm nút Thêm trên chân popup: tạo loại mới thật trong DB và trả về ID mới.
                        link.OpenAdd = delegate
                        {
                            string err;
                            addedByFooterId = typeRepo.Save(
                                new ProductTypeRow { Name = "Loại chân Thêm " + tag, CanSell = true }, "selftest", out err, null);
                            return addedByFooterId;
                        };
                        combo.OpenPopup();
                        Application.DoEvents();
                        combo.PopupForTest.AddButtonForTest.PerformClick();
                        Application.DoEvents();
                        footerAddOk = !string.IsNullOrEmpty(addedByFooterId)
                            && combo.SelectedId == addedByFooterId
                            && HasLookupId(combo.Items, addedByFooterId);

                        // Thêm trực tiếp vào DB rồi bấm Tải trên chân popup → nạp thêm mục mới, giữ chọn mục hiện tại.
                        string err2;
                        addedDirectId = typeRepo.Save(
                            new ProductTypeRow { Name = "Loại chân Tải " + tag, HasStock = true }, "selftest", out err2, null);
                        combo.OpenPopup();
                        Application.DoEvents();
                        combo.PopupForTest.ReloadButtonForTest.PerformClick();
                        Application.DoEvents();
                        footerReloadOk = !string.IsNullOrEmpty(addedDirectId)
                            && HasLookupId(combo.Items, addedDirectId)
                            && combo.SelectedId == addedByFooterId;
                        combo.ClosePopup();
                    }
                    finally { dlg.Close(); }
                }

                // Danh mục mở hộp "Loại mặt hàng" đủ 8 loại có sẵn + icon, đúng tiêu đề & mô tả.
                bool catalogHostOk = false;
                string hostDetail = "";
                using (var host = new CatalogHostDialog(
                    new ProductTypeCatalogView(admin),
                    ProductTypeText.CatalogTitle,
                    delegate (ThemeTokens t) { },
                    null,
                    ProductTypeText.CatalogSubtitle))
                {
                    ShowDialogOffscreen(host);
                    try
                    {
                        var view = host.ContentViewForTest as ProductTypeCatalogView;
                        bool hasAll8 = view != null && view.GridForTest.Rows.Count >= 8;
                        if (hasAll8)
                        {
                            for (int i = 0; i <= 7; i++)
                            {
                                bool found = false;
                                string targetId = i.ToString();
                                foreach (DataGridViewRow r in view.GridForTest.Rows)
                                    if (string.Equals(r.Tag as string, targetId, StringComparison.Ordinal))
                                    {
                                        found = true;
                                        break;
                                    }
                                if (!found)
                                    hasAll8 = false;
                            }
                        }
                        bool hasIconCol = view != null && view.GridForTest.Columns["colImage"] is DataGridViewImageColumn;
                        bool titleOk = host.HeaderDisplayTitleForTest == "LOẠI MẶT HÀNG"
                            && host.SubtitleDisplayForTest == ProductTypeText.CatalogSubtitle;
                        catalogHostOk = hasAll8 && hasIconCol && titleOk;
                        hostDetail = "rows=" + (view == null ? 0 : view.GridForTest.Rows.Count)
                            + ", iconCol=" + hasIconCol + ", title=" + host.HeaderDisplayTitleForTest;
                    }
                    finally { host.Close(); }
                }

                Check("Loại mặt hàng Khác [TC4]: chân Thêm tự chọn loại mới, Tải nạp lại giữ chọn, Danh mục mở hộp Loại mặt hàng đủ 8 loại + icon",
                    linkPermsOk && footerAddOk && footerReloadOk && catalogHostOk,
                    SingleLine("link=" + linkPermsOk + ", add=" + footerAddOk + ", reload=" + footerReloadOk + ", " + hostDetail));
            }
            finally
            {
                if (!string.IsNullOrEmpty(addedByFooterId))
                    BookingExec(db, "DELETE FROM DLOAIMATHANG WHERE ID = @I", "@I", addedByFooterId);
                if (!string.IsNullOrEmpty(addedDirectId))
                    BookingExec(db, "DELETE FROM DLOAIMATHANG WHERE ID = @I", "@I", addedDirectId);
            }
        }

        private static void LoaiMatHangKhac_Test4_LayoutAndFiveThemes(UserSession admin)
        {
            using (var dlg = new ProductEditDialog(admin, null, null, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    dlg.OtherRadioForTest.Checked = true;
                    Application.DoEvents();

                    RadioButton rOther = dlg.OtherRadioForTest;
                    LookupCombo cmb = dlg.OtherTypeComboForTest;
                    TabPage tab = dlg.InfoTabForTest;

                    bool insideTab = rOther.Left >= 0 && rOther.Top >= 0
                        && rOther.Bottom <= tab.ClientSize.Height
                        && cmb.Right <= tab.ClientSize.Width
                        && cmb.Bottom <= tab.ClientSize.Height;
                    bool sideBySide = cmb.Left >= rOther.Right && Math.Abs(cmb.Top - rOther.Top) <= 4;
                    bool noOverlap = !rOther.Bounds.IntersectsWith(dlg.MaterialRadioForTest.Bounds)
                        && !rOther.Bounds.IntersectsWith(dlg.OpenRadioForTest.Bounds)
                        && !cmb.Bounds.IntersectsWith(dlg.OpenRadioForTest.Bounds)
                        && !cmb.Bounds.IntersectsWith(dlg.GroupComboForTest.Bounds);
                    int textW = TextRenderer.MeasureText(rOther.Text, rOther.Font).Width;
                    bool noClip = rOther.Width >= textW + 18;
                    bool heightOk = dlg.Height <= 728;

                    var themes = new List<ThemeTokens>(BuiltInThemes.All());
                    bool fiveThemesOk = themes.Count >= 5;
                    foreach (ThemeTokens theme in themes)
                    {
                        ThemeManager.Apply(theme);
                        Application.DoEvents();
                        if (cmb.ForeColor != theme.Text || cmb.BackColor != theme.Surface || rOther.ForeColor != theme.Text)
                            fiveThemesOk = false;
                    }

                    Check("Loại mặt hàng Khác [TC7]: bố cục hộp mặt hàng không vỡ ở DPI hiện tại, không chồng, không cắt chữ, đạt 5 bảng màu",
                        insideTab && sideBySide && noOverlap && noClip && heightOk && fiveThemesOk,
                        SingleLine("inTab=" + insideTab + ", side=" + sideBySide + ", noOvl=" + noOverlap
                            + ", noClip=" + noClip + ", h=" + dlg.Height + ", themes=" + fiveThemesOk
                            + ", tabH=" + tab.ClientSize.Height + ", cmbBot=" + cmb.Bottom));
                }
                finally { dlg.Close(); }
            }
        }

        private static bool HasLookupId(ComboBox.ObjectCollection items, string id)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i] as LookupItem;
                if (item != null && string.Equals(item.Id, id, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }
    }
}
