using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    internal sealed partial class BookingCalendarView
    {
        /// <summary>Lưới lịch vẽ tay: 1 cột phòng + tiêu đề cố định, thanh đặt phòng kéo thả được.</summary>
        private sealed partial class CalendarGrid : Panel
        {
            private enum RowKind { Group, Room, Total }
            private enum TotalKind { Sold, Remaining, Total, Capacity }

            private sealed class GridRow
            {
                public RowKind Kind;
                public CalendarRoomType Type;   // Group + Room
                public CalendarRoom Room;       // Room
                public TotalKind Total;         // Total
                public string Label;            // Total
                public int Top;                 // y trong content
            }

            private sealed class HitInfo
            {
                public bool IsBar;
                public CalendarBookingBar Bar;
                public int RowIndex = -1;
                public int RoomIndex = -1;
                public int DayIndex = -1; // -1 = không phải cột ngày, -2 = cột Tổng
                public bool IsLeftHandle;
                public bool IsRightHandle;
            }

            private readonly BookingCalendarView _owner;
            private CalendarData _data = new CalendarData();
            private BookingCalendarRules.CalendarTotals _totals;
            private DateTime _from = ServerClock.Today;
            private int _days = 7;
            private List<GridRow> _rows = new List<GridRow>();
            private List<GridRow> _roomRows = new List<GridRow>();
            private bool _rowsDirty = true;
            private readonly ToolTip _tooltip = new ToolTip();
            private readonly Font _font = AppFonts.Body(10f);
            private readonly Font _fontBold = AppFonts.Bold(10f);
            private readonly Font _fontSmall = AppFonts.Body(8.5f);

            private string _selectedBarId;
            private bool _hasRegion;
            private int _regionFirstRow, _regionLastRow, _regionFirstDay, _regionLastDay;

            private bool _dragCandidate;
            private bool _dragging;
            private CalendarBookingBar _dragBar;
            private int _dragMode; // 0 = di chuyển, -1 = co đầu trái, 1 = co đầu phải
            private Point _dragStartPoint;
            private int _dragStartRoomIndex;
            private int _dragStartFirstDay, _dragStartLastDay;
            private int _dragRoomIndex, _dragFirstDay, _dragLastDay;

            private bool _selecting;
            private int _selectAnchorRow, _selectAnchorDay;
            private string _hoverBarId;

            public CalendarGrid(BookingCalendarView owner)
            {
                _owner = owner;
                DoubleBuffered = true;
                AutoScroll = true;
                ResizeRedraw = true;
                BackColor = ThemeManager.Current.Surface;
                ThemeManager.ThemeChanged += OnThemeChanged;
            }

            private void OnThemeChanged(object sender, EventArgs e)
            {
                BackColor = ThemeManager.Current.Surface;
                Invalidate();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    ThemeManager.ThemeChanged -= OnThemeChanged;
                    _font.Dispose();
                    _fontBold.Dispose();
                    _fontSmall.Dispose();
                    _tooltip.Dispose();
                }
                base.Dispose(disposing);
            }

            private float S { get { return DeviceDpi / 96f; } }
            // Cột Tổng nhận phần dư bề rộng (DayColumnWidth làm tròn xuống).
            private int TotalW
            {
                get { return Math.Max((int)(TotalColWidth96 * S), ClientSize.Width - LeftW - _days * DayW); }
            }
            private int HeaderH { get { return (int)(HeaderRowHeight96 * S); } }
            private int RowH { get { return (int)(DataRowHeight96 * S); } }
            private int LeftW { get { return (int)(LeftColWidth96 * S); } }
            private int HeaderH2 { get { return HeaderH * 2; } }
            private int DayW
            {
                get
                {
                    // Luật DayColumnWidth tính sẵn cột loại 90 + cột phòng 109 + Tổng 40; bù phần lệch của bố cục mới.
                    int w96 = BookingCalendarRules.DayColumnWidth(
                        (int)(ClientSize.Width / S) + (90 + 109 + 40) - (LeftColWidth96 + TotalColWidth96), _days);
                    return (int)(w96 * S);
                }
            }
            private int ContentW { get { return LeftW + _days * DayW + TotalW; } }
            private int ContentH { get { return HeaderH2 + _rows.Count * RowH; } }

            public CalendarBookingBar SelectedBar
            {
                get { return _selectedBarId == null ? null : FindBar(_selectedBarId); }
            }

            public bool HasRegion { get { return _hasRegion; } }

            private CalendarBookingBar FindBar(string id)
            {
                foreach (CalendarBookingBar bar in _data.Bars)
                    if (bar.Id == id)
                        return bar;
                return null;
            }

            public void SetData(CalendarData data, BookingCalendarRules.CalendarTotals totals,
                DateTime from, int days)
            {
                Point scroll = AutoScrollPosition;
                _data = data;
                _totals = totals;
                _from = from;
                _days = days;
                _rowsDirty = true;
                if (_selectedBarId != null && FindBar(_selectedBarId) == null)
                    _selectedBarId = null;
                _hasRegion = false;
                _dragCandidate = false;
                _dragging = false;
                _dragBar = null;
                _selecting = false;
                RebuildRows();
                AutoScrollMinSize = new Size(ContentW, ContentH);
                // Giữ vị trí cuộn (AutoScrollPosition nhận giá trị dương).
                AutoScrollPosition = new Point(Math.Abs(scroll.X), Math.Abs(scroll.Y));
                Invalidate();
            }

            private void RebuildRows()
            {
                _rows = new List<GridRow>();
                _roomRows = new List<GridRow>();
                foreach (CalendarRoomType type in _data.Types)
                {
                    _rows.Add(new GridRow { Kind = RowKind.Group, Type = type });
                    foreach (CalendarRoom room in _data.Rooms)
                    {
                        if (room.TypeId == type.Id)
                        {
                            var row = new GridRow { Kind = RowKind.Room, Room = room, Type = type };
                            _rows.Add(row);
                            _roomRows.Add(row);
                        }
                    }
                }
                _rows.Add(new GridRow { Kind = RowKind.Total, Total = TotalKind.Sold, Label = "Đã bán" });
                _rows.Add(new GridRow { Kind = RowKind.Total, Total = TotalKind.Remaining, Label = "Còn lại" });
                _rows.Add(new GridRow { Kind = RowKind.Total, Total = TotalKind.Total, Label = "Tổng cộng" });
                _rows.Add(new GridRow { Kind = RowKind.Total, Total = TotalKind.Capacity, Label = "Công suất" });
                for (int i = 0; i < _rows.Count; i++)
                    _rows[i].Top = HeaderH2 + i * RowH;
                _rowsDirty = false;
            }

            /// <summary>Dữ liệu mồi cho dialog đặt phòng từ vùng ô đã chọn (spec §1.4).</summary>
            public bool TryBuildPreset(out BookingCalendarPreset preset)
            {
                preset = null;
                if (!_hasRegion)
                    return false;
                var roomIds = new List<string>();
                var roomNames = new List<string>();
                for (int r = _regionFirstRow; r <= _regionLastRow; r++)
                {
                    GridRow row = _rows[r];
                    if (row.Kind == RowKind.Room)
                    {
                        roomIds.Add(row.Room.Id);
                        roomNames.Add(row.Room.Name);
                    }
                }
                if (roomIds.Count == 0)
                    return false;
                // Giờ vào/ra = ngày min/max của vùng (00:00) — spec §3.5.
                preset = new BookingCalendarPreset
                {
                    RoomIds = roomIds,
                    RoomNames = roomNames,
                    TuGio = _from.AddDays(_regionFirstDay),
                    DenGio = _from.AddDays(_regionLastDay)
                };
                return true;
            }

            private Point ContentPoint(Point clientPt)
            {
                return new Point(clientPt.X - AutoScrollPosition.X, clientPt.Y - AutoScrollPosition.Y);
            }

            private HitInfo HitTest(Point clientPt)
            {
                Point p = ContentPoint(clientPt);
                var hit = new HitInfo();
                if (p.Y < HeaderH2 || p.X < 0 || p.Y >= HeaderH2 + _rows.Count * RowH)
                    return hit;
                int rowIndex = (p.Y - HeaderH2) / RowH;
                if (rowIndex < 0 || rowIndex >= _rows.Count)
                    return hit;
                hit.RowIndex = rowIndex;
                GridRow row = _rows[rowIndex];
                if (row.Kind == RowKind.Room)
                {
                    for (int i = 0; i < _roomRows.Count; i++)
                    {
                        if (_roomRows[i] == row)
                        {
                            hit.RoomIndex = i;
                            break;
                        }
                    }
                }
                if (p.X < LeftW)
                    return hit;
                int x = p.X - LeftW;
                if (x < _days * DayW)
                    hit.DayIndex = x / DayW;
                else if (x < _days * DayW + TotalW)
                    hit.DayIndex = -2;
                if (row.Kind == RowKind.Room && hit.DayIndex >= 0)
                {
                    foreach (CalendarBookingBar bar in _data.Bars)
                    {
                        if (bar.RoomId != row.Room.Id)
                            continue;
                        int first, last;
                        if (!BookingCalendarRules.TryClipBar(bar.TuNgay, bar.DenNgay, _from, _days, out first, out last))
                            continue;
                        if (hit.DayIndex >= first && hit.DayIndex <= last)
                        {
                            hit.IsBar = true;
                            hit.Bar = bar;
                            int barLeft = LeftW + first * DayW;
                            int barRight = LeftW + (last + 1) * DayW;
                            int handle = (int)(8 * S);
                            hit.IsLeftHandle = p.X - barLeft <= handle;
                            hit.IsRightHandle = barRight - p.X <= handle;
                            break;
                        }
                    }
                }
                return hit;
            }
        }
    }
}
