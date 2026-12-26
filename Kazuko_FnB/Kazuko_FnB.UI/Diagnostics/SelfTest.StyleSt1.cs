using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest đợt ST1 của spec style chung (docs/specs/style-chung.md): nút cam 3D (S1), nút Xóa đỏ chữ đậm (S2),
    /// viền cam cho lưới/cây/danh sách/tab (S4).
    /// </summary>
    public static partial class SelfTest
    {
        private static void StyleSt1Tests(string db)
        {
            ThemeTokens saved = ThemeManager.Current;
            try
            {
                StyleSt1_ButtonPaint();
                StyleSt1_ApplyButtonTags();
                StyleSt1_Screens(db);
                StyleSt1_Borders();
            }
            finally
            {
                if (!ReferenceEquals(ThemeManager.Current, saved))
                    ThemeManager.Apply(saved);
            }
        }

        // ST1-1: vẽ được mọi trạng thái; nút phẳng một màu (theo-kivaro), nút đang chọn khác màu nút thường.
        private static void StyleSt1_ButtonPaint()
        {
            string detail = "";
            bool ok = true;
            try
            {
                using (var b = new FlatButton { Text = "Thử", Size = new Size(120, 40), FillColor = Color.FromArgb(234, 102, 24), SurfaceColor = Color.White })
                {
                    int upTop = PixelSum(RenderButton(b), 60, 9);
                    int upBottom = PixelSum(RenderButton(b), 60, 31);
                    b.Selected = true;
                    int selTop = PixelSum(RenderButton(b), 60, 9);
                    int selBottom = PixelSum(RenderButton(b), 60, 31);
                    b.Selected = false;
                    b.Enabled = false;
                    RenderButton(b).Dispose();
                    ok = upTop == upBottom && selTop == selBottom && upTop != selTop;
                    detail = "up=" + upTop + "/" + upBottom + ", sel=" + selTop + "/" + selBottom;
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("ST1-1: FlatButton vẽ phẳng (trên dưới cùng màu; đang chọn khác màu; disabled vẽ được)", ok, detail);
        }

        // ST1-2: mọi tag ngoài danger ra cam; danger đỏ, chữ trắng đậm; đổi theme đổi màu.
        private static void StyleSt1_ApplyButtonTags()
        {
            bool ok = true;
            string detail = "";
            foreach (ThemeTokens t in new[] { BuiltInThemes.Orange, BuiltInThemes.Ocean })
            {
                foreach (string tag in new[] { "primary", "muted", "", null, "selected" })
                {
                    using (var b = new FlatButton { Text = "X" })
                    {
                        ThemeApplier.ApplyButton(b, t, tag);
                        bool one = b.FillColor == t.Primary && b.TextColor == t.OnPrimary && !b.Font.Bold
                            && b.Selected == (tag == "selected");
                        if (!one)
                        {
                            ok = false;
                            detail += t.Name + ":" + (tag ?? "null") + " ";
                        }
                    }
                }
                using (var d = new FlatButton { Text = "Xóa" })
                {
                    ThemeApplier.ApplyButton(d, t, "danger");
                    bool dOk = d.FillColor == t.Danger && d.TextColor == Color.White && d.Font.Bold;
                    ThemeApplier.ApplyButton(d, t, "primary");
                    dOk = dOk && !d.Font.Bold && d.FillColor == t.Primary;
                    if (!dOk)
                    {
                        ok = false;
                        detail += t.Name + ":danger ";
                    }
                }
            }
            Check("ST1-2: ApplyButton primary/muted/rỗng/null/selected → cam; danger → đỏ, chữ trắng đậm; theo theme", ok, SingleLine(detail));
        }

        // ST1-3: các màn mẫu: nút "Xóa…" là đỏ đậm, nút khác cam; lưới/cây/danh sách có viền theme.
        private static void StyleSt1_Screens(string db)
        {
            UserSession admin = CreateReportB0AdminSession(db);
            var problems = new List<string>();
            int buttons = 0;
            int deletes = 0;
            int bordered = 0;
            string khTableId = new CatalogRepository(db).FindIdByTable("DKHACHHANG");

            var factories = new List<KeyValuePair<string, Func<Control>>>
            {
                new KeyValuePair<string, Func<Control>>("CatalogKH", () => new CatalogView(db, khTableId, "Danh mục khách hàng")),
                new KeyValuePair<string, Func<Control>>("BookingList", () => new BookingListView(db) { SuppressPopup = true }),
                new KeyValuePair<string, Func<Control>>("StockExport", () => new StockDocumentListView(admin, StockDocumentKind.Export) { SuppressPopup = true }),
                new KeyValuePair<string, Func<Control>>("Inventory", () => new InventoryView(admin, true) { SuppressPopup = true })
            };

            foreach (KeyValuePair<string, Func<Control>> f in factories)
            {
                try
                {
                    using (Form host = MakeOffscreenHost())
                    {
                        host.ClientSize = new Size(1280, 720);
                        Control view = f.Value();
                        view.Dock = DockStyle.Fill;
                        host.Controls.Add(view);
                        host.Show();
                        Application.DoEvents();
                        InspectStyleSt1(host, f.Key, problems, ref buttons, ref deletes, ref bordered);
                    }
                }
                catch (Exception ex)
                {
                    problems.Add(f.Key + "(ex):" + ex.GetType().Name);
                }
            }

            try
            {
                using (var dlg = new UserManagerDialog(admin))
                {
                    dlg.StartPosition = FormStartPosition.Manual;
                    dlg.Location = new Point(-20000, -20000);
                    dlg.ShowInTaskbar = false;
                    dlg.Show();
                    Application.DoEvents();
                    InspectStyleSt1(dlg, "UserManager", problems, ref buttons, ref deletes, ref bordered);
                    dlg.Close();
                }
            }
            catch (Exception ex)
            {
                problems.Add("UserManager(ex):" + ex.GetType().Name);
            }

            Check("ST1-3: màn mẫu: nút Xóa đỏ chữ đậm, nút khác cam; lưới/cây/danh sách gắn viền theme",
                problems.Count == 0 && buttons > 0 && deletes > 0 && bordered > 0,
                SingleLine("buttons=" + buttons + ", xoa=" + deletes + ", bordered=" + bordered + ", lỗi=" + string.Join(" | ", problems.ToArray())));
        }

        private static void InspectStyleSt1(Control root, string screen, List<string> problems, ref int buttons, ref int deletes, ref int bordered)
        {
            ThemeTokens t = ThemeManager.Current;
            var stack = new Stack<Control>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                Control c = stack.Pop();
                foreach (Control child in c.Controls)
                    stack.Push(child);

                var b = c as FlatButton;
                // Ngoại lệ có chủ đích: nút đóng "×" trên thanh tiêu đề cam (khung mã vạch) tô đậm hơn nền tiêu đề.
                if (b != null && !string.IsNullOrEmpty(b.Text) && b.Text.Trim() != "×")
                {
                    buttons++;
                    bool isDelete = b.Text.TrimStart().StartsWith("Xóa", StringComparison.Ordinal);
                    if (isDelete)
                    {
                        deletes++;
                        if (b.FillColor != t.Danger || !b.Font.Bold)
                            problems.Add(screen + ":'" + b.Text + "' không đỏ đậm");
                    }
                    else
                    {
                        // style-v8 V8-1 (Chiến duyệt 13/12, thay S1): nút thanh công cụ mang màu theo việc qua Tag;
                        // Tag không có màu riêng thì vẫn cam như S1.
                        Color roleColor = ThemeApplier.RoleColor(t, b.Tag as string);
                        Color expectedFill = roleColor.IsEmpty ? t.Primary : roleColor;
                        // Nút "Làm mới" dạng icon trên cây nhóm (FilterTree) tô t.Info theo style-v8 V3.
                        if (roleColor.IsEmpty && b.AccessibleName == "Làm mới" && b.Parent != null && IsInsideFilterTree(b))
                            expectedFill = t.Info;
                        if (b.FillColor != expectedFill)
                            problems.Add(screen + ":'" + b.Text + "' sai màu theo việc (tag=" + (b.Tag as string) + ")");
                    }
                    continue;
                }

                if (c is DataGridView || c is TreeView || c is ListView || c is ListBox)
                {
                    var hasBorder = BorderStyleOf(c) != BorderStyle.None;
                    if (hasBorder)
                    {
                        if (ThemedBorder.IsAttached(c))
                            bordered++;
                        else if (c.Visible)
                            problems.Add(screen + ":" + c.GetType().Name + " viền hệ thống");
                    }
                }
            }
        }

        private static bool IsInsideFilterTree(Control c)
        {
            for (Control p = c.Parent; p != null; p = p.Parent)
                if (p is FilterTree)
                    return true;
            return false;
        }

        private static BorderStyle BorderStyleOf(Control c)
        {
            var g = c as DataGridView;
            if (g != null) return g.BorderStyle;
            var tv = c as TreeView;
            if (tv != null) return tv.BorderStyle;
            var lv = c as ListView;
            if (lv != null) return lv.BorderStyle;
            var lb = c as ListBox;
            if (lb != null) return lb.BorderStyle;
            return BorderStyle.None;
        }

        // ST1-4: viền lưới và khung tab là màu theme, không phải đen hệ thống.
        private static void StyleSt1_Borders()
        {
            bool ok;
            string detail;
            try
            {
                ThemeTokens t = ThemeManager.Current;
                Color expected = Draw.FieldBorder(t);
                Color gridEdge;
                Color tabEdge;
                using (Form host = MakeOffscreenHost())
                {
                    host.ClientSize = new Size(400, 300);
                    var grid = new DataGridView { Bounds = new Rectangle(10, 10, 200, 120) };
                    grid.Columns.Add("A", "A");
                    var tabs = new ThemedTabControl { Bounds = new Rectangle(10, 140, 300, 140) };
                    tabs.TabPages.Add("Một");
                    tabs.TabPages.Add("Hai");
                    host.Controls.Add(grid);
                    host.Controls.Add(tabs);
                    host.Show();
                    ThemeApplier.ApplyGrid(grid, t);
                    Application.DoEvents();
                    using (var bmp = new Bitmap(grid.Width, grid.Height))
                    {
                        grid.DrawToBitmap(bmp, new Rectangle(0, 0, grid.Width, grid.Height));
                        gridEdge = bmp.GetPixel(0, grid.Height / 2);
                    }
                    using (var bmp = new Bitmap(tabs.Width, tabs.Height))
                    {
                        tabs.DrawToBitmap(bmp, new Rectangle(0, 0, tabs.Width, tabs.Height));
                        // style-v8-2 §1: khung trang tab vẽ 1px màu Border sát mép control (x = 0), lấy mẫu giữa chiều cao trang.
                        Rectangle page = tabs.DisplayRectangle;
                        tabEdge = bmp.GetPixel(0, Math.Min(tabs.Height - 1, page.Top + page.Height / 2));
                    }
                }
                Color expectedTab = t.Border; // style-v8-2 §1 (đường kẻ dải tab/khung trang màu Border)
                ok = SameRgb(gridEdge, expected) && SameRgb(tabEdge, expectedTab);
                detail = "expected=" + Hex(expected) + ", grid=" + Hex(gridEdge) + ", expectedTab=" + Hex(expectedTab) + ", tab=" + Hex(tabEdge);
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("ST1-4: viền lưới và khung ThemedTabControl là màu viền theme (không đen hệ thống)", ok, detail);
        }

        private static Bitmap RenderButton(FlatButton b)
        {
            var bmp = new Bitmap(b.Width, b.Height);
            b.DrawToBitmap(bmp, new Rectangle(0, 0, b.Width, b.Height));
            return bmp;
        }

        private static int PixelSum(Bitmap bmp, int x, int y)
        {
            using (bmp)
            {
                Color c = bmp.GetPixel(x, y);
                return c.R + c.G + c.B;
            }
        }

        private static bool SameRgb(Color a, Color b)
        {
            return Math.Abs(a.R - b.R) <= 2 && Math.Abs(a.G - b.G) <= 2 && Math.Abs(a.B - b.B) <= 2;
        }

        private static string Hex(Color c)
        {
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }
    }
}
