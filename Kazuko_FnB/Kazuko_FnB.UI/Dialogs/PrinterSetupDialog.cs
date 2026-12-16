using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Tab mở mặc định của hộp thoại <see cref="PrinterSetupDialog"/>.</summary>
    internal enum PrinterSetupTab
    {
        InvoiceByArea = 0,
        KitchenStations = 1
    }

    /// <summary>
    /// Quản trị ▸ Cấu hình máy in (docs/specs/cau-hinh-may-in.md):
    /// gom cấu hình máy in hóa đơn theo khu vực (lưu cục bộ trên máy này) và trạm chế biến
    /// (lưu dùng chung trong &lt;CSDL&gt;_TRAM.FDB) vào một hộp thoại 2 tab, ghi ngay khi thao tác.
    /// </summary>
    internal sealed partial class PrinterSetupDialog : ThemedDialog, IScreenPreview
    {
        private readonly UserSession _session;
        private readonly IKitchenPrinterStore _store;
        private readonly List<AreaRow> _areas;
        private readonly ThemedTabControl _tabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly TabPage _tabArea = new TabPage("Hóa đơn khách — theo khu vực") { UseVisualStyleBackColor = false };
        private readonly TabPage _tabStations = new TabPage("Phiếu chế biến — theo trạm") { UseVisualStyleBackColor = false };
        private readonly FlatButton _btnClose;
        private readonly Font _bodyFont;
        private readonly Font _smallFont;

        internal ThemedTabControl TabsForTest { get { return _tabs; } }
        internal DataGridView AreaGridForTest { get { return _areaGrid; } }
        internal Label AreaHintForTest { get { return _lblAreaIntro; } }
        internal Panel AreaWarningPanelForTest { get { return _pnlAreaWarningOuter; } }
        internal FlatButton OpenConfigButtonForTest { get { return _btnOpenConfig; } }
        internal DataGridView StationsGridForTest { get { return _stationsGrid; } }
        internal FlatButton DeleteStationButtonForTest { get { return _btnStationDelete; } }
        internal FlatButton EditStationButtonForTest { get { return _btnStationEdit; } }
        internal FlatButton TestPrintStationButtonForTest { get { return _btnStationTest; } }
        internal FlatButton CloseButtonForTest { get { return _btnClose; } }

        public PrinterSetupDialog(UserSession session, IKitchenPrinterStore store, IList<AreaRow> areas = null)
            : this(session, PrinterSetupTab.InvoiceByArea, store, areas)
        {
        }

        public PrinterSetupDialog(
            UserSession session,
            PrinterSetupTab initialTab = PrinterSetupTab.InvoiceByArea,
            IKitchenPrinterStore store = null,
            IList<AreaRow> areas = null)
            : base("CẤU HÌNH MÁY IN", "Chọn máy in hóa đơn theo khu vực và máy in phiếu chế biến theo trạm", 720, 480)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            _session = session;
            _store = store ?? KitchenPrintCoordinator.CreateDefaultPrinterStore();
            _areas = areas != null
                ? new List<AreaRow>(areas)
                : (!string.IsNullOrWhiteSpace(session.DatabasePath)
                    ? new AreaRepository(session.DatabasePath).LoadAll()
                    : new List<AreaRow>());

            float s = Dpi;
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _smallFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize);

            _btnClose = AddButton("Đóng", null, delegate { Close(); });
            CancelButton = _btnClose;

            BuildAreaTab(s);
            BuildStationTab(s);

            _tabs.TabPages.Add(_tabArea);
            _tabs.TabPages.Add(_tabStations);
            Body.Controls.Add(_tabs);
            _tabs.BringToFront();

            SelectTab(initialTab);
            LoadAreaRows();
            ReloadStationsGrid(null);
            ApplyDialogTheme();
        }

        internal void SelectTab(PrinterSetupTab tab)
        {
            _tabs.SelectedTab = tab == PrinterSetupTab.KitchenStations ? _tabStations : _tabArea;
        }

        public void Preview(string option)
        {
            if (string.Equals(option, "stations", StringComparison.OrdinalIgnoreCase)
                || string.Equals(option, "tab=2", StringComparison.OrdinalIgnoreCase))
                SelectTab(PrinterSetupTab.KitchenStations);
            else if (string.Equals(option, "area", StringComparison.OrdinalIgnoreCase)
                || string.Equals(option, "tab=1", StringComparison.OrdinalIgnoreCase))
                SelectTab(PrinterSetupTab.InvoiceByArea);
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            ApplyAreaTabTheme(t);
            ApplyStationTabTheme(t);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bodyFont.Dispose();
                _smallFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
