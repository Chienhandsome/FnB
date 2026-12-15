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
    /// Selftest spec docs/specs/nut-chuan-man-con-lai.md §2 Nhóm 1 (nut-chuan-man-con-lai-1):
    /// - 5 danh mục nhỏ: UnitCatalogView, ProvinceCatalogView, BookingPurposeCatalogView, RoomTypeCatalogView, ProductTypeCatalogView.
    /// - 8 màn danh sách/khung: LoyaltyView, PayrollView, OpeningDebtView (KH &amp; NCC), AutoReportView, ReportSqlView,
    ///   BarcodePanel, OrderControlView, ActivityLogView.
    /// Kiểm FillColor thật theo ThemeTokens, Icon đúng bảng §1.1, đổi bảng màu (BuiltInThemes + token vai trò riêng),
    /// bề rộng nút đủ chữ + icon (không cắt chữ) và nút "Giữ" không đổi Tag / không có icon mới.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class ConLai1ButtonSpec
        {
            public string Name;
            public FlatButton Button;
            public string ExpectedText;
            public bool ExpectIcon;
            public string ExpectedIconName;
            public bool ExpectNullTag;
            public string ExpectedTag;
            public Func<ThemeTokens, Color> ExpectedColor;
        }

        private static void NutChuanConLai1Tests(string db)
        {
            var admin = new UserSession
            {
                UserId = "selftest_nccl1",
                UserName = "selftest_nccl1",
                DisplayName = "Selftest NutChuanConLai1",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            UserSession savedSession = AppSession.Current;
            AppSession.Current = admin;
            try
            {
                NutChuanConLai1_VerifySmallCatalogs(admin);
                NutChuanConLai1_VerifyListScreens(db, admin);
            }
            finally
            {
                AppSession.Current = savedSession;
            }
        }

        private static void NutChuanConLai1_VerifySmallCatalogs(UserSession admin)
        {
            NutChuanConLai1_VerifyScreen(
                "UnitCatalogView (Đơn vị tính)",
                () => new UnitCatalogView(admin) { Dock = DockStyle.Fill },
                v => ExtractSmallCatalogSpecs(
                    v.AddButtonForTest, "Thêm (Insert)",
                    v.EditButtonForTest, "Sửa (F4)",
                    v.RemoveButtonForTest, "Xóa (Del)",
                    v.ReloadButtonForTest, "Tải lại (F5)",
                    v.TrashButtonForTest),
                true);

            NutChuanConLai1_VerifyScreen(
                "ProvinceCatalogView (Tỉnh thành)",
                () => new ProvinceCatalogView(admin) { Dock = DockStyle.Fill },
                v => ExtractSmallCatalogSpecs(
                    v.AddButtonForTest, "Thêm (Insert)",
                    v.EditButtonForTest, "Sửa (F4)",
                    v.RemoveButtonForTest, "Xóa (Del)",
                    v.ReloadButtonForTest, "Tải lại (F5)",
                    v.TrashButtonForTest),
                true);

            NutChuanConLai1_VerifyScreen(
                "BookingPurposeCatalogView (Mục đích đặt)",
                () => new BookingPurposeCatalogView(admin) { Dock = DockStyle.Fill },
                v => ExtractSmallCatalogSpecs(
                    v.AddButtonForTest, "Thêm (Insert)",
                    v.EditButtonForTest, "Sửa (F4)",
                    v.RemoveButtonForTest, "Xóa (Del)",
                    v.ReloadButtonForTest, "Tải lại (F5)",
                    v.TrashButtonForTest),
                true);

            NutChuanConLai1_VerifyScreen(
                "RoomTypeCatalogView (Loại phòng)",
                () => new RoomTypeCatalogView(admin) { Dock = DockStyle.Fill },
                v => ExtractSmallCatalogSpecs(
                    v.AddButtonForTest, "Thêm (Insert)",
                    v.EditButtonForTest, "Sửa (F4)",
                    v.RemoveButtonForTest, "Xóa (Del)",
                    v.ReloadButtonForTest, "Làm mới (F5)",
                    v.TrashButtonForTest),
                true);

            NutChuanConLai1_VerifyScreen(
                "ProductTypeCatalogView (Loại mặt hàng)",
                () => new ProductTypeCatalogView(admin) { Dock = DockStyle.Fill },
                v => ExtractSmallCatalogSpecs(
                    v.AddButtonForTest, "Thêm mới (Insert)",
                    v.EditButtonForTest, "Chỉnh sửa (F4)",
                    v.RemoveButtonForTest, "Xóa (Del)",
                    v.ReloadButtonForTest, "Làm mới (F5)",
                    v.TrashButtonForTest),
                true);
        }

        private static void NutChuanConLai1_VerifyListScreens(string db, UserSession admin)
        {
            NutChuanConLai1_VerifyScreen(
                "LoyaltyView (Khách hàng thân thiết)",
                () => new LoyaltyView(admin) { Dock = DockStyle.Fill, SuppressPopup = true },
                v => new[]
                {
                    ClKeep("filter", v.FilterButtonForTest, "Lọc (F3)", null, t => t.Primary),
                    ClKeep("addPoint", v.AddPointButtonForTest, "Tặng/giảm điểm", "primary", t => t.Primary),
                    ClRole("excel", v.ExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel),
                    ClRefresh(v.RefreshButtonForTest, "Làm mới (F5)"),
                    ClRole("exportBills", v.ExportBillsButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel),
                    ClRole("voucherAdd", v.VoucherAddButtonForTest, "Thêm", "plus", "add", t => t.RoleAdd),
                    ClRole("voucherEdit", v.VoucherEditButtonForTest, "Sửa", "view_details", "edit", t => t.RoleEdit),
                    ClRole("voucherDelete", v.VoucherDeleteButtonForTest, "Xóa", "delete_row", "danger", t => t.Danger),
                    ClRole("exportVouchers", v.ExportVouchersButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel)
                },
                false);

            NutChuanConLai1_VerifyScreen(
                "PayrollView (Tính lương)",
                () => new PayrollView(admin, PayrollMode.Payroll, true) { Dock = DockStyle.Fill },
                v => new[]
                {
                    ClRole("add", v.AddButtonForTest, "Thêm", "plus", "add", t => t.RoleAdd),
                    ClRole("delete", v.DeleteButtonForTest, "Xóa", "delete_row", "danger", t => t.Danger),
                    ClKeep("present", v.PresentButtonForTest, "1. Đi làm", null, t => PayrollView.AttendanceBackColor(t, AttendanceStatus.Present, false)),
                    ClKeep("paidLeave", v.PaidLeaveButtonForTest, "2. Nghỉ có phép", null, t => PayrollView.AttendanceBackColor(t, AttendanceStatus.PaidLeave, false)),
                    ClKeep("unpaidLeave", v.UnpaidLeaveButtonForTest, "3. Nghỉ không phép", null, t => PayrollView.AttendanceBackColor(t, AttendanceStatus.UnpaidLeave, false)),
                    ClKeep("clearCell", v.ClearCellButtonForTest, "0. Xóa", null, t => t.Primary),
                    ClRefresh(v.ReloadButtonForTest, "Tải lại"),
                    ClKeep("save", v.SaveButtonForTest, "Cập nhật", "primary", t => t.Primary),
                    ClKeep("payOut", v.PayOutButtonForTest, "Chi lương", null, t => t.Primary)
                },
                false);

            NutChuanConLai1_VerifyScreen(
                "OpeningDebtView (Công nợ KH ban đầu)",
                () => new OpeningDebtView(admin, DebtPartyKind.Customer) { Dock = DockStyle.Fill, SuppressPopup = true },
                ExtractOpeningDebtSpecs,
                false);

            NutChuanConLai1_VerifyScreen(
                "OpeningDebtView (Công nợ NCC ban đầu)",
                () => new OpeningDebtView(admin, DebtPartyKind.Supplier) { Dock = DockStyle.Fill, SuppressPopup = true },
                ExtractOpeningDebtSpecs,
                false);

            NutChuanConLai1_VerifyScreen(
                "AutoReportView (Báo cáo tự sinh)",
                () => new AutoReportView(admin, "", "Báo cáo tự sinh", false) { Dock = DockStyle.Fill, SuppressErrorPopup = true },
                v => new[]
                {
                    ClRole("load", v.LoadButtonForTest, "Tải dữ liệu (F5)", "refresh", "primary", t => t.Primary),
                    ClKeep("preview", v.PreviewButtonForTest, "Xem trước", null, t => t.Primary),
                    ClKeep("grid", v.GridButtonForTest, "Bảng dữ liệu", null, t => t.Primary),
                    ClRole("print", v.PrintButtonForTest, "In", "print", "print", t => t.RolePrint),
                    ClRole("excel", v.ExportExcelButtonForTest, "Xuất Excel", "export", "excel", t => t.RoleExcel)
                },
                false);

            NutChuanConLai1_VerifyScreen(
                "ReportSqlView (Báo cáo SQL)",
                () => new ReportSqlView(admin, "", "Báo cáo SQL", false) { Dock = DockStyle.Fill, SuppressErrorPopup = true },
                v => new[]
                {
                    ClRole("load", v.LoadButtonForTest, "Tải dữ liệu (F5)", "refresh", "primary", t => t.Primary),
                    ClKeep("preview", v.PreviewButtonForTest, "Xem trước", null, t => t.Primary),
                    ClKeep("grid", v.GridButtonForTest, "Bảng dữ liệu", null, t => t.Primary),
                    ClRole("print", v.PrintButtonForTest, "In", "print", "print", t => t.RolePrint),
                    ClRole("excel", v.ExportExcelButtonForTest, "Xuất Excel", "export", "excel", t => t.RoleExcel)
                },
                false);

            NutChuanConLai1_VerifyScreen(
                "BarcodePanel (In mã vạch)",
                () => new BarcodePanel(db, null) { Dock = DockStyle.Right },
                v => new[]
                {
                    ClRole("add", v.AddButtonForTest, "Thêm", "plus", "add", t => t.RoleAdd),
                    ClRole("remove", v.RemoveButtonForTest, "Xóa", "delete_row", "danger", t => t.Danger),
                    ClRole("excel", v.ExportExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel),
                    ClRole("print", v.PrintButtonForTest, "In", "print", "print", t => t.RolePrint),
                    ClKeep("close", v.CloseButtonForTest, "×", null, t => Draw.Darken(t.Primary, 0.14f))
                },
                false);

            NutChuanConLai1_VerifyScreen(
                "OrderControlView (Kiểm soát order)",
                () => new OrderControlView(admin) { Dock = DockStyle.Fill, SuppressPopup = true },
                v => new[]
                {
                    ClKeep("view", v.ViewButtonForTest, "Xem (F5)", "primary", t => t.Primary),
                    ClRole("exportUsed", v.ExportUsedButtonForTest, "Xuất Excel (Đã dùng)", "export", "excel", t => t.RoleExcel),
                    ClRole("exportIssues", v.ExportIssueButtonForTest, "Xuất Excel (Cần kiểm tra)", "export", "excel", t => t.RoleExcel)
                },
                false);

            NutChuanConLai1_VerifyScreen(
                "ActivityLogView (Lưu vết hoạt động)",
                () => new ActivityLogView(admin, true) { Dock = DockStyle.Fill, SuppressWarningPopup = true },
                v => new[]
                {
                    ClKeep("modeAll", v.ModeAllButtonForTest, "Tất cả thao tác", "selected", t => t.Primary),
                    ClKeep("modeByBill", v.ModeByBillButtonForTest, "Theo hóa đơn", null, t => Draw.Mix(t.Surface, t.Primary, 0.18f)),
                    ClRole("refresh", v.RefreshButtonForTest, "Tải dữ liệu", "refresh", "primary", t => t.Primary),
                    ClRole("delete", v.DeleteButtonForTest, "Xóa lưu vết", "delete_row", "danger", t => t.Danger)
                },
                false);
        }

        private static ConLai1ButtonSpec[] ExtractSmallCatalogSpecs(
            FlatButton add, string addText,
            FlatButton edit, string editText,
            FlatButton remove, string removeText,
            FlatButton reload, string reloadText,
            FlatButton trash)
        {
            return new[]
            {
                ClRole("add", add, addText, "plus", "add", t => t.RoleAdd),
                ClRole("edit", edit, editText, "view_details", "edit", t => t.RoleEdit),
                ClRole("remove", remove, removeText, "delete_row", "danger", t => t.Danger),
                ClRefresh(reload, reloadText),
                new ConLai1ButtonSpec
                {
                    Name = "trash",
                    Button = trash,
                    ExpectedText = RecycleText.TrashNodeTitle,
                    ExpectIcon = true,
                    ExpectedIconName = "empty_trash",
                    ExpectNullTag = true,
                    ExpectedColor = t => t.Primary
                }
            };
        }

        private static ConLai1ButtonSpec[] ExtractOpeningDebtSpecs(OpeningDebtView v)
        {
            return new[]
            {
                ClKeep("save", v.SaveButtonForTest, "Lưu (Ctrl+L)", "primary", t => t.Primary),
                ClRole("excel", v.ExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel),
                ClRefresh(v.RefreshButtonForTest, "Làm mới (F5)")
            };
        }

        private static ConLai1ButtonSpec ClRole(
            string name, FlatButton button, string text, string iconName, string tag, Func<ThemeTokens, Color> color)
        {
            return new ConLai1ButtonSpec
            {
                Name = name,
                Button = button,
                ExpectedText = text,
                ExpectIcon = true,
                ExpectedIconName = iconName,
                ExpectedTag = tag,
                ExpectedColor = color
            };
        }

        private static ConLai1ButtonSpec ClRefresh(FlatButton button, string text)
        {
            return new ConLai1ButtonSpec
            {
                Name = "refresh",
                Button = button,
                ExpectedText = text,
                ExpectIcon = true,
                ExpectedIconName = "refresh",
                ExpectNullTag = true,
                ExpectedColor = t => t.Primary
            };
        }

        private static ConLai1ButtonSpec ClKeep(
            string name, FlatButton button, string text, string tag, Func<ThemeTokens, Color> color)
        {
            return new ConLai1ButtonSpec
            {
                Name = name,
                Button = button,
                ExpectedText = text,
                ExpectIcon = false,
                ExpectNullTag = tag == null,
                ExpectedTag = tag,
                ExpectedColor = color
            };
        }

        private static void NutChuanConLai1_VerifyScreen<TView>(
            string screenLabel,
            Func<TView> createView,
            Func<TView, ConLai1ButtonSpec[]> getSpecs,
            bool useAppBodyHostFont)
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
                    host.ClientSize = new Size(1366, 768);
                    Font hostFont = useAppBodyHostFont ? AppFonts.Body(ThemeManager.BodyFontSize) : null;
                    if (hostFont != null)
                        host.Font = hostFont;
                    try
                    {
                        TView view = createView();
                        host.Controls.Add(view);
                        host.Show();
                        Application.DoEvents();
                        try
                        {
                            ConLai1ButtonSpec[] specs = getSpecs(view);
                            var buttons = new FlatButton[specs.Length];
                            for (int i = 0; i < specs.Length; i++)
                                buttons[i] = specs[i].Button;

                            // §4 #1, #2, #5: FillColor thật theo ThemeTokens, Icon đúng bảng §1.1, nút Giữ không đổi Tag và không icon mới.
                            VerifyConLai1Colors(roleIconErrors, specs, initial);
                            foreach (ConLai1ButtonSpec sp in specs)
                            {
                                if (sp.Button == null)
                                    continue;
                                if (sp.ExpectIcon)
                                {
                                    if (sp.Button.Icon == null)
                                        roleIconErrors.Add(sp.Name + " icon null");
                                    else if (!string.IsNullOrEmpty(sp.ExpectedIconName))
                                    {
                                        Image expectedImg = IconCatalog.Named(sp.ExpectedIconName);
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
                                if (sp.ExpectedTag != null && !string.Equals(sp.Button.Tag as string, sp.ExpectedTag, StringComparison.Ordinal))
                                    roleIconErrors.Add(sp.Name + " tag=" + (sp.Button.Tag ?? "null") + "!=exp:" + sp.ExpectedTag);

                                ExpectText(roleIconErrors, sp.Name, sp.Button, sp.ExpectedText);
                            }

                            // §4 #4: Bề rộng nút đủ chữ + icon sau bố cục thật (không cắt chữ).
                            VerifyNoButtonClipping(widthErrors, buttons);

                            // §4 #3 (a): Đổi sang bảng màu khác trong BuiltInThemes (Xanh Biển).
                            ThemeManager.Apply(altBuiltIn);
                            Application.DoEvents();
                            VerifyConLai1Colors(switchErrors, specs, altBuiltIn);
                            VerifyThemeChangedWhereDistinct(switchErrors, specs, initial, altBuiltIn);

                            // §4 #3 (b): Đổi sang bảng màu có token RoleAdd/RoleEdit/Danger/RoleExcel/RolePrint riêng biệt.
                            ThemeManager.Apply(customDistinct);
                            Application.DoEvents();
                            VerifyConLai1Colors(switchErrors, specs, customDistinct);
                            VerifyThemeChangedWhereDistinct(switchErrors, specs, initial, customDistinct);
                        }
                        finally
                        {
                            host.Close();
                        }
                    }
                    finally
                    {
                        if (hostFont != null)
                            hostFont.Dispose();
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

            Check("Nút chuẩn còn lại 1 §4 #1-2,#5 (" + screenLabel + "): FillColor thật theo token, Icon đúng §1.1, nút Giữ không đổi Tag/không icon mới",
                roleIconErrors.Count == 0,
                roleIconErrors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", roleIconErrors.ToArray())));

            Check("Nút chuẩn còn lại 1 §4 #3 (" + screenLabel + "): đổi bảng màu (BuiltInThemes + token vai trò mới) cập nhật FillColor nút theo token mới",
                switchErrors.Count == 0,
                switchErrors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", switchErrors.ToArray())));

            Check("Nút chuẩn còn lại 1 §4 #4 (" + screenLabel + "): bề rộng nút đủ chữ + icon (không cắt chữ)",
                widthErrors.Count == 0,
                widthErrors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", widthErrors.ToArray())));
        }

        private static void VerifyConLai1Colors(List<string> errors, ConLai1ButtonSpec[] specs, ThemeTokens t)
        {
            foreach (ConLai1ButtonSpec sp in specs)
                ExpectFillColor(errors, sp.Name, sp.Button, sp.ExpectedColor(t));
        }

        private static void VerifyThemeChangedWhereDistinct(
            List<string> errors, ConLai1ButtonSpec[] specs, ThemeTokens initial, ThemeTokens next)
        {
            foreach (ConLai1ButtonSpec sp in specs)
            {
                if (sp.Button == null)
                    continue;
                Color c0 = sp.ExpectedColor(initial);
                Color c1 = sp.ExpectedColor(next);
                if (c0 != c1 && sp.Button.FillColor == c0)
                    errors.Add(sp.Name + " unchanged on " + next.Name);
            }
        }
    }
}
