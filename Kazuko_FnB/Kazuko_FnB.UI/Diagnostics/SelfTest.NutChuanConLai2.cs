using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest spec docs/specs/nut-chuan-man-con-lai.md §2 Nhóm 2 (nut-chuan-man-con-lai-2):
    /// thanh nút dòng chi tiết trong 6 hộp phiếu:
    /// BookingEditDialog, QuoteEditDialog, PurchaseEditDialog, StockDocumentEditDialog (Xuất &amp; Chuyển),
    /// StockTakeEditDialog, AreaEditDialog (tab Mặt hàng mặc định).
    /// Kiểm FillColor thật theo ThemeTokens, Icon đúng bảng §1.1, đổi bảng màu (BuiltInThemes + token vai trò riêng),
    /// bề rộng nút đủ chữ + icon không tràn thanh, nút "Giữ" và nút Xóa phiếu trên cùng không đổi Tag / không icon mới.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class ConLai2ButtonSpec
        {
            public string Name;
            public FlatButton Button;
            public string ExpectedText;
            public bool ExpectIcon;
            public string ExpectedIconName;
            public bool ExpectNullTag;
            public string ExpectedTag;
            public bool CheckParentFit;
            public Func<ThemeTokens, Color> ExpectedColor;
        }

        private static void NutChuanConLai2Tests(string db)
        {
            var admin = new UserSession
            {
                UserId = "selftest_nccl2",
                UserName = "selftest_nccl2",
                DisplayName = "Selftest NutChuanConLai2",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            UserSession savedSession = AppSession.Current;
            AppSession.Current = admin;
            try
            {
                NutChuanConLai2_VerifyDialog(
                    "BookingEditDialog (Đặt hàng)",
                    () => new BookingEditDialog(admin, null, null),
                    d =>
                    {
                        d.SuppressPopup = true;
                        d.WindowState = FormWindowState.Normal;
                    },
                    null,
                    d => new[]
                    {
                        Cl2Role("add", d.AddProductButtonForTest, "Thêm", "plus", "add", t => t.RoleAdd),
                        Cl2Role("deleteLine", d.DeleteLineButtonForTest, "Xóa dòng (F8)", "delete_row", "danger", t => t.Danger),
                        Cl2Role("importExcel", d.ImportExcelButtonForTest, "Nhập từ excel", "import", "excel", t => t.RoleExcel),
                        Cl2Role("exportExcel", d.ExportExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel),
                        Cl2Keep("deposit", d.DepositButtonForTest, "Đặt tiền trước", null, t => t.Primary, false),
                        Cl2Keep("pickRoom", d.PickRoomButtonForTest, "Chọn (F8)", null, t => t.Primary, false),
                        Cl2Keep("deleteDoc", d.DeleteButtonForTest, "Xóa", "danger", t => t.Danger, false)
                    },
                    (d, widthErrors) =>
                    {
                        float s = d.DeviceDpi / 96f;
                        VerifyMinControlWidth(widthErrors, "BookingEditDialog._txtSearch", d.SearchBoxForTest, (int)(80 * s));
                        if (d.AddProductButtonForTest.Left < d.QtyBoxForTest.Right)
                            widthErrors.Add("searchRow overlap qty(" + d.QtyBoxForTest.Right + ")>add(" + d.AddProductButtonForTest.Left + ")");
                        VerifySiblingNoOverlap(widthErrors, "BookingEditDialog.lineRow",
                            new[] { d.DeleteLineButtonForTest, d.ImportExcelButtonForTest, d.ExportExcelButtonForTest });
                    });

                NutChuanConLai2_VerifyDialog(
                    "QuoteEditDialog (Báo giá)",
                    () => QuoteEditDialog.CreateForPreview(admin),
                    null,
                    null,
                    d => new[]
                    {
                        Cl2Role("add", d.AddProductButtonForTest, "Thêm", "plus", "add", t => t.RoleAdd),
                        Cl2Role("deleteLine", d.DeleteLineButtonForTest, "Xóa dòng (F8)", "delete_row", "danger", t => t.Danger),
                        Cl2Role("importExcel", d.ImportExcelButtonForTest, "Nhập Excel", "import", "excel", t => t.RoleExcel),
                        Cl2Role("exportExcel", d.ExportExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel),
                        Cl2Keep("deleteDoc", d.DeleteButtonForTest, "Xóa", "danger", t => t.Danger, false)
                    },
                    (d, widthErrors) =>
                    {
                        float s = d.DeviceDpi / 96f;
                        VerifyMinControlWidth(widthErrors, "QuoteEditDialog._txtSearch", d.SearchBoxForTest, (int)(80 * s));
                    });

                NutChuanConLai2_VerifyDialog(
                    "PurchaseEditDialog (Phiếu nhập kho)",
                    () => PurchaseEditDialog.CreateForPreview(admin),
                    null,
                    null,
                    d => new[]
                    {
                        Cl2Role("add", d.AddProductButtonForTest, "Thêm", "plus", "add", t => t.RoleAdd),
                        Cl2Role("deleteLine", d.DeleteLineButtonForTest, "Xóa dòng (F8)", "delete_row", "danger", t => t.Danger),
                        Cl2Role("exportExcel", d.ExportExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel)
                    },
                    (d, widthErrors) =>
                    {
                        float s = d.DeviceDpi / 96f;
                        VerifyMinControlWidth(widthErrors, "PurchaseEditDialog._txtSearch", d.SearchBoxForTest, (int)(48 * s));
                        VerifyMinControlWidth(widthErrors, "PurchaseEditDialog._cboAddUnit", d.AddUnitComboForTest, (int)(32 * s));
                    });

                NutChuanConLai2_VerifyDialog(
                    "StockDocumentEditDialog (Phiếu xuất khác)",
                    () => StockDocumentEditDialog.CreateForPreview(admin, StockDocumentKind.Export),
                    null,
                    null,
                    d => new[]
                    {
                        Cl2Role("add", d.AddProductButtonForTest, "Thêm", "plus", "add", t => t.RoleAdd),
                        Cl2Role("deleteLine", d.DeleteLineButtonForTest, "Xóa dòng (F8)", "delete_row", "danger", t => t.Danger),
                        Cl2Role("exportExcel", d.ExportExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel)
                    },
                    (d, widthErrors) =>
                    {
                        float s = d.DeviceDpi / 96f;
                        VerifyMinControlWidth(widthErrors, "StockDocumentEditDialog(Export)._txtSearch", d.SearchBoxForTest, (int)(48 * s));
                    });

                NutChuanConLai2_VerifyDialog(
                    "StockDocumentEditDialog (Phiếu chuyển kho)",
                    () => StockDocumentEditDialog.CreateForPreview(admin, StockDocumentKind.Transfer),
                    null,
                    null,
                    d => new[]
                    {
                        Cl2Role("add", d.AddProductButtonForTest, "Thêm", "plus", "add", t => t.RoleAdd),
                        Cl2Role("deleteLine", d.DeleteLineButtonForTest, "Xóa dòng (F8)", "delete_row", "danger", t => t.Danger),
                        Cl2Role("exportExcel", d.ExportExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel)
                    },
                    (d, widthErrors) =>
                    {
                        float s = d.DeviceDpi / 96f;
                        VerifyMinControlWidth(widthErrors, "StockDocumentEditDialog(Transfer)._txtSearch", d.SearchBoxForTest, (int)(48 * s));
                    });

                NutChuanConLai2_VerifyDialog(
                    "StockTakeEditDialog (Phiếu kiểm kê)",
                    () => StockTakeEditDialog.CreateForPreview(admin),
                    d =>
                    {
                        // Hiện nút Mặt hàng chưa kiểm kê để kiểm đủ cả 4 nút trên thanh chi tiết.
                        d.UncountedButtonForTest.Visible = true;
                    },
                    null,
                    d => new[]
                    {
                        Cl2Role("add", d.AddProductButtonForTest, "Thêm", "plus", "add", t => t.RoleAdd),
                        Cl2Role("deleteLine", d.DeleteLineButtonForTest, "Xóa dòng (F8)", "delete_row", "danger", t => t.Danger),
                        Cl2Keep("uncounted", d.UncountedButtonForTest, "Mặt hàng chưa kiểm kê", null, t => t.Primary, true),
                        Cl2Role("importExcel", d.ImportExcelButtonForTest, "Nhập từ excel", "import", "excel", t => t.RoleExcel),
                        Cl2Role("exportExcel", d.ExportExcelButtonForTest, "Xuất excel", "export", "excel", t => t.RoleExcel)
                    },
                    (d, widthErrors) =>
                    {
                        float s = d.DeviceDpi / 96f;
                        VerifyMinControlWidth(widthErrors, "StockTakeEditDialog._txtSearch", d.SearchBoxForTest, (int)(48 * s));
                    });

                WithMenuFlagsOn(db, "SuDungMatHangMacDinh", () =>
                {
                    NutChuanConLai2_VerifyDialog(
                        "AreaEditDialog (Khu vực - Mặt hàng mặc định)",
                        () => new AreaEditDialog(admin, null, null),
                        d => { d.SuppressPopup = true; },
                        d =>
                        {
                            d.TabsForTest.SelectedTab = d.DefaultsTabForTest;
                            Application.DoEvents();
                        },
                        d => new[]
                        {
                            Cl2Role("addLine", d.AddDefaultLineButtonForTest, "Thêm dòng (F4)", "plus", "add", t => t.RoleAdd),
                            Cl2Role("deleteLine", d.DeleteDefaultLineButtonForTest, "Xóa dòng (F8)", "delete_row", "danger", t => t.Danger),
                            Cl2Keep("deleteDoc", d.DeleteButtonForTest, "Xóa", "danger", t => t.Danger, false)
                        },
                        (d, widthErrors) =>
                        {
                            VerifySiblingNoOverlap(widthErrors, "AreaEditDialog.defaultsBar",
                                new[] { d.AddDefaultLineButtonForTest, d.DeleteDefaultLineButtonForTest });
                        });
                });
            }
            finally
            {
                AppSession.Current = savedSession;
            }
        }

        private static ConLai2ButtonSpec Cl2Role(
            string name, FlatButton button, string text, string iconName, string tag, Func<ThemeTokens, Color> color)
        {
            return new ConLai2ButtonSpec
            {
                Name = name,
                Button = button,
                ExpectedText = text,
                ExpectIcon = true,
                ExpectedIconName = iconName,
                ExpectedTag = tag,
                CheckParentFit = true,
                ExpectedColor = color
            };
        }

        private static ConLai2ButtonSpec Cl2Keep(
            string name, FlatButton button, string text, string tag, Func<ThemeTokens, Color> color, bool checkParentFit)
        {
            return new ConLai2ButtonSpec
            {
                Name = name,
                Button = button,
                ExpectedText = text,
                ExpectIcon = false,
                ExpectNullTag = tag == null,
                ExpectedTag = tag,
                CheckParentFit = checkParentFit,
                ExpectedColor = color
            };
        }

        private static void NutChuanConLai2_VerifyDialog<TDialog>(
            string dialogLabel,
            Func<TDialog> createDialog,
            Action<TDialog> beforeShow,
            Action<TDialog> afterShow,
            Func<TDialog, ConLai2ButtonSpec[]> getSpecs,
            Action<TDialog, List<string>> extraWidthCheck)
            where TDialog : Form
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

                using (TDialog dlg = createDialog())
                {
                    dlg.StartPosition = FormStartPosition.Manual;
                    dlg.Location = new Point(-20000, -20000);
                    if (beforeShow != null)
                        beforeShow(dlg);
                    dlg.Show();
                    Application.DoEvents();
                    if (afterShow != null)
                        afterShow(dlg);
                    try
                    {
                        ConLai2ButtonSpec[] specs = getSpecs(dlg);
                        var buttons = new FlatButton[specs.Length];
                        for (int i = 0; i < specs.Length; i++)
                            buttons[i] = specs[i].Button;

                        // §4 #1, #2, #5: FillColor thật theo ThemeTokens, Icon đúng bảng §1.1, nút Giữ & Xóa phiếu không đổi Tag/không icon mới.
                        VerifyConLai2Colors(roleIconErrors, specs, initial);
                        foreach (ConLai2ButtonSpec sp in specs)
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
                            if (string.Equals(sp.ExpectedTag, "danger", StringComparison.Ordinal)
                                && sp.Button.Font != null && !sp.Button.Font.Bold)
                                roleIconErrors.Add(sp.Name + " danger not bold");

                            ExpectText(roleIconErrors, sp.Name, sp.Button, sp.ExpectedText);
                        }

                        // §4 #4: Bề rộng nút đủ chữ + icon sau bố cục thật và không tràn mép phải thanh chứa.
                        VerifyNoButtonClipping(widthErrors, buttons);
                        foreach (ConLai2ButtonSpec sp in specs)
                        {
                            if (!sp.CheckParentFit || sp.Button == null || !sp.Button.Visible || sp.Button.Parent == null)
                                continue;
                            int parentW = sp.Button.Parent.ClientSize.Width;
                            if (parentW > 0 && sp.Button.Right > parentW)
                                widthErrors.Add(sp.Name + " right=" + sp.Button.Right + ">bar=" + parentW);
                        }
                        if (extraWidthCheck != null)
                            extraWidthCheck(dlg, widthErrors);

                        // §4 #3 (a): Đổi sang bảng màu khác trong BuiltInThemes (Xanh Biển).
                        ThemeManager.Apply(altBuiltIn);
                        Application.DoEvents();
                        VerifyConLai2Colors(switchErrors, specs, altBuiltIn);
                        VerifyConLai2ThemeChanged(switchErrors, specs, initial, altBuiltIn);

                        // §4 #3 (b): Đổi sang bảng màu có token RoleAdd/Danger/RoleExcel riêng biệt.
                        ThemeManager.Apply(customDistinct);
                        Application.DoEvents();
                        VerifyConLai2Colors(switchErrors, specs, customDistinct);
                        VerifyConLai2ThemeChanged(switchErrors, specs, initial, customDistinct);
                    }
                    finally
                    {
                        dlg.Close();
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

            Check("Nút chuẩn còn lại 2 §4 #1-2,#5 (" + dialogLabel + "): FillColor thật theo token, Icon đúng §1.1, nút Giữ & Xóa phiếu không đổi Tag/không icon mới",
                roleIconErrors.Count == 0,
                roleIconErrors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", roleIconErrors.ToArray())));

            Check("Nút chuẩn còn lại 2 §4 #3 (" + dialogLabel + "): đổi bảng màu (BuiltInThemes + token vai trò mới) cập nhật FillColor nút theo token mới",
                switchErrors.Count == 0,
                switchErrors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", switchErrors.ToArray())));

            Check("Nút chuẩn còn lại 2 §4 #4 (" + dialogLabel + "): bề rộng nút đủ chữ + icon, không tràn thanh (không cắt chữ)",
                widthErrors.Count == 0,
                widthErrors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", widthErrors.ToArray())));
        }

        private static void VerifyConLai2Colors(List<string> errors, ConLai2ButtonSpec[] specs, ThemeTokens t)
        {
            foreach (ConLai2ButtonSpec sp in specs)
                ExpectFillColor(errors, sp.Name, sp.Button, sp.ExpectedColor(t));
        }

        private static void VerifyConLai2ThemeChanged(
            List<string> errors, ConLai2ButtonSpec[] specs, ThemeTokens initial, ThemeTokens next)
        {
            foreach (ConLai2ButtonSpec sp in specs)
            {
                if (sp.Button == null)
                    continue;
                Color c0 = sp.ExpectedColor(initial);
                Color c1 = sp.ExpectedColor(next);
                if (c0 != c1 && sp.Button.FillColor == c0)
                    errors.Add(sp.Name + " unchanged on " + next.Name);
            }
        }

        private static void VerifySiblingNoOverlap(List<string> errors, string barName, FlatButton[] ordered)
        {
            for (int i = 1; i < ordered.Length; i++)
            {
                if (ordered[i - 1] == null || ordered[i] == null)
                    continue;
                if (ordered[i].Left < ordered[i - 1].Right)
                    errors.Add(barName + " overlap " + ordered[i - 1].Text + "(" + ordered[i - 1].Right + ")>" + ordered[i].Text + "(" + ordered[i].Left + ")");
            }
        }

        private static void VerifyMinControlWidth(List<string> errors, string name, Control control, int minWidth)
        {
            if (control == null)
                errors.Add(name + " null");
            else if (control.Width < minWidth)
                errors.Add(name + " w=" + control.Width + "<min=" + minWidth);
        }
    }
}
