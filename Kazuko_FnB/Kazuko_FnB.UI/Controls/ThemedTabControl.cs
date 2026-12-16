using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// TabControl vẽ theo theme (spec style-v8-2 giao-dien.md §1): tab bo góc trên 6px × DPI, cao 30px × DPI,
    /// cách nhau 4px; tab đang mở nền Surface, chữ đậm, vạch Primary 3px trên đỉnh, che đường kẻ dưới;
    /// tab khác pha nhẹ màu chính, rê chuột pha về Surface; ẩn hẳn mũi tên ◂▸ của Windows và dùng nút "»" khi tràn.
    /// Phần bố cục và vẽ nằm ở <c>ThemedTabControl.Paint.cs</c>.
    /// </summary>
    internal sealed partial class ThemedTabControl : TabControl
    {
        private const int WM_SIZE = 0x0005;
        private const int WM_WINDOWPOSCHANGED = 0x0047;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONDBLCLK = 0x0203;
        private const int WM_PARENTNOTIFY = 0x0210;
        private const int WM_NCHITTEST = 0x0084;
        private const int HTCLIENT = 1;

        private readonly Font _bodyFont;
        private readonly Font _boldFont;
        private readonly ToolTip _tip = new ToolTip();
        private readonly HashSet<TabPage> _watchedPages = new HashSet<TabPage>();

        private Rectangle[] _tabRects = new Rectangle[0];
        private bool[] _tabTruncated = new bool[0];
        private Rectangle _overflowRect = Rectangle.Empty;
        private bool _hasOverflow;
        private int _firstVisible;
        private int _stripBottom;
        private int _hoverTab = -1;
        private bool _hoverOverflow;
        private string _lastTipText = "";
        private bool _layoutDirty = true;
        private bool _updatingItemSize;
        private int _lastLayoutWidth = -1;
        private int _lastLayoutDpi = -1;
        private ThemedContextMenu _overflowMenu;

        public ThemedTabControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DrawMode = TabDrawMode.OwnerDrawFixed;
            float s = DpiScale;
            SizeMode = TabSizeMode.Fixed;
            Padding = new Point((int)(14 * s), (int)(5 * s));
            ItemSize = new Size(Math.Max(48, (int)Math.Round(80 * s)), Math.Max(24, (int)Math.Round(30 * s)));
            _bodyFont = AppFonts.Body(9.5f);
            _boldFont = AppFonts.Bold(9.5f);
            Font = _bodyFont;
            ThemeManager.ThemeChanged += OnThemeChanged;
        }

        private float DpiScale
        {
            get { return Math.Max(1f, DeviceDpi / 96f); }
        }

        /// <summary>Hình chữ nhật hiển thị thật của tab (rỗng nếu tab đang ẩn sau nút "»").</summary>
        internal Rectangle GetVisualTabRect(int index)
        {
            EnsureLayout();
            if (index < 0 || index >= _tabRects.Length)
                return Rectangle.Empty;
            return _tabRects[index];
        }

        internal bool OverflowButtonVisibleForTest
        {
            get
            {
                EnsureLayout();
                return _hasOverflow;
            }
        }

        internal Rectangle OverflowButtonRectForTest
        {
            get
            {
                EnsureLayout();
                return _overflowRect;
            }
        }

        private void MarkLayoutDirty()
        {
            _layoutDirty = true;
        }

        private void EnsureLayout()
        {
            if (!_layoutDirty && _lastLayoutWidth == Width && _lastLayoutDpi == DeviceDpi && _tabRects.Length == TabCount)
                return;
            ComputeTabLayout();
        }

        private int HitTestTab(Point p)
        {
            for (int i = 0; i < _tabRects.Length; i++)
                if (!_tabRects[i].IsEmpty && _tabRects[i].Contains(p))
                    return i;
            return -1;
        }

        private void ShowOverflowMenu()
        {
            EnsureLayout();
            if (!_hasOverflow)
                return;
            if (_overflowMenu != null)
            {
                _overflowMenu.Dispose();
                _overflowMenu = null;
            }
            _overflowMenu = new ThemedContextMenu();
            for (int i = 0; i < TabCount; i++)
            {
                if (i < _tabRects.Length && !_tabRects[i].IsEmpty)
                    continue;
                TabPage page = TabPages[i];
                _overflowMenu.AddItem(page.Text, delegate
                {
                    SelectedTab = page;
                });
            }
            if (_overflowMenu.Items.Count == 0)
                return;
            _overflowMenu.Show(this, new Point(_overflowRect.Left, _overflowRect.Bottom));
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_LBUTTONDOWN || m.Msg == WM_LBUTTONDBLCLK)
            {
                int lp = (int)m.LParam.ToInt64();
                var pt = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
                EnsureLayout();
                if (pt.Y <= _stripBottom)
                {
                    if (_hasOverflow && _overflowRect.Contains(pt))
                    {
                        Focus();
                        ShowOverflowMenu();
                        return;
                    }
                    int hit = HitTestTab(pt);
                    if (hit >= 0)
                    {
                        Focus();
                        if (SelectedIndex != hit)
                            SelectedIndex = hit;
                        return;
                    }
                    return;
                }
            }

            base.WndProc(ref m);

            if (m.Msg == WM_NCHITTEST)
                ClaimPaintedTabs(ref m);

            if (m.Msg == WM_SIZE || m.Msg == WM_WINDOWPOSCHANGED || m.Msg == WM_PARENTNOTIFY)
                HideUpDown();
        }

        /// <summary>
        /// TabControl gốc trả HTTRANSPARENT ở mọi chỗ ngoài tab gốc của nó, mà tab gốc hẹp hơn tab tự vẽ:
        /// phải tự nhận chuột trên tab đã vẽ, không thì cú bấm rơi xuống control cha.
        /// </summary>
        private void ClaimPaintedTabs(ref Message m)
        {
            long lp = m.LParam.ToInt64();
            Point pt = PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
            EnsureLayout();
            if (HitTestTab(pt) >= 0 || (_hasOverflow && _overflowRect.Contains(pt)))
                m.Result = (IntPtr)HTCLIENT;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            MarkLayoutDirty();
            EnsureLayout();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            MarkLayoutDirty();
            EnsureLayout();
            Invalidate();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            MarkLayoutDirty();
            EnsureLayout();
            Invalidate();
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            MarkLayoutDirty();
            EnsureLayout();
            Invalidate();
            base.OnSelectedIndexChanged(e);
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            var page = e.Control as TabPage;
            if (page != null && _watchedPages.Add(page))
                page.TextChanged += OnTabPageTextChanged;
            MarkLayoutDirty();
            Invalidate();
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            base.OnControlRemoved(e);
            var page = e.Control as TabPage;
            if (page != null && _watchedPages.Remove(page))
                page.TextChanged -= OnTabPageTextChanged;
            MarkLayoutDirty();
            Invalidate();
        }

        private void OnTabPageTextChanged(object sender, EventArgs e)
        {
            MarkLayoutDirty();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            EnsureLayout();
            int hit = HitTestTab(e.Location);
            bool overOverflow = _hasOverflow && _overflowRect.Contains(e.Location);
            if (hit != _hoverTab || overOverflow != _hoverOverflow)
            {
                _hoverTab = hit;
                _hoverOverflow = overOverflow;
                Cursor = (hit >= 0 || overOverflow) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }

            string tip = "";
            if (hit >= 0 && hit < _tabTruncated.Length && _tabTruncated[hit])
                tip = TabPages[hit].Text ?? "";
            else if (overOverflow)
                tip = "Các tab khác";
            if (!string.Equals(tip, _lastTipText, StringComparison.Ordinal))
            {
                _lastTipText = tip;
                _tip.SetToolTip(this, tip);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverTab != -1 || _hoverOverflow)
            {
                _hoverTab = -1;
                _hoverOverflow = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
            if (_lastTipText.Length > 0)
            {
                _lastTipText = "";
                _tip.SetToolTip(this, "");
            }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            Invalidate(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                foreach (TabPage p in _watchedPages)
                    p.TextChanged -= OnTabPageTextChanged;
                _watchedPages.Clear();
                if (_overflowMenu != null)
                {
                    _overflowMenu.Dispose();
                    _overflowMenu = null;
                }
                _tip.Dispose();
                _bodyFont.Dispose();
                _boldFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>Thanh kéo đổi chiều cao pane dưới lưới; tô màu viền theo theme.</summary>
    internal sealed class PaneSplitter : Splitter
    {
        public PaneSplitter()
        {
            Dock = DockStyle.Bottom;
            Width = 5;
            Height = Math.Max(5, (int)(6 * DeviceDpi / 96f));
            MinExtra = 120;
            MinSize = 90;
            Cursor = Cursors.HSplit;
            ApplyTheme();
            ThemeManager.ThemeChanged += OnThemeChanged;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            BackColor = Draw.Mix(ThemeManager.Current.Background, ThemeManager.Current.Border, 0.55f);
        }

        /// <summary>Vẽ 5 chấm ở giữa thanh để người dùng thấy đây là chỗ kéo được.</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            float s = DeviceDpi / 96f;
            int d = Math.Max(2, (int)(3 * s));
            int gap = (int)(4 * s);
            int count = 5;
            int total = count * d + (count - 1) * gap;
            int x = (Width - total) / 2;
            int y = (Height - d) / 2;
            using (var brush = new SolidBrush(Draw.Mix(BackColor, ThemeManager.Current.TextMuted, 0.7f)))
            {
                for (int i = 0; i < count; i++)
                    e.Graphics.FillEllipse(brush, x + i * (d + gap), y, d, d);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }
}
