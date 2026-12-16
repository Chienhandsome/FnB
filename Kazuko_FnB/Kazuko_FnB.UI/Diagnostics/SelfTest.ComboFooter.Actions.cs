using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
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
    /// Selftest Đợt A — Combobox tra cứu thanh chân Thêm / Tải / Danh mục: phần (d), (e), (f).
    /// </summary>
    public static partial class SelfTest
    {
        // (d) Tiêu chí 2, 4 & 6: Thêm trả Id thì chọn đúng Id đó và đồng bộ combo cùng danh mục; trả null thì không đổi; Danh mục đóng xong nạp lại.
        private static void ComboFooter_TestD_AddCatalogAndSiblings()
        {
            using (Form host = CreateOffscreenHostForm(420, 180))
            {
                List<LookupItem> backing = MakeLookupItems("g1", "Nhóm 1", "g2", "Nhóm 2");
                int loadCalls = 0;
                bool returnAddedId = false;

                Func<IList<LookupItem>> loader = delegate
                {
                    loadCalls++;
                    return new List<LookupItem>(backing);
                };
                Func<IWin32Window, string> openAdd = delegate
                {
                    if (!returnAddedId)
                        return null;
                    backing.Add(new LookupItem { Id = "g3", Name = "Nhóm mới thêm" });
                    return "g3";
                };
                Action<IWin32Window> openCatalog = delegate
                {
                    backing.Add(new LookupItem { Id = "g4", Name = "Nhóm từ Danh mục" });
                };

                var combo1 = new LookupCombo
                {
                    Location = new Point(10, 10),
                    Width = 310,
                    CatalogLink = new LookupCatalogLink
                    {
                        CatalogName = "Nhóm mặt hàng",
                        CatalogKey = "DNHOMMATHANG",
                        LoadItems = loader,
                        OpenAdd = openAdd,
                        OpenCatalog = openCatalog
                    }
                };
                var combo2 = new LookupCombo
                {
                    Location = new Point(10, 50),
                    Width = 310,
                    CatalogLink = new LookupCatalogLink
                    {
                        CatalogName = "Nhóm mặt hàng",
                        CatalogKey = "DNHOMMATHANG",
                        LoadItems = loader
                    }
                };
                combo1.SetItems(backing);
                combo2.SetItems(backing);
                combo1.SelectId("g1");
                combo2.SelectId("g2");

                int c1Changed = 0;
                int c2Changed = 0;
                combo1.SelectedIndexChanged += delegate { c1Changed++; };
                combo2.SelectedIndexChanged += delegate { c2Changed++; };

                host.Controls.Add(combo1);
                host.Controls.Add(combo2);
                ShowDialogOffscreen(host);
                try
                {
                    // 1. Thêm trả null (hủy) → không đổi chọn, không nạp lại.
                    returnAddedId = false;
                    combo1.OpenPopup();
                    Application.DoEvents();
                    combo1.PopupForTest.AddButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool cancelAddOk = combo1.SelectedId == "g1"
                        && combo1.Items.Count == 2
                        && loadCalls == 0
                        && c1Changed == 0
                        && !combo1.PopupForTest.Visible;

                    // 2. Thêm trả "g3" → combo1 chọn g3 (bắn đổi chọn), combo2 cùng danh mục nạp lại và giữ g2 (không bắn đổi chọn).
                    returnAddedId = true;
                    combo1.OpenPopup();
                    Application.DoEvents();
                    combo1.PopupForTest.AddButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool addSelectOk = combo1.SelectedId == "g3"
                        && combo1.Items.Count == 3
                        && c1Changed == 1
                        && combo2.Items.Count == 3
                        && combo2.SelectedId == "g2"
                        && c2Changed == 0;

                    // 3. Danh mục đóng xong → cả hai combo nạp lại 4 mục, giữ nguyên g3 và g2.
                    combo1.OpenPopup();
                    Application.DoEvents();
                    combo1.PopupForTest.CatalogButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool catalogReloadOk = combo1.Items.Count == 4
                        && combo1.SelectedId == "g3"
                        && c1Changed == 1
                        && combo2.Items.Count == 4
                        && combo2.SelectedId == "g2"
                        && c2Changed == 0;

                    Check("ComboFooter (d) Tiêu chí 2,4&6: Thêm trả Id chọn đúng & đồng bộ combo cùng danh mục, trả null không đổi, Danh mục đóng nạp lại",
                        cancelAddOk && addSelectOk && catalogReloadOk,
                        "cancel=" + cancelAddOk + ", add=" + addSelectOk + ", cat=" + catalogReloadOk);
                }
                finally
                {
                    combo1.ClosePopup();
                    combo2.ClosePopup();
                    host.Close();
                }
            }
        }

        // (e) Tiêu chí 7 & 8: nút cao >= 36 ở 96 DPI (nhân DPI), 3 nút bằng nhau, tối đa 8 dòng, đổi theme lúc chạy đúng màu, Esc đóng.
        private static void ComboFooter_TestE_HeightThemeAndKeyboard()
        {
            using (Form host = CreateOffscreenHostForm(420, 140))
            {
                var items = new List<LookupItem>();
                for (int i = 1; i <= 12; i++)
                    items.Add(new LookupItem { Id = "g" + i, Name = "Nhóm số " + i });

                var combo = new LookupCombo
                {
                    Location = new Point(10, 10),
                    Width = 310,
                    CatalogLink = new LookupCatalogLink { CatalogName = "Nhóm mặt hàng" }
                };
                combo.SetItems(items);
                host.Controls.Add(combo);
                ShowDialogOffscreen(host);
                try
                {
                    ThemeManager.Apply(BuiltInThemes.Orange);
                    Message keyMsg = new Message();
                    InvokeProcessCmdKey(combo, ref keyMsg, Keys.F4);
                    Application.DoEvents();
                    LookupFooterPopup pop = combo.PopupForTest;

                    float dpi = pop == null ? 1f : pop.DeviceDpi / 96f;
                    int expectedMinH = (int)Math.Ceiling(36 * dpi);
                    bool heightsOk = pop != null && pop.Visible
                        && pop.AddButtonForTest.Height >= expectedMinH && pop.AddButtonForTest.Height >= 36
                        && pop.EditButtonForTest.Height >= expectedMinH && pop.EditButtonForTest.Height >= 36
                        && pop.ReloadButtonForTest.Height >= expectedMinH && pop.ReloadButtonForTest.Height >= 36
                        && pop.CatalogButtonForTest.Height >= expectedMinH && pop.CatalogButtonForTest.Height >= 36;
                    bool equalWidthsOk = pop != null
                        && Math.Abs(pop.AddButtonForTest.Width - pop.EditButtonForTest.Width) <= 2
                        && Math.Abs(pop.EditButtonForTest.Width - pop.ReloadButtonForTest.Width) <= 2
                        && Math.Abs(pop.ReloadButtonForTest.Width - pop.CatalogButtonForTest.Width) <= 2;
                    bool maxEightRowsOk = pop != null
                        && pop.ListBoxForTest.Height <= 8 * pop.ListBoxForTest.ItemHeight + 4
                        && pop.ListBoxForTest.Height < 12 * pop.ListBoxForTest.ItemHeight;

                    // Đổi bảng màu lúc popup đang mở → popup tự cập nhật màu thật từ ThemeTokens.
                    ThemeManager.Apply(BuiltInThemes.Matcha);
                    Application.DoEvents();
                    bool themeUpdatedOk = pop != null
                        && pop.BackColor == BuiltInThemes.Matcha.Surface
                        && pop.ListBoxForTest.BackColor == BuiltInThemes.Matcha.Surface
                        && pop.AddButtonForTest.FillColor == BuiltInThemes.Matcha.RoleAdd
                        && pop.EditButtonForTest.FillColor == BuiltInThemes.Matcha.RoleEdit
                        && pop.ReloadButtonForTest.FillColor == BuiltInThemes.Matcha.Neutral
                        && pop.CatalogButtonForTest.FillColor == BuiltInThemes.Matcha.Primary;

                    // Nhấn Esc trên popup → đóng popup.
                    bool escClosedOk = false;
                    if (pop != null)
                    {
                        Message escMsg = new Message();
                        InvokeProcessCmdKey(pop, ref escMsg, Keys.Escape);
                        Application.DoEvents();
                        escClosedOk = !pop.Visible;
                    }

                    Check("ComboFooter (e) Tiêu chí 7&8: nút cao >= 36*DPI bằng nhau, tối đa 8 dòng, đổi theme lúc chạy đúng màu, F4 mở & Esc đóng",
                        heightsOk && equalWidthsOk && maxEightRowsOk && themeUpdatedOk && escClosedOk,
                        "h=" + heightsOk + ", eqW=" + equalWidthsOk + ", max8=" + maxEightRowsOk + ", theme=" + themeUpdatedOk + ", esc=" + escClosedOk);
                }
                finally
                {
                    combo.ClosePopup();
                    host.Close();
                }
            }
        }

        // (f) Tiêu chí 4 & 12: CatalogHostDialog có CatalogView Dock=Fill, tiêu đề chữ hoa, co giãn + nút Thoát; ProductEditDialog._group gắn liên kết đúng quyền.
        private static void ComboFooter_TestF_CatalogHostAndProductEdit(string db)
        {
            var adminSession = new UserSession
            {
                UserId = "selftest_combo",
                UserName = "selftest_combo",
                DisplayName = "Admin Combo",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            AppSession.Current = adminSession;

            string stableId = new CatalogRepository(db).FindIdByTable("DMATHANG");
            bool hostOk = false;
            string hostDetail = "stableId=" + (stableId ?? "null");
            if (!string.IsNullOrEmpty(stableId))
            {
                using (var dlg = new CatalogHostDialog(db, stableId, ProductText.FunctionName))
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        string expectedTitle = ProductText.FunctionName.ToUpper(CultureInfo.GetCultureInfo("vi-VN"));
                        bool viewFill = dlg.ViewForTest != null && dlg.ViewForTest.Dock == DockStyle.Fill;
                        bool titleUpper = dlg.Text == expectedTitle;
                        bool windowStyle = dlg.FormBorderStyle == FormBorderStyle.None && dlg.AllowResize && dlg.MaximizeBox && dlg.MinimizeBox;
                        bool exitOk = dlg.ExitButtonForTest != null && dlg.ExitButtonForTest.Text == "Đóng" && dlg.CancelButton == dlg.ExitButtonForTest;
                        bool sizeOk = dlg.Width >= dlg.MinimumSize.Width && dlg.Height >= dlg.MinimumSize.Height;
                        hostOk = viewFill && titleUpper && windowStyle && exitOk && sizeOk;
                        hostDetail = "fill=" + viewFill + ", title=" + dlg.Text + ", style=" + windowStyle + ", exit=" + exitOk + ", sz=" + dlg.Width + "x" + dlg.Height;
                    }
                    finally
                    {
                        dlg.Close();
                    }
                }
            }

            // Kiểm tra ProductEditDialog._group đã gắn CatalogLink và phản ánh quyền đúng.
            bool productLinkAdminOk = false;
            using (var prodDlg = new ProductEditDialog(adminSession, null, null, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(prodDlg);
                try
                {
                    LookupCatalogLink lnk = prodDlg.GroupComboForTest.CatalogLink;
                    productLinkAdminOk = lnk != null
                        && lnk.LoadItems != null
                        && lnk.OpenAdd != null
                        && lnk.OpenCatalog != null
                        && lnk.ResolveCanAdd()
                        && lnk.ResolveCanView();
                }
                finally
                {
                    prodDlg.Close();
                }
            }

            var viewOnlyPerms = new FunctionPermissions(false);
            viewOnlyPerms.Add("fn_mh", ProductText.FunctionName, RoleModes.View);
            var viewOnlySession = new UserSession
            {
                UserId = "selftest_combo_ro",
                UserName = "selftest_combo_ro",
                DisplayName = "ViewOnly Combo",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = viewOnlyPerms
            };
            AppSession.Current = viewOnlySession;

            bool productLinkViewOnlyOk = false;
            using (var prodDlgRo = new ProductEditDialog(viewOnlySession, null, null, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(prodDlgRo);
                try
                {
                    LookupCatalogLink lnk = prodDlgRo.GroupComboForTest.CatalogLink;
                    productLinkViewOnlyOk = lnk != null
                        && !lnk.ResolveCanAdd()
                        && lnk.ResolveCanView()
                        && !prodDlgRo.GroupComboForTest.Enabled;
                }
                finally
                {
                    prodDlgRo.Close();
                }
            }

            Check("ComboFooter (f) Tiêu chí 4&12: CatalogHostDialog có CatalogView Dock=Fill & tiêu đề chữ hoa; ProductEditDialog._group gắn liên kết đúng quyền",
                hostOk && productLinkAdminOk && productLinkViewOnlyOk,
                hostDetail + ", adminLink=" + productLinkAdminOk + ", viewOnlyLink=" + productLinkViewOnlyOk);
        }
    }
}
