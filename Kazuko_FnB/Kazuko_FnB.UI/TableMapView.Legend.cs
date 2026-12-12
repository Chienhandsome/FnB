using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>Chú thích màu trạng thái dưới sơ đồ bàn: xếp lưới cột đều (cột hẹp thì nhiều hàng, không để một mục lẻ lệch).</summary>
    internal sealed partial class TableMapView
    {
        private static readonly KeyValuePair<TableStatus, string>[] LegendItems =
        {
            new KeyValuePair<TableStatus, string>(TableStatus.InUse, "Đang dùng"),
            new KeyValuePair<TableStatus, string>(TableStatus.TempPrinted, "Tạm tính"),
            new KeyValuePair<TableStatus, string>(TableStatus.Reserved, "Đặt"),
            new KeyValuePair<TableStatus, string>(TableStatus.Cleaning, "Dọn"),
            new KeyValuePair<TableStatus, string>(TableStatus.UnderRepair, "Sửa"),
            new KeyValuePair<TableStatus, string>(TableStatus.Empty, "Trống")
        };

        private readonly Panel _legend = new Panel { Dock = DockStyle.Bottom };

        internal Panel LegendForTest { get { return _legend; } }

        private void BuildLegend()
        {
            typeof(Panel).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(_legend, true, null);
            _legend.Height = (int)(26 * DeviceDpi / 96f);
            _legend.Paint += delegate(object sender, PaintEventArgs e) { PaintLegend(e.Graphics, true); };
            _legend.SizeChanged += delegate
            {
                using (Graphics g = _legend.CreateGraphics())
                {
                    int h = PaintLegend(g, false);
                    if (_legend.Height != h)
                        _legend.Height = h;
                }
                _legend.Invalidate();
            };
            Controls.Add(_legend);
        }

        /// <summary>Vẽ (hoặc chỉ đo khi draw = false) và trả về chiều cao cần.</summary>
        private int PaintLegend(Graphics g, bool draw)
        {
            float s = DeviceDpi / 96f;
            ThemeTokens t = _theme ?? ThemeManager.Current;
            int pad = (int)(6 * s), gap = (int)(8 * s), box = (int)(10 * s);
            if (draw)
            {
                g.Clear(t.Background);
                g.SmoothingMode = SmoothingMode.AntiAlias;
            }
            using (var font = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize))
            {
                int lineH = TextRenderer.MeasureText("Ag", font).Height + (int)(4 * s);
                int top = (int)(3 * s), cellW = 0;
                foreach (KeyValuePair<TableStatus, string> item in LegendItems)
                    cellW = System.Math.Max(cellW, box + (int)(3 * s) + TextRenderer.MeasureText(item.Value, font, Size.Empty, TextFormatFlags.NoPadding).Width + gap);
                int n = LegendItems.Length;
                int cols = System.Math.Max(1, System.Math.Min(n, (_legend.Width - 2 * pad + gap) / System.Math.Max(1, cellW)));
                if (cols < n)
                    cols = (n + (n + cols - 1) / cols - 1) / ((n + cols - 1) / cols); // chia đều: 6 mục → 3+3 hoặc 2+2+2
                int x = pad, y = top;
                for (int i = 0; i < n; i++)
                {
                    KeyValuePair<TableStatus, string> item = LegendItems[i];
                    x = pad + (i % cols) * cellW;
                    y = top + (i / cols) * lineH;
                    if (draw)
                    {
                        Color fill, border, fore;
                        ResolveTileColors(item.Key, t, out fill, out border, out fore);
                        var r = new Rectangle(x, y + (lineH - box) / 2 - (int)(2 * s), box, box);
                        using (var b = new SolidBrush(fill))
                        using (var p = new Pen(border, 1.4f * s))
                        {
                            g.FillRectangle(b, r);
                            g.DrawRectangle(p, r);
                        }
                        TextRenderer.DrawText(g, item.Value, font, new Point(x + box + (int)(3 * s), y), t.TextMuted, TextFormatFlags.NoPadding);
                    }
                }
                return y + lineH + (int)(2 * s);
            }
        }
    }
}
