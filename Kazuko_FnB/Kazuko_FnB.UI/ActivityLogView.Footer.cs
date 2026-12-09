using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    internal sealed partial class ActivityLogView
    {
        private const string TruncatedMessage =
            "Đang hiện 5.000 dòng mới nhất. Thu hẹp khoảng ngày hoặc lọc thêm để xem đủ.";

        private void BuildFooter(float s)
        {
            _truncatedPanel.Height = (int)(26 * s);
            _truncatedPanel.Padding = new Padding((int)(12 * s), 0, (int)(12 * s), 0);
            _truncatedLabel.Font = _smallFont;
            _truncatedLabel.Text = TruncatedMessage;
            _truncatedPanel.Controls.Add(_truncatedLabel);

            _footerPanel.Height = (int)(32 * s);
            _footerPanel.Padding = new Padding((int)(12 * s), 0, (int)(12 * s), 0);

            _countLabel.Font = _smallFont;
            _countLabel.Width = (int)(280 * s);
            _countLabel.Text = FormatCountText(0, 0);

            _legendPanel.Paint += LegendPanel_Paint;

            _footerPanel.Controls.Add(_legendPanel);
            _footerPanel.Controls.Add(_countLabel);
            _legendPanel.BringToFront();
        }

        private void UpdateFooter(int visibleCount, int alertCount)
        {
            _countLabel.Text = FormatCountText(visibleCount, alertCount);
            _truncatedPanel.Visible = _mode == ActivityLogViewMode.All && _truncated;
        }

        private static string FormatCountText(int visibleCount, int alertCount)
        {
            return string.Format(
                ViCulture,
                "Đang hiện {0:N0} dòng ({1:N0} cảnh báo)",
                visibleCount,
                alertCount);
        }

        private void ApplyFooterTheme(ThemeTokens t)
        {
            _truncatedPanel.BackColor = Draw.Mix(t.Surface, t.Accent, 0.14f);
            _truncatedLabel.BackColor = Color.Transparent;
            _truncatedLabel.ForeColor = t.Text;

            Color footerBack = Draw.Mix(t.Background, t.Primary, 0.06f);
            _footerPanel.BackColor = footerBack;
            _legendPanel.BackColor = footerBack;
            _countLabel.BackColor = Color.Transparent;
            _countLabel.ForeColor = t.TextMuted;
            _legendPanel.Invalidate();
        }

        private void LegendPanel_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = DeviceDpi / 96f;
            int h = _legendPanel.Height;
            int x = 0;

            const TextFormatFlags flags =
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

            x = DrawLegendText(g, "Chú thích:", _smallFont, _theme.TextMuted, x, h, flags) + (int)Math.Round(10 * s);
            x = DrawLegendItem(g, s, _theme.Danger, ActivityRiskRules.DisplayName(ActivityRiskLevel.Critical), _smallBoldFont, x, h, flags);
            x = DrawLegendItem(g, s, _theme.Warning, ActivityRiskRules.DisplayName(ActivityRiskLevel.Warning), _smallFont, x, h, flags);
            x = DrawLegendItem(g, s, _theme.Info, ActivityRiskRules.DisplayName(ActivityRiskLevel.Notice), _smallFont, x, h, flags);
            DrawLegendItem(g, s, _theme.Success, "Thêm mới / thành công", _smallFont, x, h, flags);
        }

        private static int DrawLegendItem(
            Graphics g, float s, Color color, string text, Font font, int x, int height, TextFormatFlags flags)
        {
            int dotSize = Math.Max(7, (int)Math.Round(9 * s));
            int dotY = (height - dotSize) / 2;

            SmoothingMode prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            try
            {
                using (var br = new SolidBrush(color))
                    g.FillEllipse(br, x, dotY, dotSize, dotSize);
            }
            finally
            {
                g.SmoothingMode = prev;
            }

            x += dotSize + (int)Math.Round(5 * s);
            x = DrawLegendText(g, text, font, color, x, height, flags);
            return x + (int)Math.Round(14 * s);
        }

        private static int DrawLegendText(Graphics g, string text, Font font, Color color, int x, int height, TextFormatFlags flags)
        {
            Size measured = TextRenderer.MeasureText(g, text, font, new Size(int.MaxValue, height), flags);
            var rect = new Rectangle(x, 0, measured.Width + 2, height);
            TextRenderer.DrawText(g, text, font, rect, color, flags);
            return x + measured.Width;
        }
    }
}
