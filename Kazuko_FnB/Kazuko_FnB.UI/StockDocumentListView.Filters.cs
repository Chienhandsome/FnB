using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;
using System.Linq;

namespace Kazuko_FnB.UI
{
    /// <summary>Ô lọc và cây kho bên trái.</summary>
    internal sealed partial class StockDocumentListView
    {
        private readonly ComboBox _exportEmployee = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _importEmployee = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly FilterTree _groupTree = new FilterTree();

        internal FilterTree GroupTreeForTest { get { return _groupTree; } }

        private void BuildFilterPanel(float s)
        {
            Font bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            Font headingFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize);

            var title = new Label
            {
                Text = "Điều kiện lọc",
                Dock = DockStyle.Top,
                Height = (int)(32 * s),
                Padding = new Padding((int)(10 * s), 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = headingFont
            };

            bool transfer = _kind == StockDocumentKind.Transfer;
            string[] captions = transfer
                ? new[] { "Từ ngày", "Đến ngày", "Kho nhập", "Kho xuất", "Nhân viên nhập", "Nhân viên xuất", "Tìm kiếm" }
                : new[] { "Từ ngày", "Đến ngày", "Nhân viên xuất", "Kho xuất", "Tìm kiếm" };
            int rows = captions.Length;
            int lblColW = MeasureMaxWidth(captions, bodyFont, (int)Math.Ceiling(16 * s));
            _filterPaneWidth = lblColW + (int)Math.Ceiling(190 * s);

            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 2,
                RowCount = rows,
                Padding = new Padding((int)(8 * s), (int)(4 * s), (int)(8 * s), (int)(8 * s)),
                Height = (int)(rows * 40 * s) + (int)(12 * s)
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, lblColW));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int i = 0; i < rows; i++)
                panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40 * s));

            _dtFrom.Value = DateTime.Today.AddDays(-30);
            _dtTo.Value = DateTime.Today;
            _txtSearch.Placeholder = _kind == StockDocumentKind.Transfer
                ? "Số phiếu, kho xuất/nhập, diễn giải..."
                : "Số phiếu, kho xuất, ghi chú...";
            _dtFrom.Inner.KeyDown += OnKeyDown;
            _dtTo.Inner.KeyDown += OnKeyDown;
            _sourceWarehouse.KeyDown += OnKeyDown;
            _destWarehouse.KeyDown += OnKeyDown;
            _exportEmployee.KeyDown += OnKeyDown;
            _importEmployee.KeyDown += OnKeyDown;
            _txtSearch.Inner.KeyDown += OnKeyDown;
            _sourceWarehouse.SelectedIndexChanged += delegate { if (!_loading) Reload(); };
            _destWarehouse.SelectedIndexChanged += delegate { if (!_loading) Reload(); };
            _exportEmployee.SelectedIndexChanged += delegate { if (!_loading) Reload(); };
            _importEmployee.SelectedIndexChanged += delegate { if (!_loading) Reload(); };
            _txtSearch.TextChanged += delegate { if (!_loading) Reload(); };

            AddFilterRow(panel, 0, "Từ ngày", _dtFrom, bodyFont, s);
            AddFilterRow(panel, 1, "Đến ngày", _dtTo, bodyFont, s);
            Control[] fields = transfer
                ? new Control[] { _destWarehouse, _sourceWarehouse, _importEmployee, _exportEmployee }
                : new Control[] { _exportEmployee, _sourceWarehouse };
            for (int i = 0; i < fields.Length; i++)
                AddFilterRow(panel, i + 2, captions[i + 2], fields[i], bodyFont, s);
            AddFilterRow(panel, rows - 1, "Tìm kiếm", _txtSearch, bodyFont, s);

            BuildWarehouseTree();
            title.Text = "Kho hàng";
            FilterTree.Arrange(_split.Panel1, title, panel, _groupTree);
            LoadFilterLookups();
        }

        private void BuildWarehouseTree()
        {
            var warehouses = new WarehouseService(_session);
            _groupTree.SetPermissions(warehouses.CanAdd, warehouses.CanEdit, warehouses.CanRemove);
            _groupTree.GroupChanged += delegate { if (!_loading) Reload(); };
            _groupTree.AddRequested += delegate { EditWarehouseFromTree(null); };
            _groupTree.EditRequested += delegate { EditWarehouseFromTree(_groupTree.GroupId); };
            _groupTree.DeleteRequested += delegate { DeleteWarehouseFromTree(_groupTree.GroupId); };
            _groupTree.RefreshRequested += delegate { RefreshFilters(); };
        }

        private void EditWarehouseFromTree(string warehouseId)
        {
            using (var dlg = new WarehouseEditDialog(_session, warehouseId, false))
            {
                dlg.Saved += delegate { RefreshFilters(); };
                dlg.ShowDialog(FindForm());
            }
        }

        private void DeleteWarehouseFromTree(string warehouseId)
        {
            if (string.IsNullOrEmpty(warehouseId))
                return;
            var warehouses = new WarehouseService(_session);
            if (!warehouses.CanRemove)
                return;
            if (!SuppressPopup && !Msg.Confirm(this, WarehouseText.DeleteConfirm))
                return;
            WarehouseDeleteResult res;
            try
            {
                res = warehouses.Delete(warehouseId);
            }
            catch (DataAccessException ex)
            {
                if (!SuppressPopup)
                    Msg.Warning(this, "Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                if (!SuppressPopup)
                    Msg.Warning(this, res.ErrorMessage);
                return;
            }
            RefreshFilters();
        }

        private void LoadFilterLookups()
        {
            try
            {
                _allowedWarehouses = _service.LoadAllowedWarehouses();
            }
            catch (DataAccessException)
            {
                _allowedWarehouses = new List<WarehouseRow>();
            }

            FillWarehouseCombo(_sourceWarehouse);
            if (_kind == StockDocumentKind.Transfer)
                FillWarehouseCombo(_destWarehouse);

            _groupTree.SetItems(_allowedWarehouses.Select(w => new LookupItem { Id = w.Id, Name = w.Name }).ToList());
            _groupTree.SetItemImages(_session.DatabasePath, _allowedWarehouses
                .Where(w => !string.IsNullOrEmpty(w.Id)).GroupBy(w => w.Id).ToDictionary(g => g.Key, g => g.First().ImageId));
            List<LookupItem> employees = LoadFilterEmployees();
            FillEmployees(_exportEmployee, employees);
            FillEmployees(_importEmployee, employees);
        }

        private void FillWarehouseCombo(ComboBox combo)
        {
            combo.Items.Clear();
            combo.Items.Add(new LookupItem { Id = "", Name = "Tất cả kho" });
            foreach (WarehouseRow w in _allowedWarehouses)
                combo.Items.Add(new LookupItem { Id = w.Id, Name = w.Name });
            combo.DisplayMember = "Name";
            if (combo.Items.Count > 0)
                combo.SelectedIndex = 0;
        }

        /// <summary>Nạp lại ô lọc và cây, giữ lựa chọn đang có.</summary>
        private void RefreshFilters()
        {
            _loading = true;
            string keep0 = SelectedItemId(_sourceWarehouse);
            string keep1 = SelectedItemId(_destWarehouse);
            string keep2 = SelectedItemId(_exportEmployee);
            string keep3 = SelectedItemId(_importEmployee);
            LoadFilterLookups();
            SelectItem(_sourceWarehouse, keep0);
            SelectItem(_destWarehouse, keep1);
            SelectItem(_exportEmployee, keep2);
            SelectItem(_importEmployee, keep3);
            _loading = false;
            Reload();
        }

        private void FillEmployees(ComboBox combo, List<LookupItem> employees)
        {
            combo.Items.Clear();
            combo.Items.Add(new LookupItem { Id = "", Name = "" });
            foreach (LookupItem e in employees)
                combo.Items.Add(e);
            combo.DisplayMember = "Name";
            combo.SelectedIndex = 0;
        }

        private List<LookupItem> LoadFilterEmployees()
        {
            try
            {
                return new RewardPenaltyRepository(_session.DatabasePath).LoadActiveEmployees();
            }
            catch (DataAccessException)
            {
                return new List<LookupItem>();
            }
        }

        private static void SelectItem(ComboBox combo, string id)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var item = combo.Items[i] as LookupItem;
                if (item != null && item.Id == id)
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
            if (combo.Items.Count > 0)
                combo.SelectedIndex = 0;
        }

        private static string SelectedItemId(ComboBox combo)
        {
            var item = combo.SelectedItem as LookupItem;
            return item == null ? "" : (item.Id ?? "");
        }
    }
}
