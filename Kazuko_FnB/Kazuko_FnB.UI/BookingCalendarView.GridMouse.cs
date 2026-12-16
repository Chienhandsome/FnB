using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    internal sealed partial class BookingCalendarView
    {
        private sealed partial class CalendarGrid
        {
            protected override void OnMouseDown(MouseEventArgs e)
            {
                Focus();
                _tooltip.Hide(this);
                HitInfo hit = HitTest(e.Location);
                if (e.Button == MouseButtons.Right)
                {
                    if (hit.IsBar)
                    {
                        _selectedBarId = hit.Bar.Id;
                        _hasRegion = false;
                        Invalidate();
                    }
                    else if (hit.RowIndex >= 0 && _rows[hit.RowIndex].Kind == RowKind.Room && hit.DayIndex >= 0)
                    {
                        _regionFirstRow = _regionLastRow = hit.RowIndex;
                        _regionFirstDay = _regionLastDay = hit.DayIndex;
                        _hasRegion = true;
                        _selectedBarId = null;
                        Invalidate();
                    }
                    return; // ContextMenuStrip tự hiện.
                }
                if (e.Button != MouseButtons.Left)
                    return;
                if (hit.IsBar)
                {
                    bool wasSelected = _selectedBarId == hit.Bar.Id;
                    _selectedBarId = hit.Bar.Id;
                    _hasRegion = false;
                    Invalidate();
                    if (BookingCalendarRules.IsOutOfWindow(hit.Bar.TuNgay, hit.Bar.DenNgay, _from, _days))
                    {
                        // Thanh vượt ngoài cửa sổ: không kéo thả được — hỏi mở dialog sửa (§2.2.3).
                        if (!wasSelected)
                            _owner.AskOpenOutOfWindowBar(hit.Bar);
                        return;
                    }
                    if (!_owner.CanEditCalendar)
                        return;
                    _dragCandidate = true;
                    _dragBar = hit.Bar;
                    _dragMode = hit.IsLeftHandle ? -1 : (hit.IsRightHandle ? 1 : 0);
                    _dragStartPoint = ContentPoint(e.Location);
                    _dragStartRoomIndex = hit.RoomIndex;
                    int first, last;
                    BookingCalendarRules.TryClipBar(hit.Bar.TuNgay, hit.Bar.DenNgay, _from, _days, out first, out last);
                    _dragStartFirstDay = first;
                    _dragStartLastDay = last;
                    _dragRoomIndex = _dragStartRoomIndex;
                    _dragFirstDay = first;
                    _dragLastDay = last;
                    return;
                }
                if (hit.RowIndex >= 0 && _rows[hit.RowIndex].Kind == RowKind.Room && hit.DayIndex >= 0)
                {
                    _selectedBarId = null;
                    _selecting = true;
                    _selectAnchorRow = hit.RowIndex;
                    _selectAnchorDay = hit.DayIndex;
                    _regionFirstRow = _regionLastRow = hit.RowIndex;
                    _regionFirstDay = _regionLastDay = hit.DayIndex;
                    _hasRegion = true;
                    Invalidate();
                    return;
                }
                _selectedBarId = null;
                _hasRegion = false;
                Invalidate();
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                if (_dragCandidate && !_dragging)
                {
                    Point cur = ContentPoint(e.Location);
                    if (Math.Abs(cur.X - _dragStartPoint.X) >= 3 || Math.Abs(cur.Y - _dragStartPoint.Y) >= 3)
                        _dragging = true;
                }
                if (_dragging)
                {
                    Point cur = ContentPoint(e.Location);
                    int dayDelta = (int)Math.Round((cur.X - _dragStartPoint.X) / (double)DayW,
                        MidpointRounding.AwayFromZero);
                    int rowDelta = (int)Math.Round((cur.Y - _dragStartPoint.Y) / (double)RowH,
                        MidpointRounding.AwayFromZero);
                    int newFirst = _dragStartFirstDay + dayDelta;
                    int newLast = _dragStartLastDay + dayDelta;
                    if (_dragMode == 0)
                    {
                        // Di chuyển: kẹp cả thanh vào trong cửa sổ xem.
                        if (newFirst < 0) { newLast -= newFirst; newFirst = 0; }
                        if (newLast > _days - 1) { newFirst -= newLast - (_days - 1); newLast = _days - 1; }
                        _dragFirstDay = newFirst;
                        _dragLastDay = newLast;
                        int newRoom = _dragStartRoomIndex + rowDelta;
                        if (newRoom < 0) newRoom = 0;
                        if (newRoom > _roomRows.Count - 1) newRoom = _roomRows.Count - 1;
                        _dragRoomIndex = newRoom;
                    }
                    else if (_dragMode == -1)
                    {
                        if (newFirst < 0) newFirst = 0;
                        if (newFirst > _dragStartLastDay) newFirst = _dragStartLastDay;
                        _dragFirstDay = newFirst;
                        _dragLastDay = _dragStartLastDay;
                    }
                    else
                    {
                        if (newLast > _days - 1) newLast = _days - 1;
                        if (newLast < _dragStartFirstDay) newLast = _dragStartFirstDay;
                        _dragFirstDay = _dragStartFirstDay;
                        _dragLastDay = newLast;
                    }
                    Invalidate();
                    return;
                }
                if (_selecting)
                {
                    HitInfo hit = HitTest(e.Location);
                    if (hit.RowIndex >= 0 && hit.DayIndex >= 0)
                    {
                        _regionFirstRow = Math.Min(_selectAnchorRow, hit.RowIndex);
                        _regionLastRow = Math.Max(_selectAnchorRow, hit.RowIndex);
                        _regionFirstDay = Math.Min(_selectAnchorDay, hit.DayIndex);
                        _regionLastDay = Math.Max(_selectAnchorDay, hit.DayIndex);
                        Invalidate();
                    }
                    return;
                }
                HitInfo hover = HitTest(e.Location);
                if (hover.IsBar)
                {
                    Cursor = hover.IsLeftHandle || hover.IsRightHandle ? Cursors.SizeWE : Cursors.Hand;
                    if (_hoverBarId != hover.Bar.Id)
                    {
                        _hoverBarId = hover.Bar.Id;
                        _tooltip.Show(BookingCalendarView.BuildBarTooltip(hover.Bar), this,
                            e.Location.X + 16, e.Location.Y + 16);
                    }
                }
                else
                {
                    Cursor = Cursors.Default;
                    if (_hoverBarId != null)
                    {
                        _hoverBarId = null;
                        _tooltip.Hide(this);
                    }
                }
                base.OnMouseMove(e);
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left)
                {
                    base.OnMouseUp(e);
                    return;
                }
                if (_dragging)
                {
                    _dragging = false;
                    _dragCandidate = false;
                    CalendarBookingBar bar = _dragBar;
                    _dragBar = null;
                    Invalidate();
                    if (bar != null && _roomRows.Count > 0 &&
                        BookingCalendarRules.ValidateDrop(_dragRoomIndex, _roomRows.Count,
                            _dragFirstDay, _dragLastDay, _days))
                    {
                        GridRow targetRow = _roomRows[_dragRoomIndex];
                        _owner.CommitDrag(bar, targetRow.Room.Id, targetRow.Room.Name,
                            _from.AddDays(_dragFirstDay), _from.AddDays(_dragLastDay));
                    }
                    // Sai vị trí: trở về vị trí cũ, không hỏi gì (spec §3.3).
                    return;
                }
                _dragCandidate = false;
                _dragBar = null;
                _selecting = false;
                base.OnMouseUp(e);
            }

            protected override void OnDoubleClick(EventArgs e)
            {
                MouseEventArgs me = e as MouseEventArgs;
                if (me != null && me.Button == MouseButtons.Left)
                {
                    HitInfo hit = HitTest(me.Location);
                    if (hit.IsBar && !BookingCalendarRules.IsOutOfWindow(
                        hit.Bar.TuNgay, hit.Bar.DenNgay, _from, _days))
                        _owner.EditSelected();
                }
                base.OnDoubleClick(e);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                _hoverBarId = null;
                _tooltip.Hide(this);
                base.OnMouseLeave(e);
            }
        }
    }
}
