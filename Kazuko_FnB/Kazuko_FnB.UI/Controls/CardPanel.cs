using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Khung thẻ bo góc (spec style-v8 giao-dien-them.md §2): nền <see cref="ThemeTokens.Surface"/>,
    /// bo góc 8px × DPI, viền 1px <see cref="ThemeTokens.Border"/>, khoảng ngoài góc bo tô <see cref="SurfaceColor"/>.
    /// </summary>
    internal class CardPanel : Panel
    {
        private Color _surfaceColor;
        private Color _cardColor;
        private Color _borderColor;
        private int _radius = 8;

        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            ApplyTheme(ThemeManager.Current);
            UpdateCardPadding();
        }

        /// <summary>Màu nền bên ngoài góc bo (thường là <see cref="ThemeTokens.Background"/>).</summary>
        public Color SurfaceColor
        {
            get { return _surfaceColor; }
            set
            {
                if (_surfaceColor == value)
                    return;
                _surfaceColor = value;
                Invalidate();
            }
        }

        /// <summary>Màu nền bên trong thẻ (thường là <see cref="ThemeTokens.Surface"/>).</summary>
        public Color CardColor
        {
            get { return _cardColor; }
            set
            {
                if (_cardColor == value)
                    return;
                _cardColor = value;
                BackColor = value;
                Invalidate();
            }
        }

        /// <summary>Màu viền 1px của thẻ (thường là <see cref="ThemeTokens.Border"/>).</summary>
        public Color BorderColor
        {
            get { return _borderColor; }
            set
            {
                if (_borderColor == value)
                    return;
                _borderColor = value;
                Invalidate();
            }
        }

        /// <summary>Bán kính bo góc ở 96 DPI (mặc định 8px).</summary>
        public int Radius
        {
            get { return _radius; }
            set
            {
                if (_radius == value)
                    return;
                _radius = Math.Max(0, value);
                UpdateCardPadding();
                Invalidate();
            }
        }

        public void ApplyTheme(ThemeTokens t)
        {
            ThemeTokens tokens = t ?? ThemeManager.Current;
            _surfaceColor = tokens.Background;
            _cardColor = tokens.Surface;
            _borderColor = tokens.Border;
            BackColor = tokens.Surface;
            ForeColor = tokens.Text;
            Invalidate();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            UpdateCardPadding();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var outside = new SolidBrush(_surfaceColor))
                g.FillRectangle(outside, ClientRectangle);

            if (Width <= 2 || Height <= 2)
                return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = DeviceDpi / 96f;
            float radius = Math.Max(0f, _radius * s);
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = Draw.Rounded(rect, radius))
            {
                using (var fill = new SolidBrush(_cardColor))
                    g.FillPath(fill, path);
                using (var pen = new Pen(_borderColor, 1f))
                    g.DrawPath(pen, path);
            }
        }

        private void UpdateCardPadding()
        {
            float s = DeviceDpi / 96f;
            int pad = 1 + (int)Math.Ceiling(_radius * s * 0.6f);
            Padding = new Padding(pad);
        }
    }
}
