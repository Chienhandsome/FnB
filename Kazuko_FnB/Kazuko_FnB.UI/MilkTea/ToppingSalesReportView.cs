using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>
    /// Báo cáo "Topping đã bán" (chỉ có trên bản Kivaro Trà Sữa, đợt 4):
    /// - Bộ lọc: Từ ngày, Đến ngày, Cửa hàng (giống <see cref="ItemSalesView"/>, mặc định ngày CSDL).
    /// - Đúng 3 cột: Tên topping | Số phần | Số ly có topping (KHÔNG có cột tiền).
    /// - Hỗ trợ Xuất Excel (<see cref="GridExcelExporter"/>) và In danh sách (<see cref="ListPrintCoordinator"/>).
    /// - Không chứa SQL; mọi màu và cỡ chữ lấy từ ThemeTokens / ThemeManager.
    /// </summary>
    internal sealed class ToppingSalesReportView : Panel
    {
        private static readonly CultureInfo ViCulture = AppCulture.Vi;

        private readonly UserSession _session;
        private readonly ToppingSalesService _service;
        private readonly bool _canView;
        private readonly ListPrintCoordinator _listPrint = new ListPrintCoordinator();

        private readonly FlowLayoutPanel _topBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        private readonly DateBox _fromDate = new DateBox(false);
        private readonly DateBox _toDate = new DateBox(false);
        private readonly LookupCombo _cboStore = new LookupCombo { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly FieldFrame _storeFrame;
        private readonly FlatButton _btnRefresh = new FlatButton { Text = "Làm mới (F5)", Tag = "primary" };
        private readonly FlatButton _btnExcel = new FlatButton { Text = "Xuất Excel" };
        private readonly FlatButton _btnPrint = new FlatButton { Text = "In danh sách" };

        private readonly Label _gridTitle = new Label { Text = "TOPPING ĐÃ BÁN", Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleLeft };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _emptyLabel = new Label
        {
            Dock = DockStyle.Bottom,
            TextAlign = ContentAlignment.MiddleCenter,
            Text = "Không có dữ liệu topping bán trong khoảng đã chọn",
            Visible = false
        };
        private readonly Panel _footerPanel = new Panel { Dock = DockStyle.Bottom };
        private readonly Label _lblSummary = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

        private readonly Font _bodyFont;
        private readonly Font _headingFont;
        private List<ToppingSalesRow> _rows = new List<ToppingSalesRow>();
        private ToppingSalesSummary _summary = new ToppingSalesSummary();
        private bool _loading = true;

        internal bool SuppressErrorPopup { get; set; }
        internal string LastInfoMessageForTest { get; private set; }
        internal IGridExportOutput ExportOutputOverrideForTest { get; set; }
        internal IPrintOutputHandler PrintOutputHandlerForTest { get; set; }
        internal Func<ListPrintConfigDialog, DialogResult> PrintConfigOpenerForTest { get; set; }
        internal Func<string, PrintTemplateRecord> PrintTemplateLoaderForTest { get; set; }

        internal DateBox FromDateBoxForTest { get { return _fromDate; } }
        internal DateBox ToDateBoxForTest { get { return _toDate; } }
        internal ComboBox StoreComboForTest { get { return _cboStore; } }
        internal DataGridView GridForTest { get { return _grid; } }
        internal IList<ToppingSalesRow> CurrentRowsForTest { get { return _rows; } }
        internal ToppingSalesSummary CurrentSummaryForTest { get { return _summary; } }
        internal bool CanViewForTest { get { return _canView; } }

        public ToppingSalesReportView(UserSession session, bool autoLoad = true)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _service = new ToppingSalesService(session.DatabasePath);
            _canView = ToppingSalesService.CanView(session);

            DoubleBuffered = true;
            float s = DeviceDpi / 96f;
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _headingFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);
            _storeFrame = new FieldFrame(_cboStore, 0);

            BuildTopBar(s);
            BuildBody(s);

            Controls.Add(_grid);
            Controls.Add(_emptyLabel);
            Controls.Add(_gridTitle);
            Controls.Add(_footerPanel);
            Controls.Add(_topBar);
            _grid.BringToFront();

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);

            if (!_canView)
            {
                _topBar.Enabled = false;
                _emptyLabel.Text = ToppingSalesConstants.NoPermissionMessage;
                _emptyLabel.Visible = true;
                _loading = false;
                return;
            }

            InitializeData(autoLoad);
        }

        private void BuildTopBar(float s)
        {
            _topBar.Padding = new Padding((int)(10 * s), (int)(6 * s), (int)(10 * s), (int)(6 * s));

            _fromDate.Inner.Font = _bodyFont;
            _fromDate.Size = new Size((int)(136 * s), (int)(32 * s));
            _fromDate.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(10 * s), (int)(3 * s));
            _fromDate.ValueChanged += delegate { if (!_loading) ReloadReportData(); };

            _toDate.Inner.Font = _bodyFont;
            _toDate.Size = new Size((int)(136 * s), (int)(32 * s));
            _toDate.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(12 * s), (int)(3 * s));
            _toDate.ValueChanged += delegate { if (!_loading) ReloadReportData(); };

            _cboStore.Font = _bodyFont;
            _cboStore.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Stores(_session, LoadStoreFilterItems));
            _storeFrame.Size = new Size((int)(210 * s), (int)(32 * s));
            _storeFrame.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(12 * s), (int)(3 * s));
            _cboStore.SelectedIndexChanged += delegate { if (!_loading) ReloadReportData(); };

            SetupActionButton(_btnRefresh, IconCatalog.Named("refresh"), s, (int)(116 * s));
            _btnRefresh.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(8 * s), (int)(3 * s));
            _btnRefresh.Click += delegate { ReloadAll(); };

            SetupActionButton(_btnExcel, IconCatalog.Named("excel"), s, (int)(110 * s));
            _btnExcel.Margin = new Padding(0, (int)(3 * s), (int)(8 * s), (int)(3 * s));
            _btnExcel.Click += delegate { ExportExcel(); };

            SetupActionButton(_btnPrint, IconCatalog.Named("print"), s, (int)(114 * s));
            _btnPrint.Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s));
            _btnPrint.Click += delegate { PrintList(); };

            _topBar.Controls.Add(MakeFlowLabel("Từ", s));
            _topBar.Controls.Add(_fromDate);
            _topBar.Controls.Add(MakeFlowLabel("Đến", s));
            _topBar.Controls.Add(_toDate);
            _topBar.Controls.Add(MakeFlowLabel("Cửa hàng", s));
            _topBar.Controls.Add(_storeFrame);
            _topBar.Controls.Add(_btnRefresh);
            _topBar.Controls.Add(_btnExcel);
            _topBar.Controls.Add(_btnPrint);
        }

        private void SetupActionButton(FlatButton btn, Image icon, float s, int minWidth)
        {
            btn.Font = _bodyFont;
            btn.Icon = icon;
            int iconW = icon != null ? (int)Math.Round((btn.IconSize + 6) * s) : 0;
            int w = Math.Max(minWidth + iconW, TextRenderer.MeasureText(btn.Text, _bodyFont).Width + iconW + (int)(26 * s));
            btn.Size = new Size(w, (int)(32 * s));
        }

        private Label MakeFlowLabel(string text, float s)
        {
            return new Label
            {
                Text = text,
                AutoSize = false,
                Size = new Size(TextRenderer.MeasureText(text, _bodyFont).Width + (int)(8 * s), (int)(34 * s)),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = _bodyFont,
                Margin = new Padding((int)(4 * s), (int)(2 * s), 0, (int)(2 * s))
            };
        }

        private void BuildBody(float s)
        {
            _gridTitle.Font = _headingFont;
            _gridTitle.Height = (int)(30 * s);
            _gridTitle.Padding = new Padding((int)(10 * s), 0, (int)(8 * s), 0);

            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.AutoGenerateColumns = false;
            _grid.Font = _bodyFont;
            _grid.ColumnHeadersDefaultCellStyle.Font = _headingFont;
            _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersHeight = (int)(36 * s);
            _grid.RowTemplate.Height = (int)(34 * s);
            PropertyInfo prop = typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
            if (prop != null)
                prop.SetValue(_grid, true, null);

            // Đúng 3 cột: Tên topping | Số phần | Số ly có topping (KHÔNG có cột tiền).
            var colName = new DataGridViewTextBoxColumn
            {
                Name = "colToppingName",
                HeaderText = "Tên topping",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                MinimumWidth = (int)(220 * s),
                ValueType = typeof(string),
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colName.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;

            var colPortions = new DataGridViewTextBoxColumn
            {
                Name = "colPortions",
                HeaderText = "Số phần",
                Width = (int)(130 * s),
                MinimumWidth = (int)(110 * s),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                ValueType = typeof(decimal),
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colPortions.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colPortions.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            colPortions.DefaultCellStyle.Format = "#,##0.##";
            colPortions.DefaultCellStyle.FormatProvider = ViCulture;

            var colCups = new DataGridViewTextBoxColumn
            {
                Name = "colCups",
                HeaderText = "Số ly có topping",
                Width = (int)(160 * s),
                MinimumWidth = (int)(140 * s),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                ValueType = typeof(decimal),
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colCups.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colCups.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            colCups.DefaultCellStyle.Format = "#,##0.##";
            colCups.DefaultCellStyle.FormatProvider = ViCulture;

            _grid.Columns.AddRange(new DataGridViewColumn[] { colName, colPortions, colCups });

            _emptyLabel.Font = _bodyFont;
            _emptyLabel.Height = (int)(32 * s);

            _footerPanel.Height = (int)(36 * s);
            _footerPanel.Padding = new Padding((int)(12 * s), 0, (int)(12 * s), 0);
            _lblSummary.Font = _headingFont;
            _footerPanel.Controls.Add(_lblSummary);
        }

        private void InitializeData(bool autoLoad)
        {
            _loading = true;
            try
            {
                DateTime dbToday = _service.GetServerDate();
                _fromDate.Value = dbToday;
                _toDate.Value = dbToday;
                LoadStores();
            }
            catch (DataAccessException ex)
            {
                if (!SuppressErrorPopup)
                    Msg.Error(this, "Không khởi tạo được dữ liệu báo cáo topping: " + UserError.Text(ex));
            }
            finally
            {
                _loading = false;
            }
            if (autoLoad)
                ReloadReportData();
        }

        public void ReloadAll()
        {
            if (!_canView)
                return;
            bool was = _loading;
            _loading = true;
            try
            {
                LoadStores();
            }
            catch (DataAccessException ex)
            {
                if (!SuppressErrorPopup)
                    Msg.Error(this, "Không làm mới được danh sách cửa hàng: " + UserError.Text(ex));
            }
            finally
            {
                _loading = was;
            }
            ReloadReportData();
        }

        private IList<LookupItem> LoadStoreFilterItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "Tất cả cửa hàng" } };
            foreach (StoreRecord st in _service.LoadAllowedStores(_session.UserId, _session.IsAdmin))
                items.Add(new LookupItem { Id = st.Id, Name = st.Name });
            return items;
        }

        private void LoadStores()
        {
            var keep = _cboStore.SelectedItem as LookupItem;
            string keepId = keep == null ? "" : (keep.Id ?? "");
            _cboStore.SetItems(LoadStoreFilterItems());

            int idx = 0;
            if (keepId.Length > 0)
            {
                for (int i = 1; i < _cboStore.Items.Count; i++)
                {
                    var item = _cboStore.Items[i] as LookupItem;
                    if (item != null && string.Equals(item.Id, keepId, StringComparison.Ordinal))
                    {
                        idx = i;
                        break;
                    }
                }
            }
            _cboStore.SelectedIndex = idx;
        }

        private BillReportScope BuildCurrentScope()
        {
            var selectedStore = _cboStore.SelectedItem as LookupItem;
            return new BillReportScope
            {
                FromDate = _fromDate.Value.Date,
                ToDate = _toDate.Value.Date,
                StoreId = selectedStore == null ? "" : (selectedStore.Id ?? ""),
                UserId = _session.UserId,
                IsAdmin = _session.IsAdmin
            };
        }

        public void ReloadReportData()
        {
            if (!_canView)
                return;
            try
            {
                BillReportScope scope = BuildCurrentScope();
                _rows = _service.LoadReport(scope);
                _summary = ToppingSalesService.Summarize(_rows);
                RenderGrid();
            }
            catch (DataAccessException ex)
            {
                _rows = new List<ToppingSalesRow>();
                _summary = new ToppingSalesSummary();
                RenderGrid();
                if (!SuppressErrorPopup)
                    Msg.Error(this, "Không đọc được dữ liệu báo cáo topping: " + UserError.Text(ex));
            }
        }

        private void RenderGrid()
        {
            _grid.Rows.Clear();
            for (int i = 0; i < _rows.Count; i++)
            {
                ToppingSalesRow r = _rows[i];
                int idx = _grid.Rows.Add(r.ToppingName ?? "", r.PortionCount, r.CupCount);
                _grid.Rows[idx].Tag = r;
            }
            _grid.ClearSelection();
            _emptyLabel.Visible = _rows.Count == 0;
            _lblSummary.Text = string.Format(
                ViCulture,
                "Số loại topping: {0}   |   Tổng số phần: {1:#,##0.##}   |   Tổng số ly có topping: {2:#,##0.##}",
                _summary.ToppingKindCount,
                _summary.TotalPortions,
                _summary.TotalCups);
        }

        internal bool ExportExcel()
        {
            return GridExcelExporter.Export(
                this,
                _grid,
                "ToppingDaBan",
                ExportOutputOverrideForTest,
                delegate (string msg) { LastInfoMessageForTest = msg; });
        }

        internal bool PrintList()
        {
            return _listPrint.Print(
                this,
                _btnPrint,
                _session.DatabasePath,
                _grid,
                ToppingSalesConstants.Title,
                null,
                PrintOutputHandlerForTest,
                PrintConfigOpenerForTest,
                PrintTemplateLoaderForTest,
                delegate (string msg) { LastInfoMessageForTest = msg; });
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F5)
            {
                ReloadAll();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (!IsDisposed)
                ApplyTheme(ThemeManager.Current);
        }

        private void ApplyTheme(ThemeTokens t)
        {
            if (t == null)
                return;
            ThemeApplier.Apply(this, t);
            BackColor = t.Background;
            _topBar.BackColor = t.Surface;
            _gridTitle.BackColor = t.Surface;
            _gridTitle.ForeColor = t.Primary;
            _footerPanel.BackColor = t.Surface;
            _lblSummary.ForeColor = t.Text;
            _emptyLabel.BackColor = t.Surface;
            _emptyLabel.ForeColor = t.TextMuted;
            foreach (FlatButton btn in new[] { _btnRefresh, _btnExcel, _btnPrint })
            {
                btn.SurfaceColor = t.Surface;
                btn.Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _bodyFont.Dispose();
                _headingFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
