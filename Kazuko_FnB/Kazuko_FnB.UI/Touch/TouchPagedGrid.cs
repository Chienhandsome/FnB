using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Dữ liệu hiển thị cho một ô trên lưới cảm ứng dùng chung (TouchPagedGrid).</summary>
    internal sealed class TouchGridTile
    {
        public object Tag { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string CornerBadge { get; set; }
        public string RightTopText { get; set; }
        public string RightBottomText { get; set; }
        public string LeftColText { get; set; }
        public Color BackColor { get; set; }
        public Color ForeColor { get; set; }
        public Color BorderColor { get; set; }
        public bool IsSelected { get; set; }
        public bool IsLineRow { get; set; }
        public bool IsItemRow { get; set; }
        public bool IsMuted { get; set; }
        public bool PreserveBackColor { get; set; }
        public bool HasStatusForeColor { get; set; }
        public Dictionary<string, string> ColumnValues { get; set; }
        public string[] Cells { get; set; }
    }

    internal sealed class TouchTileTapEventArgs : EventArgs
    {
        public int Index { get; private set; }
        public TouchGridTile Tile { get; private set; }

        public TouchTileTapEventArgs(int index, TouchGridTile tile)
        {
            Index = index;
            Tile = tile;
        }
    }

    /// <summary>
    /// Lưới ô cảm ứng tự vẽ dùng chung cho khu vực (1x5), bàn (3x5), nhóm món (1x8), món (2x8), dòng hóa đơn (1x6).
    /// Co giãn theo kích thước vùng chứa, KHÔNG có thanh cuộn Windows; lật trang bằng thanh nút to ở đáy hoặc vuốt.
    /// Phần vẽ nằm ở TouchPagedGrid.Paint.cs.
    /// </summary>
    internal sealed partial class TouchPagedGrid : Control
    {
        private readonly List<TouchGridTile> _items = new List<TouchGridTile>();
        private int _columns = 3;
        private int _rows = 5;
        private int _pageIndex;
        private int _pressedSlot = -1;
        private int _pressedPager; // 0 = none, -1 = prev, 1 = next, 2 = gear
        private Point _mouseDownPoint;
        private bool _pointerDown;
        private TouchGridConfig _gridConfig;
        private bool _showSettingsButton;

        private Rectangle _prevRect;
        private Rectangle _pageLabelRect;
        private Rectangle _nextRect;
        private Rectangle _gearRect;
        private Rectangle[] _slotRects = new Rectangle[0];

        private readonly Font _titleFont;
        private readonly Font _subFont;
        private readonly Font _badgeFont;
        private readonly Font _pagerFont;

        public event EventHandler<TouchTileTapEventArgs> TileTapped;
        public event EventHandler EmptyAreaTapped;
        public event EventHandler SettingsRequested;

        public int Columns
        {
            get { return _columns; }
            set { _columns = Math.Max(1, value); ClampPage(); Invalidate(); }
        }

        public int Rows
        {
            get { return _rows; }
            set { _rows = Math.Max(1, value); ClampPage(); Invalidate(); }
        }

        public int PageSize { get { return _columns * _rows; } }
        public int PageIndex { get { return _pageIndex; } }
        public int PageCount { get { return Math.Max(1, (_items.Count + PageSize - 1) / PageSize); } }
        public bool HasPager { get { return PageCount > 1; } }
        public bool ShowSettingsButton
        {
            get { return _showSettingsButton; }
            set { _showSettingsButton = value; Invalidate(); }
        }
        public TouchGridConfig GridConfig { get { return _gridConfig; } }
        private bool HasBottomBar { get { return HasPager || _showSettingsButton; } }
        public int ItemCount { get { return _items.Count; } }
        public Color SurfaceBackColor { get; set; }
        public Color SelectedBorderColor { get; set; }
        public int CellGap { get; set; }
        public string EmptyText { get; set; }
        public float[] ColumnWeights { get; set; }
        public bool[] ColumnRightAlign { get; set; }

        public TouchPagedGrid(int columns, int rows, float titleFontDelta = 0.5f)
        {
            _columns = Math.Max(1, columns);
            _rows = Math.Max(1, rows);
            SetStyle(
                ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
                true);
            SurfaceBackColor = TouchPalette.MapBackground;
            SelectedBorderColor = TouchPalette.SelectedAreaBorder;
            CellGap = 5;
            Cursor = Cursors.Hand;
            TabStop = false;

            _titleFont = TouchPalette.CreateHeadingFont(titleFontDelta, FontStyle.Bold);
            _subFont = TouchPalette.CreateBodyFont(-1f, FontStyle.Regular);
            _badgeFont = TouchPalette.CreateBodyFont(-1f, FontStyle.Bold);
            _pagerFont = TouchPalette.CreateHeadingFont(0f, FontStyle.Bold);
        }

        public void SetItems(IList<TouchGridTile> tiles, bool resetPage = false)
        {
            _items.Clear();
            if (tiles != null)
            {
                for (int i = 0; i < tiles.Count; i++)
                    _items.Add(tiles[i]);
            }
            if (resetPage)
                _pageIndex = 0;
            ClampPage();
            Invalidate();
        }

        public void GoToPage(int page)
        {
            int next = Math.Max(0, Math.Min(PageCount - 1, page));
            if (next != _pageIndex)
            {
                _pageIndex = next;
                Invalidate();
            }
        }

        public void EnsureItemVisible(int itemIndex)
        {
            if (itemIndex < 0 || itemIndex >= _items.Count)
                return;
            GoToPage(itemIndex / PageSize);
        }

        public TouchGridTile GetItemAt(int itemIndex)
        {
            return itemIndex >= 0 && itemIndex < _items.Count ? _items[itemIndex] : null;
        }

        /// <summary>
        /// Áp thiết lập cột/dòng/màu do người dùng lưu (null = giữ nguyên hiển thị mặc định).
        /// Đổi số dòng/cột thì lưới chia lại ngay và quay về trang đầu.
        /// </summary>
        public void ApplyGridConfig(TouchGridConfig config)
        {
            _gridConfig = config != null ? config.Clone() : null;
            if (_gridConfig != null)
            {
                int newCols = TouchGridConfig.ClampDimension(_gridConfig.ColumnCount);
                int newRows = TouchGridConfig.ClampDimension(_gridConfig.RowCount);
                bool dimsChanged = newCols != _columns || newRows != _rows;
                _columns = newCols;
                _rows = newRows;
                if (dimsChanged)
                    _pageIndex = 0;
                ClampPage();
            }
            Invalidate();
        }

        internal Rectangle GearRectForTest
        {
            get
            {
                ComputeLayoutRects();
                return _gearRect;
            }
        }

        internal void TapSettingsForTest()
        {
            ComputeLayoutRects();
            if (_gearRect.IsEmpty)
                return;
            int cx = _gearRect.X + _gearRect.Width / 2;
            int cy = _gearRect.Y + _gearRect.Height / 2;
            OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, cx, cy, 0));
            OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, cx, cy, 0));
        }

        /// <summary>Trả về màu nền thật đang vẽ của một mục theo chỉ số toàn cục (dùng cho selftest).</summary>
        internal Color GetRenderedBackColorForTest(int itemIndex)
        {
            if (itemIndex < 0 || itemIndex >= _items.Count)
                return Color.Empty;
            return ResolvePaintBackColor(_items[itemIndex], itemIndex);
        }

        /// <summary>Tính lại hình chữ nhật các ô hiện hành và trả về danh sách vùng vẽ (dùng cho selftest bố cục).</summary>
        internal Rectangle[] GetVisibleSlotBoundsForTest()
        {
            ComputeLayoutRects();
            return (Rectangle[])_slotRects.Clone();
        }

        /// <summary>Mô phỏng chạm thật vào ô theo chỉ số mục qua đúng luồng MouseDown/MouseUp.</summary>
        internal bool TapItemByIndexForTest(int itemIndex)
        {
            if (itemIndex < 0 || itemIndex >= _items.Count)
                return false;
            EnsureItemVisible(itemIndex);
            ComputeLayoutRects();
            int slot = itemIndex - _pageIndex * PageSize;
            if (slot < 0 || slot >= _slotRects.Length)
                return false;
            Rectangle r = _slotRects[slot];
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, cx, cy, 0));
            OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, cx, cy, 0));
            return true;
        }

        /// <summary>Mô phỏng chạm thật vào vùng trống dưới các mục qua đúng luồng chuột (dùng cho selftest).</summary>
        internal bool TapEmptyAreaForTest()
        {
            ComputeLayoutRects();
            int start = _pageIndex * PageSize;
            int visibleCount = Math.Max(0, Math.Min(PageSize, _items.Count - start));
            if (visibleCount >= _slotRects.Length)
                return false;
            Rectangle r = _slotRects[visibleCount];
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, cx, cy, 0));
            OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, cx, cy, 0));
            return true;
        }

        /// <summary>Mô phỏng bấm nút lật trang Tiếp qua đúng luồng chuột (dùng cho selftest).</summary>
        internal void TapNextPageForTest()
        {
            ComputeLayoutRects();
            int cx = _nextRect.X + _nextRect.Width / 2;
            int cy = _nextRect.Y + _nextRect.Height / 2;
            OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, cx, cy, 0));
            OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, cx, cy, 0));
        }

        private void ClampPage()
        {
            int maxPage = PageCount - 1;
            if (_pageIndex > maxPage)
                _pageIndex = maxPage;
            if (_pageIndex < 0)
                _pageIndex = 0;
        }

        private int PagerHeightPx()
        {
            float s = DeviceDpi / 96f;
            return Math.Max(34, (int)(38 * s));
        }

        private void ComputeLayoutRects()
        {
            float s = DeviceDpi / 96f;
            int pad = Math.Max(2, (int)(3 * s));
            int gap = Math.Max(2, (int)(CellGap * s));
            bool showBar = HasBottomBar;
            int pagerH = showBar ? PagerHeightPx() : 0;
            int w = Math.Max(10, ClientSize.Width);
            int h = Math.Max(10, ClientSize.Height);

            int gridTop = pad;
            int gridH = Math.Max(20, showBar ? (h - pagerH - pad * 3) : (h - pad * 2));
            int gridW = Math.Max(20, w - pad * 2);

            if (showBar)
            {
                int pagerY = h - pagerH - pad;
                int barGap = Math.Max(2, (int)(3 * s));
                int maxGearW = gridW < (int)(160 * s) ? Math.Max(26, (int)(30 * s)) : pagerH;
                int gearW = _showSettingsButton ? Math.Max(26, Math.Min(maxGearW, gridW / 3)) : 0;
                _gearRect = _showSettingsButton
                    ? new Rectangle(w - pad - gearW, pagerY, gearW, pagerH)
                    : Rectangle.Empty;

                if (HasPager)
                {
                    int pagerRight = _showSettingsButton ? (_gearRect.Left - barGap) : (w - pad);
                    int pagerAvailW = Math.Max(40, pagerRight - pad);
                    int minLabelW = Math.Max(22, (int)(30 * s));
                    int btnW = Math.Max(22, Math.Min((int)(84 * s), (pagerAvailW - minLabelW) / 2));
                    if (btnW * 2 + 16 > pagerAvailW)
                        btnW = Math.Max(18, (pagerAvailW - 16) / 2);
                    _prevRect = new Rectangle(pad, pagerY, btnW, pagerH);
                    _nextRect = new Rectangle(pagerRight - btnW, pagerY, btnW, pagerH);
                    _pageLabelRect = new Rectangle(
                        _prevRect.Right + 1,
                        pagerY,
                        Math.Max(10, _nextRect.Left - _prevRect.Right - 2),
                        pagerH);
                }
                else
                {
                    _prevRect = Rectangle.Empty;
                    _nextRect = Rectangle.Empty;
                    _pageLabelRect = Rectangle.Empty;
                }
            }
            else
            {
                _prevRect = Rectangle.Empty;
                _nextRect = Rectangle.Empty;
                _pageLabelRect = Rectangle.Empty;
                _gearRect = Rectangle.Empty;
            }

            int totalSlots = PageSize;
            if (_slotRects.Length != totalSlots)
                _slotRects = new Rectangle[totalSlots];

            float cellW = (gridW - gap * (_columns - 1)) / (float)_columns;
            float cellH = (gridH - gap * (_rows - 1)) / (float)_rows;

            for (int r = 0; r < _rows; r++)
            {
                int y1 = gridTop + (int)Math.Round(r * (cellH + gap));
                int y2 = r == _rows - 1 ? gridTop + gridH : gridTop + (int)Math.Round(r * (cellH + gap) + cellH);
                for (int c = 0; c < _columns; c++)
                {
                    int x1 = pad + (int)Math.Round(c * (cellW + gap));
                    int x2 = c == _columns - 1 ? pad + gridW : pad + (int)Math.Round(c * (cellW + gap) + cellW);
                    _slotRects[r * _columns + c] = new Rectangle(x1, y1, Math.Max(4, x2 - x1), Math.Max(4, y2 - y1));
                }
            }
        }

        private int HitTestSlot(Point p)
        {
            int start = _pageIndex * PageSize;
            for (int i = 0; i < _slotRects.Length; i++)
            {
                if (start + i >= _items.Count)
                    break;
                if (_slotRects[i].Contains(p))
                    return i;
            }
            return -1;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
                return;
            ComputeLayoutRects();
            _pointerDown = true;
            _mouseDownPoint = e.Location;
            _pressedSlot = -1;
            _pressedPager = 0;

            if (_showSettingsButton && _gearRect.Contains(e.Location))
                _pressedPager = 2;
            else if (HasPager && _prevRect.Contains(e.Location) && _pageIndex > 0)
                _pressedPager = -1;
            else if (HasPager && _nextRect.Contains(e.Location) && _pageIndex < PageCount - 1)
                _pressedPager = 1;
            else
                _pressedSlot = HitTestSlot(e.Location);

            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_pointerDown || e.Button != MouseButtons.Left)
                return;
            _pointerDown = false;
            ComputeLayoutRects();

            int dx = e.X - _mouseDownPoint.X;
            int dy = e.Y - _mouseDownPoint.Y;
            int swipeThreshold = (int)(36 * DeviceDpi / 96f);

            int prevPager = _pressedPager;
            int prevSlot = _pressedSlot;
            _pressedPager = 0;
            _pressedSlot = -1;

            // Vuốt lên/trái -> trang sau; vuốt xuống/phải -> trang trước.
            if (Math.Abs(dy) >= swipeThreshold || Math.Abs(dx) >= swipeThreshold)
            {
                if (Math.Abs(dy) >= Math.Abs(dx))
                    GoToPage(dy < 0 ? _pageIndex + 1 : _pageIndex - 1);
                else
                    GoToPage(dx < 0 ? _pageIndex + 1 : _pageIndex - 1);
                Invalidate();
                return;
            }

            if (prevPager == 2 && _showSettingsButton && _gearRect.Contains(e.Location))
            {
                Invalidate();
                if (SettingsRequested != null)
                    SettingsRequested(this, EventArgs.Empty);
                return;
            }
            if (prevPager == -1 && _prevRect.Contains(e.Location))
            {
                GoToPage(_pageIndex - 1);
                Invalidate();
                return;
            }
            if (prevPager == 1 && _nextRect.Contains(e.Location))
            {
                GoToPage(_pageIndex + 1);
                Invalidate();
                return;
            }

            int hit = HitTestSlot(e.Location);
            Invalidate();
            if (hit >= 0 && hit == prevSlot)
            {
                int itemIndex = _pageIndex * PageSize + hit;
                if (itemIndex >= 0 && itemIndex < _items.Count && TileTapped != null)
                    TileTapped(this, new TouchTileTapEventArgs(itemIndex, _items[itemIndex]));
            }
            else if (hit < 0 && prevSlot < 0 && prevPager == 0 && EmptyAreaTapped != null)
            {
                EmptyAreaTapped(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_pointerDown || _pressedSlot >= 0 || _pressedPager != 0)
            {
                _pointerDown = false;
                _pressedSlot = -1;
                _pressedPager = 0;
                Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _subFont.Dispose();
                _badgeFont.Dispose();
                _pagerFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
