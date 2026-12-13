using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Gắn thanh cuộn mảnh tự vẽ (<see cref="ThinScrollBar"/>) cho <see cref="DataGridView"/> (spec style-v8-2
    /// giao-dien.md §4): giữ thanh cuộn gốc để không ảnh hưởng bánh xe, PageUp/PageDown, kéo chọn nhiều dòng
    /// hay cột Frozen; đặt thanh tự vẽ làm anh em (sibling) cùng Parent phủ đúng vùng thanh gốc và đồng bộ hai chiều.
    /// Bỏ qua lưới có <c>Tag</c> chuỗi chứa <c>"native-scroll"</c>, lưới <c>VirtualMode</c>, hoặc lưới nằm trực tiếp
    /// trong <see cref="TableLayoutPanel"/> / <see cref="FlowLayoutPanel"/>.
    /// </summary>
    internal static class GridScrollBars
    {
        private static readonly ConditionalWeakTable<DataGridView, Controller> Attached =
            new ConditionalWeakTable<DataGridView, Controller>();

        /// <summary>Gắn một lần mỗi lưới từ <see cref="ThemeApplier.ApplyGrid"/>; gọi lại chỉ đồng bộ màu/bố cục.</summary>
        public static void Attach(DataGridView g)
        {
            if (g == null || g.IsDisposed)
                return;
            Controller existing;
            if (ShouldSkip(g))
            {
                if (Attached.TryGetValue(g, out existing))
                {
                    existing.Dispose();
                    Attached.Remove(g);
                }
                return;
            }
            if (Attached.TryGetValue(g, out existing))
            {
                existing.SyncLayoutAndValues();
                return;
            }
            Attached.Add(g, new Controller(g));
        }

        internal static bool ShouldSkip(DataGridView g)
        {
            if (g == null || g.VirtualMode)
                return true;
            var tag = g.Tag as string;
            return tag != null && tag.IndexOf("native-scroll", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static bool IsAttached(DataGridView g)
        {
            Controller c;
            return g != null && Attached.TryGetValue(g, out c) && !c.IsDisposed;
        }

        internal static bool HasVisibleVerticalBar(DataGridView g)
        {
            Controller c = SyncAndGet(g);
            return c != null && c.VerticalBar != null && c.VerticalBar.Visible;
        }

        internal static bool HasVisibleHorizontalBar(DataGridView g)
        {
            Controller c = SyncAndGet(g);
            return c != null && c.HorizontalBar != null && c.HorizontalBar.Visible;
        }

        internal static double GetVerticalThumbRatio(DataGridView g)
        {
            Controller c = SyncAndGet(g);
            return c != null && c.VerticalBar != null ? c.VerticalBar.RatioForTest : -1.0;
        }

        internal static ThinScrollBar GetVerticalBarForTest(DataGridView g)
        {
            Controller c = SyncAndGet(g);
            return c != null ? c.VerticalBar : null;
        }

        private static Controller SyncAndGet(DataGridView g)
        {
            Controller c;
            if (g == null || !Attached.TryGetValue(g, out c) || c.IsDisposed)
                return null;
            c.SyncLayoutAndValues();
            return c;
        }

        private static bool IsUnsupportedParent(Control parent)
        {
            return parent == null || parent is TableLayoutPanel || parent is FlowLayoutPanel;
        }

        private sealed class Controller : IDisposable
        {
            private readonly DataGridView _grid;
            private readonly ThinScrollBar _vBar;
            private readonly ThinScrollBar _hBar;
            private VScrollBar _nativeV;
            private HScrollBar _nativeH;
            private Control _hostParent;
            private bool _syncing;
            private bool _disposed;

            public Controller(DataGridView grid)
            {
                _grid = grid;
                _vBar = new ThinScrollBar(Orientation.Vertical) { Visible = false };
                _hBar = new ThinScrollBar(Orientation.Horizontal) { Visible = false };
                _vBar.ScrollRatioRequested += OnVerticalRatioRequested;
                _vBar.PageStepRequested += OnVerticalPageStep;
                _vBar.WheelRequested += OnVerticalWheel;
                _hBar.ScrollRatioRequested += OnHorizontalRatioRequested;
                _hBar.PageStepRequested += OnHorizontalPageStep;
                _hBar.WheelRequested += OnHorizontalWheel;
                FindNativeBars();
                WireGridEvents(true);
                ReattachToParent();
            }

            public bool IsDisposed { get { return _disposed; } }
            public ThinScrollBar VerticalBar { get { return _vBar; } }
            public ThinScrollBar HorizontalBar { get { return _hBar; } }

            private void FindNativeBars()
            {
                for (int i = 0; i < _grid.Controls.Count; i++)
                {
                    var v = _grid.Controls[i] as VScrollBar;
                    if (v != null && _nativeV == null)
                    {
                        _nativeV = v;
                        WireNativeBar(_nativeV, true);
                        continue;
                    }
                    var h = _grid.Controls[i] as HScrollBar;
                    if (h != null && _nativeH == null)
                    {
                        _nativeH = h;
                        WireNativeBar(_nativeH, true);
                    }
                }
            }

            private void WireNativeBar(ScrollBar bar, bool attach)
            {
                if (bar == null)
                    return;
                if (attach)
                {
                    bar.VisibleChanged += OnLayoutEvent;
                    bar.SizeChanged += OnLayoutEvent;
                    bar.LocationChanged += OnLayoutEvent;
                    bar.ValueChanged += OnValueEvent;
                }
                else
                {
                    bar.VisibleChanged -= OnLayoutEvent;
                    bar.SizeChanged -= OnLayoutEvent;
                    bar.LocationChanged -= OnLayoutEvent;
                    bar.ValueChanged -= OnValueEvent;
                }
            }

            private void WireGridEvents(bool attach)
            {
                if (attach)
                {
                    _grid.Resize += OnLayoutEvent;
                    _grid.SizeChanged += OnLayoutEvent;
                    _grid.LocationChanged += OnLayoutEvent;
                    _grid.VisibleChanged += OnLayoutEvent;
                    _grid.ParentChanged += OnParentChanged;
                    _grid.Scroll += OnGridScroll;
                    _grid.RowsAdded += OnLayoutEvent;
                    _grid.RowsRemoved += OnLayoutEvent;
                    _grid.ColumnWidthChanged += OnLayoutEvent;
                    _grid.ColumnAdded += OnLayoutEvent;
                    _grid.ColumnRemoved += OnLayoutEvent;
                    _grid.ColumnStateChanged += OnLayoutEvent;
                    _grid.Sorted += OnLayoutEvent;
                    _grid.DataBindingComplete += OnLayoutEvent;
                    _grid.Paint += OnGridPaint;
                    _grid.Disposed += OnGridDisposed;
                }
                else
                {
                    _grid.Resize -= OnLayoutEvent;
                    _grid.SizeChanged -= OnLayoutEvent;
                    _grid.LocationChanged -= OnLayoutEvent;
                    _grid.VisibleChanged -= OnLayoutEvent;
                    _grid.ParentChanged -= OnParentChanged;
                    _grid.Scroll -= OnGridScroll;
                    _grid.RowsAdded -= OnLayoutEvent;
                    _grid.RowsRemoved -= OnLayoutEvent;
                    _grid.ColumnWidthChanged -= OnLayoutEvent;
                    _grid.ColumnAdded -= OnLayoutEvent;
                    _grid.ColumnRemoved -= OnLayoutEvent;
                    _grid.ColumnStateChanged -= OnLayoutEvent;
                    _grid.Sorted -= OnLayoutEvent;
                    _grid.DataBindingComplete -= OnLayoutEvent;
                    _grid.Paint -= OnGridPaint;
                    _grid.Disposed -= OnGridDisposed;
                }
            }

            private void OnLayoutEvent(object sender, EventArgs e) { SyncLayoutAndValues(); }
            private void OnValueEvent(object sender, EventArgs e) { SyncValues(); }
            private void OnGridScroll(object sender, ScrollEventArgs e) { SyncValues(); }
            private void OnGridPaint(object sender, PaintEventArgs e) { SyncLayoutAndValues(); }
            private void OnParentChanged(object sender, EventArgs e) { ReattachToParent(); }
            private void OnGridDisposed(object sender, EventArgs e) { Dispose(); }

            private void ReattachToParent()
            {
                if (_disposed)
                    return;
                if (_hostParent != null && !_hostParent.IsDisposed)
                {
                    if (_vBar.Parent == _hostParent) _hostParent.Controls.Remove(_vBar);
                    if (_hBar.Parent == _hostParent) _hostParent.Controls.Remove(_hBar);
                }
                _hostParent = IsUnsupportedParent(_grid.Parent) ? null : _grid.Parent;
                if (_hostParent != null && !_hostParent.IsDisposed)
                {
                    _hostParent.Controls.Add(_vBar);
                    _hostParent.Controls.Add(_hBar);
                    SyncLayoutAndValues();
                }
            }

            public void SyncLayoutAndValues()
            {
                if (_syncing || _disposed || _grid.IsDisposed)
                    return;
                if (_hostParent != _grid.Parent)
                    ReattachToParent();
                if (_hostParent == null || _hostParent.IsDisposed)
                    return;

                _syncing = true;
                try
                {
                    if (_nativeV == null || _nativeH == null)
                        FindNativeBars();

                    bool shown = _grid.Visible && _grid.Width > 0 && _grid.Height > 0;
                    bool showV = shown && _nativeV != null && _nativeV.Visible && _nativeV.Width > 0 && _nativeV.Height > 0;
                    bool showH = shown && _nativeH != null && _nativeH.Visible && _nativeH.Width > 0 && _nativeH.Height > 0;
                    Color track = _grid.BackgroundColor;

                    SyncOverlay(_vBar, showV, track, 0,
                        showV ? new Rectangle(_grid.Left + _nativeV.Left, _grid.Top + _nativeV.Top, _nativeV.Width, _nativeV.Height) : Rectangle.Empty);

                    int cornerW = showV ? _nativeV.Width : 0;
                    SyncOverlay(_hBar, showH, track, cornerW,
                        showH ? new Rectangle(_grid.Left + _nativeH.Left, _grid.Top + _nativeH.Top, _nativeH.Width + cornerW, _nativeH.Height) : Rectangle.Empty);

                    SyncValuesCore(showV, showH);
                }
                finally
                {
                    _syncing = false;
                }
            }

            private void SyncOverlay(ThinScrollBar bar, bool show, Color track, int cornerReserve, Rectangle bounds)
            {
                if (!show)
                {
                    if (bar.Visible) bar.Visible = false;
                    return;
                }
                bar.TrackColor = track;
                bar.CornerReserve = cornerReserve;
                if (bar.Bounds != bounds) bar.Bounds = bounds;
                if (!bar.Visible) bar.Visible = true;
                int gridIdx = _hostParent.Controls.GetChildIndex(_grid, false);
                int barIdx = _hostParent.Controls.GetChildIndex(bar, false);
                if (gridIdx >= 0 && barIdx >= 0 && barIdx > gridIdx)
                    bar.BringToFront();
            }

            private void SyncValues()
            {
                if (_syncing || _disposed || _grid.IsDisposed)
                    return;
                _syncing = true;
                try { SyncValuesCore(_vBar.Visible, _hBar.Visible); }
                finally { _syncing = false; }
            }

            private void SyncValuesCore(bool showV, bool showH)
            {
                if (showV && !_vBar.IsDragging)
                {
                    int visibleRows, frozenRows, page, maxPos;
                    ComputeVerticalMetrics(out visibleRows, out frozenRows, out page, out maxPos);
                    int scrollableTotal = Math.Max(0, visibleRows - frozenRows);
                    int pos = GetVisibleRowOffset(_grid, _grid.FirstDisplayedScrollingRowIndex, frozenRows, visibleRows);
                    if (pos > maxPos) maxPos = pos;
                    double ratio = maxPos > 0 ? (double)pos / maxPos : 0.0;
                    double frac = scrollableTotal > 0 ? Math.Min(1.0, (double)page / scrollableTotal) : 1.0;
                    _vBar.SetMetrics(ratio, frac);
                }
                if (showH && !_hBar.IsDragging)
                {
                    int scrollableW, viewportW, maxOffset;
                    ComputeHorizontalMetrics(out scrollableW, out viewportW, out maxOffset);
                    int offset = Math.Max(0, _grid.HorizontalScrollingOffset);
                    if (offset > maxOffset) maxOffset = offset;
                    double ratio = maxOffset > 0 ? (double)offset / maxOffset : 0.0;
                    double frac = scrollableW > 0 ? Math.Min(1.0, (double)viewportW / scrollableW) : 1.0;
                    _hBar.SetMetrics(ratio, frac);
                }
            }

            private void ComputeVerticalMetrics(out int visibleRows, out int frozenRows, out int page, out int maxPos)
            {
                visibleRows = _grid.Rows.GetRowCount(DataGridViewElementStates.Visible);
                frozenRows = CountVisibleFrozenRows(_grid);
                int scrollableTotal = Math.Max(0, visibleRows - frozenRows);
                page = Math.Max(1, _grid.DisplayedRowCount(false) - frozenRows);
                maxPos = Math.Max(0, scrollableTotal - page);
            }

            private void ComputeHorizontalMetrics(out int scrollableW, out int viewportW, out int maxOffset)
            {
                int frozenW = _grid.RowHeadersVisible ? _grid.RowHeadersWidth : 0;
                scrollableW = 0;
                for (int i = 0; i < _grid.Columns.Count; i++)
                {
                    DataGridViewColumn col = _grid.Columns[i];
                    if (!col.Visible) continue;
                    if (col.Frozen) frozenW += col.Width;
                    else scrollableW += col.Width;
                }
                int vBarW = (_nativeV != null && _nativeV.Visible) ? _nativeV.Width : 0;
                int borderW = _grid.BorderStyle == BorderStyle.None ? 0 : 2;
                viewportW = Math.Max(1, _grid.ClientSize.Width - borderW - vBarW - frozenW);
                maxOffset = Math.Max(0, scrollableW - viewportW);
            }

            private void OnVerticalRatioRequested(double ratio)
            {
                if (_disposed || _grid.IsDisposed) return;
                int visibleRows, frozenRows, page, maxPos;
                ComputeVerticalMetrics(out visibleRows, out frozenRows, out page, out maxPos);
                ScrollToVisibleRowOffset((int)Math.Round(Math.Max(0.0, Math.Min(1.0, ratio)) * maxPos), frozenRows, visibleRows);
            }

            private void OnVerticalPageStep(int direction)
            {
                if (_disposed || _grid.IsDisposed) return;
                int visibleRows, frozenRows, page, maxPos;
                ComputeVerticalMetrics(out visibleRows, out frozenRows, out page, out maxPos);
                int cur = GetVisibleRowOffset(_grid, _grid.FirstDisplayedScrollingRowIndex, frozenRows, visibleRows);
                ScrollToVisibleRowOffset(Math.Max(0, Math.Min(maxPos, cur + direction * page)), frozenRows, visibleRows);
                SyncValues();
            }

            private void OnVerticalWheel(int delta)
            {
                if (_disposed || _grid.IsDisposed || delta == 0) return;
                int lines = SystemInformation.MouseWheelScrollLines > 0 ? SystemInformation.MouseWheelScrollLines : 3;
                int step = -(int)Math.Round(delta / 120.0 * lines);
                if (step == 0) step = delta > 0 ? -1 : 1;
                int visibleRows, frozenRows, page, maxPos;
                ComputeVerticalMetrics(out visibleRows, out frozenRows, out page, out maxPos);
                int cur = GetVisibleRowOffset(_grid, _grid.FirstDisplayedScrollingRowIndex, frozenRows, visibleRows);
                ScrollToVisibleRowOffset(Math.Max(0, Math.Min(maxPos, cur + step)), frozenRows, visibleRows);
                SyncValues();
            }

            private void ScrollToVisibleRowOffset(int offset, int frozenRows, int visibleRows)
            {
                if (visibleRows <= frozenRows) return;
                int targetRow = FindRowIndexByVisibleOffset(_grid, frozenRows + offset, visibleRows);
                if (targetRow < 0 || targetRow >= _grid.Rows.Count || !_grid.Rows[targetRow].Visible) return;
                try
                {
                    if (_grid.FirstDisplayedScrollingRowIndex != targetRow)
                        _grid.FirstDisplayedScrollingRowIndex = targetRow;
                }
                catch (ArgumentOutOfRangeException) { }
                catch (InvalidOperationException) { }
            }

            private void OnHorizontalRatioRequested(double ratio)
            {
                if (_disposed || _grid.IsDisposed) return;
                int scrollableW, viewportW, maxOffset;
                ComputeHorizontalMetrics(out scrollableW, out viewportW, out maxOffset);
                ApplyHorizontalOffset((int)Math.Round(Math.Max(0.0, Math.Min(1.0, ratio)) * maxOffset));
            }

            private void OnHorizontalPageStep(int direction)
            {
                if (_disposed || _grid.IsDisposed) return;
                int scrollableW, viewportW, maxOffset;
                ComputeHorizontalMetrics(out scrollableW, out viewportW, out maxOffset);
                ApplyHorizontalOffset(Math.Max(0, Math.Min(maxOffset, _grid.HorizontalScrollingOffset + direction * viewportW)));
                SyncValues();
            }

            private void OnHorizontalWheel(int delta)
            {
                if (_disposed || _grid.IsDisposed || delta == 0) return;
                int scrollableW, viewportW, maxOffset;
                ComputeHorizontalMetrics(out scrollableW, out viewportW, out maxOffset);
                int step = -(int)Math.Round(delta / 120.0 * 48 * Math.Max(1f, _grid.DeviceDpi / 96f));
                ApplyHorizontalOffset(Math.Max(0, Math.Min(maxOffset, _grid.HorizontalScrollingOffset + step)));
                SyncValues();
            }

            private void ApplyHorizontalOffset(int offset)
            {
                try
                {
                    if (_grid.HorizontalScrollingOffset != offset)
                        _grid.HorizontalScrollingOffset = offset;
                }
                catch (ArgumentOutOfRangeException) { }
                catch (InvalidOperationException) { }
            }

            private static int CountVisibleFrozenRows(DataGridView g)
            {
                int count = 0;
                for (int i = 0; i < g.Rows.Count && g.Rows[i].Frozen; i++)
                    if (g.Rows[i].Visible) count++;
                return count;
            }

            private static int GetVisibleRowOffset(DataGridView g, int rowIndex, int frozenRows, int visibleRows)
            {
                if (rowIndex < 0) return 0;
                if (visibleRows == g.Rows.Count) return Math.Max(0, rowIndex - frozenRows);
                int seen = 0;
                int limit = Math.Min(rowIndex, g.Rows.Count);
                for (int i = 0; i < limit; i++)
                    if (g.Rows[i].Visible) seen++;
                return Math.Max(0, seen - frozenRows);
            }

            private static int FindRowIndexByVisibleOffset(DataGridView g, int visibleIndex, int visibleRows)
            {
                if (visibleIndex < 0) visibleIndex = 0;
                if (visibleRows == g.Rows.Count) return Math.Min(g.Rows.Count - 1, visibleIndex);
                int seen = 0;
                int lastVisible = -1;
                for (int i = 0; i < g.Rows.Count; i++)
                {
                    if (!g.Rows[i].Visible) continue;
                    lastVisible = i;
                    if (seen == visibleIndex) return i;
                    seen++;
                }
                return lastVisible;
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                WireGridEvents(false);
                WireNativeBar(_nativeV, false);
                WireNativeBar(_nativeH, false);
                if (_hostParent != null && !_hostParent.IsDisposed)
                {
                    if (_vBar.Parent == _hostParent) _hostParent.Controls.Remove(_vBar);
                    if (_hBar.Parent == _hostParent) _hostParent.Controls.Remove(_hBar);
                }
                _vBar.Dispose();
                _hBar.Dispose();
            }
        }
    }
}
