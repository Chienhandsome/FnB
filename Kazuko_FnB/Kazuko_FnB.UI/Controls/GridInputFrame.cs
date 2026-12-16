using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Vẽ khung textfield bo góc bên trong các ô nhập sửa được (chữ/số và ComboBox) trên <see cref="DataGridView"/>
    /// (spec icon-menu-o-nhap-nut-combo, giao-dien.md §2).
    /// Tôn trọng <see cref="DataGridViewCellPaintingEventArgs.Handled"/> của handler khác (ô tích, tiêu đề, màn tự vẽ),
    /// giữ dấu lỗi <see cref="DataGridViewCellPaintingEventArgs.ErrorText"/> và không vẽ chồng khi ô đang gõ.
    /// </summary>
    internal static class GridInputFrame
    {
        internal static bool IsFramedCell(DataGridView grid, int rowIndex, int columnIndex)
        {
            if (!GridInputStyle.IsEditableCell(grid, rowIndex, columnIndex))
                return false;
            DataGridViewCell cell = grid.Rows[rowIndex].Cells[columnIndex];
            return cell is DataGridViewTextBoxCell || cell is DataGridViewComboBoxCell;
        }

        internal static Rectangle ComputeFrameBounds(Rectangle cellBounds, float scale, int fontHeight)
        {
            const int rightBorder = 1;
            const int bottomBorder = 1;
            int availW = cellBounds.Width - rightBorder;
            int availH = cellBounds.Height - bottomBorder;
            if (availW <= 6 || availH <= 6)
                return Rectangle.Empty;

            int padX = Math.Max(2, (int)Math.Round(3f * scale, MidpointRounding.AwayFromZero));
            int desiredPadY = Math.Max(2, (int)Math.Round(2f * scale, MidpointRounding.AwayFromZero));
            int safeFontH = fontHeight > 0 ? fontHeight : (int)Math.Ceiling(16f * scale);
            int maxPadY = Math.Max(1, (availH - safeFontH - 2) / 2);
            int padY = Math.Min(desiredPadY, maxPadY);

            int w = availW - padX * 2;
            int h = availH - padY * 2;
            if (w < 6 || h < 6)
                return Rectangle.Empty;
            return new Rectangle(cellBounds.X + padX, cellBounds.Y + padY, w, h);
        }

        internal static void OnCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e == null || e.Handled)
                return;
            var grid = sender as DataGridView;
            if (grid == null || grid.IsDisposed)
                return;
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;
            if (!IsFramedCell(grid, e.RowIndex, e.ColumnIndex))
                return;
            if (grid.IsCurrentCellInEditMode
                && grid.CurrentCellAddress.X == e.ColumnIndex
                && grid.CurrentCellAddress.Y == e.RowIndex)
                return;

            float scale = Math.Max(1f, grid.DeviceDpi / 96f);
            Font font = (e.CellStyle != null && e.CellStyle.Font != null) ? e.CellStyle.Font : grid.Font;
            Rectangle frame = ComputeFrameBounds(e.CellBounds, scale, font != null ? font.Height : 0);
            if (frame.IsEmpty)
                return;

            DataGridViewPaintParts baseParts = e.PaintParts & (
                DataGridViewPaintParts.Background
                | DataGridViewPaintParts.SelectionBackground
                | DataGridViewPaintParts.Border);
            if (baseParts != DataGridViewPaintParts.None)
                e.Paint(e.CellBounds, baseParts);

            ThemeTokens tokens = ThemeManager.Current;
            Color explicitBack;
            Color fillColor = GridInputStyle.TryGetExplicitBackColor(grid, e.RowIndex, e.ColumnIndex, out explicitBack)
                ? explicitBack
                : tokens.GridEditingFill;
            Color borderColor = Draw.FieldBorder(tokens);

            Graphics g = e.Graphics;
            SmoothingMode oldSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            try
            {
                var rectF = new RectangleF(frame.X + 0.5f, frame.Y + 0.5f, frame.Width - 1f, frame.Height - 1f);
                float maxRadius = Math.Min(frame.Width, frame.Height) / 2f;
                float radius = Math.Min(4f * scale, Math.Max(0f, maxRadius - 0.5f));
                using (GraphicsPath path = Draw.Rounded(rectF, radius))
                {
                    using (var fill = new SolidBrush(fillColor))
                        g.FillPath(fill, path);
                    using (var pen = new Pen(borderColor, 1f))
                        g.DrawPath(pen, path);
                }
            }
            finally
            {
                g.SmoothingMode = oldSmoothing;
            }

            DataGridViewCell cell = grid.Rows[e.RowIndex].Cells[e.ColumnIndex];
            bool isCombo = cell is DataGridViewComboBoxCell;
            int arrowW = 0;
            if (isCombo)
            {
                arrowW = Math.Min(
                    Math.Max(16, (int)Math.Round(18f * scale, MidpointRounding.AwayFromZero)),
                    Math.Max(10, frame.Width / 2));
                var arrowRect = new Rectangle(
                    frame.Right - arrowW - 1,
                    frame.Y + 1,
                    arrowW,
                    Math.Max(1, frame.Height - 2));
                FieldArrow.DrawArrow(g, arrowRect, FieldArrow.ColorFor(grid.Enabled), scale);
            }

            if ((e.PaintParts & DataGridViewPaintParts.ContentForeground) != 0)
            {
                string text = e.FormattedValue == null
                    ? ""
                    : (Convert.ToString(e.FormattedValue, CultureInfo.CurrentCulture) ?? "");
                if (text.Length > 0 && font != null)
                {
                    int textPadX = Math.Max(4, (int)Math.Round(5f * scale, MidpointRounding.AwayFromZero));
                    int left = frame.X + textPadX;
                    int right = frame.Right - (isCombo ? arrowW + 2 : textPadX);
                    if (right > left)
                    {
                        var textRect = new Rectangle(left, frame.Y + 1, right - left, Math.Max(1, frame.Height - 2));
                        bool selected = (e.State & DataGridViewElementStates.Selected) != 0;
                        Color foreColor = ResolveForeColor(e.CellStyle, tokens, selected);
                        DataGridViewContentAlignment align = e.CellStyle != null
                            ? e.CellStyle.Alignment
                            : DataGridViewContentAlignment.MiddleLeft;
                        TextRenderer.DrawText(g, text, font, textRect, foreColor, AlignmentToFlags(align));
                    }
                }
            }

            if (!string.IsNullOrEmpty(e.ErrorText) && (e.PaintParts & DataGridViewPaintParts.ErrorIcon) != 0)
                e.Paint(e.CellBounds, DataGridViewPaintParts.ErrorIcon);

            e.Handled = true;
        }

        private static Color ResolveForeColor(DataGridViewCellStyle style, ThemeTokens tokens, bool selected)
        {
            if (selected)
                return tokens.Text;
            if (style != null && !style.ForeColor.IsEmpty)
                return style.ForeColor;
            return tokens.Text;
        }

        private static TextFormatFlags AlignmentToFlags(DataGridViewContentAlignment alignment)
        {
            TextFormatFlags flags = TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix
                | TextFormatFlags.NoPadding;

            switch (alignment)
            {
                case DataGridViewContentAlignment.TopLeft:
                    return flags | TextFormatFlags.Top | TextFormatFlags.Left;
                case DataGridViewContentAlignment.TopCenter:
                    return flags | TextFormatFlags.Top | TextFormatFlags.HorizontalCenter;
                case DataGridViewContentAlignment.TopRight:
                    return flags | TextFormatFlags.Top | TextFormatFlags.Right;
                case DataGridViewContentAlignment.MiddleCenter:
                    return flags | TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter;
                case DataGridViewContentAlignment.MiddleRight:
                    return flags | TextFormatFlags.VerticalCenter | TextFormatFlags.Right;
                case DataGridViewContentAlignment.BottomLeft:
                    return flags | TextFormatFlags.Bottom | TextFormatFlags.Left;
                case DataGridViewContentAlignment.BottomCenter:
                    return flags | TextFormatFlags.Bottom | TextFormatFlags.HorizontalCenter;
                case DataGridViewContentAlignment.BottomRight:
                    return flags | TextFormatFlags.Bottom | TextFormatFlags.Right;
                case DataGridViewContentAlignment.MiddleLeft:
                default:
                    return flags | TextFormatFlags.VerticalCenter | TextFormatFlags.Left;
            }
        }
    }
}
