using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    internal sealed partial class TouchStatsForm
    {
        private void PaintHeaderBar(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = DeviceDpi / 96f;
            var rf = new RectangleF(0.5f, 0.5f, Math.Max(2f, _header.ClientSize.Width - 1.5f), Math.Max(2f, _header.ClientSize.Height - 1.5f));
            using (GraphicsPath path = Draw.Rounded(rf, 6f * s))
            using (var br = new SolidBrush(TouchPalette.StatsHeaderBack))
                g.FillPath(br, path);
        }

        private void PaintTableHeader(object sender, PaintEventArgs e)
        {
            string[] headers = _activeTab == TouchStatsTab.CashFlows ? CashFlowColHeaders : ItemColHeaders;
            float[] weights = _activeTab == TouchStatsTab.CashFlows ? CashFlowColWeights : ItemColWeights;
            bool[] rightAlign = _activeTab == TouchStatsTab.CashFlows ? CashFlowColRight : ItemColRight;

            Graphics g = e.Graphics;
            g.Clear(TouchPalette.StatsTableHeaderBack);
            float s = DeviceDpi / 96f;
            int pad = Math.Max(4, (int)(6 * s));
            float totalW = 0f;
            for (int i = 0; i < weights.Length; i++)
                totalW += weights[i];

            float x = 0f;
            int w = _tableHeader.ClientSize.Width;
            int h = _tableHeader.ClientSize.Height;
            for (int i = 0; i < headers.Length; i++)
            {
                int cw = i == headers.Length - 1
                    ? Math.Max(10, w - (int)Math.Round(x))
                    : Math.Max(10, (int)Math.Round(w * (weights[i] / totalW)));
                var r = new Rectangle((int)Math.Round(x) + pad, 0, Math.Max(4, cw - pad * 2), h);
                TextFormatFlags flags = (rightAlign[i] ? TextFormatFlags.Right : TextFormatFlags.Left)
                    | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                TextRenderer.DrawText(g, headers[i], _tableHeaderFont, r, TouchPalette.TextLight, flags);
                x += cw;
            }
        }

        private void PaintDetailHeaderLine(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(TouchPalette.StatsHeaderBack, 1.5f))
                e.Graphics.DrawLine(pen, 6, _detailHeader.ClientSize.Height - 1, _detailHeader.ClientSize.Width - 6, _detailHeader.ClientSize.Height - 1);
        }

        private void PaintDetailFooterLine(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(TouchPalette.StatsHeaderBack, 1.5f))
                e.Graphics.DrawLine(pen, 6, 1, _detailFooter.ClientSize.Width - 6, 1);
        }
    }
}
