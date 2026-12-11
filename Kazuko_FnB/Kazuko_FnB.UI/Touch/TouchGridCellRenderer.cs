using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Vẽ ô lưới POS cảm ứng theo thiết lập cột của người dùng (banh-rang.md §3).
    /// Dùng chung giữa TouchPagedGrid (khi đã có thiết lập) và ô xem trước trong hộp Thiết lập cột hiển thị.
    /// </summary>
    internal static class TouchGridCellRenderer
    {
        private sealed class RenderEntry
        {
            public string Text;
            public Color ForeColor;
            public bool Bold;
            public bool Italic;
            public float BaseFontSize;
            public float FittedFontSize;
            public int MeasuredHeight;
            public int MeasuredWidth;
        }

        /// <summary>
        /// Tính màu nền thực tế của ô theo thiết lập:
        /// MÀU Ô chỉ thay màu nền mặc định; giữ nguyên màu trạng thái (bàn đang dùng/tạm tính, dòng đang chọn, tạm khóa) và màu dữ liệu (MAUSAC).
        /// </summary>
        public static Color ResolveCellBackColor(TouchGridTile tile, int itemIndex, TouchGridConfig config)
        {
            if (tile == null)
                return TouchPalette.DefaultItemBack;

            if (tile.IsLineRow)
            {
                if (tile.IsSelected)
                    return TouchPalette.SelectedLineBack;
                if (config != null && config.CellBackColorArgb != 0)
                    return TouchPalette.FromArgbOrFallback(config.CellBackColorArgb, TouchPalette.BillSurface);
                return (itemIndex % 2 == 1) ? TouchPalette.AlternateLineBack : TouchPalette.BillSurface;
            }

            if (tile.PreserveBackColor && !tile.BackColor.IsEmpty)
                return tile.BackColor;
            if (config != null && config.CellBackColorArgb != 0)
                return TouchPalette.FromArgbOrFallback(config.CellBackColorArgb, TouchPalette.DefaultItemBack);
            return tile.BackColor.IsEmpty ? TouchPalette.DefaultItemBack : tile.BackColor;
        }

        public static void DrawConfiguredCell(
            Graphics g,
            Rectangle rect,
            TouchGridTile tile,
            int itemIndex,
            TouchGridConfig config,
            Color selectedBorderColor,
            float dpiScale,
            bool pressed)
        {
            if (rect.Width < 4 || rect.Height < 4 || tile == null || config == null)
                return;

            Color baseFill = ResolveCellBackColor(tile, itemIndex, config);
            Color effectiveFill = pressed ? TouchPalette.PressedShade(baseFill) : baseFill;
            Rectangle face;

            if (tile.IsLineRow)
            {
                using (var br = new SolidBrush(effectiveFill))
                    g.FillRectangle(br, rect);
                using (var pen = new Pen(
                    tile.IsSelected ? TouchPalette.WarningButtonBack : TouchPalette.LineSeparator,
                    tile.IsSelected ? 2f * dpiScale : 1f))
                {
                    g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
                }
                int inset = tile.IsSelected ? Math.Max(2, (int)Math.Ceiling(2f * dpiScale)) : 1;
                face = new Rectangle(
                    rect.X + inset,
                    rect.Y + inset,
                    Math.Max(2, rect.Width - inset * 2),
                    Math.Max(2, rect.Height - inset * 2));
            }
            else
            {
                face = Touch3DSurface.DrawRaisedSurface(
                    g,
                    new RectangleF(rect.X, rect.Y, rect.Width, rect.Height),
                    baseFill,
                    selectedBorderColor,
                    dpiScale,
                    Touch3DStyle.Tile,
                    true,
                    pressed,
                    false,
                    tile.IsSelected);
            }

            int padX = Math.Max(4, (int)(6 * dpiScale));
            int padY = Math.Max(2, (int)(3 * dpiScale));
            var inner = new Rectangle(
                face.X + padX,
                face.Y + padY,
                Math.Max(4, face.Width - padX * 2),
                Math.Max(4, face.Height - padY * 2));

            var leftEntries = new List<RenderEntry>();
            var rightEntries = new List<RenderEntry>();
            CollectEntries(tile, config, effectiveFill, leftEntries, rightEntries);

            if (leftEntries.Count == 0 && rightEntries.Count == 0)
                return;

            bool hasRight = rightEntries.Count > 0;
            bool hasLeft = leftEntries.Count > 0;

            int rightW = 0;
            if (hasRight)
            {
                FitStackVertically(g, rightEntries, inner.Height);
                int maxW = 0;
                for (int i = 0; i < rightEntries.Count; i++)
                {
                    if (rightEntries[i].MeasuredWidth > maxW)
                        maxW = rightEntries[i].MeasuredWidth;
                }
                int extra = Math.Max(2, (int)(4 * dpiScale));
                int halfW = Math.Max(4, inner.Width / 2);
                rightW = hasLeft ? Math.Min(halfW, maxW + extra) : inner.Width;
                if (rightW < 4)
                    rightW = 4;
            }

            if (hasLeft)
            {
                FitStackVertically(g, leftEntries, inner.Height);
                int gap = hasRight ? Math.Max(4, (int)(6 * dpiScale)) : 0;
                int leftW = hasRight ? Math.Max(4, inner.Width - rightW - gap) : inner.Width;
                var leftArea = new Rectangle(inner.X, inner.Y, leftW, inner.Height);
                // Không có cột phải thì chữ trái căn giữa (banh-rang.md §3).
                TextFormatFlags alignFlag = hasRight ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
                DrawStack(g, leftEntries, leftArea, alignFlag);
            }

            if (hasRight)
            {
                var rightArea = new Rectangle(inner.Right - rightW, inner.Y, rightW, inner.Height);
                DrawStack(g, rightEntries, rightArea, TextFormatFlags.Right);
            }
        }

        private static void CollectEntries(
            TouchGridTile tile,
            TouchGridConfig config,
            Color effectiveFill,
            List<RenderEntry> leftEntries,
            List<RenderEntry> rightEntries)
        {
            List<TouchGridColumnConfig> cols = config.GetOrderedVisibleColumns();
            Color autoFore = TouchPalette.ReadableForeColor(effectiveFill);

            for (int i = 0; i < cols.Count; i++)
            {
                TouchGridColumnConfig col = cols[i];
                string rawVal = ResolveColumnValue(tile, col.FieldName);
                if (string.IsNullOrEmpty(rawVal))
                    continue;

                string displayText = config.ShowHeader
                    ? (col.EffectiveCaption + ": " + rawVal)
                    : rawVal;

                Color fore;
                if (tile.HasStatusForeColor && !tile.ForeColor.IsEmpty)
                {
                    fore = tile.ForeColor;
                }
                else if (col.ForeColorArgb != 0)
                {
                    fore = TouchPalette.FromArgbOrFallback(col.ForeColorArgb, autoFore);
                }
                else if (tile.IsLineRow && string.Equals(col.FieldName, TouchGridDefaults.FieldTiLeGiamGia, StringComparison.OrdinalIgnoreCase))
                {
                    fore = TouchPalette.TotalHighlightFore;
                }
                else
                {
                    fore = autoFore;
                }

                var entry = new RenderEntry
                {
                    Text = displayText,
                    ForeColor = fore,
                    Bold = col.Bold,
                    Italic = col.Italic,
                    BaseFontSize = TouchGridConfig.ClampFontSize(col.FontSize, TouchGridConfig.DefaultFontSize)
                };

                if (col.Align == TouchGridColumnAlign.Right)
                    rightEntries.Add(entry);
                else
                    leftEntries.Add(entry);
            }
        }

        private static string ResolveColumnValue(TouchGridTile tile, string fieldName)
        {
            if (tile == null || string.IsNullOrEmpty(fieldName))
                return "";
            if (tile.ColumnValues != null)
            {
                string val;
                if (tile.ColumnValues.TryGetValue(fieldName, out val))
                    return val ?? "";
            }
            if (string.Equals(fieldName, TouchGridDefaults.FieldName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(fieldName, TouchGridDefaults.FieldTenHang, StringComparison.OrdinalIgnoreCase))
            {
                return tile.Title ?? "";
            }
            return "";
        }

        private static void FitStackVertically(Graphics g, List<RenderEntry> entries, int maxHeight)
        {
            if (entries.Count == 0 || maxHeight <= 0)
                return;

            int totalH = MeasureEntries(g, entries, 1f);
            if (totalH > maxHeight && totalH > 0)
            {
                float scale = (float)maxHeight / totalH;
                totalH = MeasureEntries(g, entries, scale);
                if (totalH > maxHeight && totalH > 0)
                {
                    float scale2 = scale * ((float)maxHeight / totalH);
                    MeasureEntries(g, entries, scale2);
                }
            }
        }

        private static int MeasureEntries(Graphics g, List<RenderEntry> entries, float scale)
        {
            int totalH = 0;
            const TextFormatFlags measureFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            for (int i = 0; i < entries.Count; i++)
            {
                RenderEntry e = entries[i];
                float sz = e.BaseFontSize * scale;
                if (sz < 5.5f) sz = 5.5f;
                e.FittedFontSize = sz;
                using (Font f = TouchPalette.CreateColumnFont(sz, e.Bold, e.Italic))
                {
                    Size measured = TextRenderer.MeasureText(g, e.Text, f, Size.Empty, measureFlags);
                    e.MeasuredWidth = measured.Width;
                    e.MeasuredHeight = Math.Max(8, measured.Height);
                    totalH += e.MeasuredHeight;
                }
            }
            return totalH;
        }

        private static void DrawStack(Graphics g, List<RenderEntry> entries, Rectangle area, TextFormatFlags alignFlag)
        {
            if (entries.Count == 0 || area.Width <= 2 || area.Height <= 2)
                return;

            int totalH = 0;
            for (int i = 0; i < entries.Count; i++)
                totalH += entries[i].MeasuredHeight;

            bool squeeze = totalH > area.Height && totalH > 0;
            int y = squeeze ? area.Y : area.Y + (area.Height - totalH) / 2;
            TextFormatFlags flags = alignFlag | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

            for (int i = 0; i < entries.Count; i++)
            {
                RenderEntry e = entries[i];
                int rowH = squeeze
                    ? (i == entries.Count - 1
                        ? Math.Max(4, area.Bottom - y)
                        : Math.Max(4, (int)Math.Round(area.Height * (e.MeasuredHeight / (float)totalH))))
                    : e.MeasuredHeight;
                if (y >= area.Bottom)
                    break;
                if (y + rowH > area.Bottom)
                    rowH = Math.Max(4, area.Bottom - y);

                var rowRect = new Rectangle(area.X, y, area.Width, rowH);
                using (Font f = TouchPalette.CreateColumnFont(e.FittedFontSize, e.Bold, e.Italic))
                {
                    TextRenderer.DrawText(g, e.Text, f, rowRect, e.ForeColor, flags);
                }
                y += rowH;
            }
        }

        internal static TouchGridTile CreateOrderLinePreviewSampleTile()
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldDonGia] = "35.000";
            values[TouchGridDefaults.FieldSoLuong] = "2";
            values[TouchGridDefaults.FieldTenHang] = "Trà đào cam sả";
            values[TouchGridDefaults.FieldGhiChu] = "Ít đá";
            values[TouchGridDefaults.FieldTiLeGiamGia] = "-10%";
            values[TouchGridDefaults.FieldThanhTien] = "63.000";
            return new TouchGridTile
            {
                IsLineRow = true,
                Title = "Trà đào cam sả",
                BackColor = TouchPalette.BillSurface,
                ForeColor = TouchPalette.TextDark,
                ColumnValues = values
            };
        }
    }

    /// <summary>Ô xem trước trực tiếp 1 ô lưới trong hộp "Thiết lập cột hiển thị".</summary>
    internal sealed class TouchGridPreviewBox : Control
    {
        private TouchGridConfig _config;
        private TouchGridTile _sampleTile;

        public Color SurfaceBackColor { get; set; }

        public TouchGridPreviewBox()
        {
            SetStyle(
                ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
                true);
            SurfaceBackColor = TouchPalette.ChooserPreviewSurface;
            TabStop = false;
        }

        public void SetPreview(TouchGridConfig config, TouchGridTile sampleTile)
        {
            _config = config;
            _sampleTile = sampleTile;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(SurfaceBackColor);

            float s = DeviceDpi / 96f;
            int pad = Math.Max(8, (int)(12 * s));
            var cellRect = new Rectangle(
                pad,
                pad,
                Math.Max(10, ClientSize.Width - pad * 2),
                Math.Max(10, ClientSize.Height - pad * 2));

            if (_config != null && _sampleTile != null)
            {
                TouchGridCellRenderer.DrawConfiguredCell(
                    g, cellRect, _sampleTile, 0, _config, TouchPalette.SelectedAreaBorder, s, false);
            }

            using (var pen = new Pen(TouchPalette.ButtonLightBorder, 1f))
                g.DrawRectangle(pen, 0, 0, Math.Max(1, ClientSize.Width - 1), Math.Max(1, ClientSize.Height - 1));

            base.OnPaint(e);
        }
    }
}
