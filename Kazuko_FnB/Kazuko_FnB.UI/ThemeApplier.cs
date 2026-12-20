using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Tô màu cho cả cây control của một dialog/màn hình từ token của theme (không hard-code màu ở màn nghiệp vụ).
    /// Dùng thẻ chuỗi trong Control.Tag để chọn kiểu:
    ///   "surface" (Panel/Label nền thẻ), "muted" (chữ phụ), "primary" (nút chính), "danger" (nút nguy hiểm),
    ///   "header" (thanh tiêu đề nền Primary), "footer" (thanh nút cuối).
    /// Gọi lại khi ThemeManager.ThemeChanged.
    /// </summary>
    internal static class ThemeApplier
    {
        public static void Apply(Control root, ThemeTokens t)
        {
            Apply(root, t, t.Background);
        }

        /// <summary>
        /// Tô cả cây control với màu nền mặc định <paramref name="defaultBack"/> cho vùng không có Tag màu riêng
        /// (vd. <see cref="ThemeTokens.Surface"/> trong thân <see cref="Dialogs.ThemedDialog"/>).
        /// </summary>
        public static void Apply(Control root, ThemeTokens t, Color defaultBack)
        {
            ApplyOne(root, t, defaultBack);
            // InputBox tự quản TextBox bên trong (không viền); không tô đè lên nó.
            // FieldFrame/DateBox cũng tự quản control con (khung bo góc + ô nhập không viền).
            // NumericUpDown/NumberBox: ô chữ con và nút mũi tên do control cha quản (màu nền đi theo cha);
            // tô ô con như TextBox thường sẽ thêm viền thứ hai bên trong.
            if (root is InputBox || root is FieldFrame || root is NumericUpDown || root is FilterTree)
                return;
            Color childBack = root is CardPanel ? t.Surface : defaultBack;
            var grid = root as DataGridView;
            int childCount = root.Controls.Count;
            if (childCount == 0)
                return;
            // Chụp danh sách con trước khi duyệt: ApplyGrid → GridScrollBars.Attach thêm ThinScrollBar
            // vào Controls của cha và gọi BringToFront(), làm dịch chỉ số nếu duyệt trực tiếp root.Controls
            // (khiến thanh nút/ô tìm đứng sau DataGridView bị bỏ sót ở lần tô theme đầu).
            var children = new Control[childCount];
            root.Controls.CopyTo(children, 0);
            foreach (Control c in children)
            {
                // Không tô đè EditingPanel/EditingControl đang mở trong lưới (GridInputStyle quản màu và viền nhấn riêng).
                if (grid != null && ReferenceEquals(c, grid.EditingPanel))
                    continue;
                Apply(c, t, childBack);
            }
        }

        private static bool InsideCard(Control c)
        {
            for (Control p = c.Parent; p != null; p = p.Parent)
                if (p is CardPanel)
                    return true;
            return false;
        }

        private static Color SurfaceBehind(Control c, Color fallback)
        {
            for (Control p = c.Parent; p != null; p = p.Parent)
                if (p.BackColor.A == 255)
                    return p.BackColor;
            return fallback;
        }

        private static string TagOf(Control c)
        {
            return c.Tag as string;
        }

        private static void ApplyOne(Control c, ThemeTokens t, Color defaultBack)
        {
            string tag = TagOf(c);
            Color surface = t.Surface;
            Color strong = Draw.StrongBorder(t);

            var btn = c as FlatButton;
            if (btn != null)
            {
                ApplyButton(btn, t, tag);
                return;
            }

            // Nút duy nhất của app là FlatButton; Button thô (nếu lỡ có) vẫn được tô theo theme thay vì để màu hệ thống.
            var plain = c as Button;
            if (plain != null)
            {
                plain.FlatStyle = FlatStyle.Flat;
                plain.BackColor = surface;
                plain.ForeColor = t.Text;
                plain.FlatAppearance.BorderColor = strong;
                return;
            }

            var input = c as InputBox;
            if (input != null)
            {
                ApplyInput(input, t, SurfaceBehind(input, defaultBack), strong);
                return;
            }

            // Ô ngày/giờ trong hộp thoại tự lấy màu theme (nền ngoài khung theo control cha).
            var date = c as DateBox;
            if (date != null)
            {
                date.ApplyTheme(t, SurfaceBehind(date, defaultBack));
                return;
            }
            var time = c as TimeBox;
            if (time != null)
            {
                time.ApplyTheme(t, SurfaceBehind(time, defaultBack));
                return;
            }

            var grid = c as DataGridView;
            if (grid != null)
            {
                ApplyGrid(grid, t);
                return;
            }

            var tree = c as TreeView;
            if (tree != null)
            {
                tree.BackColor = surface;
                tree.ForeColor = t.Text;
                tree.LineColor = strong;
                // Cây nằm trong khung thẻ bo góc (style-v8 V3): khung đã có viền, không vẽ thêm viền thứ hai.
                if (InsideCard(tree))
                    tree.BorderStyle = BorderStyle.None;
                else
                {
                    tree.BorderStyle = BorderStyle.FixedSingle;
                    ThemedBorder.AttachNonClient(tree);
                }
                ThemedNativeParts.AttachTreeSelection(tree);
                TreeContextMenu.AttachDefault(tree); // menu chuột phải mặc định cho cây chưa có menu riêng
                return;
            }

            var list = c as ListView;
            if (list != null)
            {
                list.BackColor = surface;
                list.ForeColor = t.Text;
                list.BorderStyle = BorderStyle.FixedSingle;
                ThemedBorder.AttachNonClient(list);
                return;
            }

            var listBox = c as ListBox;
            if (listBox != null)
            {
                listBox.BackColor = surface;
                listBox.ForeColor = t.Text;
                if (listBox.BorderStyle != BorderStyle.None)
                {
                    listBox.BorderStyle = BorderStyle.FixedSingle;
                    ThemedBorder.AttachNonClient(listBox);
                }
                return;
            }

            var text = c as TextBoxBase;
            if (text != null)
            {
                FieldStyle.ApplyFill(text, t, surface); // style-v8 V4: ô khóa xám chung, ô bắt buộc nền vàng
                text.ForeColor = t.Text;
                // Viền cam theo theme (style-chung ST2), giữ viền 1px nên không đổi bố cục.
                text.BorderStyle = BorderStyle.FixedSingle;
                ThemedBorder.AttachRounded(text);
                return;
            }

            var combo = c as ComboBox;
            if (combo != null)
            {
                FieldStyle.ApplyFill(combo, t, surface);
                combo.ForeColor = t.Text;
                combo.FlatStyle = FlatStyle.Flat;
                ThemedBorder.AttachRounded(combo); // vẽ đè khung phẳng của combo bằng viền theme bo góc
                return;
            }

            var num = c as NumericUpDown;
            if (num != null)
            {
                FieldStyle.ApplyFill(num, t, surface);
                num.ForeColor = t.Text;
                num.BorderStyle = BorderStyle.FixedSingle;
                ThemedBorder.AttachRounded(num);
                return;
            }

            if (c is CheckBox || c is RadioButton)
            {
                c.BackColor = Color.Transparent;
                c.ForeColor = t.Text;
                return;
            }

            if (c is GroupBox)
            {
                // ThemedGroupBox tự vẽ khung theo token; ở đây chỉ chỉnh màu chữ/nền cho GroupBox thô còn sót.
                c.BackColor = Color.Transparent;
                c.ForeColor = t.Text;
                return;
            }

            if (c is Label)
            {
                c.BackColor = Color.Transparent;
                c.ForeColor = tag == "muted" ? t.TextMuted : tag == "header" ? t.OnPrimary : t.Text;
                return;
            }

            if (c is PictureBox)
            {
                c.BackColor = surface;
                return;
            }

            var card = c as CardPanel;
            if (card != null)
            {
                card.ApplyTheme(t);
                return;
            }

            var filterTree = c as FilterTree;
            if (filterTree != null)
            {
                filterTree.ApplyTheme(t);
                return;
            }

            if (c is Panel || c is Form || c is UserControl || c is SplitContainer || c is TableLayoutPanel || c is FlowLayoutPanel)
            {
                switch (tag)
                {
                    case "surface":
                        c.BackColor = surface;
                        break;
                    case "header":
                        c.BackColor = t.Primary;
                        c.ForeColor = t.OnPrimary;
                        break;
                    case "footer":
                        c.BackColor = Draw.Mix(t.Background, t.Primary, 0.06f);
                        break;
                    default:
                        c.BackColor = defaultBack;
                        break;
                }
                if (!(c is Form))
                    c.ForeColor = t.Text;
            }
        }

        /// <summary>
        /// Tô nút theo spec style-chung: mọi nút cùng kiểu cam 3D (S1) bất kể tag ("primary", "muted", rỗng…);
        /// "danger" = nền đỏ, chữ trắng đậm (S2); "selected" = cam, vẽ lún (nút bật/tắt đang chọn).
        /// Spec style-v8: tag vai trò "add", "edit", "excel", "print", "neutral" lấy màu theo <see cref="RoleColor"/>, chữ trắng.
        /// </summary>
        public static void ApplyButton(FlatButton b, ThemeTokens t, string tag)
        {
            b.SurfaceColor = SurfaceBehind(b, t.Background);
            b.BorderColor = Color.Empty;
            bool danger = tag == "danger";
            Color role = RoleColor(t, tag);
            if (!role.IsEmpty)
            {
                b.FillColor = role;
                b.TextColor = Color.White;
            }
            else
            {
                b.FillColor = t.Primary;
                b.TextColor = t.OnPrimary;
            }
            b.Selected = tag == "selected";
            SetBold(b, danger);
            b.Invalidate();
        }

        /// <summary>
        /// Màu nút theo việc (spec style-v8 V8-1, V8-2): "danger" đỏ, "add" xanh lá, "edit" xanh dương, "excel" xanh rêu,
        /// "print" tím, "neutral" xám (nút Đóng). Tag khác trả Empty = nút cam như S1.
        /// </summary>
        internal static Color RoleColor(ThemeTokens t, string tag)
        {
            switch (tag)
            {
                case "danger": return t.Danger;
                case "add": return t.RoleAdd;
                case "edit": return t.RoleEdit;
                case "excel": return t.RoleExcel;
                case "print": return t.RolePrint;
                case "neutral": return t.Neutral;
                default: return Color.Empty;
            }
        }

        /// <summary>Đổi đậm/thường cho chữ nút; chỉ tạo Font mới khi kiểu thực sự đổi và font hỗ trợ kiểu đó (icon font chỉ có Regular).</summary>
        private static void SetBold(FlatButton b, bool bold)
        {
            Font f = b.Font;
            if (f == null || f.Bold == bold)
                return;
            FontStyle style = bold ? (f.Style | FontStyle.Bold) : (f.Style & ~FontStyle.Bold);
            if (!f.FontFamily.IsStyleAvailable(style))
                return;
            b.Font = new Font(f, style);
        }

        /// <summary>Tô một ô nhập bo góc: surface = màu nền phía sau (lộ ra ở góc bo), border = màu viền khi chưa focus.</summary>
        public static void ApplyInput(InputBox box, ThemeTokens t, Color surface, Color border)
        {
            box.SurfaceColor = surface;
            box.FieldColor = FieldStyle.OpenFill(box, t, t.Surface);
            box.BorderColor = border;
            box.FocusColor = t.Primary;
            box.TextColor = t.Text;
            box.MutedColor = t.TextMuted;
            box.ApplyColors();
        }

        private static readonly ConditionalWeakTable<DataGridView, object> HeaderBorderAttached =
            new ConditionalWeakTable<DataGridView, object>();

        private static void AttachHeaderBorder(DataGridView grid)
        {
            object ignored;
            if (HeaderBorderAttached.TryGetValue(grid, out ignored))
                return;
            HeaderBorderAttached.Add(grid, new object());
            grid.CellPainting += PaintHeaderBorder;
        }

        private static void PaintHeaderBorder(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex != -1)
                return;
            var grid = (DataGridView)sender;
            if (grid.ColumnHeadersBorderStyle == DataGridViewHeaderBorderStyle.None)
                return;
            e.Paint(e.CellBounds, e.PaintParts & ~DataGridViewPaintParts.Border);
            Color baseColor = e.CellStyle != null && !e.CellStyle.BackColor.IsEmpty
                ? e.CellStyle.BackColor
                : ThemeManager.Current.Primary;
            using (var pen = new Pen(Draw.Darken(baseColor, 0.15f), 1f))
            {
                e.Graphics.DrawLine(pen, e.CellBounds.Right - 1, e.CellBounds.Top, e.CellBounds.Right - 1, e.CellBounds.Bottom - 1);
                e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right - 1, e.CellBounds.Bottom - 1);
            }
            e.Handled = true;
        }

        /// <summary>Nền dòng dữ liệu của mọi bảng: trắng (Chiến chốt 14/12).</summary>
        public static Color GridRowBack(ThemeTokens t) { return Draw.Lighten(t.Surface, 1f); }

        /// <summary>Nền dòng đang chọn: màu chính nhạt đi một chút (14/12), chữ trắng vẫn đọc được.</summary>
        public static Color GridSelectionBack(ThemeTokens t) { return Draw.Lighten(t.Primary, 0.12f); }

        public static void ApplyGrid(DataGridView g, ThemeTokens t)
        {
            g.EnableHeadersVisualStyles = false;
            g.BorderStyle = BorderStyle.FixedSingle;
            ThemedBorder.AttachGrid(g); // viền cam đè lên viền đen của lưới, không đổi bố cục (S4)
            ThemedNativeParts.AttachGridChecks(g);
            AttachHeaderBorder(g);
            GridEmptyState.Attach(g);
            GridContextMenu.AttachDefault(g); // menu chuột phải mặc định cho bảng chưa có menu riêng
            GridInputStyle.Attach(g, t);
            g.BackgroundColor = t.Surface;
            g.GridColor = Draw.Mix(t.Border, t.Surface, 0.4f);
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            g.ColumnHeadersDefaultCellStyle.BackColor = t.Primary;
            g.ColumnHeadersDefaultCellStyle.ForeColor = t.OnPrimary;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = t.Primary;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = t.OnPrimary;
            g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            Font hdrFont = g.ColumnHeadersDefaultCellStyle.Font ?? g.Font;
            if (hdrFont == null)
                g.ColumnHeadersDefaultCellStyle.Font = AppFonts.Bold(ThemeManager.BodyFontSize);
            else if (!hdrFont.Bold)
                g.ColumnHeadersDefaultCellStyle.Font = AppFonts.Bold(hdrFont.Size);
            g.RowHeadersDefaultCellStyle.BackColor = Draw.Mix(t.Surface, t.Primary, 0.10f);
            // Ô đầu hàng đang chọn: không để màu chọn mặc định (xanh hệ thống) cạnh hàng chọn màu Primary.
            g.RowHeadersDefaultCellStyle.SelectionBackColor = Draw.Mix(t.Surface, t.Primary, 0.35f);
            g.RowHeadersDefaultCellStyle.SelectionForeColor = t.Text;
            g.DefaultCellStyle.BackColor = GridRowBack(t);
            g.DefaultCellStyle.ForeColor = t.Text;
            g.DefaultCellStyle.SelectionBackColor = GridSelectionBack(t);
            g.DefaultCellStyle.SelectionForeColor = t.OnPrimary;
            g.AlternatingRowsDefaultCellStyle.BackColor = GridRowBack(t);
            g.AlternatingRowsDefaultCellStyle.SelectionBackColor = GridSelectionBack(t);
            g.AlternatingRowsDefaultCellStyle.SelectionForeColor = t.OnPrimary;
            g.ForeColor = t.Text;
            GridScrollBars.Attach(g);
            g.Invalidate();
        }
    }
}
