using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Công tắc lớn "Order từ xa" (yeu-cau-14-12-toi.md #9): rãnh bo tròn + núm, bật màu Success, tắt xám nhạt.
    /// Vẫn là CheckBox (Checked/CheckedChanged, Space bật tắt) nên logic cũ giữ nguyên. Màu lấy từ ThemeTokens.
    /// </summary>
    internal sealed class RemoteToggleSwitch : CheckBox
    {
        private ThemeTokens _theme = ThemeManager.Current;

        public RemoteToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoSize = false;
            Cursor = Cursors.Hand;
        }

        public void ApplyTheme(ThemeTokens t)
        {
            _theme = t ?? ThemeManager.Current;
            Invalidate();
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ThemeTokens t = _theme ?? ThemeManager.Current;
            Graphics g = e.Graphics;
            g.Clear(ToggleDrawing.OpaqueBack(this));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = DeviceDpi / 96f;
            int trackH = (int)Math.Round(26 * s);
            int trackW = (int)Math.Round(48 * s);
            int y = (Height - trackH) / 2;
            var track = new Rectangle(0, y, trackW, trackH);

            Color on = t.Success;
            Color off = Draw.Mix(t.Surface, t.TextMuted, 0.45f);
            Color fill = Checked ? on : off;
            if (!Enabled)
                fill = Draw.Mix(t.Surface, fill, 0.5f);
            using (GraphicsPath p = Pill(track))
            using (var b = new SolidBrush(fill))
                g.FillPath(b, p);

            int knobPad = (int)Math.Round(3 * s);
            int knob = trackH - 2 * knobPad;
            int knobX = Checked ? track.Right - knobPad - knob : track.Left + knobPad;
            using (var b = new SolidBrush(t.Surface))
                g.FillEllipse(b, knobX, y + knobPad, knob, knob);

            var textRect = new Rectangle(trackW + (int)Math.Round(10 * s), 0, Math.Max(1, Width - trackW - (int)(10 * s)), Height);
            Color fore = Enabled ? t.Text : t.TextMuted;
            TextRenderer.DrawText(g, Text ?? "", Font, textRect, fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(g, textRect);
        }

        private static GraphicsPath Pill(Rectangle r)
        {
            var p = new GraphicsPath();
            int d = r.Height;
            p.AddArc(r.Left, r.Top, d, d, 90, 180);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 180);
            p.CloseFigure();
            return p;
        }
    }
}
