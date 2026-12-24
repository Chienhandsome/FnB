using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>Nút phẳng của màn Đăng ký và màn Khóa: nền một màu, chữ đậm màu tối, icon trái (theo-kivaro/giao-dien.md §1).</summary>
    internal sealed class KivaroButton : Button
    {
        private bool _hover, _down;

        public bool Primary { get; set; }
        /// <summary>Ảnh dùng chung từ IconCatalog, nút không Dispose.</summary>
        public Image Icon { get; set; }

        public KivaroButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color page = Parent == null ? KivaroPalette.Page : Parent.BackColor;
            g.Clear(page);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = DeviceDpi / 96f;
            Color fill = Primary ? KivaroPalette.PrimaryBack : KivaroPalette.ButtonBack;
            Color border = Primary ? KivaroPalette.PrimaryBorder : KivaroPalette.ButtonBorder;
            if (!Enabled)
                fill = Draw.Mix(fill, page, 0.5f);
            else if (_down)
                fill = Draw.Darken(fill, 0.12f);
            else if (_hover)
                fill = Draw.Lighten(fill, 0.25f);
            using (GraphicsPath path = Draw.Rounded(new RectangleF(s, s, Width - 2 * s - 1, Height - 2 * s - 1), 4 * s))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(border, (Focused ? 2f : 1f) * s))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            const TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            Color textColor = Enabled ? KivaroPalette.ButtonText : Draw.Mix(KivaroPalette.ButtonText, page, 0.5f);
            int textW = TextRenderer.MeasureText(g, Text, Font, Size.Empty, flags).Width;
            int icon = Icon == null ? 0 : (int)(Font.GetHeight(g) * 1.15f);
            int gap = Icon == null ? 0 : (int)(7 * s);
            int x = Math.Max((int)(4 * s), (Width - textW - icon - gap) / 2);
            if (Icon != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(Icon, new Rectangle(x, (Height - icon) / 2, icon, icon));
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x + icon + gap, 0, textW + 2, Height), textColor,
                flags | TextFormatFlags.VerticalCenter);
        }
    }
}
