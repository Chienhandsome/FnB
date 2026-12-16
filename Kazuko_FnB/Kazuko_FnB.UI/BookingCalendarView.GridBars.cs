using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    internal sealed partial class BookingCalendarView
    {
        private sealed partial class CalendarGrid
        {
            private GridRow FindRoomRow(string roomId)
            {
                foreach (GridRow row in _roomRows)
                    if (row.Room.Id == roomId)
                        return row;
                return null;
            }

            private Rectangle BarRect(int rowTop, int firstDay, int lastDay)
            {
                return new Rectangle(LeftW + firstDay * DayW + 3, rowTop + 3,
                    (lastDay - firstDay + 1) * DayW - 6, RowH - 7);
            }

            private Rectangle DayRect(int day, int rowTop)
            {
                return new Rectangle(LeftW + day * DayW, rowTop, DayW, RowH);
            }

            private Rectangle TotalRect(int rowTop)
            {
                return new Rectangle(LeftW + _days * DayW, rowTop, TotalW, RowH);
            }

            private void PaintBar(Graphics g, CalendarBookingBar bar, GridRow row)
            {
                if (row == null)
                    return;
                int first, last;
                if (!BookingCalendarRules.TryClipBar(bar.TuNgay, bar.DenNgay, _from, _days, out first, out last))
                    return;
                PaintBarBody(g, bar, BarRect(row.Top, first, last), 0.16f);
            }

            /// <summary>Thân thanh: nền nhạt theo màu phiếu, vạch đậm bên trái, tên khách và khoảng ngày.</summary>
            private void PaintBarBody(Graphics g, CalendarBookingBar bar, Rectangle rect, float tint)
            {
                Color color = ColorFromArgbOr(bar.ColorArgb, Tk.Accent);
                SmoothingMode old = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = Draw.Rounded(rect, 6 * S))
                using (var fill = new SolidBrush(Draw.Mix(Tk.Surface, color, tint)))
                using (var stripe = new SolidBrush(color))
                using (var pen = new Pen(Draw.Mix(Tk.Surface, color, 0.4f)))
                {
                    g.FillPath(fill, path);
                    GraphicsState state = g.Save();
                    g.SetClip(path, CombineMode.Intersect);
                    g.FillRectangle(stripe, rect.X, rect.Y, (int)(5 * S), rect.Height);
                    g.Restore(state);
                    g.DrawPath(pen, path);
                }
                g.SmoothingMode = old;

                int textX = rect.X + (int)(11 * S);
                int width = rect.Right - textX - (int)(4 * S);
                if (width <= 0)
                    return;
                DrawLabel(g, bar.TenKhach, new Rectangle(textX, rect.Y, width, rect.Height), Tk.Text,
                    _fontBold, TextFormatFlags.Left);
                string dates = bar.TuNgay.ToString("dd/MM", CultureInfo.InvariantCulture) + " – " +
                               bar.DenNgay.ToString("dd/MM", CultureInfo.InvariantCulture);
                int nameW = TextRenderer.MeasureText(bar.TenKhach, _fontBold).Width + (int)(6 * S);
                // Khoảng ngày chỉ hiện khi đủ chỗ sau tên (chi tiết vẫn có trong tooltip).
                if (nameW + TextRenderer.MeasureText(dates, _fontSmall).Width <= width)
                    DrawLabel(g, dates, new Rectangle(textX + nameW, rect.Y, width - nameW, rect.Height), Tk.TextMuted,
                        _fontSmall, TextFormatFlags.Left);
            }

            private void PaintGhostBar(Graphics g, int rowTop)
            {
                Rectangle rect = BarRect(rowTop, _dragFirstDay, _dragLastDay);
                PaintBarBody(g, _dragBar, rect, 0.35f);
                using (var pen = new Pen(Tk.Text, 2))
                    g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
                DrawHandles(g, rect);
            }

            private Rectangle RegionRect()
            {
                return new Rectangle(LeftW + _regionFirstDay * DayW, HeaderH2 + _regionFirstRow * RowH,
                    (_regionLastDay - _regionFirstDay + 1) * DayW, (_regionLastRow - _regionFirstRow + 1) * RowH);
            }

            /// <summary>Nền vùng ô đã chọn, vẽ dưới các thanh.</summary>
            private void PaintRegionFill(Graphics g)
            {
                if (!_hasRegion)
                    return;
                using (var fill = new SolidBrush(Draw.Mix(Tk.Surface, RoomNameBack, 0.25f)))
                    g.FillRectangle(fill, RegionRect());
            }

            /// <summary>Vùng ô đã chọn, khung quanh thanh đang chọn và 2 tay nắm (spec §1.2).</summary>
            private void PaintSelection(Graphics g)
            {
                if (_hasRegion)
                {
                    Rectangle region = RegionRect();
                    using (var pen = new Pen(RoomNameBack, 2))
                        g.DrawRectangle(pen, region.X, region.Y, region.Width - 1, region.Height - 1);
                }
                if (_selectedBarId == null || _dragging)
                    return;
                CalendarBookingBar bar = FindBar(_selectedBarId);
                if (bar == null)
                    return;
                GridRow row = FindRoomRow(bar.RoomId);
                int first, last;
                if (row == null || !BookingCalendarRules.TryClipBar(
                    bar.TuNgay, bar.DenNgay, _from, _days, out first, out last))
                    return;
                Rectangle rect = BarRect(row.Top, first, last);
                using (var pen = new Pen(Tk.Text, 2))
                    g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
                DrawHandles(g, rect);
            }

            private void DrawHandles(Graphics g, Rectangle rect)
            {
                int h = (int)(8 * S);
                using (var brush = new SolidBrush(Tk.Text))
                {
                    g.FillRectangle(brush, rect.X - h / 2, rect.Y + rect.Height / 2 - h / 2, h, h);
                    g.FillRectangle(brush, rect.X + rect.Width - h / 2, rect.Y + rect.Height / 2 - h / 2, h, h);
                }
            }
        }
    }
}
