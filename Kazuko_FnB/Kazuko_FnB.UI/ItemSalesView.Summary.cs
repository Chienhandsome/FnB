using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Khối tổng dưới của "Thống kê mặt hàng bán" dạng dải thẻ (phương án A, Chiến duyệt 16/12):
    /// Tổng tiền bán · Tổng tiền nhập · Lãi bán hàng · 4 khoản cộng trừ · Tổng tiền lãi.
    /// Số liệu và công thức không đổi; dấu +/− chỉ vẽ thêm, Text của nhãn vẫn là số thuần.
    /// </summary>
    internal sealed partial class ItemSalesView
    {
        private const int SummaryHeight96 = 96;

        private readonly Panel _bottomPanel = new Panel { Dock = DockStyle.Bottom };
        private readonly Label _lblTotalSalesValue = new MoneyLabel();
        private readonly Label _lblTotalCostValue = new MoneyLabel();
        private readonly Label _lblGrossProfitValue = new MoneyLabel();
        private readonly Label _lblTimeChargeValue = new MoneyLabel { Sign = "+" };
        private readonly Label _lblDiscountValue = new MoneyLabel { Sign = "−" };
        private readonly Label _lblServiceFeeValue = new MoneyLabel { Sign = "+" };
        private readonly Label _lblTaxValue = new MoneyLabel { Sign = "+" };
        private readonly Label _lblNetProfitValue = new MoneyLabel();
        private readonly Label _lblNetProfitCaption = new Label { Text = "TỔNG TIỀN LÃI  ⓘ" };

        private readonly System.Collections.Generic.List<Label> _summaryCaptions = new System.Collections.Generic.List<Label>();
        private readonly System.Collections.Generic.List<SummaryCard> _summaryCards = new System.Collections.Generic.List<SummaryCard>();
        private SummaryCard _netCard;
        private Font _summaryValueFont;

        private void BuildSummaryPanel(float s)
        {
            _summaryValueFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize + 6f, FontStyle.Bold);
            _bottomPanel.Height = (int)(SummaryHeight96 * s);
            _bottomPanel.Padding = new Padding((int)(5 * s), (int)(4 * s), (int)(5 * s), (int)(5 * s));

            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, Margin = Padding.Empty };
            foreach (float percent in new[] { 15f, 15f, 15f, 34f, 21f })
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, percent));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            row.Controls.Add(MakeValueCard(s, "Tổng tiền bán", _lblTotalSalesValue), 0, 0);
            row.Controls.Add(MakeValueCard(s, "Tổng tiền nhập", _lblTotalCostValue), 1, 0);
            row.Controls.Add(MakeValueCard(s, "Lãi bán hàng", _lblGrossProfitValue), 2, 0);
            row.Controls.Add(MakeAdjustCard(s), 3, 0);
            row.Controls.Add(MakeNetCard(s), 4, 0);
            _bottomPanel.Controls.Add(row);

            // Tooltip giải thích công thức Tổng tiền lãi
            foreach (Control c in new Control[] { _lblNetProfitValue, _lblNetProfitCaption, _netCard, _bottomPanel })
                _tip.SetToolTip(c, ItemSalesConstants.NetProfitFormulaTooltip);
        }

        private SummaryCard MakeCard(float s)
        {
            var card = new SummaryCard
            {
                Dock = DockStyle.Fill,
                Radius = 10 * s,
                Margin = new Padding((int)(5 * s), (int)(4 * s), (int)(5 * s), (int)(4 * s)),
                Padding = new Padding((int)(12 * s), (int)(6 * s), (int)(12 * s), (int)(6 * s))
            };
            _summaryCards.Add(card);
            return card;
        }

        private Label MakeCaption(string text)
        {
            var label = new Label { Text = text };
            StyleSummaryLabel(label, _bodyFont, ContentAlignment.MiddleLeft);
            _summaryCaptions.Add(label);
            return label;
        }

        private static void StyleSummaryLabel(Label label, Font font, ContentAlignment align)
        {
            label.Font = font;
            label.Dock = DockStyle.Fill;
            label.Margin = Padding.Empty;
            label.UseMnemonic = false;
            label.AutoSize = false;
            label.AutoEllipsis = true;
            label.TextAlign = align;
        }

        private Control MakeValueCard(float s, string caption, Label value)
        {
            SummaryCard card = MakeCard(s);
            Label title = MakeCaption(caption);
            title.Dock = DockStyle.Top;
            title.Height = (int)(22 * s);
            StyleSummaryLabel(value, _summaryValueFont, ContentAlignment.MiddleLeft);
            value.Text = "0";
            card.Controls.Add(value);
            card.Controls.Add(title);
            return card;
        }

        private Control MakeAdjustCard(float s)
        {
            SummaryCard card = MakeCard(s);
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2, Margin = Padding.Empty };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            AddAdjust(s, grid, "Tiền giờ", _lblTimeChargeValue, 0, 0);
            AddAdjust(s, grid, "Giảm giá", _lblDiscountValue, 2, 0);
            AddAdjust(s, grid, "Phí dịch vụ", _lblServiceFeeValue, 0, 1);
            AddAdjust(s, grid, "Thuế", _lblTaxValue, 2, 1);
            card.Controls.Add(grid);
            return card;
        }

        private void AddAdjust(float s, TableLayoutPanel grid, string caption, Label value, int column, int row)
        {
            Label title = MakeCaption(caption);
            title.AutoSize = true;
            title.Anchor = AnchorStyles.Left;
            title.Dock = DockStyle.None;
            title.Margin = new Padding(column == 0 ? 0 : (int)(12 * s), 0, (int)(2 * s), 0);
            StyleSummaryLabel(value, _headingFont, ContentAlignment.MiddleRight);
            value.Text = "0";
            grid.Controls.Add(title, column, row);
            grid.Controls.Add(value, column + 1, row);
        }

        private Control MakeNetCard(float s)
        {
            _netCard = MakeCard(s);
            StyleSummaryLabel(_lblNetProfitCaption, _headingFont, ContentAlignment.MiddleRight);
            _lblNetProfitCaption.Dock = DockStyle.Top;
            _lblNetProfitCaption.Height = (int)(20 * s);
            StyleSummaryLabel(_lblNetProfitValue, _netProfitFont, ContentAlignment.MiddleRight);
            _lblNetProfitValue.Text = "0";
            _netCard.Controls.Add(_lblNetProfitValue);
            _netCard.Controls.Add(_lblNetProfitCaption);
            return _netCard;
        }

        private void UpdateSummaryDisplay()
        {
            _lblTotalSalesValue.Text = FormatMoney(_summary.TotalSalesBeforeDiscount);
            _lblTotalCostValue.Text = FormatMoney(_summary.TotalCost);
            _lblGrossProfitValue.Text = FormatMoney(_summary.GrossSalesProfit);
            _lblTimeChargeValue.Text = FormatMoney(_summary.TimeCharge);
            _lblDiscountValue.Text = FormatMoney(_summary.TotalDiscount);
            _lblServiceFeeValue.Text = FormatMoney(_summary.ServiceFee);
            _lblTaxValue.Text = FormatMoney(_summary.Tax);
            _lblNetProfitValue.Text = FormatMoney(_summary.NetProfit);
        }

        private static string FormatMoney(decimal value)
        {
            return value.ToString("n0", ViCulture);
        }

        private void ApplySummaryTheme(ThemeTokens t)
        {
            _bottomPanel.BackColor = t.Background;
            foreach (SummaryCard card in _summaryCards)
            {
                bool net = card == _netCard;
                card.FillColor = net ? t.Primary : t.Surface;
                card.LineColor = net ? t.Primary : t.Border;
                PaintCardChildren(card, card.FillColor, net ? t.OnPrimary : t.Text);
                card.Invalidate();
            }
            foreach (Label caption in _summaryCaptions)
                caption.ForeColor = t.TextMuted;
            _lblGrossProfitValue.ForeColor = t.Success;
        }

        private static void PaintCardChildren(Control parent, Color back, Color fore)
        {
            foreach (Control child in parent.Controls)
            {
                child.BackColor = back;
                child.ForeColor = fore;
                PaintCardChildren(child, back, fore);
            }
        }

        /// <summary>Thẻ bo góc: nền ngoài góc theo nền khối tổng.</summary>
        private sealed class SummaryCard : Panel
        {
            public float Radius { get; set; }
            public Color FillColor { get; set; }
            public Color LineColor { get; set; }

            public SummaryCard()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Parent == null ? BackColor : Parent.BackColor);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
                using (GraphicsPath path = Draw.Rounded(rect, Radius))
                using (var fill = new SolidBrush(FillColor))
                using (var pen = new Pen(LineColor))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(pen, path);
                }
            }
        }

        /// <summary>Nhãn số tiền: có thể kèm dấu cộng/trừ, tự thu chữ khi thẻ hẹp (không cắt số). Text giữ nguyên số.</summary>
        private sealed class MoneyLabel : Label
        {
            public string Sign { get; set; }

            protected override void OnPaint(PaintEventArgs e)
            {
                string shown = string.IsNullOrEmpty(Sign) || Text.StartsWith("-", StringComparison.Ordinal)
                    ? Text : Sign + " " + Text;
                TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
                    (TextAlign == ContentAlignment.MiddleRight ? TextFormatFlags.Right : TextFormatFlags.Left);
                Font font = Font;
                Font smaller = null;
                while (font.Size > 8f && TextRenderer.MeasureText(shown, font).Width > ClientSize.Width)
                {
                    var next = new Font(font.FontFamily, font.Size - 1f, font.Style);
                    if (smaller != null)
                        smaller.Dispose();
                    font = smaller = next;
                }
                TextRenderer.DrawText(e.Graphics, shown, font, ClientRectangle, ForeColor, flags);
                if (smaller != null)
                    smaller.Dispose();
            }
        }
    }
}
