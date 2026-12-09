using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Nhãn trạng thái dạng viên thuốc cho tab Từ xa: chấm màu + chữ trên nền pha nhạt của màu trạng thái.
    /// Màu do RemoteOrderView gán từ ThemeTokens (Success/Danger/TextMuted), không hard-code.
    /// </summary>
    internal sealed class RemoteStatusPill : Control
    {
        public Color StatusColor { get; set; }
        public Color FillColor { get; set; }
        public Color TextColor { get; set; }
        public Color SurfaceColor { get; set; }

        public RemoteStatusPill()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            ThemeTokens t = ThemeManager.Current;
            StatusColor = t.TextMuted;
            FillColor = t.Surface;
            TextColor = t.Text;
            SurfaceColor = t.Surface;
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = DeviceDpi / 96f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(SurfaceColor);
            if (Width < 8 || Height < 8)
                return;

            var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            using (GraphicsPath path = Draw.Rounded(rect, Math.Min(10f * s, rect.Height / 2f)))
            {
                using (var b = new SolidBrush(FillColor))
                    g.FillPath(b, path);
                using (var pen = new Pen(Draw.Mix(FillColor, StatusColor, 0.45f), 1.2f * s))
                    g.DrawPath(pen, path);
            }

            float dot = 10f * s;
            float dotX = 12f * s;
            using (var b = new SolidBrush(StatusColor))
                g.FillEllipse(b, dotX, (Height - dot) / 2f, dot, dot);

            int textLeft = (int)(dotX + dot + 8f * s);
            var textRect = new Rectangle(textLeft, 0, Math.Max(10, Width - textLeft - (int)(8 * s)), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, TextColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>
    /// Khung thông báo nổi (cảnh báo mạng Public / ghi chú quyền) của tab Từ xa: nền pha nhạt, viền màu,
    /// chữ bên trái và một nút hành động tùy chọn bên phải.
    /// </summary>
    internal sealed class RemoteNoticeBox : Control
    {
        private readonly Label _label = new Label { AutoSize = false, Dock = DockStyle.Fill, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };

        public Color AccentColor { get; set; }
        public Color FillColor { get; set; }
        public Color SurfaceColor { get; set; }
        public FlatButton ActionButton { get; private set; }

        public RemoteNoticeBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            ThemeTokens t = ThemeManager.Current;
            AccentColor = t.Accent;
            FillColor = t.Surface;
            SurfaceColor = t.Surface;
            Controls.Add(_label);
        }

        public void SetActionButton(FlatButton button, int width)
        {
            ActionButton = button;
            button.Dock = DockStyle.Right;
            button.Width = width;
            Controls.Add(button);
            _label.BringToFront();
            _label.Padding = new Padding(0, 0, (int)(8 * DeviceDpi / 96f), 0);
        }

        /// <summary>Control gốc không trừ Padding khi xếp Dock; tự trừ để chữ và nút nằm gọn trong viền.</summary>
        public override Rectangle DisplayRectangle
        {
            get
            {
                Rectangle r = ClientRectangle;
                Padding p = Padding;
                return new Rectangle(r.X + p.Left, r.Y + p.Top,
                    Math.Max(0, r.Width - p.Horizontal), Math.Max(0, r.Height - p.Vertical));
            }
        }

        public void SetMessage(string text, Color textColor)
        {
            _label.Text = text ?? "";
            _label.ForeColor = textColor;
            _label.BackColor = Color.Transparent;
        }

        public Font MessageFont
        {
            get { return _label.Font; }
            set { _label.Font = value; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = DeviceDpi / 96f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(SurfaceColor);
            if (Width < 8 || Height < 8)
                return;
            var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            using (GraphicsPath path = Draw.Rounded(rect, 8f * s))
            {
                using (var b = new SolidBrush(FillColor))
                    g.FillPath(b, path);
                using (var pen = new Pen(AccentColor, 1.4f * s))
                    g.DrawPath(pen, path);
            }
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            Invalidate();
        }
    }
}
