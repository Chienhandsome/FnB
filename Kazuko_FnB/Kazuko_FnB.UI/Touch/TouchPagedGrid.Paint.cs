using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    internal sealed partial class TouchPagedGrid
    {
        private Color ResolvePaintBackColor(TouchGridTile tile, int itemIndex)
        {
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
                int emptyBottom = HasPager ? _prevRect.Top : ClientSize.Height;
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
                    else if (tile.IsLineRow)
                        PaintLineRow(g, _slotRects[slot], tile, idx, pressed, s);
                    else if (tile.IsItemRow)
                        PaintItemRow(g, _slotRects[slot], tile, idx, pressed, s);
                    else
                        PaintTileCell(g, _slotRects[slot], tile, idx, pressed, s);
                }
            }

            if (HasPager)
                PaintPagerBar(g, s);
        }

        /// <summary>Vẽ ô món ăn/đồ uống một hàng ngang: tên căn trái (đậm), giá căn phải (đậm) như ảnh gốc.</summary>
        private void PaintItemRow(Graphics g, Rectangle rect, TouchGridTile tile, int itemIndex, bool pressed, float s)
        {
            Color fill = ResolvePaintBackColor(tile, itemIndex);
            if (pressed)
                fill = TouchPalette.PressedShade(fill);
            Color fore = tile.ForeColor.IsEmpty ? TouchPalette.ReadableForeColor(fill) : tile.ForeColor;
            Color border = tile.IsSelected
                ? SelectedBorderColor
                : (tile.BorderColor.IsEmpty ? TouchPalette.TableTileBorder : tile.BorderColor);
            float penW = tile.IsSelected ? 3f * s : 1.2f * s;

            var rf = new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f);
            using (GraphicsPath path = Draw.Rounded(rf, 6f * s))
            {
                using (var br = new SolidBrush(fill))
                    g.FillPath(br, path);
                using (var pen = new Pen(border, penW))
                    g.DrawPath(pen, path);
            }

            int pad = Math.Max(6, (int)(10 * s));
            string priceText = tile.RightTopText ?? "";
            int priceW = 0;
            if (priceText.Length > 0)
            {
                priceW = Math.Min(rect.Width * 40 / 100, TextRenderer.MeasureText(priceText, _titleFont).Width + (int)(8 * s));
                var priceRect = new Rectangle(rect.Right - pad - priceW, rect.Y + 2, priceW, Math.Max(14, rect.Height - 4));
                TextRenderer.DrawText(g, priceText, _titleFont, priceRect, fore,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            int nameW = Math.Max(20, rect.Width - pad * 2 - (priceW > 0 ? priceW + (int)(6 * s) : 0));
            bool hasSub = !string.IsNullOrEmpty(tile.Subtitle);
            if (hasSub)
            {
                int topH = Math.Max(14, (rect.Height - 4) * 54 / 100);
                var nameRect = new Rectangle(rect.X + pad, rect.Y + 2, nameW, topH);
                TextRenderer.DrawText(g, tile.Title ?? "", _titleFont, nameRect, fore,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                var subRect = new Rectangle(rect.X + pad, nameRect.Bottom, nameW, Math.Max(12, rect.Bottom - nameRect.Bottom - 2));
                TextRenderer.DrawText(g, tile.Subtitle, _subFont, subRect, fore,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else
            {
                var nameRect = new Rectangle(rect.X + pad, rect.Y + 2, nameW, Math.Max(14, rect.Height - 4));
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
            Color fill = ResolvePaintBackColor(tile, itemIndex);
            if (pressed)
                fill = TouchPalette.PressedShade(fill);
            Color fore = tile.ForeColor.IsEmpty ? TouchPalette.ReadableForeColor(fill) : tile.ForeColor;
            Color border = tile.IsSelected
                ? SelectedBorderColor
                : (tile.BorderColor.IsEmpty ? TouchPalette.TableTileBorder : tile.BorderColor);
            float penW = tile.IsSelected ? 3.2f * s : 1.2f * s;

            var rf = new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f);
            using (GraphicsPath path = Draw.Rounded(rf, 6f * s))
            {
                using (var br = new SolidBrush(fill))
                    g.FillPath(br, path);
                using (var pen = new Pen(border, penW))
                    g.DrawPath(pen, path);
            }

            int pad = Math.Max(3, (int)(5 * s));
            int top = rect.Y + pad;
            int bottom = rect.Bottom - pad;

            if (!string.IsNullOrEmpty(tile.CornerBadge) && rect.Height >= (int)(44 * s))
            {
                int badgeH = Math.Max(15, TextRenderer.MeasureText("Ag", _badgeFont).Height);
                var badgeRect = new Rectangle(rect.X + pad, top, Math.Max(4, rect.Width - pad * 2), badgeH);
                TextRenderer.DrawText(g, tile.CornerBadge, _badgeFont, badgeRect, fore,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                top += badgeH + 1;
            }

            if (!string.IsNullOrEmpty(tile.Subtitle) && rect.Height >= (int)(36 * s))
            {
                int subH = Math.Max(16, TextRenderer.MeasureText("Ag", _subFont).Height);
                var subRect = new Rectangle(rect.X + pad, bottom - subH, Math.Max(4, rect.Width - pad * 2), subH);
                TextRenderer.DrawText(g, tile.Subtitle, _subFont, subRect, fore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                bottom -= subH + 1;
            }

            var titleRect = new Rectangle(rect.X + pad, top, Math.Max(4, rect.Width - pad * 2), Math.Max(14, bottom - top));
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
            bool canPrev = _pageIndex > 0;
            bool canNext = _pageIndex < PageCount - 1;
            PaintPagerBtn(g, _prevRect, "◀", canPrev, _pressedPager == -1, s);
            PaintPagerBtn(g, _nextRect, "▶", canNext, _pressedPager == 1, s);

            string pageText = (_pageIndex + 1) + "/" + PageCount;
            Color lblColor = TouchPalette.ReadableForeColor(SurfaceBackColor);
            TextRenderer.DrawText(g, pageText, _pagerFont, _pageLabelRect, lblColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        private void PaintPagerBtn(Graphics g, Rectangle rect, string text, bool enabled, bool pressed, float s)
        {
            Color fill = !enabled
                ? TouchPalette.PagerButtonDisabledBack
                : pressed
                    ? TouchPalette.PressedShade(TouchPalette.PagerButtonBack)
                    : TouchPalette.PagerButtonBack;
            Color fore = enabled ? TouchPalette.TextLight : Draw.Mix(TouchPalette.TextLight, fill, 0.45f);
            using (GraphicsPath path = Draw.Rounded(rect, 5f * s))
            using (var br = new SolidBrush(fill))
                g.FillPath(br, path);
            TextRenderer.DrawText(g, text, _pagerFont, rect, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }
}
