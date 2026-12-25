using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Tab "Báo cáo" AppFood (docs/specs/hddt-appfood-kzpos §3.4, AC9):
    /// lọc kỳ + cửa hàng; 4 ô tổng (Tổng đơn, Tổng tiền hãng thu, Tổng món, Đơn hủy / món hủy);
    /// bảng theo nền tảng (số đơn, đơn hủy, tổng món, món hủy, tiền hãng thu, % hủy); nút Xuất Excel.
    /// Nguồn dữ liệu chỉ từ _APPFOOD.FDB (AF_DONHANG, AF_DONCHITIET), không đọc TDONHANG.
    /// </summary>
    internal sealed class AppFoodReportPanel : Panel
    {
        private sealed class SummaryTile
        {
            public CardPanel Card;
            public Label Caption;
            public Label Value;
            public bool Emphasized;
        }

        private readonly UserSession _session;
        private readonly AppFoodService _service;
        private readonly DateBox _from = new DateBox();
        private readonly DateBox _to = new DateBox();
        private readonly LookupCombo _store = new LookupCombo { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly FlowLayoutPanel _filters = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        private readonly TableLayoutPanel _summaryStrip = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 4,
            RowCount = 1,
            Margin = Padding.Empty
        };
        private readonly Label _note = new Label { Dock = DockStyle.Top, AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Visible = false };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly List<FieldFrame> _frames = new List<FieldFrame>();
        private readonly List<FlatButton> _buttons = new List<FlatButton>();
        private readonly FlatButton _btnExcel;

        private SummaryTile _tileOrders;
        private SummaryTile _tileCollected;
        private SummaryTile _tileItems;
        private SummaryTile _tileCancelled;
        private SummaryTile[] _tiles;
        private Font _captionFont;
        private Font _valueFont;
        private bool _loading = true;

        internal IGridExportOutput GridExportOutputForTest { get; set; }
        internal string LastMessageForTest { get; private set; }

        internal DateBox FromDateBoxForTest { get { return _from; } }
        internal DateBox ToDateBoxForTest { get { return _to; } }
        internal ComboBox StoreComboForTest { get { return _store; } }
        internal DataGridView GridForTest { get { return _grid; } }
        internal FlatButton ExportExcelButtonForTest { get { return _btnExcel; } }
        internal TableLayoutPanel SummaryStripForTest { get { return _summaryStrip; } }
        internal Label TotalOrdersValueLabelForTest { get { return _tileOrders.Value; } }
        internal Label TotalCollectedValueLabelForTest { get { return _tileCollected.Value; } }
        internal Label TotalItemsValueLabelForTest { get { return _tileItems.Value; } }
        internal Label CancelledValueLabelForTest { get { return _tileCancelled.Value; } }
        internal CardPanel[] SummaryCardsForTest
        {
            get { return new[] { _tileOrders.Card, _tileCollected.Card, _tileItems.Card, _tileCancelled.Card }; }
        }
        internal Label[] SummaryCaptionLabelsForTest
        {
            get { return new[] { _tileOrders.Caption, _tileCollected.Caption, _tileItems.Caption, _tileCancelled.Caption }; }
        }

        public AppFoodReportPanel(UserSession session, AppFoodService service)
        {
            _session = session ?? AppSession.Current;
            _service = service;
            DoubleBuffered = true;
            float s = DeviceDpi / 96f;
            Font font = AppFoodUi.Font();

            _from.Value = ServerClock.Today;
            _to.Value = ServerClock.Today;
            _from.Inner.Font = font;
            _to.Inner.Font = font;
            _store.Font = font;
            _store.SetItems(BuildSessionStoreItems());
            _store.SelectedIndex = 0;
            _store.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Stores(_session, LoadStoreFilterItems));

            var storeFrame = new FieldFrame(_store, 0);
            _frames.Add(_from);
            _frames.Add(_to);
            _frames.Add(storeFrame);

            _filters.Padding = new Padding((int)(8 * s), (int)(6 * s), (int)(8 * s), (int)(4 * s));
            _filters.Controls.Add(AppFoodUi.LabeledField(s, font, "Từ ngày", _from, 130));
            _filters.Controls.Add(AppFoodUi.LabeledField(s, font, "Đến ngày", _to, 130));
            _filters.Controls.Add(AppFoodUi.LabeledField(s, font, "Cửa hàng", storeFrame, 210));
            FlatButton btnRefresh = AddButton(s, font, "Làm mới", null, delegate { Reload(); });
            btnRefresh.Icon = IconCatalog.Named("refresh");
            if (btnRefresh.Icon != null)
                btnRefresh.Width += (int)Math.Round((btnRefresh.IconSize + 6) * s);
            _btnExcel = AddButton(s, font, "Xuất Excel", "excel", delegate { ExportGridToExcel(); });

            BuildSummaryStrip(s);

            _note.Height = (int)(26 * s);
            _note.Font = font;
            _note.Padding = new Padding((int)(10 * s), 0, (int)(10 * s), 0);

            AppFoodUi.StyleGrid(_grid, s, font);
            _grid.Columns.Add(AppFoodUi.Column(s, "Nền tảng", 160, false, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "Tổng đơn", 100, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "Đơn hủy", 100, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "Tổng món", 100, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "Món hủy", 100, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "Tiền hãng thu", 150, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "% hủy", 100, true));

            Controls.Add(_grid);
            Controls.Add(_note);
            Controls.Add(_summaryStrip);
            Controls.Add(_filters);
            _grid.BringToFront();

            _from.ValueChanged += delegate { if (!_loading) Reload(); };
            _to.ValueChanged += delegate { if (!_loading) Reload(); };
            _store.SelectedIndexChanged += delegate { if (!_loading) Reload(); };

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
            _loading = false;
            Reload();
        }

        private FlatButton AddButton(float s, Font font, string text, string kind, EventHandler click)
        {
            FlatButton b = AppFoodUi.Button(s, font, text, kind, click);
            _filters.Controls.Add(b);
            _buttons.Add(b);
            return b;
        }

        private void BuildSummaryStrip(float s)
        {
            _captionFont = AppFonts.Body(ThemeManager.SmallFontSize);
            _valueFont = AppFonts.Bold(ThemeManager.BodyFontSize + 2f);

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

            _tileOrders = CreateTile("Tổng đơn", s, new Padding(0, 0, gap, 0), false);
            _tileCollected = CreateTile("Tổng tiền hãng thu", s, new Padding(0, 0, gap, 0), true);
            _tileItems = CreateTile("Tổng món", s, new Padding(0, 0, gap, 0), false);
            _tileCancelled = CreateTile("Đơn hủy / món hủy", s, Padding.Empty, false);
            _tiles = new[] { _tileOrders, _tileCollected, _tileItems, _tileCancelled };

            for (int i = 0; i < _tiles.Length; i++)
                _summaryStrip.Controls.Add(_tiles[i].Card, i, 0);
        }

        private SummaryTile CreateTile(string caption, float s, Padding margin, bool emphasized)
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
                Font = _captionFont,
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
                Font = _valueFont,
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

        private IList<LookupItem> BuildSessionStoreItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "Tất cả" } };
            if (_session != null && _session.Stores != null)
            {
                foreach (StoreRecord st in _session.Stores)
                    items.Add(new LookupItem { Id = st.Id, Name = st.Name });
            }
            return items;
        }

        private IList<LookupItem> LoadStoreFilterItems()
        {
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return BuildSessionStoreItems();
            try
            {
                var repo = new FormRepository(_session.DatabasePath);
                List<LookupItem> allStores = repo.LoadAll("DCUAHANG");
                List<string> userIds = _session.Stores == null
                    ? new List<string>()
                    : _session.Stores.Select(x => x.Id).ToList();
                if (!_session.IsAdmin && userIds.Count == 0 && !string.IsNullOrEmpty(_session.UserId))
                    userIds = repo.LoadStoresOfUser(_session.UserId).Select(x => x.Id).ToList();
                List<string> allowed = FundLedgerRules.AllowedStores(_session.IsAdmin, allStores.Select(x => x.Id).ToList(), userIds);
                var items = new List<LookupItem> { new LookupItem { Id = "", Name = "Tất cả" } };
                foreach (LookupItem st in allStores)
                    if (allowed.Contains(st.Id))
                        items.Add(st);
                return items;
            }
            catch (DataAccessException)
            {
                return BuildSessionStoreItems();
            }
        }

        private string SelectedStoreId()
        {
            var st = _store.SelectedItem as LookupItem;
            return st == null ? "" : (st.Id ?? "");
        }

        public void Reload()
        {
            AppFoodReportSummary summary;
            try
            {
                summary = _service.GetReport(_from.Value, _to.Value, SelectedStoreId());
                _note.Visible = false;
            }
            catch (Exception ex)
            {
                summary = new AppFoodReportSummary();
                _note.Text = "Không tải được báo cáo AppFood: " + UserError.Text(ex);
                _note.Visible = true;
            }

            _tileOrders.Value.Text = AppFoodReportCalculator.FormatCount(summary.TotalOrders);
            _tileCollected.Value.Text = AppFoodReportCalculator.FormatMoney(summary.TotalCollected);
            _tileItems.Value.Text = AppFoodReportCalculator.FormatQty(summary.TotalItems);
            _tileCancelled.Value.Text = AppFoodReportCalculator.FormatCancelledCard(summary.CancelledOrders, summary.CancelledItems);

            _grid.Rows.Clear();
            foreach (AppFoodPlatformReportRow row in summary.Platforms)
            {
                int i = _grid.Rows.Add(
                    AppFoodText.Platform(row.Platform),
                    row.TotalOrders,
                    row.CancelledOrders,
                    AppFoodReportCalculator.FormatQty(row.TotalItems),
                    AppFoodReportCalculator.FormatQty(row.CancelledItems),
                    AppFoodReportCalculator.FormatMoney(row.CollectedTotal),
                    AppFoodReportCalculator.FormatPercent(row.CancelRatePercent));
                _grid.Rows[i].Tag = row;
            }
            PaintRows(ThemeManager.Current);
        }

        internal string BuildExportFileName()
        {
            string fromStr = _from.Value.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            string toStr = _to.Value.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            return "BaoCao_AppFood_" + fromStr + "_" + toStr;
        }

        internal bool ExportGridToExcel()
        {
            if (_grid.Rows.Count == 0)
            {
                LastMessageForTest = "Không có dữ liệu báo cáo AppFood để xuất Excel.";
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

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            ThemeApplier.Apply(this, t);
            BackColor = t.Background;
            _filters.BackColor = t.Background;
            _summaryStrip.BackColor = t.Background;
            foreach (FieldFrame f in _frames)
                f.ApplyTheme(t, t.Background);
            foreach (FlatButton b in _buttons)
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
            ThemeApplier.ApplyGrid(_grid, t);
            _note.ForeColor = t.Danger;

            Color emphasisFill = Draw.Mix(t.Surface, t.Primary, 0.08f);
            for (int i = 0; i < _tiles.Length; i++)
            {
                SummaryTile tile = _tiles[i];
                tile.Card.ApplyTheme(t);
                tile.Card.SurfaceColor = t.Background;
                tile.Card.CardColor = tile.Emphasized ? emphasisFill : t.Surface;
                tile.Card.BorderColor = t.Border;
                tile.Caption.BackColor = Color.Transparent;
                tile.Caption.ForeColor = tile.Emphasized ? t.Primary : t.TextMuted;
                tile.Value.BackColor = Color.Transparent;
                tile.Value.ForeColor = tile.Emphasized ? t.Primary : t.Text;
            }
            PaintRows(t);
        }

        private void PaintRows(ThemeTokens t)
        {
            foreach (DataGridViewRow row in _grid.Rows)
            {
                var p = row.Tag as AppFoodPlatformReportRow;
                if (p == null)
                    continue;
                row.Cells[6].Style.ForeColor = p.CancelRatePercent > 0m ? t.Danger : Color.Empty;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                if (_captionFont != null)
                {
                    _captionFont.Dispose();
                    _captionFont = null;
                }
                if (_valueFont != null)
                {
                    _valueFont.Dispose();
                    _valueFont = null;
                }
            }
            base.Dispose(disposing);
        }
    }
}
