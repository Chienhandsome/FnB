using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Thanh cuộn mảnh tự vẽ theo theme (spec style-v8-2 giao-dien.md §4): con trượt bo tròn rộng 10px × DPI
    /// nằm trên nền cùng màu nền lưới, màu thường <c>Draw.Mix(Surface, TextMuted, 0.35f)</c>,
    /// rê chuột hoặc kéo đậm lên <see cref="ThemeTokens.TextMuted"/>. Hỗ trợ kéo con trượt, bấm vùng trống
    /// nhảy trang và chuyển sự kiện bánh xe chuột.
    /// </summary>
    internal sealed class ThinScrollBar : Control
    {
        private readonly Orientation _orientation;
        private Color _trackColor = Color.Empty;
        private int _cornerReserve;
        private double _ratio;
        private double _viewportFraction = 1.0;
        private int _thumbStart;
        private int _thumbLength;
        private bool _hover;
        private bool _dragging;
        private int _dragOffset;

        public event Action<double> ScrollRatioRequested;
        public event Action<int> PageStepRequested;
        public event Action<int> WheelRequested;

        public ThinScrollBar(Orientation orientation)
        {
            _orientation = orientation;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            ThemeManager.ThemeChanged += OnThemeChanged;
        }

        public Orientation Orientation
        {
            get { return _orientation; }
        }

        public Color TrackColor
        {
            get { return _trackColor; }
            set
            {
                if (_trackColor == value)
                    return;
                _trackColor = value;
                Invalidate();
            }
        }

        /// <summary>Phần góc dưới-phải phủ thêm khi cả hai thanh cuộn đều hiện; con trượt không chạy vào vùng này.</summary>
        public int CornerReserve
        {
            get { return _cornerReserve; }
            set
            {
                int next = Math.Max(0, value);
                if (_cornerReserve == next)
                    return;
                _cornerReserve = next;
                RecalculateThumb();
                Invalidate();
            }
        }

        public bool IsDragging
        {
            get { return _dragging; }
        }

        internal double RatioForTest
        {
            get { return _ratio; }
        }

        internal int ThumbStartForTest
        {
            get { return _thumbStart; }
        }

        internal int ThumbLengthForTest
        {
            get { return _thumbLength; }
        }

        internal int TrackLengthForTest
        {
            get { return TrackLength; }
        }

        internal Color ThumbColorForTest
        {
            get { return ResolveThumbColor(ThemeManager.Current, _hover || _dragging); }
        }

        internal static Color ResolveThumbColor(ThemeTokens t, bool hot)
        {
            ThemeTokens tokens = t ?? ThemeManager.Current;
            return hot ? tokens.TextMuted : Draw.Mix(tokens.Surface, tokens.TextMuted, 0.35f);
        }

        private float DpiScale
        {
            get { return Math.Max(1f, DeviceDpi / 96f); }
        }

        private int TrackLength
        {
            get
            {
                int raw = _orientation == Orientation.Vertical ? Height : Width;
                return Math.Max(1, raw - _cornerReserve);
            }
        }

        /// <summary>Cập nhật vị trí (0..1) và tỷ lệ kích thước con trượt (0..1); chỉ vẽ lại khi thay đổi.</summary>
        public void SetMetrics(double ratio, double viewportFraction)
        {
            double clampedRatio = Math.Max(0.0, Math.Min(1.0, ratio));
            double clampedFrac = Math.Max(0.01, Math.Min(1.0, viewportFraction));
            _ratio = clampedRatio;
            _viewportFraction = clampedFrac;

            int oldStart = _thumbStart;
            int oldLen = _thumbLength;
            RecalculateThumb();
            if (_thumbStart != oldStart || _thumbLength != oldLen)
                Invalidate();
        }

        private void RecalculateThumb()
        {
            int track = TrackLength;
            int minThumb = Math.Min(track, Math.Max(18, (int)Math.Round(24 * DpiScale)));
            int len = Math.Max(minThumb, Math.Min(track, (int)Math.Round(track * _viewportFraction)));
            int travel = Math.Max(0, track - len);
            int start = (int)Math.Round(travel * _ratio);
            if (start < 0) start = 0;
            if (start > travel) start = travel;
            _thumbLength = len;
            _thumbStart = start;
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            RecalculateThumb();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (!_hover)
            {
                _hover = true;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover && !_dragging)
            {
                _hover = false;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
                return;

            int track = TrackLength;
            int pos = _orientation == Orientation.Vertical ? e.Y : e.X;
            if (pos >= track)
                return;

            if (pos >= _thumbStart && pos <= _thumbStart + _thumbLength)
            {
                _dragging = true;
                _dragOffset = pos - _thumbStart;
                Capture = true;
                Invalidate();
            }
            else if (pos < _thumbStart)
            {
                Action<int> h = PageStepRequested;
                if (h != null)
                    h(-1);
            }
            else
            {
                Action<int> h = PageStepRequested;
                if (h != null)
                    h(1);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_dragging)
                return;

            int track = TrackLength;
            int travel = Math.Max(0, track - _thumbLength);
            if (travel <= 0)
                return;

            int pos = _orientation == Orientation.Vertical ? e.Y : e.X;
            int nextStart = Math.Max(0, Math.Min(travel, pos - _dragOffset));
            double nextRatio = (double)nextStart / travel;
            if (nextStart != _thumbStart)
            {
                _thumbStart = nextStart;
                _ratio = nextRatio;
                Invalidate();
            }
            Action<double> h = ScrollRatioRequested;
            if (h != null)
                h(nextRatio);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                Capture = false;
                _hover = ClientRectangle.Contains(e.Location);
                Invalidate();
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (_dragging)
            {
                _dragging = false;
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Action<int> h = WheelRequested;
            if (h != null)
                h(e.Delta);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ThemeTokens t = ThemeManager.Current;
            Graphics g = e.Graphics;
            Color bg = _trackColor.IsEmpty ? t.Surface : _trackColor;
            using (var bgBrush = new SolidBrush(bg))
                g.FillRectangle(bgBrush, ClientRectangle);

            if (Width <= 2 || Height <= 2 || _thumbLength <= 0)
                return;

            float s = DpiScale;
            int lane = Math.Max(6, (int)Math.Round(10 * s));
            int pad = Math.Max(1, (int)Math.Round(1 * s));
            int thickness = Math.Max(4, lane - pad * 2);

            RectangleF pill;
            if (_orientation == Orientation.Vertical)
            {
                float x = Math.Max(0, Width - lane) + (lane - thickness) / 2f;
                float y = _thumbStart + pad;
                float h = Math.Max(thickness, _thumbLength - pad * 2);
                pill = new RectangleF(x, y, thickness, h);
            }
            else
            {
                float x = _thumbStart + pad;
                float y = Math.Max(0, Height - lane) + (lane - thickness) / 2f;
                float w = Math.Max(thickness, _thumbLength - pad * 2);
                pill = new RectangleF(x, y, w, thickness);
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color thumb = ResolveThumbColor(t, _hover || _dragging);
            using (GraphicsPath path = Draw.Rounded(pill, thickness / 2f))
            using (var br = new SolidBrush(thumb))
                g.FillPath(br, path);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }
}
