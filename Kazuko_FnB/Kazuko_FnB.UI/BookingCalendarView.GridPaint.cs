using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    internal sealed partial class BookingCalendarView
    {
        private sealed partial class CalendarGrid
        {
            // TextRenderer bỏ qua TranslateTransform/Clip nếu thiếu hai cờ Preserve: chữ lệch khỏi ô khi cuộn.
            private const TextFormatFlags TextBase = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
                TextFormatFlags.PreserveGraphicsTranslateTransform | TextFormatFlags.PreserveGraphicsClipping;

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if (_rowsDirty)
                    RebuildRows();
                Graphics g = e.Graphics;
                ThemeTokens t = ThemeManager.Current;
                using (var back = new SolidBrush(t.Surface))
                    g.FillRectangle(back, ClientRectangle);
                AutoScrollMinSize = new Size(ContentW, ContentH);
                Point scroll = AutoScrollPosition;
                // 1. Vùng chính (ô ngày + thanh + cột Tổng), cuộn cả 2 chiều.
                g.SetClip(new Rectangle(LeftW, HeaderH2, ClientSize.Width - LeftW, ClientSize.Height - HeaderH2));
                g.TranslateTransform(scroll.X, scroll.Y);
                PaintDayArea(g, t);
                g.ResetTransform();
                // 2. Tiêu đề ngày, chỉ cuộn ngang.
                g.SetClip(new Rectangle(LeftW, 0, ClientSize.Width - LeftW, HeaderH2));
                g.TranslateTransform(scroll.X, 0);
                PaintHeader(g, t);
                g.ResetTransform();
                // 3. Cột phòng, chỉ cuộn dọc.
                g.SetClip(new Rectangle(0, HeaderH2, LeftW, ClientSize.Height - HeaderH2));
                g.TranslateTransform(0, scroll.Y);
                PaintLeftStrip(g, t);
                g.ResetTransform();
                // 4. Góc trái-trên: tháng đang xem.
                g.SetClip(new Rectangle(0, 0, LeftW, HeaderH2));
                PaintCorner(g, t);
                g.ResetClip();
            }

            private void PaintCorner(Graphics g, ThemeTokens t)
            {
                using (var brush = new SolidBrush(t.Surface))
                    g.FillRectangle(brush, 0, 0, LeftW, HeaderH2);
                DateTime last = _from.AddDays(_days - 1);
                bool oneMonth = last.Month == _from.Month && last.Year == _from.Year;
                string label = oneMonth
                    ? "Tháng " + _from.Month.ToString(CultureInfo.InvariantCulture) + " – " +
                      _from.Year.ToString(CultureInfo.InvariantCulture)
                    : _from.ToString("MM/yyyy", CultureInfo.InvariantCulture) + " – " +
                      last.ToString("MM/yyyy", CultureInfo.InvariantCulture);
                int pad = (int)(12 * S);
                DrawLabel(g, label, new Rectangle(pad, 0, LeftW - pad, HeaderH2), t.Text,
                    oneMonth ? _fontBold : _font, TextFormatFlags.Left);
                using (var pen = new Pen(t.Border))
                {
                    g.DrawLine(pen, LeftW - 1, 0, LeftW - 1, HeaderH2);
                    g.DrawLine(pen, 0, HeaderH2 - 1, LeftW, HeaderH2 - 1);
                }
            }

            private void PaintHeader(Graphics g, ThemeTokens t)
            {
                using (var brush = new SolidBrush(t.Surface))
                    g.FillRectangle(brush, LeftW, 0, _days * DayW + TotalW, HeaderH2);
                int gap = (int)(3 * S);
                for (int i = 0; i < _days; i++)
                {
                    DateTime day = _from.AddDays(i);
                    bool sunday = day.DayOfWeek == DayOfWeek.Sunday;
                    // Nhãn thứ giữ bug T4/T5 đảo của app gốc (BookingCalendarRules.WeekdayLabel).
                    string[] parts = BookingCalendarRules.WeekdayLabel(day).Split('.');
                    var top = new Rectangle(LeftW + i * DayW, gap, DayW, HeaderH - gap);
                    var bottom = new Rectangle(LeftW + i * DayW, HeaderH, DayW, HeaderH - gap);
                    Center(g, parts[1], top, sunday ? SundayFore : t.TextMuted, _fontSmall);
                    // Ngày 1 kèm số tháng để cửa sổ nhiều tháng vẫn đọc được.
                    string number = day.Day == 1 && i > 0 ? "1/" + day.Month.ToString(CultureInfo.InvariantCulture) : parts[0];
                    Color fore = sunday ? SundayFore : t.Text;
                    if (day.Date == ServerClock.Today)
                    {
                        int w = Math.Min(DayW - 4, (int)(36 * S));
                        var pill = new Rectangle(bottom.X + (DayW - w) / 2, bottom.Y, w, bottom.Height);
                        FillRounded(g, pill, pill.Height / 2f, t.Primary);
                        fore = t.OnPrimary;
                    }
                    Center(g, number, bottom, fore, _fontBold);
                }
                Center(g, "Tổng", new Rectangle(LeftW + _days * DayW, 0, TotalW, HeaderH2), t.TextMuted, _fontBold);
                using (var pen = new Pen(t.Border))
                    g.DrawLine(pen, LeftW, HeaderH2 - 1, ContentW, HeaderH2 - 1);
            }

            private void PaintDayArea(Graphics g, ThemeTokens t)
            {
                if (_totals == null)
                    return;
                int visibleTop = -AutoScrollPosition.Y;
                int visibleBottom = visibleTop + ClientSize.Height;
                int width = _days * DayW + TotalW;
                int todayDay = (int)(ServerClock.Today - _from).TotalDays;
                using (var borderPen = new Pen(t.Border))
                using (var strongPen = new Pen(Draw.StrongBorder(t), 2))
                using (var surface = new SolidBrush(t.Surface))
                using (var todayBrush = new SolidBrush(TodayBack))
                using (var sundayBrush = new SolidBrush(SundayBack))
                {
                    foreach (GridRow row in _rows)
                    {
                        if (row.Top + RowH < visibleTop || row.Top > visibleBottom)
                            continue;
                        int y = row.Top;
                        if (row.Kind == RowKind.Group)
                        {
                            Color fore = ColorFromArgbOr(row.Type.ForeColorArgb, GroupRowFore);
                            using (var brush = new SolidBrush(ColorFromArgbOr(row.Type.BackColorArgb, GroupRowBack)))
                                g.FillRectangle(brush, LeftW, y, width, RowH);
                            int[] counts;
                            if (_totals.SoldPerDayByType.TryGetValue(row.Type.Id, out counts))
                                for (int d = 0; d < _days; d++)
                                    Center(g, CountText(counts[d]), DayRect(d, y), fore, _fontBold);
                            Center(g, GroupTotalText(row.Type.Id), TotalRect(y), fore, _fontBold);
                            continue;
                        }
                        g.FillRectangle(surface, LeftW, y, width, RowH);
                        for (int d = 0; d < _days; d++)
                        {
                            if (d == todayDay)
                                g.FillRectangle(todayBrush, DayRect(d, y));
                            if (_from.AddDays(d).DayOfWeek == DayOfWeek.Sunday)
                                g.FillRectangle(sundayBrush, DayRect(d, y));
                        }
                        if (row.Kind == RowKind.Room)
                        {
                            Center(g, RoomTotalText(row.Room.Id), TotalRect(y), t.Text, _font);
                            for (int d = 0; d <= _days; d++)
                                g.DrawLine(borderPen, LeftW + d * DayW, y, LeftW + d * DayW, y + RowH);
                            g.DrawLine(borderPen, LeftW, y + RowH - 1, ContentW, y + RowH - 1);
                        }
                        else
                        {
                            PaintTotalRow(g, t, row, y);
                            if (row.Total == TotalKind.Sold)
                                g.DrawLine(strongPen, LeftW, y, ContentW, y);
                        }
                    }
                }
                PaintRegionFill(g);
                // Thanh đặt phòng.
                foreach (CalendarBookingBar bar in _data.Bars)
                {
                    if (_dragging && _dragBar == bar)
                        continue;
                    PaintBar(g, bar, FindRoomRow(bar.RoomId));
                }
                // Thanh đang kéo (vẽ ở vị trí mới).
                if (_dragging && _dragBar != null && _roomRows.Count > 0)
                    PaintGhostBar(g, _roomRows[_dragRoomIndex].Top);
                PaintSelection(g);
            }

            private void PaintTotalRow(Graphics g, ThemeTokens t, GridRow row, int y)
            {
                bool capacity = row.Total == TotalKind.Capacity;
                int textH = capacity ? RowH - (int)(6 * S) : RowH;
                for (int d = 0; d < _days; d++)
                {
                    var cell = new Rectangle(LeftW + d * DayW, y, DayW, textH);
                    // Cột hẹp (xem 30 ngày trở lên): chữ nhỏ để % không bị cắt.
                    if (capacity && DayW < (int)(52 * S))
                        TextRenderer.DrawText(g, TotalDayText(row.Total, d), _fontSmall, cell, t.Text,
                            TextBase | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                    else
                        Center(g, TotalDayText(row.Total, d), cell, t.Text, capacity ? _fontBold : _font);
                    if (!capacity)
                        continue;
                    int w = Math.Min((int)(100 * S), DayW - (int)(10 * S));
                    int h = Math.Max(3, (int)(3 * S));
                    var track = new Rectangle(cell.X + (DayW - w) / 2, y + textH, w, h);
                    using (var brush = new SolidBrush(t.Border))
                        g.FillRectangle(brush, track);
                    using (var brush = new SolidBrush(t.Primary))
                        g.FillRectangle(brush, track.X, track.Y,
                            (int)(w * Math.Min(100.0, _totals.CapacityPerDay[d]) / 100.0), h);
                }
                Center(g, TotalSumText(row.Total), TotalRect(y), t.Text, _fontBold);
            }

            private void PaintLeftStrip(Graphics g, ThemeTokens t)
            {
                int visibleTop = -AutoScrollPosition.Y;
                int visibleBottom = visibleTop + ClientSize.Height;
                int pad = (int)(12 * S);
                using (var borderPen = new Pen(t.Border))
                using (var strongPen = new Pen(Draw.StrongBorder(t), 2))
                using (var surface = new SolidBrush(t.Surface))
                {
                    foreach (GridRow row in _rows)
                    {
                        if (row.Top + RowH < visibleTop || row.Top > visibleBottom)
                            continue;
                        int y = row.Top;
                        if (row.Kind == RowKind.Group)
                        {
                            using (var brush = new SolidBrush(ColorFromArgbOr(row.Type.BackColorArgb, GroupRowBack)))
                                g.FillRectangle(brush, 0, y, LeftW, RowH);
                            int rooms = 0;
                            foreach (CalendarRoom room in _data.Rooms)
                                if (room.TypeId == row.Type.Id)
                                    rooms++;
                            DrawLabel(g, row.Type.Name + "  (" + rooms.ToString(CultureInfo.InvariantCulture) + ")",
                                new Rectangle(pad, y, LeftW - pad, RowH),
                                ColorFromArgbOr(row.Type.ForeColorArgb, GroupRowFore), _fontBold, TextFormatFlags.Left);
                        }
                        else
                        {
                            g.FillRectangle(surface, 0, y, LeftW, RowH);
                            if (row.Kind == RowKind.Room)
                            {
                                var mark = new Rectangle(pad, y + (int)(7 * S), (int)(4 * S), RowH - (int)(14 * S));
                                FillRounded(g, mark, mark.Width / 2f, RoomMarkColor(row.Room.Id));
                                int textX = mark.Right + (int)(10 * S);
                                DrawLabel(g, row.Room.Name, new Rectangle(textX, y, LeftW - textX, RowH), t.Text,
                                    _fontBold, TextFormatFlags.Left);
                                g.DrawLine(borderPen, 0, y + RowH - 1, LeftW, y + RowH - 1);
                            }
                            else
                            {
                                bool strong = row.Total == TotalKind.Capacity;
                                DrawLabel(g, row.Label, new Rectangle(pad, y, LeftW - pad, RowH),
                                    strong ? t.Text : t.TextMuted, strong ? _fontBold : _font, TextFormatFlags.Left);
                                if (row.Total == TotalKind.Sold)
                                    g.DrawLine(strongPen, 0, y, LeftW, y);
                            }
                        }
                        g.DrawLine(borderPen, LeftW - 1, y, LeftW - 1, y + RowH);
                    }
                }
            }

            /// <summary>Vạch màu cạnh tên phòng: màu của phiếu đầu tiên của phòng, không có phiếu thì xám nhạt.</summary>
            private Color RoomMarkColor(string roomId)
            {
                foreach (CalendarBookingBar bar in _data.Bars)
                    if (bar.RoomId == roomId)
                        return ColorFromArgbOr(bar.ColorArgb, Tk.Accent);
                return Draw.Mix(Tk.Surface, Tk.TextMuted, 0.3f);
            }

            private static void DrawLabel(Graphics g, string text, Rectangle rect, Color fore, Font font, TextFormatFlags align)
            {
                TextRenderer.DrawText(g, text, font, rect, fore, TextBase | align);
            }

            private static void Center(Graphics g, string text, Rectangle rect, Color fore, Font font)
            {
                DrawLabel(g, text, rect, fore, font, TextFormatFlags.HorizontalCenter);
            }

            private static void FillRounded(Graphics g, Rectangle rect, float radius, Color color)
            {
                SmoothingMode old = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = Draw.Rounded(rect, radius))
                using (var brush = new SolidBrush(color))
                    g.FillPath(brush, path);
                g.SmoothingMode = old;
            }

            private string CountText(int n)
            {
                return n == 0 ? "-" : n.ToString(CultureInfo.InvariantCulture);
            }

            private string GroupTotalText(string typeId)
            {
                int total = 0;
                foreach (CalendarRoom room in _data.Rooms)
                {
                    if (room.TypeId != typeId)
                        continue;
                    int days;
                    if (_totals.TotalDaysByRoom.TryGetValue(room.Id, out days))
                        total += days;
                }
                return CountText(total);
            }

            private string RoomTotalText(string roomId)
            {
                int days;
                if (!_totals.TotalDaysByRoom.TryGetValue(roomId, out days))
                    return "-";
                return CountText(days);
            }

            private string TotalDayText(TotalKind kind, int day)
            {
                switch (kind)
                {
                    case TotalKind.Sold: return CountText(_totals.SoldPerDay[day]);
                    case TotalKind.Remaining: return CountText(_totals.RemainingPerDay[day]);
                    case TotalKind.Total: return _data.TotalRooms.ToString(CultureInfo.InvariantCulture);
                    default:
                        return _totals.CapacityPerDay[day] == 0
                            ? "-"
                            : _totals.CapacityPerDay[day].ToString("0.0", CultureInfo.InvariantCulture) + "%";
                }
            }

            private string TotalSumText(TotalKind kind)
            {
                switch (kind)
                {
                    case TotalKind.Sold: return CountText(_totals.TotalSoldDays);
                    case TotalKind.Remaining: return CountText(_totals.TotalRemainingDays);
                    case TotalKind.Total: return (_data.TotalRooms * _days).ToString(CultureInfo.InvariantCulture);
                    default:
                        return _totals.TotalCapacity == 0
                            ? "-"
                            : _totals.TotalCapacity.ToString("0.0", CultureInfo.InvariantCulture) + "%";
                }
            }
        }
    }
}
