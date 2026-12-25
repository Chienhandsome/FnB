using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp xác nhận in chế biến bản cảm ứng (dùng chung KitchenPrintCoordinator và KdsRules như desktop):
    /// hiển thị danh sách trạm chế biến (máy in/KDS, cảnh báo trạm thiếu máy in), danh sách món chưa in của trạm đang chọn,
    /// số món bỏ qua (không thuộc trạm), và hai nút to "In chế biến" / "Đóng". Không thanh cuộn Windows.
    /// </summary>
    internal sealed class TouchKitchenPrintDialog : BaseForm
    {
        private readonly TableService _service;
        private readonly UserSession _session;
        private readonly string _billId;
        private readonly IList<string> _installedPrintersOverride;
        private readonly string _defaultWindowsPrinterOverride;
        private readonly KitchenPrintCoordinator _coordinator = new KitchenPrintCoordinator();

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblSubtitle = new Label();
        private readonly TouchPagedGrid _stationGrid = new TouchPagedGrid(2, 2, -0.5f);
        private readonly Label _lblStationInfo = new Label();
        private readonly TouchPagedGrid _itemGrid = new TouchPagedGrid(1, 6, -0.5f);
        private readonly Label _lblSkipped = new Label { Visible = false };
        private readonly TouchButton _btnPrint = new TouchButton { Text = "In chế biến" };
        private readonly TouchButton _btnClose = new TouchButton { Text = "Đóng" };

        private readonly Font _titleFont;
        private readonly Font _subFont;
        private readonly Font _infoFont;
        private readonly Font _btnFont;

        private KitchenPrintPlan _currentPlan;
        private CupLabelPlan _currentLabelPlan;
        private int _selectedBatchIndex;

        internal static bool? MilkTeaLabelsUiOverrideForTest { get; set; }
        private static bool IsMilkTeaLabelsUiEnabled
        {
            get { return MilkTeaLabelsUiOverrideForTest ?? MilkTeaService.IsMilkTeaEdition; }
        }

        public bool PrintedSuccessfully { get; private set; }
        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal IPrintOutputHandler PrintOutputHandlerForTest { get; set; }
        internal Func<PrintTemplateRecord> TemplateOverrideForTest { get; set; }
        internal TouchButton PrintButtonForTest { get { return _btnPrint; } }
        internal TouchButton CloseButtonForTest { get { return _btnClose; } }
        internal TouchPagedGrid StationGridForTest { get { return _stationGrid; } }
        internal TouchPagedGrid ItemGridForTest { get { return _itemGrid; } }
        internal Label StationInfoLabelForTest { get { return _lblStationInfo; } }
        internal KitchenPrintPlan CurrentPlanForTest { get { return _currentPlan; } }

        public TouchKitchenPrintDialog(
            TableService service,
            UserSession session,
            string billId,
            IList<string> installedPrinters = null,
            bool suppressPopup = false,
            string defaultWindowsPrinter = null)
        {
            if (service == null) throw new ArgumentNullException("service");
            if (session == null) throw new ArgumentNullException("session");
            _service = service;
            _session = session;
            _billId = billId;
            _installedPrintersOverride = installedPrinters;
            _defaultWindowsPrinterOverride = defaultWindowsPrinter;
            SuppressPopup = suppressPopup;

            Text = "IN CHẾ BIẾN";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.DialogBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(780 * s), (int)(540 * s));

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _subFont = TouchPalette.CreateBodyFont(0.5f, FontStyle.Regular);
            _infoFont = TouchPalette.CreateHeadingFont(0f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);

            BuildControls();
            ReloadPlan(false);
        }

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.Text = "IN CHẾ BIẾN";
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;

            _lblSubtitle.Text = "Kiểm tra các món chưa gửi theo từng trạm chế biến";
            _lblSubtitle.Font = _subFont;
            _lblSubtitle.ForeColor = TouchPalette.TextLight;
            _lblSubtitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblSubtitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblSubtitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);
            _header.Controls.Add(_lblSubtitle);

            _stationGrid.SurfaceBackColor = TouchPalette.DialogBackground;
            _stationGrid.CellGap = 5;
            _stationGrid.EmptyText = ServicePrintConstants.KitchenNoItemToPrint;
            _stationGrid.TileTapped += delegate (object sender, TouchTileTapEventArgs e)
            {
                _selectedBatchIndex = e.Index;
                RenderStations();
                RenderSelectedBatchItems();
            };

            _lblStationInfo.Font = _infoFont;
            _lblStationInfo.ForeColor = TouchPalette.TextDark;
            _lblStationInfo.BackColor = TouchPalette.DialogBackground;
            _lblStationInfo.TextAlign = ContentAlignment.MiddleLeft;
            _lblStationInfo.AutoEllipsis = true;

            _itemGrid.SurfaceBackColor = TouchPalette.BillSurface;
            _itemGrid.CellGap = 1;
            _itemGrid.EmptyText = "Không có món chưa in.";

            _lblSkipped.Font = _subFont;
            _lblSkipped.ForeColor = TouchPalette.TextMuted;
            _lblSkipped.BackColor = TouchPalette.DialogBackground;
            _lblSkipped.TextAlign = ContentAlignment.MiddleLeft;
            _lblSkipped.AutoEllipsis = true;

            _btnPrint.Font = _btnFont;
            _btnPrint.FillColor = TouchPalette.OrderKitchenBack;
            _btnPrint.ForeColor = TouchPalette.TextLight;
            _btnPrint.Click += delegate { ExecutePrint(); };

            _btnClose.Font = _btnFont;
            _btnClose.FillColor = TouchPalette.NeutralButtonBack;
            _btnClose.ForeColor = TouchPalette.TextLight;
            _btnClose.Click += delegate { DialogResult = PrintedSuccessfully ? DialogResult.OK : DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _header, _stationGrid, _lblStationInfo, _itemGrid, _lblSkipped, _btnPrint, _btnClose
            });
        }

        public void ReloadPlan(bool quiet)
        {
            IList<string> installed = _installedPrintersOverride ?? KitchenPrintCoordinator.LoadInstalledPrinters();
            string defaultPrinter = _defaultWindowsPrinterOverride != null
                ? _defaultWindowsPrinterOverride
                : KitchenPrintCoordinator.GetDefaultWindowsPrinter();
            _currentPlan = _service.BuildKitchenPrintPlan(_billId, installed, defaultPrinter);
            _selectedBatchIndex = 0;

            if (!_currentPlan.Ok || _currentPlan.Batches == null || _currentPlan.Batches.Count == 0)
            {
                string msg = !string.IsNullOrEmpty(_currentPlan.ErrorMessage)
                    ? _currentPlan.ErrorMessage
                    : ServicePrintConstants.KitchenNoItemToPrint;
                _stationGrid.EmptyText = msg;
                _stationGrid.SetItems(new List<TouchGridTile>(), true);
                _itemGrid.SetItems(new List<TouchGridTile>(), true);
                _lblStationInfo.Text = msg;
                _lblStationInfo.ForeColor = TouchPalette.TextMuted;
                _lblSkipped.Visible = false;
                _btnPrint.Enabled = false;
                if (!quiet)
                {
                    if (_currentPlan.NoStationItems)
                    {
                        LastWarningForTest = msg;
                        KitchenNoStationAlert.Show(this, _session, msg, true, SuppressPopup);
                    }
                    else
                    {
                        Warn(msg);
                    }
                }
                return;
            }

            _lblSubtitle.Text = "Bàn " + (_currentPlan.TableName ?? "") + "  •  Phiếu " + (_currentPlan.BillName ?? "");
            _lblSkipped.Visible = _currentPlan.SkippedItemCount > 0;
            _lblSkipped.Text = _currentPlan.SkippedItemCount > 0
                ? _currentPlan.SkippedItemCount + " món không thuộc trạm nào, không in"
                : "";

            _currentLabelPlan = BuildLabelPlanOnce();
            bool anySendable = false;
            for (int i = 0; i < _currentPlan.Batches.Count; i++)
            {
                KitchenPrintBatch b = _currentPlan.Batches[i];
                if (b == null)
                    continue;
                CupLabelBatchPlan bp = FindLabelBatch(b);
                bool hasLabels = bp != null && bp.Setting != null && bp.Setting.UsesLabel && bp.Labels.Count > 0;
                if (!b.PrinterMissing || KdsRules.UsesScreen(b.DisplayMode) || hasLabels)
                {
                    anySendable = true;
                    break;
                }
            }
            _btnPrint.Enabled = anySendable;

            RenderStations();
            RenderSelectedBatchItems();
        }

        private CupLabelPlan BuildLabelPlanOnce()
        {
            if (!IsMilkTeaLabelsUiEnabled || _currentPlan == null || !_currentPlan.Ok
                || _session == null || string.IsNullOrWhiteSpace(_session.DatabasePath))
                return null;

            Dictionary<string, StationLabelSetting> settings = new MilkTeaLabelSettingService(_session.DatabasePath, true).LoadAll();
            bool anyUsesLabel = false;
            foreach (StationLabelSetting st in settings.Values)
            {
                if (st != null && st.UsesLabel)
                {
                    anyUsesLabel = true;
                    break;
                }
            }
            if (!anyUsesLabel)
                return null;

            MilkTeaCatalogSnapshot catalog = new MilkTeaService(_session.DatabasePath, true).LoadCatalog(forSale: false);
            return CupLabelBuilder.Build(_currentPlan, catalog, settings, ServerClock.Now);
        }

        private CupLabelBatchPlan FindLabelBatch(KitchenPrintBatch batch)
        {
            if (_currentLabelPlan == null || batch == null || string.IsNullOrWhiteSpace(batch.StationId))
                return null;
            CupLabelBatchPlan found;
            return _currentLabelPlan.ByStationId.TryGetValue(batch.StationId.Trim(), out found) ? found : null;
        }

        private bool IsAllItemsLabelOnly(KitchenPrintBatch batch, out string labelPrinterName)
        {
            labelPrinterName = "";
            CupLabelBatchPlan bp = FindLabelBatch(batch);
            if (bp == null || bp.Setting == null || !bp.Setting.UsesLabel)
                return false;
            if (bp.Labels.Count == 0 || bp.PaperItems.Count > 0)
                return false;
            labelPrinterName = string.IsNullOrWhiteSpace(bp.Setting.LabelPrinterName)
                ? "(chưa chọn)"
                : bp.Setting.LabelPrinterName.Trim();
            return true;
        }

        private void RenderStations()
        {
            var tiles = new List<TouchGridTile>();
            if (_currentPlan != null && _currentPlan.Batches != null)
            {
                for (int i = 0; i < _currentPlan.Batches.Count; i++)
                {
                    KitchenPrintBatch b = _currentPlan.Batches[i];
                    string labelPrinter;
                    bool allLabelOnly = IsAllItemsLabelOnly(b, out labelPrinter);
                    bool warn = !allLabelOnly && b.PrinterMissing && KdsRules.UsesPaper(b.DisplayMode);
                    string target = KdsRules.SendTargetLabel(b.DisplayMode);
                    string status = allLabelOnly
                        ? ("Sẵn sàng • Ra tem: " + labelPrinter)
                        : (warn ? "Thiếu máy in" : (target + " • " + b.Items.Count + " món"));
                    tiles.Add(new TouchGridTile
                    {
                        Tag = b,
                        Title = b.Caption ?? "",
                        Subtitle = status,
                        BackColor = warn ? TouchPalette.StationWarnBack : TouchPalette.StationReadyBack,
                        ForeColor = warn ? TouchPalette.StationWarnFore : TouchPalette.TextDark,
                        IsSelected = i == _selectedBatchIndex
                    });
                }
            }
            _stationGrid.SetItems(tiles, false);
        }

        private void RenderSelectedBatchItems()
        {
            if (_currentPlan == null || _currentPlan.Batches == null || _currentPlan.Batches.Count == 0)
            {
                _itemGrid.SetItems(new List<TouchGridTile>(), true);
                return;
            }
            if (_selectedBatchIndex < 0 || _selectedBatchIndex >= _currentPlan.Batches.Count)
                _selectedBatchIndex = 0;

            KitchenPrintBatch batch = _currentPlan.Batches[_selectedBatchIndex];
            bool usesPaper = KdsRules.UsesPaper(batch.DisplayMode);
            bool usesScreen = KdsRules.UsesScreen(batch.DisplayMode);
            string printerName = string.IsNullOrWhiteSpace(batch.PrinterName) ? "(chưa chọn)" : batch.PrinterName;
            string labelPrinter;

            if (IsAllItemsLabelOnly(batch, out labelPrinter))
            {
                _lblStationInfo.Text = "Ra tem: " + labelPrinter + (usesScreen ? "  •  + Màn hình bếp" : "");
                _lblStationInfo.ForeColor = TouchPalette.PrimaryButtonBack;
            }
            else if (!usesPaper && usesScreen)
            {
                _lblStationInfo.Text = "Gửi tới: Màn hình bếp (KDS)";
                _lblStationInfo.ForeColor = TouchPalette.PrimaryButtonBack;
            }
            else if (batch.PrinterMissing)
            {
                _lblStationInfo.Text = (batch.ErrorMessage ?? ("Thiếu máy in: " + printerName))
                    + (usesScreen ? "  •  Vẫn gửi lên màn hình" : "");
                _lblStationInfo.ForeColor = TouchPalette.StationWarnFore;
            }
            else
            {
                _lblStationInfo.Text = "Máy in: " + printerName + "  •  " + batch.Copies + " liên"
                    + (usesScreen ? "  •  + Màn hình bếp" : "");
                _lblStationInfo.ForeColor = TouchPalette.PrimaryButtonBack;
            }

            bool showPrice = SystemConfig.InDonGiaTrenMauInBep;
            var tiles = new List<TouchGridTile>(batch.Items.Count);
            for (int i = 0; i < batch.Items.Count; i++)
            {
                KitchenPendingItem it = batch.Items[i];
                tiles.Add(new TouchGridTile
                {
                    Tag = it,
                    IsLineRow = true,
                    LeftColText = NumberInput.FormatForDisplay(it.Quantity, 2, true),
                    Title = it.ItemName ?? "",
                    Subtitle = it.Note ?? "",
                    RightTopText = showPrice ? NumberInput.FormatForDisplay(it.UnitPrice, 0, true) : (it.UnitName ?? ""),
                    ForeColor = TouchPalette.TextDark
                });
            }
            _itemGrid.SetItems(tiles, true);
        }

        private void ExecutePrint()
        {
            if (_currentPlan == null || !_currentPlan.Ok || _currentPlan.Batches == null || _currentPlan.Batches.Count == 0)
            {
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
                false,
                PrintOutputHandlerForTest,
                TemplateOverrideForTest,
                delegate (string msg) { LastWarningForTest = msg; });

            if (_coordinator.LastPrintedBatchCount > 0)
                PrintedSuccessfully = true;

            if (allOk)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
            else if (_coordinator.LastPrintedBatchCount > 0)
            {
                ReloadPlan(true);
            }
        }

        private void Warn(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = PrintedSuccessfully ? DialogResult.OK : DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 300 || h < 240)
                return;

            int pad = (int)(12 * s);
            int gap = (int)(8 * s);
            int headerH = (int)(58 * s);
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, (int)(6 * s), w - pad * 2, (int)(26 * s));
            _lblSubtitle.SetBounds(pad, (int)(32 * s), w - pad * 2, (int)(22 * s));

            int cw = w - pad * 2;
            int y = headerH + pad;
            int stationH = (int)(124 * s);
            _stationGrid.SetBounds(pad, y, cw, stationH);
            y += stationH + gap;

            int infoH = (int)(26 * s);
            _lblStationInfo.SetBounds(pad, y, cw, infoH);
            y += infoH + (int)(4 * s);

            int bottomH = (int)(52 * s);
            int skipH = _lblSkipped.Visible ? (int)(24 * s) : 0;
            int itemH = Math.Max(100, h - y - bottomH - skipH - pad * 2 - (skipH > 0 ? gap : 0));
            _itemGrid.SetBounds(pad, y, cw, itemH);

            if (skipH > 0)
                _lblSkipped.SetBounds(pad, y + itemH + (int)(4 * s), cw, skipH);

            int by = h - pad - bottomH;
            int bw = (cw - gap) / 2;
            _btnPrint.SetBounds(pad, by, bw, bottomH);
            _btnClose.SetBounds(pad + bw + gap, by, cw - bw - gap, bottomH);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.DialogHeaderBackground, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _subFont.Dispose();
                _infoFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
