using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Vẽ theo theme những phần Windows tự vẽ bên trong lưới và cây: ô tích của cột checkbox, dòng đang chọn của cây.
    /// Màu lấy từ theme lúc vẽ nên đổi bảng màu không cần gắn lại.
    /// </summary>
    internal static class ThemedNativeParts
    {
        private static readonly ConditionalWeakTable<Control, object> Attached = new ConditionalWeakTable<Control, object>();

        private static bool MarkAttached(Control c)
        {
            object ignored;
            if (Attached.TryGetValue(c, out ignored))
                return false;
            Attached.Add(c, new object());
            return true;
        }

        public static void AttachGridChecks(DataGridView grid)
        {
            if (MarkAttached(grid))
                grid.CellPainting += PaintCheckCell;
        }

        /// <summary>Chỉ gắn cho cây chưa tự vẽ: cây có DrawNode riêng giữ nguyên.</summary>
        public static void AttachTreeSelection(TreeView tree)
        {
            if (tree.DrawMode != TreeViewDrawMode.Normal || !MarkAttached(tree))
                return;
            tree.DrawMode = TreeViewDrawMode.OwnerDrawText;
            tree.DrawNode += PaintTreeNode;
        }

        private static void PaintCheckCell(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var grid = (DataGridView)sender;
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || !(grid.Columns[e.ColumnIndex] is DataGridViewCheckBoxColumn))
                return;

            e.Paint(e.CellBounds, e.PaintParts & ~DataGridViewPaintParts.ContentForeground);
            e.Handled = true;

            ThemeTokens t = ThemeManager.Current;
            object value = e.FormattedValue;
            bool unknown = value is CheckState && (CheckState)value == CheckState.Indeterminate;
            bool on = unknown || (value is bool && (bool)value) || (value is CheckState && (CheckState)value == CheckState.Checked);
            float s = grid.DeviceDpi / 96f;
            int size = (int)Math.Round(15 * s);
            var box = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - size) / 2,
                e.CellBounds.Y + (e.CellBounds.Height - size) / 2, size, size);

            Graphics g = e.Graphics;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Draw.Rounded(new RectangleF(box.X, box.Y, box.Width - 1, box.Height - 1), 3f * s))
            {
                using (var fill = new SolidBrush(on ? t.Primary : t.Surface))
                    g.FillPath(fill, path);
                // Viền sáng khi ô đã tích để vẫn nổi trên dòng đang chọn (nền Primary).
                using (var pen = new Pen(on ? t.OnPrimary : Draw.FieldBorder(t), Math.Max(1.5f, 1.5f * s)))
                    g.DrawPath(pen, path);
            }
            if (on)
            {
                using (var pen = new Pen(t.OnPrimary, Math.Max(2f, 2f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    if (unknown)
                        g.DrawLine(pen, box.X + size * 0.28f, box.Y + size * 0.5f, box.X + size * 0.72f, box.Y + size * 0.5f);
                    else
                        g.DrawLines(pen, new[]
                        {
                            new PointF(box.X + size * 0.24f, box.Y + size * 0.52f),
                            new PointF(box.X + size * 0.43f, box.Y + size * 0.72f),
                            new PointF(box.X + size * 0.77f, box.Y + size * 0.30f)
                        });
                }
            }
            g.SmoothingMode = old;
        }

        private static void PaintTreeNode(object sender, DrawTreeNodeEventArgs e)
        {
            if (e.Node == null || e.Bounds.IsEmpty || (e.State & TreeNodeStates.Selected) == 0)
            {
                e.DrawDefault = true;
                return;
            }

            var tree = (TreeView)sender;
            ThemeTokens t = ThemeManager.Current;
            Font font = e.Node.NodeFont ?? tree.Font;
            int width = TextRenderer.MeasureText(e.Node.Text, font).Width;
            var rect = new Rectangle(e.Bounds.X, e.Bounds.Y, Math.Max(width, e.Bounds.Width), e.Bounds.Height);
            using (var back = new SolidBrush(t.Primary))
                e.Graphics.FillRectangle(back, rect);
            TextRenderer.DrawText(e.Graphics, e.Node.Text, font, rect, t.OnPrimary,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }
}
