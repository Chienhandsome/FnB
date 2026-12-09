using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại "IN CHẾ BIẾN" theo Trạm chế biến (docs/specs/tram-che-bien/giao-dien.md §3):
    /// - Trên: danh sách phiếu sẽ in (mỗi dòng một trạm: tên trạm, máy in, số liên, số món, trạng thái); trạm thiếu máy in tô màu cảnh báo.
    /// - Giữa: tab chi tiết các món của từng trạm.
    /// - Dưới: dòng chữ mờ "N món không thuộc trạm nào, không in." nếu có món bị bỏ qua.
    /// Không còn chế độ thiết lập máy in theo loại đồ; chưa có món thuộc trạm thì hiện hướng dẫn vào Quản trị ▸ Cấu hình máy in.
    /// </summary>
    internal sealed class KitchenPrintDialog : ThemedDialog
    {
        private readonly TableService _service;
        private readonly UserSession _session;
        private readonly string _billId;
        private readonly IList<string> _installedPrintersOverride;
        private readonly KitchenPrintCoordinator _coordinator = new KitchenPrintCoordinator();

        private readonly DataGridView _stationGrid = new DataGridView { Dock = DockStyle.Top };
        private readonly ThemedTabControl _tabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly Label _lblEmpty = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Visible = false };
        private readonly Label _lblSkipped = new Label { Dock = DockStyle.Bottom, AutoSize = false, Tag = "muted", Visible = false };

        private readonly FlatButton _btnPrint;
        private readonly FlatButton _btnClose;

        private readonly Font _bodyFont;
        private readonly Font _boldFont;
        private KitchenPrintPlan _currentPlan;
        private bool _syncingSelection;

        public bool PrintedSuccessfully { get; private set; }
        public bool NoItemsToPrint { get; private set; }

        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal IPrintOutputHandler PrintOutputHandlerForTest { get; set; }
        internal Func<PrintTemplateRecord> TemplateOverrideForTest { get; set; }
        internal FlatButton PrintButtonForTest { get { return _btnPrint; } }
        internal DataGridView StationGridForTest { get { return _stationGrid; } }
        internal ThemedTabControl TabsForTest { get { return _tabs; } }
        internal Label SkippedLabelForTest { get { return _lblSkipped; } }
        internal Label EmptyLabelForTest { get { return _lblEmpty; } }
        internal KitchenPrintPlan CurrentPlanForTest { get { return _currentPlan; } }

        public KitchenPrintDialog(
            TableService service,
            UserSession session,
            string billId,
            IList<string> installedPrinters = null,
            bool suppressPopup = false)
            : base("IN CHẾ BIẾN", "Kiểm tra danh sách phiếu sẽ in theo từng trạm chế biến", 660, 500)
        {
            if (service == null) throw new ArgumentNullException("service");
            if (session == null) throw new ArgumentNullException("session");
            _service = service;
            _session = session;
            _billId = billId;
            _installedPrintersOverride = installedPrinters;
            SuppressPopup = suppressPopup;

            float s = Dpi;
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _boldFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);

            int btnH = Math.Max((int)(44 * s), 44);
            _btnClose = AddButton("Đóng", null, delegate { DialogResult = PrintedSuccessfully ? DialogResult.OK : DialogResult.Cancel; Close(); });
            _btnPrint = AddButton("In chế biến", "primary", delegate { ExecutePrint(false); });
            _btnClose.Height = btnH;
            _btnPrint.Height = btnH;
            CompactFooter();
            CancelButton = _btnClose;
            AcceptButton = _btnPrint;

            BuildBody(s);
            ApplyDialogTheme();
            ReloadPlan(false);
        }

        private void BuildBody(float s)
        {
            BuildStationGrid(s);

            _lblSkipped.Height = (int)(26 * s);
            _lblSkipped.Font = _bodyFont;
            _lblSkipped.TextAlign = ContentAlignment.MiddleLeft;
            _lblSkipped.UseMnemonic = false;

            _lblEmpty.Font = _bodyFont;
            _lblEmpty.UseMnemonic = false;

            _tabs.SelectedIndexChanged += delegate
            {
                if (_syncingSelection)
                    return;
                int idx = _tabs.SelectedIndex;
                if (idx >= 0 && idx < _stationGrid.Rows.Count)
                {
                    _syncingSelection = true;
                    try
                    {
                        _stationGrid.ClearSelection();
                        _stationGrid.Rows[idx].Selected = true;
                        _stationGrid.CurrentCell = _stationGrid.Rows[idx].Cells[0];
                    }
                    finally { _syncingSelection = false; }
                }
            };

            Body.Controls.Add(_lblSkipped);
            Body.Controls.Add(_stationGrid);
            Body.Controls.Add(_lblEmpty);
            Body.Controls.Add(_tabs);
            _tabs.BringToFront();
            FitBody(640, 380);
        }

        private void BuildStationGrid(float s)
        {
            _stationGrid.Height = (int)(120 * s);
            _stationGrid.ReadOnly = true;
            _stationGrid.AllowUserToAddRows = false;
            _stationGrid.AllowUserToDeleteRows = false;
            _stationGrid.AllowUserToResizeRows = false;
            _stationGrid.MultiSelect = false;
            _stationGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _stationGrid.RowHeadersVisible = false;
            _stationGrid.AutoGenerateColumns = false;
            _stationGrid.Font = _bodyFont;
            _stationGrid.RowTemplate.Height = Math.Max((int)(30 * s), 28);
            _stationGrid.ColumnHeadersHeight = (int)(28 * s);
            _stationGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _stationGrid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            _stationGrid.SelectionChanged += delegate
            {
                if (_syncingSelection || _stationGrid.CurrentRow == null)
                    return;
                int idx = _stationGrid.CurrentRow.Index;
                if (idx >= 0 && idx < _tabs.TabPages.Count)
                {
                    _syncingSelection = true;
                    try { _tabs.SelectedIndex = idx; }
                    finally { _syncingSelection = false; }
                }
            };

            _stationGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colStation",
                HeaderText = "Trạm chế biến",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            _stationGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colPrinter",
                HeaderText = "Máy in",
                Width = (int)(175 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            var colCopies = new DataGridViewTextBoxColumn
            {
                Name = "colCopies",
                HeaderText = "Liên",
                Width = (int)(50 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colCopies.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _stationGrid.Columns.Add(colCopies);

            var colItems = new DataGridViewTextBoxColumn
            {
                Name = "colItems",
                HeaderText = "Số món",
                Width = (int)(66 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colItems.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _stationGrid.Columns.Add(colItems);

            _stationGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colStatus",
                HeaderText = "Trạng thái",
                Width = (int)(126 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }

        public void ReloadPlan(bool autoPrint)
        {
            IList<string> installed = _installedPrintersOverride ?? KitchenPrintCoordinator.LoadInstalledPrinters();
            _currentPlan = _service.BuildKitchenPrintPlan(_billId, installed);
            NoItemsToPrint = _currentPlan.NoItemsToPrint;

            if (!_currentPlan.Ok)
            {
                _stationGrid.Rows.Clear();
                _stationGrid.Visible = false;
                _tabs.TabPages.Clear();
                _tabs.Visible = false;
                _lblSkipped.Visible = false;
                _lblEmpty.Text = !string.IsNullOrEmpty(_currentPlan.ErrorMessage)
                    ? _currentPlan.ErrorMessage
                    : ServicePrintConstants.KitchenNoItemToPrint;
                _lblEmpty.Visible = true;
                _lblEmpty.BringToFront();
                _btnPrint.Enabled = false;
                if (!autoPrint && !string.IsNullOrEmpty(_currentPlan.ErrorMessage))
                    Warn(_currentPlan.ErrorMessage);
                return;
            }

            _lblEmpty.Visible = false;
            _stationGrid.Visible = true;
            _tabs.Visible = true;
            _tabs.BringToFront();

            RenderBatches(_currentPlan.Batches);

            if (_currentPlan.SkippedItemCount > 0)
            {
                _lblSkipped.Text = _currentPlan.SkippedItemCount + " món không thuộc trạm nào, không in";
                _lblSkipped.Visible = true;
            }
            else
            {
                _lblSkipped.Text = "";
                _lblSkipped.Visible = false;
            }

            bool hasPrintable = false;
            for (int i = 0; i < _currentPlan.Batches.Count; i++)
            {
                if (!_currentPlan.Batches[i].PrinterMissing)
                {
                    hasPrintable = true;
                    break;
                }
            }
            _btnPrint.Enabled = hasPrintable;
        }

        private void RenderBatches(List<KitchenPrintBatch> batches)
        {
            _syncingSelection = true;
            try
            {
                _stationGrid.Rows.Clear();
                _tabs.TabPages.Clear();
                float s = Dpi;
                bool showPrice = SystemConfig.InDonGiaTrenMauInBep;
                ThemeTokens t = ThemeManager.Current;

                for (int i = 0; i < batches.Count; i++)
                {
                    KitchenPrintBatch batch = batches[i];
                    string printerText = string.IsNullOrWhiteSpace(batch.PrinterName) ? "(chưa chọn)" : batch.PrinterName;
                    string statusText = batch.PrinterMissing ? "Thiếu máy in" : "Sẵn sàng";
                    int rowIdx = _stationGrid.Rows.Add(
                        batch.Caption,
                        printerText,
                        batch.Copies.ToString(),
                        batch.Items.Count.ToString(),
                        statusText);
                    _stationGrid.Rows[rowIdx].Tag = batch;
                    StyleStationRow(_stationGrid.Rows[rowIdx], batch, t);

                    var page = new TabPage(batch.Caption)
                    {
                        BackColor = t.Background,
                        Padding = new Padding((int)(6 * s))
                    };
                    var lblPrinter = new Label
                    {
                        Dock = DockStyle.Top,
                        Height = (int)(26 * s),
                        Font = _boldFont,
                        ForeColor = batch.PrinterMissing ? t.Danger : t.Primary,
                        Text = batch.PrinterMissing
                            ? (batch.ErrorMessage ?? ("Thiếu máy in: " + printerText))
                            : ("Máy in: " + printerText + "  •  " + batch.Copies + " liên"),
                        TextAlign = ContentAlignment.MiddleLeft,
                        UseMnemonic = false
                    };

                    var grid = CreateItemsGrid(s, showPrice, batch.Items, t);
                    page.Controls.Add(lblPrinter);
                    page.Controls.Add(grid);
                    grid.BringToFront();
                    _tabs.TabPages.Add(page);
                }

                if (_stationGrid.Rows.Count > 0)
                {
                    _stationGrid.ClearSelection();
                    _stationGrid.Rows[0].Selected = true;
                    _stationGrid.CurrentCell = _stationGrid.Rows[0].Cells[0];
                }
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        private DataGridView CreateItemsGrid(float s, bool showPrice, List<KitchenPendingItem> items, ThemeTokens t)
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                AutoGenerateColumns = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Font = _bodyFont,
                ColumnHeadersHeight = (int)(30 * s)
            };
            grid.RowTemplate.Height = Math.Max((int)(32 * s), 30);
            grid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colName",
                HeaderText = "Mặt hàng",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colUnit",
                HeaderText = "ĐVT",
                Width = (int)(70 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            var colQty = new DataGridViewTextBoxColumn
            {
                Name = "colQty",
                HeaderText = "SL",
                Width = (int)(66 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns.Add(colQty);
            if (showPrice)
            {
                var colPrice = new DataGridViewTextBoxColumn
                {
                    Name = "colPrice",
                    HeaderText = "Đơn giá",
                    Width = (int)(92 * s),
                    SortMode = DataGridViewColumnSortMode.NotSortable
                };
                colPrice.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                grid.Columns.Add(colPrice);
            }
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colNote",
                HeaderText = "Ghi chú",
                Width = (int)(150 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });

            for (int r = 0; r < items.Count; r++)
            {
                KitchenPendingItem it = items[r];
                string qtyTxt = NumberInput.FormatForDisplay(it.Quantity, 2, true);
                if (showPrice)
                    grid.Rows.Add(it.ItemName, it.UnitName, qtyTxt, NumberInput.FormatForDisplay(it.UnitPrice, 0, true), it.Note);
                else
                    grid.Rows.Add(it.ItemName, it.UnitName, qtyTxt, it.Note);
            }

            ThemeApplier.Apply(grid, t);
            return grid;
        }

        private static void StyleStationRow(DataGridViewRow row, KitchenPrintBatch batch, ThemeTokens t)
        {
            if (batch != null && batch.PrinterMissing)
            {
                Color warnBg = Draw.Mix(t.Surface, t.Danger, 0.14f);
                Color warnSelBg = Draw.Mix(t.Surface, t.Danger, 0.24f);
                row.DefaultCellStyle.ForeColor = t.Danger;
                row.DefaultCellStyle.BackColor = warnBg;
                row.DefaultCellStyle.SelectionForeColor = t.Danger;
                row.DefaultCellStyle.SelectionBackColor = warnSelBg;
            }
            else
            {
                row.DefaultCellStyle.ForeColor = t.Text;
                row.DefaultCellStyle.BackColor = t.Surface;
            }
        }

        private void ExecutePrint(bool autoPrint)
        {
            if (_currentPlan == null || !_currentPlan.Ok || _currentPlan.Batches == null || _currentPlan.Batches.Count == 0)
            {
                if (!autoPrint)
                    Warn(_currentPlan != null && !string.IsNullOrEmpty(_currentPlan.ErrorMessage)
                        ? _currentPlan.ErrorMessage
                        : ServicePrintConstants.KitchenNoRemainingItem);
                return;
            }

            bool allOk = _coordinator.ExecuteBatches(
                this,
                _btnPrint,
                _service,
                _session.DatabasePath,
                _session,
                _currentPlan,
                autoPrint,
                PrintOutputHandlerForTest,
                TemplateOverrideForTest,
                delegate (string msg) { LastWarningForTest = msg; });

            if (_coordinator.LastPrintedBatchCount > 0)
                PrintedSuccessfully = true;

            if (allOk)
            {
                if (!autoPrint)
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
            }
            else if (_coordinator.LastPrintedBatchCount > 0)
            {
                // Một số trạm in thành công, trạm lỗi chưa ghi TINCHEBIEN → nạp lại để giữ lại đúng phần lỗi.
                ReloadPlan(true);
            }
        }

        private void Warn(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            _lblSkipped.ForeColor = t.TextMuted;
            _lblEmpty.ForeColor = t.TextMuted;
            ThemeApplier.Apply(_stationGrid, t);
            for (int i = 0; i < _stationGrid.Rows.Count; i++)
                StyleStationRow(_stationGrid.Rows[i], _stationGrid.Rows[i].Tag as KitchenPrintBatch, t);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bodyFont.Dispose();
                _boldFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
