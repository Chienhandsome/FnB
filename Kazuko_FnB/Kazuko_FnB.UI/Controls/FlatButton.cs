using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Nút bo góc tự vẽ kiểu 3D (spec style-chung S1): dải màu dọc sáng trên tối dưới, vệt sáng mép trên,
    /// bóng mờ mép dưới, viền đậm hơn nền; nhấn hoặc <see cref="Selected"/> thì lún (đảo dải màu, chữ dịch xuống 1px).
    /// Kế thừa Button để giữ bàn phím (Enter/Space, AcceptButton).
    /// </summary>
    internal class FlatButton : Button
    {
        private bool _hover;
        private bool _down;
        private bool _selected;

        public Color FillColor { get; set; }
        public Color TextColor { get; set; }
        /// <summary>Màu nền phía sau (lộ ra ở góc bo).</summary>
        public Color SurfaceColor { get; set; }
        public int Radius { get; set; }
        /// <summary>Độ dày viền (96 DPI); nút icon nhỏ dùng viền mảnh hơn nút chữ.</summary>
        public float BorderWidth { get; set; } = 1.8f;
        /// <summary>Màu viền; Empty = tự lấy màu nền tối hơn.</summary>
        public Color BorderColor { get; set; }

        private Image _icon;

        /// <summary>
        /// Icon vẽ bên trái chữ (spec style-v8 §2), cỡ <see cref="IconSize"/> × DPI, cách chữ 6px; cụm icon + chữ căn giữa nút.
        /// Null = vẽ như cũ (chỉ chữ). Nút không sở hữu ảnh (ảnh dùng chung từ IconCatalog), không Dispose.
        /// </summary>
        public Image Icon
        {
            get { return _icon; }
            set
            {
                _icon = value;
                Invalidate();
            }
        }

        /// <summary>Cỡ icon ở 96 DPI.</summary>
        public int IconSize { get; set; } = 18;

        /// <summary>Đặt icon phía trên chữ (nút dọc gọn bề ngang, vd. cột thao tác Sử dụng dịch vụ); phím tắt "(F10)" tự xuống dòng nhỏ.</summary>
        public bool IconAboveText { get; set; }

        /// <summary>Nút bật/tắt đang chọn (vd Lưới/Xem trước, tab vai trò): vẽ lún như đang nhấn.</summary>
        public bool Selected
        {
            get { return _selected; }
            set
            {
                if (_selected == value)
                    return;
                _selected = value;
                Invalidate();
            }
        }

        /// <summary>Chạy sự kiện Click khi nút đang bật, kể cả khi nút không nằm trên màn (lệnh của menu thả xuống).</summary>
        internal void RaiseClick()
        {
            if (Enabled)
                OnClick(EventArgs.Empty);
        }

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            FillColor = Color.FromArgb(234, 102, 24);
            TextColor = Color.White;
            SurfaceColor = Color.White;
            Radius = 8;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _down = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            _down = true;
            Invalidate();
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _down = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        /// <summary>Màu nền thực tế theo trạng thái (dùng cho vẽ và kiểm thử).</summary>
        internal Color EffectiveFill()
        {
            if (!Enabled)
                return Draw.Mix(FillColor, SurfaceColor, 0.5f);
            if (_down || _selected)
                return Draw.Darken(FillColor, 0.14f);
            if (_hover)
                return Draw.Lighten(FillColor, 0.08f);
            return FillColor;
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(SurfaceColor);
            if (Width < 4 || Height < 4)
                return;

            bool sunken = Enabled && (_down || _selected);
            Color fill = EffectiveFill();
            float s = DeviceDpi / 96f;
            float inset = 1.2f * s;
            float shadow = sunken || !Enabled ? 0f : Math.Max(1f, 1.5f * s);
            var body = new RectangleF(inset, inset, Width - inset * 2 - 0.5f, Height - inset * 2 - 0.5f - shadow);

            // Bóng mờ dưới nút (nút nổi); nút lún thì không có bóng.
            if (shadow > 0f)
            {
                var shadowRect = new RectangleF(body.X, body.Y + shadow, body.Width, body.Height);
                using (GraphicsPath sp = Draw.Rounded(shadowRect, Radius))
                using (var sb = new SolidBrush(Draw.Mix(SurfaceColor, Draw.Darken(FillColor, 0.45f), 0.45f)))
                    g.FillPath(sb, sp);
            }

            using (GraphicsPath path = Draw.Rounded(body, Radius))
            {
                Color top = sunken ? Draw.Darken(fill, 0.10f) : Draw.Lighten(fill, 0.22f);
                Color bottom = sunken ? Draw.Lighten(fill, 0.06f) : Draw.Darken(fill, 0.12f);
                var gradRect = new RectangleF(body.X, body.Y - 1f, body.Width, body.Height + 2f);
                using (var brush = new LinearGradientBrush(gradRect, top, bottom, LinearGradientMode.Vertical))
                    g.FillPath(brush, path);

                // Vệt sáng mảnh mép trên (nút nổi).
                if (!sunken && Enabled)
                {
                    float hi = Math.Max(1f, s);
                    using (var pen = new Pen(Color.FromArgb(110, Color.White), hi))
                    {
                        float y = body.Y + hi + 0.5f;
                        float r = Math.Min(Radius, body.Height / 2f);
                        g.DrawLine(pen, body.X + r, y, body.Right - r, y);
                    }
                }

                Color border = BorderColor.IsEmpty ? Draw.Darken(fill, 0.30f) : BorderColor;
                using (var pen = new Pen(border, BorderWidth * s))
                    g.DrawPath(pen, path);
            }

            Rectangle textRect = Rectangle.Round(body);
            if (sunken)
                textRect.Offset(0, Math.Max(1, (int)Math.Round(s)));
            const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (_icon != null)
            {
                if (IconAboveText)
                    DrawIconAboveText(g, textRect, s);
                else
                    DrawIconAndText(g, textRect, s, flags);
            }
            else
                TextRenderer.DrawText(g, Text, Font, textRect, TextColor, flags | TextFormatFlags.HorizontalCenter);

            if (Focused && ShowFocusCues)
            {
                using (var pen = new Pen(Draw.Mix(TextColor, fill, 0.35f), 1f) { DashStyle = DashStyle.Dot })
                using (GraphicsPath inner = Draw.Rounded(new RectangleF(3.5f, 3.5f, Width - 8f, Height - 8f - shadow), Math.Max(0, Radius - 3)))
                    g.DrawPath(pen, inner);
            }
        }

        /// <summary>Vẽ cụm icon + chữ căn giữa; nút hẹp thì chữ co lại (dấu …), icon giữ nguyên cỡ.</summary>
        private void DrawIconAndText(Graphics g, Rectangle area, float s, TextFormatFlags flags)
        {
            int iconPx = (int)Math.Round(IconSize * s);
            int gap = string.IsNullOrEmpty(Text) ? 0 : (int)Math.Round(6 * s);
            int pad = string.IsNullOrEmpty(Text) ? 0 : (int)Math.Round(8 * s);
            int textW = string.IsNullOrEmpty(Text) ? 0 : TextRenderer.MeasureText(g, Text, Font, Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width + (int)Math.Ceiling(4 * s);
            // Đo không có EndEllipsis: với khung rỗng, cờ này làm chữ bị đo thành "L…" (13/12).
            int maxText = Math.Max(0, area.Width - pad * 2 - iconPx - gap);
            textW = Math.Min(textW, maxText);
            int x = area.X + Math.Max(pad, (area.Width - (iconPx + gap + textW)) / 2);
            int iy = area.Y + (area.Height - iconPx) / 2;

            InterpolationMode old = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            if (Enabled)
                g.DrawImage(_icon, new Rectangle(x, iy, iconPx, iconPx));
            else
                using (var scaled = new Bitmap(_icon, iconPx, iconPx))
                    ControlPaint.DrawImageDisabled(g, scaled, x, iy, EffectiveFill());
            g.InterpolationMode = old;

            if (textW > 0)
            {
                var tr = new Rectangle(x + iconPx + gap, area.Y, textW, area.Height);
                TextRenderer.DrawText(g, Text, Font, tr, TextColor, flags | TextFormatFlags.Left | TextFormatFlags.NoPadding);
            }
        }

        /// <summary>Tách phần phím tắt "(…)" ở cuối chữ nút (vd. "Thanh toán (F11)" → "Thanh toán" + "(F11)").</summary>
        internal static void SplitStackedLines(string text, out string line1, out string line2)
        {
            string raw = (text ?? "").Trim();
            int nl = raw.IndexOf('\n');
            if (nl >= 0)
            {
                line1 = raw.Substring(0, nl).Trim();
                line2 = raw.Substring(nl + 1).Trim();
                return;
            }
            if (raw.EndsWith(")", StringComparison.Ordinal))
            {
                int open = raw.LastIndexOf('(');
                if (open > 0)
                {
                    line1 = raw.Substring(0, open).TrimEnd();
                    line2 = raw.Substring(open).Trim();
                    return;
                }
            }
            line1 = raw;
            line2 = "";
        }

        /// <summary>Vẽ icon phía trên, chữ căn giữa bên dưới (nếu có phím tắt trong ngoặc thì tách xuống dòng nhỏ thứ hai).</summary>
        private void DrawIconAboveText(Graphics g, Rectangle area, float s)
        {
            int iconPx = (int)Math.Round(IconSize * s);
            string line1, line2;
            SplitStackedLines(Text, out line1, out line2);
            bool hasLine1 = !string.IsNullOrEmpty(line1);
            bool hasLine2 = !string.IsNullOrEmpty(line2);
            const TextFormatFlags measureFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            const TextFormatFlags drawFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

            int gap1 = hasLine1 ? Math.Max(1, (int)Math.Round(1 * s)) : 0;
            int h1 = hasLine1 ? TextRenderer.MeasureText(g, line1, Font, Size.Empty, measureFlags).Height : 0;
            Font subFont = hasLine2 ? new Font(Font.FontFamily, Math.Max(7.0f, Font.Size - 1.0f), FontStyle.Regular) : null;
            try
            {
                int h2 = hasLine2 ? TextRenderer.MeasureText(g, line2, subFont, Size.Empty, measureFlags).Height : 0;
                int gap2 = hasLine2 ? -(int)Math.Round(1 * s) : 0;
                int totalH = iconPx + gap1 + h1 + (hasLine2 ? gap2 + h2 : 0);
                int y = area.Y + Math.Max(0, (area.Height - totalH) / 2);
                int ix = area.X + (area.Width - iconPx) / 2;

                InterpolationMode old = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                if (Enabled)
                    g.DrawImage(_icon, new Rectangle(ix, y, iconPx, iconPx));
                else
                    using (var scaled = new Bitmap(_icon, iconPx, iconPx))
                        ControlPaint.DrawImageDisabled(g, scaled, ix, y, EffectiveFill());
                g.InterpolationMode = old;

                int padX = Math.Max(2, (int)Math.Round(3 * s));
                int tw = Math.Max(8, area.Width - padX * 2);
                int ty = y + iconPx + gap1;
                if (hasLine1)
                {
                    int drawH1 = Math.Max(1, Math.Min(h1, area.Bottom - ty));
                    TextRenderer.DrawText(g, line1, Font, new Rectangle(area.X + padX, ty, tw, drawH1), TextColor, drawFlags);
                    ty += h1 + gap2;
                }
                if (hasLine2 && ty < area.Bottom)
                {
                    int drawH2 = Math.Max(1, Math.Min(h2, area.Bottom - ty));
                    TextRenderer.DrawText(g, line2, subFont, new Rectangle(area.X + padX, ty, tw, drawH2), TextColor, drawFlags);
                }
            }
            finally
            {
                if (subFont != null)
                    subFont.Dispose();
            }
        }
    }
}
