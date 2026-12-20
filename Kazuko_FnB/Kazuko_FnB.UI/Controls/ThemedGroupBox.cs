using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// GroupBox tự vẽ theo theme (style-chung ST4): khung bo góc viền theo theme, tiêu đề đậm màu chữ theme nằm trên khung.
    /// Giữ API GroupBox; vùng chứa control con không đổi.
    /// </summary>
    internal sealed class ThemedGroupBox : GroupBox
    {
        public ThemedGroupBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            ThemeManager.ThemeChanged += OnThemeChanged;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ThemeTokens t = ThemeManager.Current;
            Graphics g = e.Graphics;
            float s = DeviceDpi / 96f;
            Size text = string.IsNullOrEmpty(Text)
                ? Size.Empty
                : TextRenderer.MeasureText(Text, Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            int top = text.Height / 2;
            var frame = new RectangleF(0.5f, top + 0.5f, Width - 1.5f, Height - top - 1.5f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Draw.Rounded(frame, 4f * s))
            using (var pen = new Pen(Draw.FieldBorder(t)))
                g.DrawPath(pen, path);
            g.SmoothingMode = SmoothingMode.Default;
            if (text.Width > 0)
            {
                int x = (int)(10 * s);
                var label = new Rectangle(x, 0, text.Width + (int)(8 * s), text.Height);
                // Nền tiêu đề: nền cha (control trong suốt) hoặc nền theme, che đoạn khung phía sau chữ.
                Color back = BackColor == Color.Transparent && Parent != null ? Parent.BackColor : BackColor;
                if (back.A == 0)
                    back = t.Background;
                using (var br = new SolidBrush(back))
                    g.FillRectangle(br, label);
                using (var bold = new Font(Font, FontStyle.Bold))
                    TextRenderer.DrawText(g, Text, bold, label, Enabled ? t.Text : t.TextMuted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// ListBox vẽ dòng chọn theo theme (nền Primary, chữ OnPrimary) thay cho màu xanh hệ thống. Giữ API ListBox.
    /// Không dùng cho ListBox đã tự vẽ (DrawMode riêng).
    /// </summary>
    internal sealed class ThemedListBox : ListBox
    {
        /// <summary>Tùy chọn: trả icon cho văn bản mục (null = không icon). Có thì vẽ icon bên trái chữ.</summary>
        public Func<string, Image> ItemIcon { get; set; }

        public ThemedListBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = Math.Max(ItemHeight, (int)(Font.GetHeight(DeviceDpi) + 8));
            ThemeManager.ThemeChanged += OnThemeChanged;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            ItemHeight = (int)(Font.GetHeight(DeviceDpi) + 8);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;
            ThemeTokens t = ThemeManager.Current;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var back = new SolidBrush(selected ? t.Primary : BackColor))
                e.Graphics.FillRectangle(back, e.Bounds);
            string text = GetItemText(Items[e.Index]);
            int left = 6;
            Image icon = ItemIcon != null ? ItemIcon(text) : null;
            if (icon != null)
            {
                int size = Math.Max(16, e.Bounds.Height - 10);
                e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                e.Graphics.DrawImage(icon, new Rectangle(e.Bounds.X + 8, e.Bounds.Y + (e.Bounds.Height - size) / 2, size, size));
                left = 8 + size + 8;
            }
            var r = new Rectangle(e.Bounds.X + left, e.Bounds.Y, Math.Max(0, e.Bounds.Width - left - 2), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, text, Font, r, selected ? t.OnPrimary : ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }
}
