using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// CheckBox tự vẽ theo theme (style-chung ST4): ô vuông bo góc viền theo theme, đánh dấu tick màu OnPrimary trên nền Primary.
    /// Giữ nguyên API CheckBox (Checked, CheckState, ThreeState, CheckAlign, sự kiện, bàn phím, cảm ứng).
    /// </summary>
    internal sealed class ThemedCheckBox : CheckBox
    {
        public ThemedCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            ThemeManager.ThemeChanged += OnThemeChanged;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ToggleDrawing.Paint(this, e.Graphics, false, CheckState, ToggleDrawing.HotState(this), ShowFocusCues);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            return ToggleDrawing.Preferred(this);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }

    /// <summary>RadioButton tự vẽ theo theme: vòng tròn viền theo theme, chấm tròn Primary khi chọn.</summary>
    internal sealed class ThemedRadioButton : RadioButton
    {
        public ThemedRadioButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            ThemeManager.ThemeChanged += OnThemeChanged;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ToggleDrawing.Paint(this, e.Graphics, true, Checked ? CheckState.Checked : CheckState.Unchecked, ToggleDrawing.HotState(this), ShowFocusCues);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            return ToggleDrawing.Preferred(this);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }

    /// <summary>Phần vẽ dùng chung của ThemedCheckBox và ThemedRadioButton.</summary>
    internal static class ToggleDrawing
    {
        private const int GlyphSize = 16;
        private const int Gap = 6;

        /// <summary>true khi chuột đang nằm trên control.</summary>
        public static bool HotState(ButtonBase b)
        {
            return b.IsHandleCreated && b.ClientRectangle.Contains(b.PointToClient(Control.MousePosition));
        }

        public static Size Preferred(ButtonBase b)
        {
            float s = b.DeviceDpi / 96f;
            Size text = string.IsNullOrEmpty(b.Text)
                ? Size.Empty
                : TextRenderer.MeasureText(b.Text, b.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            int glyph = (int)(GlyphSize * s);
            int w = glyph + (text.Width > 0 ? (int)(Gap * s) + text.Width : 0) + (int)(2 * s);
            int h = Math.Max(glyph, text.Height) + (int)(4 * s);
            return new Size(w, h);
        }

        private static bool RightGlyph(ContentAlignment a)
        {
            return a == ContentAlignment.TopRight || a == ContentAlignment.MiddleRight || a == ContentAlignment.BottomRight;
        }

        /// <summary>Màu nền đặc của control: BackColor của chính nó nếu đặc, không thì của cha gần nhất, không có thì nền theme.</summary>
        public static Color OpaqueBack(Control c)
        {
            for (Control p = c; p != null; p = p.Parent)
            {
                if (p.BackColor.A == 255)
                    return p.BackColor;
            }
            return ThemeManager.Current.Background;
        }

        public static void Paint(ButtonBase b, Graphics g, bool radio, CheckState state, bool hot, bool showFocus)
        {
            ThemeTokens t = ThemeManager.Current;
            // ButtonBase đặt cờ Opaque nên .NET không tự tô nền: phải tô ở đây, nếu không chữ cũ còn lại và chồng lên chữ mới.
            using (var back = new SolidBrush(OpaqueBack(b)))
                g.FillRectangle(back, b.ClientRectangle);
            float s = b.DeviceDpi / 96f;
            int glyph = (int)Math.Round(GlyphSize * s);
            int gap = (int)Math.Round(Gap * s);
            ContentAlignment align = radio ? ((RadioButton)b).CheckAlign : ((CheckBox)b).CheckAlign;
            bool right = RightGlyph(align);
            int gy = (align == ContentAlignment.TopLeft || align == ContentAlignment.TopCenter || align == ContentAlignment.TopRight)
                ? (int)(2 * s)
                : (align == ContentAlignment.BottomLeft || align == ContentAlignment.BottomCenter || align == ContentAlignment.BottomRight)
                    ? b.Height - glyph - (int)(2 * s)
                    : (b.Height - glyph) / 2;
            int gx = right ? b.Width - glyph - 1 : 1;
            var box = new Rectangle(gx, gy, glyph, glyph);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool enabled = b.Enabled;
            bool on = state != CheckState.Unchecked;
            Color border = on ? t.Primary : Draw.FieldBorder(t);
            Color fill = on && !radio ? t.Primary : t.Surface;
            if (!enabled)
            {
                border = Draw.Mix(t.Border, t.Background, 0.4f);
                fill = on && !radio ? Draw.Mix(t.Primary, t.Background, 0.55f) : Draw.Mix(t.Surface, t.Background, 0.5f);
            }
            else if (hot && !on)
            {
                border = t.Primary;
            }

            if (radio)
            {
                using (var br = new SolidBrush(fill))
                    g.FillEllipse(br, box);
                using (var pen = new Pen(border, Math.Max(1.5f, 1.5f * s)))
                    g.DrawEllipse(pen, box.X + 0.5f, box.Y + 0.5f, box.Width - 1, box.Height - 1);
                if (on)
                {
                    int d = (int)Math.Round(glyph * 0.5f);
                    var dot = new Rectangle(box.X + (glyph - d) / 2, box.Y + (glyph - d) / 2, d, d);
                    using (var br = new SolidBrush(enabled ? t.Primary : Draw.Mix(t.Primary, t.Background, 0.55f)))
                        g.FillEllipse(br, dot);
                }
            }
            else
            {
                using (var path = Draw.Rounded(new RectangleF(box.X, box.Y, box.Width - 1, box.Height - 1), 3f * s))
                {
                    using (var br = new SolidBrush(fill))
                        g.FillPath(br, path);
                    using (var pen = new Pen(border, Math.Max(1.5f, 1.5f * s)))
                        g.DrawPath(pen, path);
                }
                if (state == CheckState.Checked)
                {
                    using (var pen = new Pen(enabled ? t.OnPrimary : t.Background, Math.Max(2f, 2f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    {
                        g.DrawLines(pen, new[]
                        {
                            new PointF(box.X + glyph * 0.24f, box.Y + glyph * 0.52f),
                            new PointF(box.X + glyph * 0.43f, box.Y + glyph * 0.72f),
                            new PointF(box.X + glyph * 0.77f, box.Y + glyph * 0.30f)
                        });
                    }
                }
                else if (state == CheckState.Indeterminate)
                {
                    using (var br = new SolidBrush(t.OnPrimary))
                        g.FillRectangle(br, box.X + glyph * 0.25f, box.Y + glyph * 0.43f, glyph * 0.5f, Math.Max(2f, 2f * s));
                }
            }

            g.SmoothingMode = SmoothingMode.Default;
            Rectangle textRect = right
                ? new Rectangle(0, 0, Math.Max(0, gx - gap), b.Height)
                : new Rectangle(gx + glyph + gap, 0, Math.Max(0, b.Width - (gx + glyph + gap)), b.Height);
            if (!string.IsNullOrEmpty(b.Text))
            {
                Color fore = enabled ? b.ForeColor : Draw.Mix(b.ForeColor, t.Background, 0.5f);
                TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                if (!b.AutoSize && textRect.Width > 0)
                    flags |= TextFormatFlags.WordBreak;
                else
                    flags |= TextFormatFlags.SingleLine;
                TextRenderer.DrawText(g, b.Text, b.Font, textRect, fore, flags);
            }

            if (b.Focused && showFocus)
            {
                Rectangle f = Rectangle.Inflate(textRect.Width > 0 ? textRect : b.ClientRectangle, 1, -1);
                using (var pen = new Pen(Draw.Mix(t.Text, t.Background, 0.55f)) { DashStyle = DashStyle.Dot })
                    g.DrawRectangle(pen, f.X, f.Y, Math.Max(0, f.Width - 1), Math.Max(0, f.Height - 1));
            }
        }
    }
}
