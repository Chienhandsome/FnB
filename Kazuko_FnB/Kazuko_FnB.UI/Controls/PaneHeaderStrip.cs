using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Dải tiêu đề gọn đặt ở đỉnh mỗi khung thẻ (vd. "Nhóm mặt hàng" / "Mặt hàng") để phân tách rõ pane trái và pane phải.
    /// Nền pha nhẹ màu chủ đạo, gạch nhấn dưới chữ tiêu đề, đường ngăn đáy tinh tế theo <see cref="ThemeTokens"/>.
    /// </summary>
    internal sealed class PaneHeaderStrip : Panel
    {
        private readonly Font _titleFont;
        private string _title = "";
        private ThemeTokens _theme = ThemeManager.Current;

        public PaneHeaderStrip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            Dock = DockStyle.Top;
            _titleFont = AppFonts.Bold(10f);
            UpdateHeight();
        }

        public string Title
        {
            get { return _title; }
            set
            {
                string next = value ?? "";
                if (string.Equals(_title, next, StringComparison.Ordinal))
                    return;
                _title = next;
                Invalidate();
            }
        }

        public void ApplyTheme(ThemeTokens t)
        {
            _theme = t ?? ThemeManager.Current;
            BackColor = Draw.Mix(_theme.Surface, _theme.Primary, 0.08f);
            ForeColor = _theme.Primary;
            Invalidate();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            UpdateHeight();
            Invalidate();
        }

        private void UpdateHeight()
        {
            Height = (int)Math.Round(30 * (DeviceDpi / 96f));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ThemeTokens t = _theme ?? ThemeManager.Current;
            float s = DeviceDpi / 96f;
            int w = Width;
            int h = Height;
            if (w <= 2 || h <= 2)
                return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = Draw.Mix(t.Surface, t.Primary, 0.08f);
            Color sep = Draw.Mix(t.Border, t.Surface, 0.20f);
            using (var br = new SolidBrush(bg))
                g.FillRectangle(br, 0, 0, w, h);

            int padX = (int)Math.Round(10 * s);
            var textRect = new Rectangle(padX, 0, Math.Max(10, w - padX * 2), h - (int)Math.Round(2 * s));
            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, _title, _titleFont, textRect, t.Primary, flags);

            using (var pen = new Pen(sep, 1f))
                g.DrawLine(pen, 0, h - 1, w, h - 1);

            if (!string.IsNullOrEmpty(_title))
            {
                int textW = TextRenderer.MeasureText(g, _title, _titleFont, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
                int lineW = Math.Min(textW, Math.Max(0, w - padX * 2));
                if (lineW > 0)
                {
                    float lineH = Math.Max(2f, 2.5f * s);
                    using (var accent = new Pen(t.Primary, lineH))
                        g.DrawLine(accent, padX, h - lineH / 2f, padX + lineW, h - lineH / 2f);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _titleFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
