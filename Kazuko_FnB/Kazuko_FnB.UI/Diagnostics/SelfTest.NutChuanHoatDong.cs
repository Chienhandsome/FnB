using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest spec docs/specs/nut-chuan-man-kho.md §2 Nhóm 3 (danh sách phiếu ở Hoạt động):
    /// BookingListView, QuoteListView, SalaryAdvanceListView, VoucherListView (Phiếu thu &amp; Phiếu chi),
    /// DebtListView (Công nợ khách hàng &amp; Công nợ nhà cung cấp).
    /// Tái sử dụng KhoButtonExpectation, ExpectFillColor, ExpectText, VerifyTonColors,
    /// VerifyNoButtonClipping và CreateDistinctRoleTheme từ SelfTest.NutChuanKho.cs.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class HoatDongButtonSpec
        {
            public KhoButtonExpectation Base;
            public string ExpectedIconName;
            public string ExpectedTag;
        }

        private static void NutChuanHoatDongTests(string db)
        {
            var admin = new UserSession
            {
                UserId = "selftest_nchd",
                UserName = "selftest_nchd",
                DisplayName = "Selftest NutChuanHoatDong",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            UserSession savedSession = AppSession.Current;
            AppSession.Current = admin;
            try
            {
                NutChuanHoatDong_VerifyScreen(
                    "BookingListView (Khách đặt hàng)",
                    () => new BookingListView(db) { Dock = DockStyle.Fill, SuppressPopup = true },
                    v => new[]
                    {
                        HdPlain("filter", v.FilterButtonForTest, "Lọc (F3)", null),
                        HdRole("add", v.AddButtonForTest, "Thêm mới (Insert)", "plus", "add", t => t.RoleAdd),
                        HdRole("edit", v.EditButtonForTest, "Chỉnh sửa (F4)", "view_details", "edit", t => t.RoleEdit),
                        HdRole("remove", v.RemoveButtonForTest, "Xóa (Del)", "delete_row", "danger", t => t.Danger),
                        HdRole("excel", v.ExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel),
                        HdRole("print", v.PrintButtonForTest, "In", "print", "print", t => t.RolePrint),
                        HdPlain("total", v.TotalButtonForTest, "Tổng", null),
                        HdPlain("analysis", v.AnalysisButtonForTest, "P.tích", null),
                        HdRefresh(v.RefreshButtonForTest, "Làm mới")
                    },
                    false);

                NutChuanHoatDong_VerifyScreen(
                    "QuoteListView (Báo giá bán hàng)",
                    () => new QuoteListView(admin) { Dock = DockStyle.Fill, SuppressPopup = true },
                    v => new[]
                    {
                        HdPlain("filter", v.FilterButtonForTest, "Lọc (F3)", null),
                        HdRole("add", v.AddButtonForTest, "Thêm mới (Insert)", "plus", "add", t => t.RoleAdd),
                        HdRole("edit", v.EditButtonForTest, "Chỉnh sửa (F4)", "view_details", "edit", t => t.RoleEdit),
                        HdRole("remove", v.RemoveButtonForTest, "Xóa (Del)", "delete_row", "danger", t => t.Danger),
                        HdRole("excel", v.ExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel),
                        HdRole("print", v.PrintButtonForTest, "In", "print", "print", t => t.RolePrint),
                        HdPlain("total", v.TotalButtonForTest, "Tổng", null),
                        HdRefresh(v.RefreshButtonForTest, "Làm mới")
                    },
                    false);

                NutChuanHoatDong_VerifyScreen(
                    "SalaryAdvanceListView (Tạm ứng lương)",
                    () => new SalaryAdvanceListView(admin) { Dock = DockStyle.Fill, SuppressPopup = true },
                    v => new[]
                    {
                        HdPlain("filter", v.FilterButtonForTest, "Lọc (F3)", null),
                        HdRole("add", v.AddButtonForTest, "Thêm mới (Insert)", "plus", "add", t => t.RoleAdd),
                        HdRole("edit", v.EditButtonForTest, "Chỉnh sửa (F4)", "view_details", "edit", t => t.RoleEdit),
                        HdRole("remove", v.RemoveButtonForTest, "Xóa (Del)", "delete_row", "danger", t => t.Danger),
                        HdRole("excel", v.ExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel),
                        HdPlain("total", v.TotalButtonForTest, "Tổng", null),
                        HdRefresh(v.RefreshButtonForTest, "Làm mới")
                    },
                    false);

                NutChuanHoatDong_VerifyScreen(
                    "VoucherListView (Phiếu thu)",
                    () => new VoucherListView(admin, VoucherKind.Income) { Dock = DockStyle.Fill, SuppressPopup = true },
                    ExtractVoucherToolbarSpecs,
                    false);

                NutChuanHoatDong_VerifyScreen(
                    "VoucherListView (Phiếu chi)",
                    () => new VoucherListView(admin, VoucherKind.Expense) { Dock = DockStyle.Fill, SuppressPopup = true },
                    ExtractVoucherToolbarSpecs,
                    false);

                NutChuanHoatDong_VerifyScreen(
                    "DebtListView (Công nợ khách hàng)",
                    () => new DebtListView(admin, DebtPartyKind.Customer) { Dock = DockStyle.Fill, SuppressPopup = true },
                    v => ExtractDebtToolbarSpecs(v, "Thu tiền nợ"),
                    true);

                NutChuanHoatDong_VerifyScreen(
                    "DebtListView (Công nợ nhà cung cấp)",
                    () => new DebtListView(admin, DebtPartyKind.Supplier) { Dock = DockStyle.Fill, SuppressPopup = true },
                    v => ExtractDebtToolbarSpecs(v, "Chi trả nợ"),
                    true);
            }
            finally
            {
                AppSession.Current = savedSession;
            }
        }

        private static HoatDongButtonSpec[] ExtractVoucherToolbarSpecs(VoucherListView v)
        {
            return new[]
            {
                HdPlain("filter", v.FilterButtonForTest, "Lọc (F3)", null),
                HdRole("add", v.AddButtonForTest, "Thêm mới (Insert)", "plus", "add", t => t.RoleAdd),
                HdRole("edit", v.EditButtonForTest, "Chỉnh sửa (F4)", "view_details", "edit", t => t.RoleEdit),
                HdRole("remove", v.RemoveButtonForTest, "Xóa (Del)", "delete_row", "danger", t => t.Danger),
                HdRole("print", v.PrintButtonForTest, "In", "print", "print", t => t.RolePrint),
                HdRole("excel", v.ExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel),
                HdPlain("total", v.TotalButtonForTest, "Tổng", null),
                HdRefresh(v.RefreshButtonForTest, "Làm mới")
            };
        }

        private static HoatDongButtonSpec[] ExtractDebtToolbarSpecs(DebtListView v, string actionText)
        {
            return new[]
            {
                HdPlain("filter", v.FilterButtonForTest, "Lọc (F3)", null),
                HdPlain("action", v.ActionButtonForTest, actionText, "primary"),
                HdPlain("payByDoc", v.PayByDocButtonForTest, "Trả nợ theo phiếu", "primary"),
                HdRole("excel", v.ExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel),
                HdRefresh(v.RefreshButtonForTest, "Làm mới (F5)")
            };
        }

        private static HoatDongButtonSpec HdRole(
            string name, FlatButton button, string text, string iconName, string tag, Func<ThemeTokens, Color> color)
        {
            return new HoatDongButtonSpec
            {
                Base = new KhoButtonExpectation
                {
                    Name = name,
                    Button = button,
                    ExpectedText = text,
                    ExpectIcon = true,
                    IsRoleColored = true,
                    ExpectedColor = color
                },
                ExpectedIconName = iconName,
                ExpectedTag = tag
            };
        }

        private static HoatDongButtonSpec HdPlain(string name, FlatButton button, string text, string tag)
        {
            return new HoatDongButtonSpec
            {
                Base = new KhoButtonExpectation
                {
                    Name = name,
                    Button = button,
                    ExpectedText = text,
                    ExpectIcon = false,
                    ExpectNullTag = tag == null,
                    ExpectedColor = t => t.Primary
                },
                ExpectedTag = tag
            };
        }

        private static HoatDongButtonSpec HdRefresh(FlatButton button, string text)
        {
            return new HoatDongButtonSpec
            {
                Base = new KhoButtonExpectation
                {
                    Name = "refresh",
                    Button = button,
                    ExpectedText = text,
                    ExpectIcon = true,
                    ExpectNullTag = true,
                    ExpectedColor = t => t.Primary
                },
                ExpectedIconName = "refresh"
            };
        }

        private static void NutChuanHoatDong_VerifyScreen<TView>(
            string screenLabel,
            Func<TView> createView,
            Func<TView, HoatDongButtonSpec[]> getSpecs,
            bool checkBarOverflow)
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
                        HoatDongButtonSpec[] hdSpecs = getSpecs(view);
                        var baseSpecs = new KhoButtonExpectation[hdSpecs.Length];
                        var buttons = new FlatButton[hdSpecs.Length];
                        for (int i = 0; i < hdSpecs.Length; i++)
                        {
                            baseSpecs[i] = hdSpecs[i].Base;
                            buttons[i] = hdSpecs[i].Base.Button;
                        }

                        // Kiểm ngay sau constructor (tô theme lần đầu) và sau ThemeApplier.Apply tường minh.
                        VerifyTonColors(roleIconErrors, baseSpecs, initial);
                        ThemeApplier.Apply(view, ThemeManager.Current);
                        Application.DoEvents();

                        // §4 #1-2: FillColor thật theo ThemeTokens, Icon đúng theo bảng §1, Tag và chữ giữ đúng chuẩn.
                        VerifyTonColors(roleIconErrors, baseSpecs, initial);
                        foreach (HoatDongButtonSpec hs in hdSpecs)
                        {
                            KhoButtonExpectation sp = hs.Base;
                            if (sp.Button == null) continue;
                            if (sp.ExpectIcon)
                            {
                                if (sp.Button.Icon == null)
                                    roleIconErrors.Add(sp.Name + " icon null");
                                else if (!string.IsNullOrEmpty(hs.ExpectedIconName))
                                {
                                    Image expectedImg = IconCatalog.Named(hs.ExpectedIconName);
                                    if (expectedImg != null && !ReferenceEquals(sp.Button.Icon, expectedImg))
                                        roleIconErrors.Add(sp.Name + " wrong icon");
                                }
                            }
                            else if (sp.Button.Icon != null)
                            {
                                roleIconErrors.Add(sp.Name + " unexpected icon");
                            }

                            if (sp.ExpectNullTag && sp.Button.Tag != null)
                                roleIconErrors.Add(sp.Name + " tag=" + sp.Button.Tag);
                            if (hs.ExpectedTag != null && !string.Equals(sp.Button.Tag as string, hs.ExpectedTag, StringComparison.Ordinal))
                                roleIconErrors.Add(sp.Name + " tag=" + (sp.Button.Tag ?? "null") + "!=exp:" + hs.ExpectedTag);

                            ExpectText(roleIconErrors, sp.Name, sp.Button, sp.ExpectedText);
                        }

                        // §4 #4: Bề rộng nút đủ chữ + icon sau bố cục thật (không cắt chữ).
                        VerifyNoButtonClipping(widthErrors, buttons);
                        if (checkBarOverflow)
                        {
                            foreach (FlatButton btn in buttons)
                            {
                                if (btn != null && btn.Visible && btn.Parent != null && btn.Parent.ClientSize.Width > 0 && btn.Right > btn.Parent.ClientSize.Width)
                                    widthErrors.Add(btn.Text + " right=" + btn.Right + ">bar=" + btn.Parent.ClientSize.Width);
                            }
                        }

                        // §4 #3 (a): Đổi sang bảng màu khác trong BuiltInThemes (Xanh Biển) qua ThemeManager.Apply.
                        ThemeManager.Apply(altBuiltIn);
                        Application.DoEvents();
                        VerifyTonColors(switchErrors, baseSpecs, altBuiltIn);
                        foreach (KhoButtonExpectation sp in baseSpecs)
                        {
                            if (sp.Button != null && !sp.IsRoleColored && sp.Button.FillColor == sp.ExpectedColor(initial))
                                switchErrors.Add(sp.Name + " did not switch from initial Primary");
                        }

                        // §4 #3 (b): Đổi sang bảng màu có token RoleAdd/RoleEdit/Danger/RoleExcel/RolePrint riêng biệt.
                        ThemeManager.Apply(customDistinct);
                        Application.DoEvents();
                        VerifyTonColors(switchErrors, baseSpecs, customDistinct);
                        foreach (KhoButtonExpectation sp in baseSpecs)
                        {
                            if (sp.Button != null && sp.IsRoleColored && sp.Button.FillColor == sp.ExpectedColor(initial))
                                switchErrors.Add(sp.Name + " unchanged on custom theme");
                        }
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

            Check("Nút chuẩn hoạt động §4 #1-2 (" + screenLabel + "): FillColor thật theo token, Icon đúng bảng §1, giữ nguyên chữ/Tag",
                roleIconErrors.Count == 0,
                roleIconErrors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", roleIconErrors.ToArray())));

            Check("Nút chuẩn hoạt động §4 #3 (" + screenLabel + "): đổi bảng màu (BuiltInThemes + token vai trò mới) cập nhật FillColor nút theo token mới",
                switchErrors.Count == 0,
                switchErrors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", switchErrors.ToArray())));

            Check("Nút chuẩn hoạt động §4 #4 (" + screenLabel + "): bề rộng nút đủ chữ + icon (không cắt chữ)",
                widthErrors.Count == 0,
                widthErrors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", widthErrors.ToArray())));
        }
    }
}
