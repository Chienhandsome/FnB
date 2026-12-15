using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Dải 4 ô tổng (docs/specs/hddt-appfood-kzpos/index.md §2.6), xuất Excel lưới đang lọc và hook kiểm thử
    /// cho <see cref="EInvoiceListView"/>.
    /// </summary>
    internal sealed partial class EInvoiceListView
    {
        private sealed class SummaryTile
        {
            public CardPanel Card;
            public Label Caption;
            public Label Value;
            public bool Emphasized;
        }

        private readonly TableLayoutPanel _summaryStrip = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 4,
            RowCount = 1,
            Margin = Padding.Empty
        };

        private SummaryTile _tileIssuedCount;
        private SummaryTile _tileSubtotal;
        private SummaryTile _tileTotal;
        private SummaryTile _tileTax;
        private SummaryTile[] _summaryTiles;
        private Font _summaryCaptionFont;
        private Font _summaryValueFont;

        internal IGridExportOutput GridExportOutputForTest { get; set; }
        internal string LastMessageForTest { get; private set; }

        internal DateBox FromDateBoxForTest { get { return _from; } }
        internal DateBox ToDateBoxForTest { get { return _to; } }
        internal ComboBox StoreComboForTest { get { return _store; } }
        internal ComboBox StatusComboForTest { get { return _status; } }
        internal InputBox SearchBoxForTest { get { return _search; } }
        internal DataGridView GridForTest { get { return _grid; } }
        internal FlatButton ExportExcelButtonForTest { get { return _btnExcel; } }
        internal TableLayoutPanel SummaryStripForTest { get { return _summaryStrip; } }
        internal Label IssuedCountValueLabelForTest { get { return _tileIssuedCount.Value; } }
        internal Label SubtotalValueLabelForTest { get { return _tileSubtotal.Value; } }
        internal Label TotalValueLabelForTest { get { return _tileTotal.Value; } }
        internal Label TaxValueLabelForTest { get { return _tileTax.Value; } }

        internal CardPanel[] SummaryCardsForTest
        {
            get
            {
                return new[]
                {
                    _tileIssuedCount.Card,
                    _tileSubtotal.Card,
                    _tileTotal.Card,
                    _tileTax.Card
                };
            }
        }

        internal Label[] SummaryCaptionLabelsForTest
        {
            get
            {
                return new[]
                {
                    _tileIssuedCount.Caption,
                    _tileSubtotal.Caption,
                    _tileTotal.Caption,
                    _tileTax.Caption
                };
            }
        }

        internal Label[] SummaryValueLabelsForTest
        {
            get
            {
                return new[]
                {
                    _tileIssuedCount.Value,
                    _tileSubtotal.Value,
                    _tileTotal.Value,
                    _tileTax.Value
                };
            }
        }

        private void BuildSummaryStrip(float s)
        {
            _summaryCaptionFont = AppFonts.Body(ThemeManager.SmallFontSize);
            _summaryValueFont = AppFonts.Bold(ThemeManager.BodyFontSize + 2f);

            int padX = (int)(8 * s);
            int padTop = (int)(2 * s);
            int padBottom = (int)(6 * s);
            int gap = (int)(8 * s);

            _summaryStrip.Padding = new Padding(padX, padTop, padX, padBottom);
            _summaryStrip.Height = (int)(66 * s);
            _summaryStrip.ColumnStyles.Clear();
            _summaryStrip.RowStyles.Clear();
            for (int i = 0; i < 4; i++)
                _summaryStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            _summaryStrip.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _tileIssuedCount = CreateSummaryTile("Số bill có HĐĐT", s, new Padding(0, 0, gap, 0), false);
            _tileSubtotal = CreateSummaryTile("Tiền hàng trước thuế", s, new Padding(0, 0, gap, 0), false);
            _tileTotal = CreateSummaryTile("Tổng tiền có thuế", s, new Padding(0, 0, gap, 0), true);
            _tileTax = CreateSummaryTile("Tổng thuế", s, Padding.Empty, false);
            _summaryTiles = new[] { _tileIssuedCount, _tileSubtotal, _tileTotal, _tileTax };

            for (int i = 0; i < _summaryTiles.Length; i++)
                _summaryStrip.Controls.Add(_summaryTiles[i].Card, i, 0);
        }

        private SummaryTile CreateSummaryTile(string caption, float s, Padding margin, bool emphasized)
        {
            var card = new CardPanel
            {
                Dock = DockStyle.Fill,
                Margin = margin,
                Radius = 8
            };
            card.Padding = new Padding((int)(10 * s), (int)(5 * s), (int)(10 * s), (int)(5 * s));

            var lblCaption = new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                Height = (int)(20 * s),
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = _summaryCaptionFont,
                Margin = Padding.Empty
            };

            var lblValue = new Label
            {
                Text = "0",
                Dock = DockStyle.Fill,
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleRight,
                Font = _summaryValueFont,
                Margin = Padding.Empty
            };

            card.Controls.Add(lblValue);
            card.Controls.Add(lblCaption);
            lblValue.BringToFront();

            return new SummaryTile
            {
                Card = card,
                Caption = lblCaption,
                Value = lblValue,
                Emphasized = emphasized
            };
        }

        private void UpdateSummaryCards(EInvoiceListSummary summary)
        {
            if (_tileIssuedCount == null)
                return;
            EInvoiceListSummary s = summary ?? new EInvoiceListSummary();
            _tileIssuedCount.Value.Text = EInvoiceListSummaryCalculator.FormatCount(s.IssuedBillCount);
            _tileSubtotal.Value.Text = EInvoiceListSummaryCalculator.FormatMoney(s.Subtotal);
            _tileTotal.Value.Text = EInvoiceListSummaryCalculator.FormatMoney(s.Total);
            _tileTax.Value.Text = EInvoiceListSummaryCalculator.FormatMoney(s.TaxAmount);
        }

        private void ApplySummaryTheme(ThemeTokens t)
        {
            if (t == null || _summaryTiles == null)
                return;
            _summaryStrip.BackColor = t.Background;
            Color emphasisFill = Draw.Mix(t.Surface, t.Primary, 0.08f);
            for (int i = 0; i < _summaryTiles.Length; i++)
            {
                SummaryTile tile = _summaryTiles[i];
                tile.Card.ApplyTheme(t);
                tile.Card.SurfaceColor = t.Background;
                tile.Card.CardColor = tile.Emphasized ? emphasisFill : t.Surface;
                tile.Card.BorderColor = t.Border;
                tile.Caption.BackColor = Color.Transparent;
                tile.Caption.ForeColor = tile.Emphasized ? t.Primary : t.TextMuted;
                tile.Value.BackColor = Color.Transparent;
                tile.Value.ForeColor = tile.Emphasized ? t.Primary : t.Text;
            }
        }

        private void DisposeSummaryStrip()
        {
            if (_summaryCaptionFont != null)
            {
                _summaryCaptionFont.Dispose();
                _summaryCaptionFont = null;
            }
            if (_summaryValueFont != null)
            {
                _summaryValueFont.Dispose();
                _summaryValueFont = null;
            }
        }

        internal string BuildExportFileName()
        {
            string fromStr = _from.Value.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            string toStr = _to.Value.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            return "HDDT_" + fromStr + "_" + toStr;
        }

        private void DoExportExcel()
        {
            if (_busy)
                return;
            ExportGridToExcel();
        }

        internal bool ExportGridToExcel()
        {
            if (_grid.Rows.Count == 0)
            {
                LastMessageForTest = "Không có dữ liệu hóa đơn điện tử để xuất Excel.";
                Msg.Info(FindForm(), LastMessageForTest);
                return false;
            }
            LastMessageForTest = null;
            return GridExcelExporter.Export(
                this,
                _grid,
                BuildExportFileName(),
                GridExportOutputForTest,
                msg => LastMessageForTest = msg);
        }
    }
}
