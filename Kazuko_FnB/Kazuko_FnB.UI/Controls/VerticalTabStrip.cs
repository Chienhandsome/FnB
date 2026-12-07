using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Dải tab dọc chữ xoay 90° (như tab "TỔNG" / "GHI CHÚ" ở đáy hóa đơn app gốc).
    /// Mỗi tab chiếm một đoạn bằng nhau theo chiều cao; bấm để chọn, màu lấy từ theme.
    /// </summary>
    internal sealed class VerticalTabStrip : Control
    {
        private readonly List<string> _tabs = new List<string>();
        private int _selected;
        private ThemeTokens _theme = ThemeManager.Current;

        public event EventHandler SelectedIndexChanged;

        public VerticalTabStrip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        public int SelectedIndex
        {
            get { return _selected; }
            set
            {
                if (value < 0 || value >= _tabs.Count || value == _selected)
                    return;
                _selected = value;
                Invalidate();
                if (SelectedIndexChanged != null)
                    SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        public void AddTab(string text)
        {
            _tabs.Add(text ?? "");
            Invalidate();
        }

        public void ApplyTheme(ThemeTokens t)
        {
            _theme = t ?? ThemeManager.Current;
            Invalidate();
        }

        private Rectangle TabRect(int i)
        {
            if (_tabs.Count == 0)
                return Rectangle.Empty;
            int h = ClientSize.Height / _tabs.Count;
            return new Rectangle(0, i * h, ClientSize.Width, i == _tabs.Count - 1 ? ClientSize.Height - i * h : h);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            for (int i = 0; i < _tabs.Count; i++)
            {
                if (TabRect(i).Contains(e.Location))
                {
                    SelectedIndex = i;
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (var bg = new SolidBrush(_theme.Background))
                g.FillRectangle(bg, ClientRectangle);
            float s = DeviceDpi / 96f;
            for (int i = 0; i < _tabs.Count; i++)
            {
                Rectangle r = TabRect(i);
                r.Inflate(-(int)(2 * s), -(int)(2 * s));
                bool sel = i == _selected;
                using (var fill = new SolidBrush(sel ? _theme.Primary : _theme.Surface))
                using (var pen = new Pen(_theme.Border))
                {
                    g.FillRectangle(fill, r);
                    g.DrawRectangle(pen, r);
                }
                using (var font = new Font(Font, sel ? FontStyle.Bold : FontStyle.Regular))
                using (var brush = new SolidBrush(sel ? _theme.OnPrimary : _theme.Text))
                {
                    GraphicsState st = g.Save();
                    g.TranslateTransform(r.Left + r.Width / 2f, r.Top + r.Height / 2f);
                    g.RotateTransform(-90f);
                    SizeF sz = g.MeasureString(_tabs[i], font);
                    g.DrawString(_tabs[i], font, brush, -sz.Width / 2f, -sz.Height / 2f);
                    g.Restore(st);
                }
            }
        }
    }
}
