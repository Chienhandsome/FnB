using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Biểu tượng tự vẽ bằng GDI+ trên TouchButton (không cần file ảnh).</summary>
    internal enum TouchGlyphKind
    {
        None = 0,
        Keyboard = 1,
        Power = 2,
        LeftArrow = 3,
        RightArrow = 4
    }

    /// <summary>
    /// Nút cảm ứng tự vẽ: bo góc, màu lấy từ TouchPalette, hỗ trợ vẽ biểu tượng tự vẽ (bàn phím ảo, nút nguồn)
    /// và không chiếm focus khi đặt PreventFocus = true.
    /// </summary>
    internal sealed class TouchButton : Control
    {
        private bool _pressed;
        private bool _hovered;
        private Image _icon;

        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }
        public Color SelectedBorderColor { get; set; }
        public int CornerRadius { get; set; }
        public bool MultiLine { get; set; }
        public bool IsSelected { get; set; }
        public bool PreventFocus { get; set; }
        public bool RightAlignText { get; set; }
        public TouchGlyphKind Glyph { get; set; }
        /// <summary>Dòng chữ thứ hai (vd. số tiền lớn bên dưới nhãn); rỗng thì vẽ 1 dòng như cũ.</summary>
        public string SubText { get; set; }
        /// <summary>Font riêng cho <see cref="SubText"/>; null thì dùng cùng Font.</summary>
        public Font SubFont { get; set; }
        /// <summary>
        /// Icon vẽ bên trái chữ (~45% chiều cao mặt nút, cách chữ 8*s, cả cụm căn giữa mặt nút).
        /// Null = vẽ y như cũ. Nút không sở hữu ảnh (ảnh dùng chung từ IconCatalog), không Dispose.
        /// </summary>
        public Image Icon
        {
            get { return _icon; }
            set
            {
                if (ReferenceEquals(_icon, value))
                    return;
                _icon = value;
                Invalidate();
            }
        }

        public TouchButton()
        {
            SetStyle(
                ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
                true);
            FillColor = TouchPalette.PrimaryButtonBack;
            ForeColor = TouchPalette.TextLight;
            BorderColor = TouchPalette.ButtonLightBorder;
            SelectedBorderColor = TouchPalette.SelectedAreaBorder;
            CornerRadius = TouchPalette.ButtonCornerRadius;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        /// <summary>Kích hoạt sự kiện Click thật (dùng cho thao tác phím tắt hoặc selftest).</summary>
        public void PerformClick()
        {
            if (Enabled && Visible)
                OnClick(EventArgs.Empty);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                if (!PreventFocus && CanFocus)
                    Focus();
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_pressed)
            {
                _pressed = false;
                Invalidate();
            }
            base.OnMouseUp(e);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled)
                _pressed = false;
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = DeviceDpi / 96f;

            Color parentBg = Parent != null ? Parent.BackColor : TouchPalette.OrderBackground;
            g.Clear(parentBg);

            Color baseFill = Enabled ? FillColor : TouchPalette.PagerButtonDisabledBack;
            Color fore = !Enabled
                ? Draw.Mix(TouchPalette.ReadableForeColor(baseFill), baseFill, 0.35f)
                : ForeColor;

            Rectangle faceRect = Touch3DSurface.DrawRaisedSurface(
                g,
                new RectangleF(0f, 0f, Width, Height),
                baseFill,
                SelectedBorderColor,
                s,
                Touch3DStyle.Button,
                Enabled,
                _pressed,
                _hovered,
                IsSelected,
                CornerRadius);

            if (Glyph == TouchGlyphKind.Keyboard)
            {
                PaintKeyboardGlyph(g, faceRect, fore, s);
                return;
            }
            if (Glyph == TouchGlyphKind.Power)
            {
                PaintPowerGlyph(g, faceRect, fore, s);
                return;
            }
            if (Glyph == TouchGlyphKind.LeftArrow)
            {
                PaintTriangleGlyph(g, faceRect, fore, true);
                return;
            }
            if (Glyph == TouchGlyphKind.RightArrow)
            {
                PaintTriangleGlyph(g, faceRect, fore, false);
                return;
            }

            if (_icon != null)
            {
                PaintIconAndText(g, faceRect, baseFill, fore, s);
                return;
            }

            int padX = (int)((RightAlignText ? 10 : 4) * s);
            int padY = Math.Max(1, (int)(2 * s));
            var textRect = new Rectangle(
                faceRect.X + padX,
                faceRect.Y + padY,
                Math.Max(4, faceRect.Width - padX * 2),
                Math.Max(4, faceRect.Height - padY * 2));
            if (!string.IsNullOrEmpty(SubText))
            {
                Font subFont = SubFont ?? Font;
                const TextFormatFlags lineFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                int topH = TextRenderer.MeasureText(g, "Ag", Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Height;
                int subH = TextRenderer.MeasureText(g, "0", subFont, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Height;
                int lineGap = Math.Max(2, (int)(3 * s));
                int blockH = topH + lineGap + subH;
                int startY = textRect.Y + Math.Max(0, (textRect.Height - blockH) / 2);
                var topRect = new Rectangle(textRect.X, startY, textRect.Width, topH + (int)(2 * s));
                var subRect = new Rectangle(textRect.X, startY + topH + lineGap, textRect.Width, subH + (int)(2 * s));
                TextRenderer.DrawText(g, Text ?? "", Font, topRect, fore, lineFlags);
                TextRenderer.DrawText(g, SubText, subFont, subRect, fore, lineFlags);
                return;
            }

            TextFormatFlags flags = (RightAlignText ? TextFormatFlags.Right : TextFormatFlags.HorizontalCenter)
                | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
            if (MultiLine)
                flags |= TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis;
            else
                flags |= TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;

            TextRenderer.DrawText(g, Text ?? "", Font, textRect, fore, flags);
        }

        private void PaintIconAndText(Graphics g, Rectangle faceRect, Color baseFill, Color fore, float s)
        {
            if (faceRect.Width < 4 || faceRect.Height < 4)
                return;

            int padX = (int)((RightAlignText ? 10 : 4) * s);
            int padY = Math.Max(1, (int)(2 * s));
            int innerW = Math.Max(4, faceRect.Width - padX * 2);
            int innerH = Math.Max(4, faceRect.Height - padY * 2);

            int iconH = Math.Max(12, (int)Math.Round(faceRect.Height * 0.45f));
            if (iconH > innerH)
                iconH = innerH;
            int iconW = (_icon.Height > 0 && _icon.Width > 0)
                ? Math.Max(1, (int)Math.Round(iconH * ((double)_icon.Width / _icon.Height)))
                : iconH;
            if (iconW > innerW)
            {
                iconW = innerW;
                if (_icon.Width > 0 && _icon.Height > 0)
                    iconH = Math.Max(1, (int)Math.Round(iconW * ((double)_icon.Height / _icon.Width)));
            }
            iconW = Math.Max(1, iconW);
            iconH = Math.Max(1, iconH);

            string text = Text ?? "";
            bool hasText = text.Length > 0;
            int gap = hasText ? Math.Max(4, (int)Math.Round(8 * s)) : 0;
            int maxTextW = Math.Max(0, innerW - iconW - gap);
            int textW = 0;
            bool wrapped = false;

            if (hasText && maxTextW > 0)
            {
                const TextFormatFlags measureSingle = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
                int singleW = TextRenderer.MeasureText(g, text, Font, Size.Empty, measureSingle).Width + (int)Math.Ceiling(4 * s);
                if (!MultiLine || singleW <= maxTextW)
                {
                    textW = Math.Min(singleW, maxTextW);
                }
                else
                {
                    wrapped = true;
                    Size wrapSz = TextRenderer.MeasureText(g, text, Font, new Size(maxTextW, Math.Max(innerH, 1000)),
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                    textW = Math.Min(maxTextW, wrapSz.Width + (int)Math.Ceiling(4 * s));
                }
            }

            int groupW = iconW + (textW > 0 ? gap + textW : 0);
            int startX = faceRect.X + padX + Math.Max(0, (innerW - groupW) / 2);
            int iconY = faceRect.Y + (faceRect.Height - iconH) / 2;

            InterpolationMode oldInterp = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            if (Enabled)
            {
                g.DrawImage(_icon, new Rectangle(startX, iconY, iconW, iconH));
            }
            else
            {
                using (var scaled = new Bitmap(_icon, iconW, iconH))
                    ControlPaint.DrawImageDisabled(g, scaled, startX, iconY, baseFill);
            }
            g.InterpolationMode = oldInterp;

            if (textW > 0)
            {
                var textRect = new Rectangle(startX + iconW + gap, faceRect.Y + padY, textW, innerH);
                TextFormatFlags drawFlags = wrapped
                    ? (TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak
                        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding)
                    : (TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, text, Font, textRect, fore, drawFlags);
            }
        }

        private void PaintTriangleGlyph(Graphics g, Rectangle face, Color color, bool pointLeft)
        {
            int size = Math.Max(10, Math.Min(face.Width, face.Height) * 52 / 100);
            int halfH = size / 2;
            int halfW = Math.Max(6, size * 48 / 100);
            int cx = face.X + face.Width / 2;
            int cy = face.Y + face.Height / 2;
            Point[] pts = pointLeft
                ? new[]
                {
                    new Point(cx - halfW, cy),
                    new Point(cx + halfW, cy - halfH),
                    new Point(cx + halfW, cy + halfH)
                }
                : new[]
                {
                    new Point(cx + halfW, cy),
                    new Point(cx - halfW, cy - halfH),
                    new Point(cx - halfW, cy + halfH)
                };
            using (var br = new SolidBrush(color))
                g.FillPolygon(br, pts);
        }

        private void PaintKeyboardGlyph(Graphics g, Rectangle face, Color color, float s)
        {
            int kw = Math.Min(face.Width - (int)(10 * s), (int)(26 * s));
            int kh = Math.Min(face.Height - (int)(8 * s), (int)(18 * s));
            int kx = face.X + (face.Width - kw) / 2;
            int ky = face.Y + (face.Height - kh) / 2;
            using (var pen = new Pen(color, Math.Max(1.4f, 1.5f * s)))
            using (var br = new SolidBrush(color))
            {
                g.DrawRectangle(pen, kx, ky, kw, kh);
                int dot = Math.Max(2, (int)(2.5f * s));
                int stepX = Math.Max(dot + 2, kw / 5);
                for (int row = 0; row < 2; row++)
                {
                    int ry = ky + (int)(4 * s) + row * (int)(5 * s);
                    for (int col = 0; col < 4; col++)
                        g.FillRectangle(br, kx + (int)(3 * s) + col * stepX, ry, dot, dot);
                }
                int barW = Math.Max(6, kw / 2);
                g.FillRectangle(br, kx + (kw - barW) / 2, ky + kh - (int)(4 * s), barW, Math.Max(2, (int)(2 * s)));
            }
        }

        private void PaintPowerGlyph(Graphics g, Rectangle face, Color color, float s)
        {
            int d = Math.Min(face.Width, face.Height) * 56 / 100;
            int cx = face.X + face.Width / 2;
            int cy = face.Y + face.Height / 2;
            var arcRect = new Rectangle(cx - d / 2, cy - d / 2 + (int)(2 * s), d, d);
            using (var pen = new Pen(color, Math.Max(3f, 3.6f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawArc(pen, arcRect, -50f, 280f);
                g.DrawLine(pen, cx, arcRect.Top - (int)(3 * s), cx, cy + (int)(1 * s));
            }
        }
    }
}
