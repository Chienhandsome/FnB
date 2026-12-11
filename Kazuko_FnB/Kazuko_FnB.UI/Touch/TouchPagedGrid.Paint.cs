using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    internal sealed partial class TouchPagedGrid
    {
        private Color ResolvePaintBackColor(TouchGridTile tile, int itemIndex)
        {
            if (_gridConfig != null && (tile.Cells == null || tile.Cells.Length == 0))
                return TouchGridCellRenderer.ResolveCellBackColor(tile, itemIndex, _gridConfig);
            if (tile.IsLineRow || (tile.Cells != null && tile.Cells.Length > 0))
            {
                if (tile.IsSelected)
                    return TouchPalette.SelectedLineBack;
                return (itemIndex % 2 == 1) ? TouchPalette.AlternateLineBack : TouchPalette.BillSurface;
            }
            return tile.BackColor.IsEmpty ? TouchPalette.DefaultItemBack : tile.BackColor;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = DeviceDpi / 96f;

            g.Clear(SurfaceBackColor);
            ComputeLayoutRects();

            int start = _pageIndex * PageSize;
            if (_items.Count == 0 && !string.IsNullOrEmpty(EmptyText))
            {
                int emptyBottom = HasBottomBar
                    ? (HasPager ? _prevRect.Top : _gearRect.Top)
                    : ClientSize.Height;
                var area = new Rectangle(8, 8, Math.Max(10, ClientSize.Width - 16), Math.Max(10, emptyBottom - 16));
                TextRenderer.DrawText(g, EmptyText, _subFont, area, TouchPalette.ReadableForeColor(SurfaceBackColor),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            }
            else
            {
                for (int slot = 0; slot < _slotRects.Length; slot++)
                {
                    int idx = start + slot;
                    if (idx >= _items.Count)
                        break;
                    TouchGridTile tile = _items[idx];
                    bool pressed = slot == _pressedSlot;
                    if (tile.Cells != null && tile.Cells.Length > 0)
                        PaintTableRow(g, _slotRects[slot], tile, idx, pressed, s);
                    else if (TouchGridDefaults.HasCustomColumns(_gridConfig))
                        TouchGridCellRenderer.DrawConfiguredCell(g, _slotRects[slot], tile, idx, _gridConfig, SelectedBorderColor, s, pressed);
                    else if (tile.IsLineRow)
                        PaintLineRow(g, _slotRects[slot], tile, idx, pressed, s);
                    else if (tile.IsItemRow)
                        PaintItemRow(g, _slotRects[slot], tile, idx, pressed, s);
                    else
                        PaintTileCell(g, _slotRects[slot], tile, idx, pressed, s);
                }
            }

            if (HasBottomBar)
                PaintPagerBar(g, s);
            base.OnPaint(e);
        }

        /// <summary>Vẽ ô món ăn/đồ uống một hàng ngang: tên căn trái (đậm), giá căn phải (đậm) như ảnh gốc.</summary>
        private void PaintItemRow(Graphics g, Rectangle rect, TouchGridTile tile, int itemIndex, bool pressed, float s)
        {
            Color baseFill = ResolvePaintBackColor(tile, itemIndex);
            Color effectiveFill = pressed ? TouchPalette.PressedShade(baseFill) : baseFill;
            Color fore = tile.ForeColor.IsEmpty ? TouchPalette.ReadableForeColor(effectiveFill) : tile.ForeColor;

            Rectangle face = Touch3DSurface.DrawRaisedSurface(
                g,
                new RectangleF(rect.X, rect.Y, rect.Width, rect.Height),
                baseFill,
                SelectedBorderColor,
                s,
                Touch3DStyle.Tile,
                true,
                pressed,
                false,
                tile.IsSelected);

            int padX = Math.Max(6, (int)(10 * s));
            int padY = Math.Max(1, (int)(2 * s));
            int innerH = Math.Max(14, face.Height - padY * 2);
            string priceText = tile.RightTopText ?? "";
            int priceW = 0;
            if (priceText.Length > 0)
            {
                int availW = Math.Max(20, face.Width - padX * 2);
                int leftMeasured = string.IsNullOrEmpty(tile.Title)
                    ? 0
                    : TextRenderer.MeasureText(tile.Title, _titleFont).Width + (int)(8 * s);
                int minLeftW = Math.Min(leftMeasured, availW * 35 / 100);
                int maxRightW = Math.Max(face.Width * 40 / 100, availW - minLeftW - (int)(6 * s));
                priceW = Math.Min(maxRightW, TextRenderer.MeasureText(priceText, _titleFont).Width + (int)(8 * s));
                var priceRect = new Rectangle(face.Right - padX - priceW, face.Y + padY, priceW, innerH);
                TextRenderer.DrawText(g, priceText, _titleFont, priceRect, fore,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            int nameW = Math.Max(20, face.Width - padX * 2 - (priceW > 0 ? priceW + (int)(6 * s) : 0));
            bool hasSub = !string.IsNullOrEmpty(tile.Subtitle);
            if (hasSub)
            {
                int topH = Math.Max(14, innerH * 54 / 100);
                var nameRect = new Rectangle(face.X + padX, face.Y + padY, nameW, topH);
                TextRenderer.DrawText(g, tile.Title ?? "", _titleFont, nameRect, fore,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                int subBottom = face.Bottom - padY;
                var subRect = new Rectangle(face.X + padX, nameRect.Bottom, nameW, Math.Max(12, subBottom - nameRect.Bottom));
                TextRenderer.DrawText(g, tile.Subtitle, _subFont, subRect, fore,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else
            {
                var nameRect = new Rectangle(face.X + padX, face.Y + padY, nameW, innerH);
                TextRenderer.DrawText(g, tile.Title ?? "", _titleFont, nameRect, fore,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private void PaintTableRow(Graphics g, Rectangle rect, TouchGridTile tile, int itemIndex, bool pressed, float s)
        {
            Color fill = ResolvePaintBackColor(tile, itemIndex);
            if (pressed)
                fill = TouchPalette.PressedShade(fill);
            Color fore = tile.ForeColor.IsEmpty ? TouchPalette.TextDark : tile.ForeColor;

            using (var br = new SolidBrush(fill))
                g.FillRectangle(br, rect);
            using (var pen = new Pen(tile.IsSelected ? TouchPalette.WarningButtonBack : TouchPalette.LineSeparator, tile.IsSelected ? 2f * s : 1f))
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);

            string[] cells = tile.Cells;
            int count = cells.Length;
            float totalWeight = 0f;
            for (int i = 0; i < count; i++)
            {
                float w = (ColumnWeights != null && i < ColumnWeights.Length && ColumnWeights[i] > 0f) ? ColumnWeights[i] : 1f;
                totalWeight += w;
            }
            if (totalWeight <= 0f)
                totalWeight = count;

            int pad = Math.Max(4, (int)(6 * s));
            float x = rect.X;
            for (int i = 0; i < count; i++)
            {
                float w = (ColumnWeights != null && i < ColumnWeights.Length && ColumnWeights[i] > 0f) ? ColumnWeights[i] : 1f;
                int cw = i == count - 1
                    ? Math.Max(10, rect.Right - (int)Math.Round(x))
                    : Math.Max(10, (int)Math.Round(rect.Width * (w / totalWeight)));
                var cellRect = new Rectangle((int)Math.Round(x) + pad, rect.Y + 2, Math.Max(4, cw - pad * 2), Math.Max(12, rect.Height - 4));
                bool rightAlign = ColumnRightAlign != null && i < ColumnRightAlign.Length && ColumnRightAlign[i];
                TextFormatFlags flags = (rightAlign ? TextFormatFlags.Right : TextFormatFlags.Left)
                    | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                TextRenderer.DrawText(g, cells[i] ?? "", _subFont, cellRect, fore, flags);
                x += cw;
            }
        }

        private void PaintTileCell(Graphics g, Rectangle rect, TouchGridTile tile, int itemIndex, bool pressed, float s)
        {
            Color baseFill = ResolvePaintBackColor(tile, itemIndex);
            Color effectiveFill = pressed ? TouchPalette.PressedShade(baseFill) : baseFill;
            Color fore = tile.ForeColor.IsEmpty ? TouchPalette.ReadableForeColor(effectiveFill) : tile.ForeColor;

            Rectangle face = Touch3DSurface.DrawRaisedSurface(
                g,
                new RectangleF(rect.X, rect.Y, rect.Width, rect.Height),
                baseFill,
                SelectedBorderColor,
                s,
                Touch3DStyle.Tile,
                true,
                pressed,
                false,
                tile.IsSelected);

            int padX = Math.Max(3, (int)(5 * s));
            int padY = Math.Max(2, (int)(3 * s));
            int top = face.Y + padY;
            int bottom = face.Bottom - padY;
            int contentW = Math.Max(4, face.Width - padX * 2);

            if (!string.IsNullOrEmpty(tile.CornerBadge) && face.Height >= (int)(40 * s))
            {
                int badgeH = Math.Max(15, TextRenderer.MeasureText("Ag", _badgeFont).Height);
                var badgeRect = new Rectangle(face.X + padX, top, contentW, badgeH);
                TextRenderer.DrawText(g, tile.CornerBadge, _badgeFont, badgeRect, fore,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                top += badgeH + 1;
            }

            if (!string.IsNullOrEmpty(tile.Subtitle) && face.Height >= (int)(32 * s))
            {
                int subH = Math.Max(15, TextRenderer.MeasureText("Ag", _subFont).Height);
                if (bottom - top >= subH + 14)
                {
                    var subRect = new Rectangle(face.X + padX, bottom - subH, contentW, subH);
                    TextRenderer.DrawText(g, tile.Subtitle, _subFont, subRect, fore,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    bottom -= subH + 1;
                }
            }

            var titleRect = new Rectangle(face.X + padX, top, contentW, Math.Max(14, bottom - top));
            TextRenderer.DrawText(g, tile.Title ?? "", _titleFont, titleRect, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void PaintLineRow(Graphics g, Rectangle rect, TouchGridTile tile, int itemIndex, bool pressed, float s)
        {
            Color fill = ResolvePaintBackColor(tile, itemIndex);
            if (pressed)
                fill = TouchPalette.PressedShade(fill);
            Color fore = tile.ForeColor.IsEmpty ? TouchPalette.TextDark : tile.ForeColor;

            using (var br = new SolidBrush(fill))
                g.FillRectangle(br, rect);
            using (var pen = new Pen(tile.IsSelected ? TouchPalette.WarningButtonBack : TouchPalette.LineSeparator, tile.IsSelected ? 2f * s : 1f))
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);

            int pad = Math.Max(4, (int)(5 * s));
            int qtyW = Math.Max(28, (int)(36 * s));
            int rightW = string.IsNullOrEmpty(tile.RightTopText) && string.IsNullOrEmpty(tile.RightBottomText)
                ? 0
                : Math.Max(68, (int)(86 * s));

            var qtyRect = new Rectangle(rect.X + pad, rect.Y + 2, qtyW, rect.Height - 4);
            TextRenderer.DrawText(g, tile.LeftColText ?? "", _titleFont, qtyRect, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            int midX = qtyRect.Right + pad;
            int midW = Math.Max(20, rect.Right - pad - rightW - midX);
            bool hasSub = !string.IsNullOrEmpty(tile.Subtitle);
            int topH = hasSub ? (rect.Height * 56) / 100 : rect.Height - 4;

            var nameRect = new Rectangle(midX, rect.Y + 2, midW, Math.Max(14, topH));
            TextRenderer.DrawText(g, tile.Title ?? "", _titleFont, nameRect, fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (hasSub)
            {
                var subRect = new Rectangle(midX, nameRect.Bottom, midW, Math.Max(12, rect.Bottom - nameRect.Bottom - 2));
                TextRenderer.DrawText(g, tile.Subtitle, _subFont, subRect, TouchPalette.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            if (rightW > 0)
            {
                int rx = rect.Right - pad - rightW;
                bool hasDisc = !string.IsNullOrEmpty(tile.RightBottomText);
                int rTopH = hasDisc ? (rect.Height * 56) / 100 : rect.Height - 4;
                var amtRect = new Rectangle(rx, rect.Y + 2, rightW, Math.Max(14, rTopH));
                TextRenderer.DrawText(g, tile.RightTopText ?? "", _titleFont, amtRect, fore,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (hasDisc)
                {
                    var discRect = new Rectangle(rx, amtRect.Bottom, rightW, Math.Max(12, rect.Bottom - amtRect.Bottom - 2));
                    TextRenderer.DrawText(g, tile.RightBottomText, _subFont, discRect, TouchPalette.TotalHighlightFore,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }
            }
        }

        private void PaintPagerBar(Graphics g, float s)
        {
            if (HasPager)
            {
                bool canPrev = _pageIndex > 0;
                bool canNext = _pageIndex < PageCount - 1;
                PaintPagerBtn(g, _prevRect, "◀", canPrev, _pressedPager == -1, s);
                PaintPagerBtn(g, _nextRect, "▶", canNext, _pressedPager == 1, s);

                string pageText = (_pageIndex + 1) + "/" + PageCount;
                Color lblColor = TouchPalette.ReadableForeColor(SurfaceBackColor);
                TextRenderer.DrawText(g, pageText, _pagerFont, _pageLabelRect, lblColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            if (_showSettingsButton && !_gearRect.IsEmpty)
                PaintGearBtn(g, _gearRect, _pressedPager == 2, s);
        }

        private void PaintGearBtn(Graphics g, Rectangle rect, bool pressed, float s)
        {
            Color baseFill = TouchPalette.GearButtonBack;
            Color effectiveFill = pressed ? TouchPalette.PressedShade(baseFill) : baseFill;
            Rectangle face = Touch3DSurface.DrawRaisedSurface(
                g,
                new RectangleF(rect.X, rect.Y, rect.Width, rect.Height),
                baseFill,
                SelectedBorderColor,
                s,
                Touch3DStyle.Tile,
                true,
                pressed,
                false,
                false);
            PaintGearGlyph(g, face, TouchPalette.TextLight, effectiveFill, s);
        }

        /// <summary>Vẽ biểu tượng bánh răng 8 răng bằng GDI+ (không cần file ảnh).</summary>
        private static void PaintGearGlyph(Graphics g, Rectangle face, Color fore, Color holeFill, float s)
        {
            float cx = face.X + face.Width * 0.5f;
            float cy = face.Y + face.Height * 0.5f;
            float rOut = Math.Max(5f, Math.Min(face.Width, face.Height) * 0.34f);
            float rBody = rOut * 0.72f;
            float rHole = rOut * 0.34f;
            float toothW = Math.Max(2f, rOut * 0.34f);

            SmoothingMode prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            try
            {
                using (var toothPen = new Pen(fore, toothW))
                {
                    toothPen.StartCap = LineCap.Flat;
                    toothPen.EndCap = LineCap.Flat;
                    for (int i = 0; i < 4; i++)
                    {
                        double rad = i * Math.PI / 4.0;
                        float dx = (float)(Math.Cos(rad) * rOut);
                        float dy = (float)(Math.Sin(rad) * rOut);
                        g.DrawLine(toothPen, cx - dx, cy - dy, cx + dx, cy + dy);
                    }
                }
                using (var bodyBr = new SolidBrush(fore))
                    g.FillEllipse(bodyBr, cx - rBody, cy - rBody, rBody * 2f, rBody * 2f);
                using (var holeBr = new SolidBrush(holeFill))
                    g.FillEllipse(holeBr, cx - rHole, cy - rHole, rHole * 2f, rHole * 2f);
            }
            finally
            {
                g.SmoothingMode = prev;
            }
        }

        private void PaintPagerBtn(Graphics g, Rectangle rect, string text, bool enabled, bool pressed, float s)
        {
            Color baseFill = enabled ? TouchPalette.PagerButtonBack : TouchPalette.PagerButtonDisabledBack;
            Color fore = enabled ? TouchPalette.TextLight : Draw.Mix(TouchPalette.TextLight, baseFill, 0.45f);
            Rectangle face = Touch3DSurface.DrawRaisedSurface(
                g,
                new RectangleF(rect.X, rect.Y, rect.Width, rect.Height),
                baseFill,
                SelectedBorderColor,
                s,
                Touch3DStyle.Tile,
                enabled,
                pressed,
                false,
                false);
            TextRenderer.DrawText(g, text, _pagerFont, face, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }
}
