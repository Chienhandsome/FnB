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
            TextRenderer.DrawText(g, Text, Font, textRect, TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (Focused && ShowFocusCues)
            {
                using (var pen = new Pen(Draw.Mix(TextColor, fill, 0.35f), 1f) { DashStyle = DashStyle.Dot })
                using (GraphicsPath inner = Draw.Rounded(new RectangleF(3.5f, 3.5f, Width - 8f, Height - 8f - shadow), Math.Max(0, Radius - 3)))
                    g.DrawPath(pen, inner);
            }
        }
    }
}
