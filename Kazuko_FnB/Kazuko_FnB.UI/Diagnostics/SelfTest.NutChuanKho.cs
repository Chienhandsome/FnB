using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest spec docs/specs/nut-chuan-man-kho.md (Nhóm 1 — danh sách phiếu kho:
    /// PurchaseListView, StockDocumentListView Export/Transfer, StockTakeListView):
    /// kiểm màu nền thật (FillColor) theo vai trò, icon khác null, đổi bảng màu (BuiltInThemes và token riêng),
    /// bề rộng nút không cắt chữ khi có icon, và giữ nguyên chữ/phím tắt.
    /// </summary>
    public static partial class SelfTest
    {
        private static void NutChuanKhoTests(string db)
        {
            var admin = new UserSession
            {
                UserId = "selftest_nck",
                UserName = "selftest_nck",
                DisplayName = "Selftest NutChuanKho",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            NutChuanKho_VerifyScreen(
                "PurchaseListView (Nhập kho)",
                () => new PurchaseListView(admin) { Dock = DockStyle.Fill, SuppressPopup = true },
                v => ExtractKhoToolbarButtons(
                    v.FilterButtonForTest, v.AddButtonForTest, v.EditButtonForTest, v.RemoveButtonForTest,
                    v.PrintButtonForTest, v.ExcelButtonForTest, v.TotalButtonForTest, v.RefreshButtonForTest));

            NutChuanKho_VerifyScreen(
                "StockDocumentListView (Xuất khác)",
                () => new StockDocumentListView(admin, StockDocumentKind.Export) { Dock = DockStyle.Fill, SuppressPopup = true },
                v => ExtractKhoToolbarButtons(
                    v.FilterButtonForTest, v.AddButtonForTest, v.EditButtonForTest, v.RemoveButtonForTest,
                    v.PrintButtonForTest, v.ExcelButtonForTest, v.TotalButtonForTest, v.RefreshButtonForTest));

            NutChuanKho_VerifyScreen(
                "StockDocumentListView (Chuyển kho)",
                () => new StockDocumentListView(admin, StockDocumentKind.Transfer) { Dock = DockStyle.Fill, SuppressPopup = true },
                v => ExtractKhoToolbarButtons(
                    v.FilterButtonForTest, v.AddButtonForTest, v.EditButtonForTest, v.RemoveButtonForTest,
                    v.PrintButtonForTest, v.ExcelButtonForTest, v.TotalButtonForTest, v.RefreshButtonForTest));

            NutChuanKho_VerifyScreen(
                "StockTakeListView (Kiểm kê)",
                () => new StockTakeListView(admin) { Dock = DockStyle.Fill, SuppressPopup = true },
                v => ExtractKhoToolbarButtons(
                    v.FilterButtonForTest, v.AddButtonForTest, v.EditButtonForTest, v.RemoveButtonForTest,
                    v.PrintButtonForTest, v.ExcelButtonForTest, v.TotalButtonForTest, v.RefreshButtonForTest));
        }

        private sealed class KhoToolbarButtons
        {
            public FlatButton Filter;
            public FlatButton Add;
            public FlatButton Edit;
            public FlatButton Remove;
            public FlatButton Print;
            public FlatButton Excel;
            public FlatButton Total;
            public FlatButton Refresh;
        }

        private static KhoToolbarButtons ExtractKhoToolbarButtons(
            FlatButton filter, FlatButton add, FlatButton edit, FlatButton remove,
            FlatButton print, FlatButton excel, FlatButton total, FlatButton refresh)
        {
            return new KhoToolbarButtons
            {
                Filter = filter,
                Add = add,
                Edit = edit,
                Remove = remove,
                Print = print,
                Excel = excel,
                Total = total,
                Refresh = refresh
            };
        }

        private static void NutChuanKho_VerifyScreen<TView>(
            string screenLabel,
            Func<TView> createView,
            Func<TView, KhoToolbarButtons> getButtons)
            where TView : Control
        {
            ThemeTokens saved = ThemeManager.Current;
            var roleIconErrors = new List<string>();
            var switchErrors = new List<string>();
            var widthErrors = new List<string>();

            try
            {
                ThemeTokens initial = BuiltInThemes.Orange;
                ThemeTokens altBuiltIn = BuiltInThemes.Ocean;
                ThemeTokens customDistinct = CreateDistinctRoleTheme();

                ThemeManager.Apply(initial);

                using (Form host = MakeOffscreenHost())
                {
                    host.ClientSize = new Size(1360, 760);
                    TView view = createView();
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        KhoToolbarButtons b = getButtons(view);

                        // Kiểm ngay sau constructor (tô theme lần đầu) và sau ThemeApplier.Apply tường minh.
                        VerifyRoleColors(roleIconErrors, b, initial);
                        ThemeApplier.Apply(view, ThemeManager.Current);
                        Application.DoEvents();

                        // §4.1 & §4.2: Màu thật (FillColor) theo ThemeTokens hiện tại + Icon khác null + giữ chữ/phím tắt.
                        VerifyRoleColors(roleIconErrors, b, initial);
                        VerifyIcons(roleIconErrors, b);
                        VerifyButtonTexts(roleIconErrors, b);

                        // §4.4: Bề rộng nút đủ chữ + icon sau bố cục thật (không cắt chữ).
                        VerifyNoButtonClipping(widthErrors, b);

                        // §4.3 (a): Đổi sang bảng màu khác trong BuiltInThemes (Xanh Biển) qua ThemeManager.Apply.
                        ThemeManager.Apply(altBuiltIn);
                        Application.DoEvents();
                        VerifyRoleColors(switchErrors, b, altBuiltIn);
                        if (b.Refresh.FillColor == initial.Primary)
                            switchErrors.Add("refresh did not switch from initial Primary");
                        if (b.Filter.FillColor == initial.Primary)
                            switchErrors.Add("filter did not switch from initial Primary");

                        // §4.3 (b): Đổi sang bảng màu có token RoleAdd/RoleEdit/Danger/RoleExcel/RolePrint khác hẳn
                        // để chứng minh mọi nút vai trò đều lấy màu động theo token, không hard-code.
                        ThemeManager.Apply(customDistinct);
                        Application.DoEvents();
                        VerifyRoleColors(switchErrors, b, customDistinct);
                        if (b.Add.FillColor == initial.RoleAdd) switchErrors.Add("add unchanged on custom theme");
                        if (b.Edit.FillColor == initial.RoleEdit) switchErrors.Add("edit unchanged on custom theme");
                        if (b.Remove.FillColor == initial.Danger) switchErrors.Add("remove unchanged on custom theme");
                        if (b.Excel.FillColor == initial.RoleExcel) switchErrors.Add("excel unchanged on custom theme");
                        if (b.Print.FillColor == initial.RolePrint) switchErrors.Add("print unchanged on custom theme");
                    }
                    finally
                    {
                        host.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                string err = SingleLine(ex.GetType().Name + ": " + ex.Message);
                roleIconErrors.Add(err);
                switchErrors.Add(err);
                widthErrors.Add(err);
            }
            finally
            {
                ThemeManager.Apply(saved);
            }

            Check("Nút chuẩn kho §4 #1-2 (" + screenLabel + "): FillColor thật theo RoleAdd/RoleEdit/Danger/RoleExcel/RolePrint/Primary, Icon khác null, giữ nguyên chữ",
                roleIconErrors.Count == 0,
                roleIconErrors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", roleIconErrors.ToArray())));

            Check("Nút chuẩn kho §4 #3 (" + screenLabel + "): đổi bảng màu (BuiltInThemes + token vai trò mới) cập nhật FillColor nút theo token mới",
                switchErrors.Count == 0,
                switchErrors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", switchErrors.ToArray())));

            Check("Nút chuẩn kho §4 #4 (" + screenLabel + "): bề rộng nút đủ chữ + icon (không cắt chữ)",
                widthErrors.Count == 0,
                widthErrors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", widthErrors.ToArray())));
        }

        private static void VerifyRoleColors(List<string> errors, KhoToolbarButtons b, ThemeTokens t)
        {
            ExpectFillColor(errors, "add", b.Add, t.RoleAdd);
            ExpectFillColor(errors, "edit", b.Edit, t.RoleEdit);
            ExpectFillColor(errors, "remove", b.Remove, t.Danger);
            ExpectFillColor(errors, "excel", b.Excel, t.RoleExcel);
            ExpectFillColor(errors, "print", b.Print, t.RolePrint);
            ExpectFillColor(errors, "refresh", b.Refresh, t.Primary);
            ExpectFillColor(errors, "filter", b.Filter, t.Primary);
            ExpectFillColor(errors, "total", b.Total, t.Primary);
        }

        private static void ExpectFillColor(List<string> errors, string name, FlatButton button, Color expected)
        {
            if (button == null)
            {
                errors.Add(name + "=null");
                return;
            }
            if (button.FillColor != expected)
                errors.Add(name + " fill=" + button.FillColor.ToArgb().ToString("X8") + "!=exp:" + expected.ToArgb().ToString("X8"));
        }

        private static void VerifyIcons(List<string> errors, KhoToolbarButtons b)
        {
            if (b.Add == null || b.Add.Icon == null) errors.Add("add icon null");
            if (b.Edit == null || b.Edit.Icon == null) errors.Add("edit icon null");
            if (b.Remove == null || b.Remove.Icon == null) errors.Add("remove icon null");
            if (b.Excel == null || b.Excel.Icon == null) errors.Add("excel icon null");
            if (b.Print == null || b.Print.Icon == null) errors.Add("print icon null");
            if (b.Refresh == null || b.Refresh.Icon == null) errors.Add("refresh icon null");
            if (b.Filter != null && b.Filter.Icon != null) errors.Add("filter unexpected icon");
            if (b.Total != null && b.Total.Icon != null) errors.Add("total unexpected icon");
        }

        private static void VerifyButtonTexts(List<string> errors, KhoToolbarButtons b)
        {
            ExpectText(errors, "filter", b.Filter, "Lọc (F3)");
            ExpectText(errors, "add", b.Add, "Thêm mới (Insert)");
            ExpectText(errors, "edit", b.Edit, "Chỉnh sửa (F4)");
            ExpectText(errors, "remove", b.Remove, "Xóa (Del)");
            ExpectText(errors, "print", b.Print, "In");
            ExpectText(errors, "excel", b.Excel, "Xuất excel");
            ExpectText(errors, "total", b.Total, "Tổng");
            ExpectText(errors, "refresh", b.Refresh, "Làm mới");
        }

        private static void ExpectText(List<string> errors, string name, FlatButton button, string expected)
        {
            if (button == null) return;
            if (button.Text != expected)
                errors.Add(name + " text=" + button.Text);
        }

        private static void VerifyNoButtonClipping(List<string> errors, KhoToolbarButtons b)
        {
            FlatButton[] all = { b.Filter, b.Add, b.Edit, b.Remove, b.Print, b.Excel, b.Total, b.Refresh };
            foreach (FlatButton btn in all)
            {
                if (btn == null) continue;
                float s = btn.DeviceDpi / 96f;
                int textW = TextRenderer.MeasureText(btn.Text, btn.Font).Width;
                int iconW = btn.Icon != null ? (int)Math.Round((btn.IconSize + 6) * s) : 0;
                if (btn.Width < textW + iconW)
                {
                    errors.Add(btn.Text + " w=" + btn.Width + "<need=" + (textW + iconW));
                    continue;
                }
                if (btn.Icon != null)
                {
                    using (Graphics g = btn.CreateGraphics())
                    {
                        int iconPx = (int)Math.Round(btn.IconSize * s);
                        int gap = (int)Math.Round(6 * s);
                        int pad = (int)Math.Round(8 * s);
                        float inset = 1.2f * s;
                        int areaW = (int)Math.Round(btn.Width - inset * 2 - 0.5f);
                        int noPadTextW = TextRenderer.MeasureText(g, btn.Text, btn.Font, Size.Empty,
                            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width
                            + (int)Math.Ceiling(4 * s);
                        int maxText = areaW - pad * 2 - iconPx - gap;
                        if (maxText < noPadTextW)
                            errors.Add(btn.Text + " inner=" + maxText + "<draw=" + noPadTextW);
                    }
                }
            }
        }

        private static ThemeTokens CreateDistinctRoleTheme()
        {
            return new ThemeTokens
            {
                Name = "Selftest Distinct Roles",
                Background = Color.FromArgb(245, 245, 248),
                Surface = Color.FromArgb(255, 255, 255),
                Text = Color.FromArgb(30, 30, 36),
                TextMuted = Color.FromArgb(100, 100, 112),
                Primary = Color.FromArgb(130, 60, 15),
                OnPrimary = Color.White,
                Accent = Color.FromArgb(150, 80, 30),
                Border = Color.FromArgb(210, 210, 220),
                Danger = Color.FromArgb(195, 25, 40),
                Warning = Color.FromArgb(185, 100, 10),
                Success = Color.FromArgb(30, 130, 55),
                Info = Color.FromArgb(25, 110, 200),
                RoleAdd = Color.FromArgb(18, 135, 62),
                RoleEdit = Color.FromArgb(28, 108, 205),
                RoleExcel = Color.FromArgb(16, 112, 74),
                RolePrint = Color.FromArgb(132, 48, 184),
                Neutral = Color.FromArgb(88, 98, 112)
            };
        }
    }
}
