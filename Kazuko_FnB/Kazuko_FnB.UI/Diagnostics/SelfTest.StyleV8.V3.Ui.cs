using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest đợt V3 của spec style-v8 (giao-dien.md §5, giao-dien-them.md §2, §3, §5): nút danh mục theo việc,
    /// đầu cột lưới màu chính, STT hai chữ số, khung thẻ, cây nhóm, rút gọn chữ nút khi thanh chật.
    /// </summary>
    public static partial class SelfTest
    {
        private static void StyleV8V3Tests(string db)
        {
            StyleV8_V3_RowNumberAndShortcutText();
            StyleV8_V3_CustomerCatalog(db, BuiltInThemes.Find("Cam Nắng"));
            StyleV8_V3_CustomerCatalog(db, BuiltInThemes.Find("Xanh Biển"));
        }

        // V8-V3-1: FormatRowNumber 0 → "01", 8 → "09", 99 → "100"; StripShortcut bỏ cụm "(…)".
        private static void StyleV8_V3_RowNumberAndShortcutText()
        {
            var errors = new List<string>();
            if (CatalogView.FormatRowNumber(0) != "01") errors.Add("0=>" + CatalogView.FormatRowNumber(0));
            if (CatalogView.FormatRowNumber(8) != "09") errors.Add("8=>" + CatalogView.FormatRowNumber(8));
            if (CatalogView.FormatRowNumber(99) != "100") errors.Add("99=>" + CatalogView.FormatRowNumber(99));
            if (CatalogView.StripShortcut("Thêm mới (Insert)") != "Thêm mới") errors.Add("strip1");
            if (CatalogView.StripShortcut("Thêm mới (Insert) ▾") != "Thêm mới ▾") errors.Add("strip2");
            if (CatalogView.StripShortcut("In mã vạch") != "In mã vạch") errors.Add("strip3");
            Check("V8-V3-1: STT hai chữ số và bỏ cụm phím tắt khỏi chữ nút", errors.Count == 0,
                errors.Count == 0 ? "ok" : string.Join(" | ", errors.ToArray()));
        }

        // V8-V3-2: Danh mục khách hàng: màu nút theo việc, icon, chữ phím tắt, đầu cột Primary đậm căn giữa,
        // cây / lưới / khung dưới nằm trong CardPanel, cây vẽ kiểu style-v8, nút nhóm vuông màu theo việc.
        private static void StyleV8_V3_CustomerCatalog(string db, ThemeTokens t)
        {
            var errors = new List<string>();
            ThemeTokens saved = ThemeManager.Current;
            try
            {
                ThemeManager.Apply(t);
                string khTableId = new CatalogRepository(db).FindIdByTable("DKHACHHANG");
                using (var host = MakeOffscreenHost())
                {
                    host.Width = 1920;
                    var view = new CatalogView(db, khTableId, "Danh mục khách hàng") { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    view.ApplyTheme(t, t.Background);
                    view.PerformLayout();
                    Application.DoEvents();

                    ExpectButton(errors, "add", view.AddButtonForTest, t.RoleAdd);
                    ExpectButton(errors, "edit", view.EditButtonForTest, t.RoleEdit);
                    ExpectButton(errors, "remove", view.RemoveButtonForTest, t.Danger);
                    ExpectButton(errors, "export", view.ExcelExportButtonForTest, t.RoleExcel);
                    ExpectButton(errors, "print", view.PrintButtonForTest, t.RolePrint);
                    if (view.AddButtonForTest.Text != "Thêm mới (Insert)")
                        errors.Add("addText=" + view.AddButtonForTest.Text);

                    DataGridViewCellStyle h = view.GridForTest.ColumnHeadersDefaultCellStyle;
                    if (h.BackColor != t.Primary || h.ForeColor != t.OnPrimary)
                        errors.Add("header color");
                    if (h.Font == null || !h.Font.Bold)
                        errors.Add("header bold");
                    if (h.Alignment != DataGridViewContentAlignment.MiddleCenter)
                        errors.Add("header align=" + h.Alignment);

                    if (!InCard(view.TreeForTest)) errors.Add("tree not in card");
                    if (!InCard(view.GridForTest)) errors.Add("grid not in card");
                    if (view.BottomCardForTest == null) errors.Add("bottom card null");
                    if (view.TreeForTest.DrawMode != TreeViewDrawMode.OwnerDrawAll) errors.Add("tree draw=" + view.TreeForTest.DrawMode);
                    if (FilterTree.ResolveNodeIconName("Tất cả") != "globe") errors.Add("icon tat ca");
                    if ((view.GroupAddButtonForTest.Tag as string) != "add" || view.GroupAddButtonForTest.Width != view.GroupAddButtonForTest.Height)
                        errors.Add("group add");
                }
            }
            catch (Exception ex)
            {
                errors.Add(SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                ThemeManager.Apply(saved);
            }
            Check("V8-V3-2: Danh mục khách hàng (" + t.Name + "): nút theo việc, đầu cột màu chính, khung thẻ, cây nhóm",
                errors.Count == 0, errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }

        private static void ExpectButton(List<string> errors, string name, FlatButton b, System.Drawing.Color fill)
        {
            if (b.Icon == null)
                errors.Add(name + " no icon");
            if (b.FillColor != fill)
                errors.Add(name + " fill=" + b.FillColor.Name);
        }

        private static bool InCard(Control c)
        {
            for (Control p = c.Parent; p != null; p = p.Parent)
                if (p is CardPanel)
                    return true;
            return false;
        }
    }
}
