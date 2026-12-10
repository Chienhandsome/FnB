using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Ô chọn tự vẽ cho POS cảm ứng (kế thừa CheckBox như ThemedCheckBox để đạt ST4-3,
    /// vẽ ô vuông lớn có dấu X đậm như ảnh gốc đăng nhập cảm ứng).
    /// </summary>
    internal sealed class TouchCheckBox : CheckBox
    {
        public Color BoxFillColor { get; set; }
        public Color BoxBorderColor { get; set; }
        public Color MarkColor { get; set; }

        public TouchCheckBox()
        {
            SetStyle(
                ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer,
                true);
            AutoSize = false;
            Cursor = Cursors.Hand;
            BoxFillColor = TouchPalette.InputSurface;
            BoxBorderColor = TouchPalette.ButtonLightBorder;
            MarkColor = TouchPalette.LoginBackground;
            BackColor = TouchPalette.LoginBackground;
            ForeColor = TouchPalette.TextLight;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = DeviceDpi / 96f;

            using (var bg = new SolidBrush(BackColor))
                g.FillRectangle(bg, ClientRectangle);

            int boxSize = Math.Max(20, Math.Min(Height - 4, (int)Math.Round(24 * s)));
            int bx = 2;
            int by = (Height - boxSize) / 2;
            var box = new Rectangle(bx, by, boxSize, boxSize);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var br = new SolidBrush(BoxFillColor))
                g.FillRectangle(br, box);
            using (var pen = new Pen(BoxBorderColor, Math.Max(1.5f, 1.8f * s)))
                g.DrawRectangle(pen, box.X, box.Y, box.Width - 1, box.Height - 1);

            if (Checked)
            {
                float inset = Math.Max(4f, boxSize * 0.22f);
                using (var xPen = new Pen(MarkColor, Math.Max(2.6f, 2.8f * s))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                })
                {
                    g.DrawLine(xPen, box.Left + inset, box.Top + inset, box.Right - inset, box.Bottom - inset);
                    g.DrawLine(xPen, box.Right - inset, box.Top + inset, box.Left + inset, box.Bottom - inset);
                }
            }

            g.SmoothingMode = SmoothingMode.Default;
            int gap = Math.Max(8, (int)(10 * s));
            int tx = box.Right + gap;
            var textRect = new Rectangle(tx, 0, Math.Max(10, Width - tx - 2), Height);
            TextRenderer.DrawText(g, Text ?? "", Font, textRect, ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
