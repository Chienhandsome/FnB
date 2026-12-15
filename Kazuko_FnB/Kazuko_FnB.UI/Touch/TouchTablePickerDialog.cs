using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Màn chọn bàn cảm ứng cho Chuyển bàn / Gộp bàn (G9, đúng bố cục và màu gốc goc-chon-ban.jpg):
    /// nền tím, lưới bàn 3x5 bên trái, cột phải gồm lưới khu vực 1x5 và hai nút "LÀM MỚI", "HỦY BỎ".
    /// Dùng chung luật kiểm bàn đích ở TableTransferRules.ValidateTargetTable.
    /// Hỗ trợ IScreenPreview cho id "cam-ung-chon-ban" và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchTablePickerDialog : BaseForm, IScreenPreview
    {
        public const int DefaultAreaColumns = 1;
        public const int DefaultAreaRows = 5;
        public const int DefaultTableColumns = 3;
        public const int DefaultTableRows = 5;

        internal static Func<TableTransferMode, string, ServiceTableInfo> PromptOverrideForTest { get; set; }

        private readonly TableService _service;
        private readonly TableTransferMode _mode;
        private readonly string _sourceTableId;
        private readonly bool _built;

        private readonly TouchPagedGrid _tableGrid = new TouchPagedGrid(DefaultTableColumns, DefaultTableRows, 1f);
        private readonly Panel _rightPanel = new Panel();
        private readonly TouchPagedGrid _areaGrid = new TouchPagedGrid(DefaultAreaColumns, DefaultAreaRows, -1f);
        private readonly TouchButton _btnRefresh = new TouchButton { Text = "LÀM MỚI" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };
        private readonly Font _btnFont;

        private readonly List<ServiceAreaInfo> _areas = new List<ServiceAreaInfo>();
        private readonly List<ServiceTableInfo> _allTables = new List<ServiceTableInfo>();
        private readonly List<ServiceTableInfo> _visibleTables = new List<ServiceTableInfo>();
        private string _selectedAreaId;

        public ServiceTableInfo SelectedTargetTable { get; private set; }
        public bool Accepted { get; private set; }

        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal TouchPagedGrid TableGridForTest { get { return _tableGrid; } }
        internal TouchPagedGrid AreaGridForTest { get { return _areaGrid; } }
        internal TouchButton RefreshButtonForTest { get { return _btnRefresh; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal string SelectedAreaIdForTest { get { return _selectedAreaId; } }

        public TouchTablePickerDialog(
            TableService service,
            TableTransferMode mode,
            string sourceTableId,
            string sourceTableName)
        {
            if (service == null)
                throw new ArgumentNullException("service");
            _service = service;
            _mode = mode;
            _sourceTableId = sourceTableId ?? "";

            Text = mode == TableTransferMode.SplitTable
                ? "TÁCH BÀN - " + (sourceTableName ?? "")
                : mode == TableTransferMode.MergeTable
                ? "GỘP BÀN - " + (sourceTableName ?? "")
                : (mode == TableTransferMode.TransferItem
                    ? "CHUYỂN HÓA ĐƠN - " + (sourceTableName ?? "")
                    : "CHUYỂN BÀN - " + (sourceTableName ?? ""));
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.PickTableBackground;

            _btnFont = TouchPalette.CreateHeadingFont(-1f, FontStyle.Bold);

            BuildControls();
            _built = true;
            ReloadData();
            PerformLayout();
        }

        public static ServiceTableInfo Ask(
            IWin32Window owner,
            TableService service,
            TableTransferMode mode,
            string sourceTableId,
            string sourceTableName,
            bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(mode, sourceTableId);
            if (suppressPopup)
                return null;
            using (var dlg = new TouchTablePickerDialog(service, mode, sourceTableId, sourceTableName))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.SelectedTargetTable : null;
            }
        }

        public static TouchTablePickerDialog CreateForPreview(UserSession session)
        {
            var svc = new TableService(session);
            var form = new TouchTablePickerDialog(svc, TableTransferMode.MoveTable, "", "");
            form.SuppressPopup = true;
            form.WindowState = FormWindowState.Normal;
            form.Size = new Size(1366, 768);
            return form;
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
            }
        }

        private void BuildControls()
        {
            _tableGrid.SurfaceBackColor = TouchPalette.PickTableBackground;
            _tableGrid.EmptyText = "Khu vực này chưa có bàn.";
            _tableGrid.TileTapped += OnTableTileTapped;

            _rightPanel.BackColor = TouchPalette.PickTableBackground;

            _areaGrid.SurfaceBackColor = TouchPalette.PickTableBackground;
            _areaGrid.EmptyText = "Chưa có khu vực";
            _areaGrid.TileTapped += OnAreaTileTapped;

            SetupButton(_btnRefresh, TouchPalette.PickRefreshBack);
            _btnRefresh.Icon = IconCatalog.Named("refresh");
            _btnRefresh.Click += delegate { ReloadData(); };

            SetupButton(_btnCancel, TouchPalette.PickCancelBack);
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            _rightPanel.Controls.AddRange(new Control[] { _areaGrid, _btnRefresh, _btnCancel });
            Controls.Add(_tableGrid);
            Controls.Add(_rightPanel);
        }

        private void SetupButton(TouchButton btn, Color fill)
        {
            btn.Font = _btnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
            btn.MultiLine = true;
        }

        public void ReloadData()
        {
            _areas.Clear();
            List<ServiceAreaInfo> loadedAreas = _service.LoadAreas();
            if (loadedAreas != null)
                _areas.AddRange(loadedAreas);

            _allTables.Clear();
            List<ServiceTableInfo> loadedTables = _service.LoadTables();
            if (loadedTables != null)
                _allTables.AddRange(loadedTables);

            if (string.IsNullOrEmpty(_selectedAreaId)
                || !_areas.Exists(a => string.Equals(a.Id, _selectedAreaId, StringComparison.Ordinal)))
            {
                ServiceTableInfo src = _allTables.Find(t => string.Equals(t.Id, _sourceTableId, StringComparison.Ordinal));
                if (src != null && !string.IsNullOrEmpty(src.AreaId)
                    && _areas.Exists(a => string.Equals(a.Id, src.AreaId, StringComparison.Ordinal)))
                    _selectedAreaId = src.AreaId;
                else
                    _selectedAreaId = _areas.Count > 0 ? _areas[0].Id : null;
            }

            RenderAreas();
            RenderTablesForSelectedArea(false);
        }

        private void RenderAreas()
        {
            var tiles = new List<TouchGridTile>(_areas.Count);
            for (int i = 0; i < _areas.Count; i++)
            {
                ServiceAreaInfo area = _areas[i];
                Color fill = TouchPalette.ResolveDataColor(area.ColorArgb, TouchPalette.DefaultAreaBack);
                tiles.Add(new TouchGridTile
                {
                    Tag = area,
                    Title = area.Name ?? "",
                    BackColor = fill,
                    ForeColor = TouchPalette.ReadableForeColor(fill),
                    IsSelected = string.Equals(area.Id, _selectedAreaId, StringComparison.Ordinal)
                });
            }
            _areaGrid.SetItems(tiles, false);
        }

        private void RenderTablesForSelectedArea(bool resetPage)
        {
            _visibleTables.Clear();
            for (int i = 0; i < _allTables.Count; i++)
            {
                ServiceTableInfo tb = _allTables[i];
                if (string.IsNullOrEmpty(_selectedAreaId)
                    || string.Equals(tb.AreaId, _selectedAreaId, StringComparison.Ordinal))
                {
                    _visibleTables.Add(tb);
                }
            }
            _visibleTables.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));

            var tiles = new List<TouchGridTile>(_visibleTables.Count);
            for (int i = 0; i < _visibleTables.Count; i++)
            {
                ServiceTableInfo tb = _visibleTables[i];
                Color fill = TouchPalette.ResolveTableBackColor(tb.Status);
                tiles.Add(new TouchGridTile
                {
                    Tag = tb,
                    Title = tb.Name ?? "",
                    BackColor = fill,
                    ForeColor = TouchPalette.ReadableForeColor(fill),
                    IsSelected = string.Equals(tb.Id, _sourceTableId, StringComparison.Ordinal)
                });
            }
            _tableGrid.SetItems(tiles, resetPage);
        }

        private void OnAreaTileTapped(object sender, TouchTileTapEventArgs e)
        {
            var area = e.Tile != null ? e.Tile.Tag as ServiceAreaInfo : null;
            if (area == null)
                return;
            _selectedAreaId = area.Id;
            RenderAreas();
            RenderTablesForSelectedArea(true);
        }

        private void OnTableTileTapped(object sender, TouchTileTapEventArgs e)
        {
            var table = e.Tile != null ? e.Tile.Tag as ServiceTableInfo : null;
            string err = TableTransferRules.ValidateTargetTable(_mode, _sourceTableId, table);
            if (err != null)
            {
                Warn(err);
                return;
            }
            SelectedTargetTable = table;
            Accepted = true;
            DialogResult = DialogResult.OK;
            Close();
        }

        internal int FindTableVisibleIndexForTest(string tableId)
        {
            for (int i = 0; i < _visibleTables.Count; i++)
            {
                if (string.Equals(_visibleTables[i].Id, tableId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        internal int FindAreaIndexForTest(string areaId)
        {
            for (int i = 0; i < _areas.Count; i++)
            {
                if (string.Equals(_areas[i].Id, areaId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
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
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 300 || h < 240)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(3, (int)(4 * s));
            int gap = Math.Max(4, (int)(5 * s));
            int rightW = Math.Max((int)(136 * s), Math.Min((int)(164 * s), w * 9 / 100));
            int leftW = Math.Max(200, w - rightW);

            _tableGrid.SetBounds(pad, pad, Math.Max(100, leftW - pad * 2), Math.Max(100, h - pad * 2));
            _rightPanel.SetBounds(leftW, 0, rightW, h);

            int rw = Math.Max(60, rightW - pad * 2);
            int btnH = Math.Max(50, Math.Min((int)(64 * s), (h - pad * 3) / 8));
            int btnsTotalH = btnH * 2 + gap;
            int btnsY = h - pad - btnsTotalH;

            _btnRefresh.SetBounds(pad, btnsY, rw, btnH);
            _btnCancel.SetBounds(pad, btnsY + btnH + gap, rw, btnH);

            int areaH = Math.Max(80, btnsY - pad - gap);
            _areaGrid.SetBounds(pad, pad, rw, areaH);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _btnFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
