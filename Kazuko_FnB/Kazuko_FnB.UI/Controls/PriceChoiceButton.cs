using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Nút chọn mức giá 2 dòng tự vẽ 3D theo spec fb1412-giao-dien G1:
    /// dòng trên là tên mức giá (cỡ nhỏ hơn), dòng dưới là số tiền định dạng #.##0 (chữ đậm lớn hơn),
    /// góc trái trên có số phím tắt 1..9.
    /// Mức giá mặc định theo khu vực dùng kiểu nút chính 3D nổi bật; các mức khác dùng kiểu nút phụ hài hòa mọi bảng màu.
    /// </summary>
    internal sealed class PriceChoiceButton : FlatButton
    {
        private bool _hover;
        private bool _down;

        private readonly Font _labelFont;
        private readonly Font _priceFont;
        private readonly Font _badgeFont;

        private Color _labelColor;
        private Color _badgeFill;
        private Color _badgeText;
        private Color _hoverFill;
        private Color _downFill;
        private Color _highlightRing;

        public string PriceLabel { get; set; }
        public string PriceText { get; set; }
        public decimal PriceValue { get; set; }
        public int ShortcutNumber { get; set; }
        public bool IsDefaultChoice { get; set; }

        public PriceChoiceButton()
        {
            _labelFont = AppFonts.Body(ThemeManager.SmallFontSize);
            _priceFont = AppFonts.Bold(13f);
            _badgeFont = AppFonts.Bold(8f);
            Radius = 10;
            TabStop = true;
            ApplyChoiceTheme(ThemeManager.Current, ThemeManager.Current.Surface);
        }

        /// <summary>Cập nhật màu nút theo bảng màu hiện tại (gọi khi mở hộp thoại và khi đổi theme).</summary>
        public void ApplyChoiceTheme(ThemeTokens t, Color surfaceColor)
        {
            if (t == null)
                return;

            SurfaceColor = surfaceColor;
            if (IsDefaultChoice)
            {
                FillColor = t.Primary;
                _hoverFill = Draw.Lighten(t.Primary, 0.08f);
                _downFill = Draw.Darken(t.Primary, 0.14f);
                TextColor = t.OnPrimary;
                _labelColor = Draw.Mix(t.OnPrimary, t.Primary, 0.08f);
                BorderColor = Draw.Darken(t.Primary, 0.34f);
                BorderWidth = 2.4f;
                _badgeFill = Draw.Darken(t.Primary, 0.24f);
                _badgeText = t.OnPrimary;
                _highlightRing = Draw.Lighten(t.Primary, 0.45f);
            }
            else
            {
                FillColor = Draw.Mix(t.Surface, t.Primary, 0.09f);
                _hoverFill = Draw.Mix(t.Surface, t.Primary, 0.18f);
                _downFill = Draw.Mix(t.Surface, t.Primary, 0.27f);
                TextColor = Draw.Darken(t.Primary, 0.14f);
                _labelColor = Draw.Mix(t.Text, t.TextMuted, 0.25f);
                BorderColor = Draw.StrongBorder(t);
                BorderWidth = 1.6f;
                _badgeFill = Draw.Mix(t.Surface, t.Primary, 0.22f);
                _badgeText = Draw.Darken(t.Primary, 0.18f);
                _highlightRing = Color.Empty;
            }
            Invalidate();
        }

        /// <summary>Đo bề rộng gợi ý (tính về 96 DPI) để cả dòng nhãn và dòng số tiền không bị cắt.</summary>
        public int MeasurePreferredWidth96(float dpi)
        {
            float s = dpi > 0.1f ? dpi : 1f;
            const TextFormatFlags measureFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            int labelW = string.IsNullOrEmpty(PriceLabel)
                ? 0
                : TextRenderer.MeasureText(PriceLabel, _labelFont, Size.Empty, measureFlags).Width;
            int priceW = string.IsNullOrEmpty(PriceText)
                ? 0
                : TextRenderer.MeasureText(PriceText, _priceFont, Size.Empty, measureFlags).Width;

            // Chừa khoảng đối xứng hai bên nhãn cho huy hiệu phím tắt 1..9 ở góc trái trên.
            int labelNeed = (int)Math.Ceiling(labelW / s) + (ShortcutNumber > 0 ? 54 : 28);
            int priceNeed = (int)Math.Ceiling(priceW / s) + 32;
            return Math.Max(labelNeed, priceNeed);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _down = false;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
                _down = true;
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _down = false;
            base.OnMouseUp(mevent);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(SurfaceColor);
            if (Width < 8 || Height < 8)
                return;

            float s = DeviceDpi / 96f;
            bool sunken = Enabled && _down;
            Color fill = !Enabled
                ? Draw.Mix(FillColor, SurfaceColor, 0.5f)
                : sunken ? _downFill
                : _hover ? _hoverFill
                : FillColor;

            float inset = 1.4f * s;
            float shadow = sunken || !Enabled ? 0f : Math.Max(1.5f, 2f * s);
            float radius = Radius * s;
            var body = new RectangleF(inset, inset, Width - inset * 2f - 0.5f, Height - inset * 2f - 0.5f - shadow);

            if (shadow > 0f)
            {
                var shadowRect = new RectangleF(body.X, body.Y + shadow, body.Width, body.Height);
                Color shadowBase = IsDefaultChoice ? Draw.Darken(FillColor, 0.45f) : Draw.Darken(BorderColor, 0.25f);
                using (GraphicsPath sp = Draw.Rounded(shadowRect, radius))
                using (var sb = new SolidBrush(Draw.Mix(SurfaceColor, shadowBase, IsDefaultChoice ? 0.45f : 0.30f)))
                    g.FillPath(sb, sp);
            }

            using (GraphicsPath path = Draw.Rounded(body, radius))
            {
                Color top = IsDefaultChoice
                    ? (sunken ? Draw.Darken(fill, 0.10f) : Draw.Lighten(fill, 0.20f))
                    : (sunken ? Draw.Darken(fill, 0.05f) : Draw.Lighten(fill, 0.45f));
                Color bottom = IsDefaultChoice
                    ? (sunken ? Draw.Lighten(fill, 0.06f) : Draw.Darken(fill, 0.12f))
                    : (sunken ? Draw.Lighten(fill, 0.05f) : Draw.Darken(fill, 0.05f));

                var gradRect = new RectangleF(body.X, body.Y - 1f, body.Width, body.Height + 2f);
                using (var brush = new LinearGradientBrush(gradRect, top, bottom, LinearGradientMode.Vertical))
                    g.FillPath(brush, path);

                if (!sunken && Enabled)
                {
                    float hi = Math.Max(1f, s);
                    int alpha = IsDefaultChoice ? 115 : 180;
                    using (var pen = new Pen(Color.FromArgb(alpha, Color.White), hi))
                    {
                        float y = body.Y + hi + 0.5f;
                        float r = Math.Min(radius, body.Height / 2f);
                        g.DrawLine(pen, body.X + r, y, body.Right - r, y);
                    }
                }

                // Đường nhấn mảnh bên trong cho mức giá mặc định để phân biệt rõ ngay khi nhìn.
                if (IsDefaultChoice && !_highlightRing.IsEmpty && !sunken)
                {
                    float innerOff = 2.4f * s;
                    var innerRect = new RectangleF(
                        body.X + innerOff,
                        body.Y + innerOff,
                        body.Width - innerOff * 2f,
                        body.Height - innerOff * 2f);
                    using (GraphicsPath ip = Draw.Rounded(innerRect, Math.Max(2f, radius - innerOff)))
                    using (var ipen = new Pen(Color.FromArgb(120, _highlightRing), Math.Max(1f, s)))
                        g.DrawPath(ipen, ip);
                }

                Color border = BorderColor.IsEmpty ? Draw.Darken(fill, 0.30f) : BorderColor;
                if (_hover && !sunken && !IsDefaultChoice)
                    border = Draw.Darken(border, 0.16f);
                using (var pen = new Pen(border, BorderWidth * s))
                    g.DrawPath(pen, path);
            }

            Rectangle face = Rectangle.Round(body);
            if (sunken)
                face.Offset(0, Math.Max(1, (int)Math.Round(s)));

            int badgeReserve = 0;
            if (ShortcutNumber > 0 && ShortcutNumber <= 9)
            {
                int badgeSize = (int)Math.Round(18 * s);
                int badgeMargin = (int)Math.Round(7 * s);
                var badgeRect = new Rectangle(face.X + badgeMargin, face.Y + badgeMargin, badgeSize, badgeSize);
                using (GraphicsPath bp = Draw.Rounded(badgeRect, 5f * s))
                using (var br = new SolidBrush(_badgeFill))
                    g.FillPath(br, bp);
                TextRenderer.DrawText(
                    g,
                    ShortcutNumber.ToString(),
                    _badgeFont,
                    badgeRect,
                    _badgeText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                badgeReserve = badgeSize + badgeMargin + (int)Math.Round(4 * s);
            }

            int padX = Math.Max((int)Math.Round(10 * s), badgeReserve);
            int labelH = TextRenderer.MeasureText(g, "Ag", _labelFont, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Height;
            int priceH = TextRenderer.MeasureText(g, "0", _priceFont, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Height;
            int lineGap = (int)Math.Round(3 * s);
            int totalH = labelH + lineGap + priceH;
            int topY = face.Y + Math.Max((int)Math.Round(6 * s), (face.Height - totalH) / 2);

            const TextFormatFlags textFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

            var labelRect = new Rectangle(face.X + padX, topY, Math.Max(10, face.Width - padX * 2), labelH + (int)Math.Round(2 * s));
            var priceRect = new Rectangle(face.X + (int)Math.Round(8 * s), topY + labelH + lineGap, Math.Max(10, face.Width - (int)Math.Round(16 * s)), priceH + (int)Math.Round(2 * s));

            TextRenderer.DrawText(g, PriceLabel ?? "", _labelFont, labelRect, _labelColor, textFlags);
            TextRenderer.DrawText(g, PriceText ?? "", _priceFont, priceRect, TextColor, textFlags);

            if (Focused && ShowFocusCues)
            {
                float fo = 4f * s;
                using (var pen = new Pen(Draw.Mix(TextColor, fill, 0.35f), 1f) { DashStyle = DashStyle.Dot })
                using (GraphicsPath inner = Draw.Rounded(new RectangleF(body.X + fo, body.Y + fo, body.Width - fo * 2f, body.Height - fo * 2f), Math.Max(2f, radius - fo)))
                    g.DrawPath(pen, inner);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _labelFont.Dispose();
                _priceFont.Dispose();
                _badgeFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
