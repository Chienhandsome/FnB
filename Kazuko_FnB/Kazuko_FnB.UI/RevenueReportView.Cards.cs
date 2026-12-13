using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Đợt P3 của spec style-v8-2 (docs/specs/style-v8-2/giao-dien.md §3):
    /// 3 khối tổng DOANH THU / HÌNH THỨC THANH TOÁN / THU CHI dùng <see cref="CardPanel"/> bo góc có icon tiêu đề 16px,
    /// số liệu căn phải đậm (cỡ nhãn, TỔNG DOANH THU +1 màu Primary), dải TỔNG THỰC THU là thẻ nền pha Primary 10%
    /// với số tiền cỡ +2 đậm, giữ đúng chiều cao tổng khối dưới như trước vòng 1. Không đổi công thức, nhãn hay thứ tự dòng.
    /// </summary>
    internal sealed partial class RevenueReportView
    {
        private Font _cardHeaderFont;
        private Font _summaryValueFont;
        private Font _totalRevenueFont;
        private Font _netReceiptValueFont;

        internal CardPanel RevenueCardForTest { get { return _cardRevenue; } }
        internal CardPanel PaymentCardForTest { get { return _cardPayment; } }
        internal CardPanel CashFlowCardForTest { get { return _cardCashFlow; } }
        internal CardPanel NetReceiptCardForTest { get { return _netReceiptPanel; } }

        internal Label[] SummaryValueLabelsForTest
        {
            get
            {
                return new[]
                {
                    _lblGoodsAmountVal, _lblTimeChargeVal, _lblGoodsDiscountVal, _lblTimeDiscountVal,
                    _lblTotalDiscountVal, _lblServiceFeeVal, _lblTaxVal, _lblTotalRevenueVal,
                    _lblCashVal, _lblCardVal, _lblBankTransferVal, _lblVoucherVal,
                    _lblLoyaltyVal, _lblPrepaidVal, _lblDebtVal,
                    _lblOtherIncomeVal, _lblOtherExpenseVal, _lblNetReceiptVal
                };
            }
        }

        private void InitSummaryCardFonts()
        {
            float baseSize = ThemeManager.BodyFontSize;
            _cardHeaderFont = AppFonts.Bold(ThemeManager.SmallFontSize);
            _summaryValueFont = AppFonts.Bold(baseSize);
            _totalRevenueFont = AppFonts.Bold(baseSize + 1f);
            _netReceiptValueFont = AppFonts.Bold(baseSize + 2f);
        }

        private void DisposeSummaryCardFonts()
        {
            if (_cardHeaderFont != null) _cardHeaderFont.Dispose();
            if (_summaryValueFont != null) _summaryValueFont.Dispose();
            if (_totalRevenueFont != null) _totalRevenueFont.Dispose();
            if (_netReceiptValueFont != null) _netReceiptValueFont.Dispose();
        }

        private void BuildSummaryCards(float s)
        {
            InitSummaryCardFonts();

            int padX = (int)(10 * s);
            int padY = (int)(6 * s);
            int gap = (int)(8 * s);
            _bottomPanel.Padding = new Padding(padX, padY, padX, padY);
            _bottomPanel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Draw.StrongBorder(_theme)))
                    e.Graphics.DrawLine(pen, 0, 0, _bottomPanel.Width, 0);
            };

            int rowH = (int)(22 * s);
            int totalRevRowH = (int)(24 * s);
            int totalRowH = (int)(30 * s);
            int moneyW = Math.Max((int)(120 * s), MeasureLabelWidth("-999.999.999", _totalRevenueFont, s));
            int totalMoneyW = Math.Max((int)(150 * s), MeasureLabelWidth("-999.999.999", _netReceiptValueFont, s));

            _bottomLayout.Margin = Padding.Empty;
            _bottomLayout.Padding = Padding.Empty;
            _bottomLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _bottomLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _bottomLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _groupsRow.Margin = Padding.Empty;
            _groupsRow.Padding = Padding.Empty;
            _groupsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34f));
            _groupsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33f));
            _groupsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33f));
            _groupsRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            SetupSummaryCardV8(_cardRevenue, _hdrRevenue, _tblRevenue, "statistics", moneyW, s, new Padding(0, 0, gap, 0));
            SetupSummaryCardV8(_cardPayment, _hdrPayment, _tblPayment, "safe", moneyW, s, new Padding(0, 0, gap, 0));
            SetupSummaryCardV8(_cardCashFlow, _hdrCashFlow, _tblCashFlow, "debt", moneyW, s, Padding.Empty);

            // Nhóm 1: Doanh thu (Q7: ẩn TIỀN GIỜ và GIẢM GIÁ TIỀN GIỜ, vẫn cộng vào TỔNG GIẢM GIÁ)
            AddSummaryRow(_tblRevenue, _lblGoodsAmountCap, _lblGoodsAmountVal, _bodyFont, _summaryValueFont, rowH, true);
            AddSummaryRow(_tblRevenue, _lblTimeChargeCap, _lblTimeChargeVal, _bodyFont, _summaryValueFont, rowH, false);
            AddSummaryRow(_tblRevenue, _lblGoodsDiscountCap, _lblGoodsDiscountVal, _bodyFont, _summaryValueFont, rowH, true);
            AddSummaryRow(_tblRevenue, _lblTimeDiscountCap, _lblTimeDiscountVal, _bodyFont, _summaryValueFont, rowH, false);
            AddSummaryRow(_tblRevenue, _lblTotalDiscountCap, _lblTotalDiscountVal, _bodyFont, _summaryValueFont, rowH, true);
            AddSummaryRow(_tblRevenue, _lblServiceFeeCap, _lblServiceFeeVal, _bodyFont, _summaryValueFont, rowH, true);
            AddSummaryRow(_tblRevenue, _lblTaxCap, _lblTaxVal, _bodyFont, _summaryValueFont, rowH, true);
            AddSummaryRow(_tblRevenue, _lblTotalRevenueCap, _lblTotalRevenueVal, _totalRevenueFont, _totalRevenueFont, totalRevRowH, true);

            // Nhóm 2: Hình thức thanh toán
            AddSummaryRow(_tblPayment, _lblCashCap, _lblCashVal, _bodyFont, _summaryValueFont, rowH, true);
            AddSummaryRow(_tblPayment, _lblCardCap, _lblCardVal, _bodyFont, _summaryValueFont, rowH, true);
            AddSummaryRow(_tblPayment, _lblBankTransferCap, _lblBankTransferVal, _bodyFont, _summaryValueFont, rowH, true);
            AddSummaryRow(_tblPayment, _lblVoucherCap, _lblVoucherVal, _bodyFont, _summaryValueFont, rowH, true);
            AddSummaryRow(_tblPayment, _lblLoyaltyCap, _lblLoyaltyVal, _bodyFont, _summaryValueFont, rowH, true);
            AddSummaryRow(_tblPayment, _lblPrepaidCap, _lblPrepaidVal, _bodyFont, _summaryValueFont, rowH, true);
            AddSummaryRow(_tblPayment, _lblDebtCap, _lblDebtVal, _bodyFont, _summaryValueFont, rowH, true);

            // Nhóm 3: Thu chi
            AddSummaryRow(_tblCashFlow, _lblOtherIncomeCap, _lblOtherIncomeVal, _bodyFont, _summaryValueFont, rowH, true);
            AddSummaryRow(_tblCashFlow, _lblOtherExpenseCap, _lblOtherExpenseVal, _bodyFont, _summaryValueFont, rowH, true);

            _groupsRow.Controls.Add(_cardRevenue, 0, 0);
            _groupsRow.Controls.Add(_cardPayment, 1, 0);
            _groupsRow.Controls.Add(_cardCashFlow, 2, 0);

            // Thẻ TỔNG THỰC THU full-width ở dưới cùng
            _netReceiptPanel.Margin = new Padding(0, (int)(6 * s), 0, 0);
            _netReceiptPanel.Padding = new Padding((int)(10 * s), (int)(4 * s), (int)(10 * s), (int)(4 * s));

            _netReceiptTable.Margin = Padding.Empty;
            _netReceiptTable.Padding = Padding.Empty;
            _netReceiptTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _netReceiptTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, totalMoneyW));
            _netReceiptTable.RowStyles.Add(new RowStyle(SizeType.Absolute, totalRowH));

            _lblNetReceiptCap.Font = _totalFont;
            _lblNetReceiptCap.Height = totalRowH;
            _lblNetReceiptVal.Font = _netReceiptValueFont;
            _lblNetReceiptVal.Height = totalRowH;
            _netReceiptTable.Controls.Add(_lblNetReceiptCap, 0, 0);
            _netReceiptTable.Controls.Add(_lblNetReceiptVal, 1, 0);
            _netReceiptPanel.Controls.Add(_netReceiptTable);

            // Tooltip P2 giải thích rõ khoản được cộng/trừ và khoản không cộng vào TỔNG THỰC THU
            _tip.SetToolTip(_netReceiptPanel, RevenueReportConstants.NetActualReceiptTooltip);
            _tip.SetToolTip(_netReceiptTable, RevenueReportConstants.NetActualReceiptTooltip);
            _tip.SetToolTip(_lblNetReceiptCap, RevenueReportConstants.NetActualReceiptTooltip);
            _tip.SetToolTip(_lblNetReceiptVal, RevenueReportConstants.NetActualReceiptTooltip);

            _bottomLayout.Controls.Add(_groupsRow, 0, 0);
            _bottomLayout.Controls.Add(_netReceiptPanel, 0, 1);
            _bottomPanel.Controls.Add(_bottomLayout);
        }

        private void SetupSummaryCardV8(
            CardPanel card,
            Label header,
            TableLayoutPanel table,
            string iconName,
            int moneyW,
            float s,
            Padding margin)
        {
            card.Margin = margin;
            card.Padding = new Padding((int)(10 * s), (int)(5 * s), (int)(10 * s), (int)(5 * s));

            header.Font = _cardHeaderFont;
            header.Height = (int)(22 * s);
            header.UseMnemonic = false;
            header.Margin = Padding.Empty;

            Image icon = IconCatalog.Named(iconName);
            if (icon != null)
            {
                int iconSize = (int)Math.Round(16 * s);
                header.Padding = new Padding(iconSize + (int)Math.Round(6 * s), 0, 0, 0);
                header.Paint += delegate(object sender, PaintEventArgs e)
                {
                    int ip = (int)Math.Round(16 * Math.Max(1f, header.DeviceDpi / 96f));
                    int iy = (header.Height - ip) / 2;
                    e.Graphics.DrawImage(icon, new Rectangle(0, iy, ip, ip));
                };
            }

            table.Margin = Padding.Empty;
            table.Padding = Padding.Empty;
            table.RowCount = 0;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, moneyW));

            card.Controls.Add(table);
            card.Controls.Add(header);
            table.BringToFront();
        }

        private void ApplySummaryCardsTheme(ThemeTokens t)
        {
            Color summaryBg = t.Background;
            _bottomPanel.BackColor = summaryBg;
            _bottomLayout.BackColor = summaryBg;
            _groupsRow.BackColor = summaryBg;

            ApplyOneSummaryCardTheme(_cardRevenue, _hdrRevenue, _tblRevenue, t, summaryBg);
            ApplyOneSummaryCardTheme(_cardPayment, _hdrPayment, _tblPayment, t, summaryBg);
            ApplyOneSummaryCardTheme(_cardCashFlow, _hdrCashFlow, _tblCashFlow, t, summaryBg);

            _lblTotalRevenueCap.ForeColor = t.Primary;
            _lblTotalRevenueVal.ForeColor = t.Primary;

            Color netBg = Draw.Mix(t.Surface, t.Primary, 0.10f);
            _netReceiptPanel.ApplyTheme(t);
            _netReceiptPanel.SurfaceColor = summaryBg;
            _netReceiptPanel.CardColor = netBg;
            _netReceiptPanel.BorderColor = t.Border;
            _netReceiptTable.BackColor = netBg;
            _lblNetReceiptCap.BackColor = Color.Transparent;
            _lblNetReceiptVal.BackColor = Color.Transparent;
            _lblNetReceiptCap.ForeColor = t.Primary;
            _lblNetReceiptVal.ForeColor = t.Primary;
        }

        private static void ApplyOneSummaryCardTheme(
            CardPanel card,
            Label header,
            TableLayoutPanel table,
            ThemeTokens t,
            Color summaryBg)
        {
            card.ApplyTheme(t);
            card.SurfaceColor = summaryBg;
            header.BackColor = Color.Transparent;
            header.ForeColor = t.Primary;
            table.BackColor = t.Surface;

            for (int i = 0; i < table.Controls.Count; i++)
            {
                var lbl = table.Controls[i] as Label;
                if (lbl == null)
                    continue;
                lbl.BackColor = Color.Transparent;
                int col = table.GetColumn(lbl);
                lbl.ForeColor = col == 0 ? t.TextMuted : t.Text;
            }
        }
    }
}
