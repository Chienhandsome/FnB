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
        private readonly LookupCombo _exportEmployee = new LookupCombo { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly LookupCombo _importEmployee = new LookupCombo { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly FilterTree _groupTree = new FilterTree();

        internal FilterTree GroupTreeForTest { get { return _groupTree; } }
        internal ComboBox ExportEmployeeComboForTest { get { return _exportEmployee; } }
        internal ComboBox ImportEmployeeComboForTest { get { return _importEmployee; } }

        private void BuildFilterPanel(float s)
        {
            bool transfer = _kind == StockDocumentKind.Transfer;
            _dtFrom.Value = ServerClock.Today.AddDays(-30);
            _dtTo.Value = ServerClock.Today;
            _txtSearch.Placeholder = transfer
                ? "Số phiếu, kho xuất/nhập, diễn giải..."
                : "Số phiếu, kho xuất, ghi chú...";
            _dtFrom.Inner.KeyDown += OnKeyDown;
            _dtTo.Inner.KeyDown += OnKeyDown;
            _sourceWarehouse.KeyDown += OnKeyDown;
            _sourceWarehouse.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Warehouses(_session, LoadWarehouseFilterItems));
            _destWarehouse.KeyDown += OnKeyDown;
            _destWarehouse.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Warehouses(_session, LoadWarehouseFilterItems));
            _exportEmployee.KeyDown += OnKeyDown;
            _exportEmployee.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Employees(_session, LoadEmployeeFilterItems));
            _importEmployee.KeyDown += OnKeyDown;
            _importEmployee.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Employees(_session, LoadEmployeeFilterItems));
            _txtSearch.Inner.KeyDown += OnKeyDown;
            _sourceWarehouse.SelectedIndexChanged += delegate { if (!_loading && !_filter.Panel.IsBuilding) Reload(); };
            _destWarehouse.SelectedIndexChanged += delegate { if (!_loading && !_filter.Panel.IsBuilding) Reload(); };
            _exportEmployee.SelectedIndexChanged += delegate { if (!_loading && !_filter.Panel.IsBuilding) Reload(); };
            _importEmployee.SelectedIndexChanged += delegate { if (!_loading && !_filter.Panel.IsBuilding) Reload(); };
            _txtSearch.TextChanged += delegate { if (!_loading) Reload(); };

            BuildWarehouseTree();
            LoadFilterLookups();

            _filter = new DocumentListFilter(this, _session.DatabasePath, "TDONHANG", transfer ? StockDocumentConstants.TransferFunctionName : StockDocumentConstants.ExportFunctionName, _service.CanEdit,
                transfer ? "Quản lý chuyển kho" : "Quản lý xuất kho");
            _filter.Panel.BindDate("NGAY", _dtFrom, _dtTo);
            _filter.Panel.BindControl("DKHOXUATID", _sourceWarehouse, delegate { ResetCombo(_sourceWarehouse); });
            _filter.Panel.BindControl("DNHANVIENXUATID", _exportEmployee, delegate { ResetCombo(_exportEmployee); });
            if (transfer)
            {
                _filter.Panel.BindControl("DKHONHAPID", _destWarehouse, delegate { ResetCombo(_destWarehouse); });
                _filter.Panel.BindControl("DNHANVIENNHAPID", _importEmployee, delegate { ResetCombo(_importEmployee); });
            }
            _filter.Panel.FilterKeyDown += OnKeyDown;
            _filter.Panel.CriteriaChanged += delegate { if (!_loading) ShowRows(); };
            _filter.Configured += delegate { Reload(); ApplyTheme(ThemeManager.Current); };

            var title = new Label
            {
                Text = "Kho hàng",
                Dock = DockStyle.Top,
                Height = (int)(32 * s),
                Padding = new Padding((int)(10 * s), 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize)
            };
            FilterTree.Arrange(_split.Panel1, title, _filter.BuildHost(_txtSearch, s), _groupTree);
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
                    Msg.Warning(this, "Không xóa được dữ liệu: " + UserError.Text(ex));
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

        private IList<LookupItem> LoadWarehouseFilterItems()
        {
            try
            {
                _allowedWarehouses = _service.LoadAllowedWarehouses();
            }
            catch (DataAccessException)
            {
                _allowedWarehouses = new List<WarehouseRow>();
            }
            var items = new List<LookupItem>(_allowedWarehouses.Count + 1)
            {
                new LookupItem { Id = "", Name = "Tất cả kho" }
            };
            foreach (WarehouseRow w in _allowedWarehouses)
                items.Add(new LookupItem { Id = w.Id, Name = w.Name });
            return items;
        }

        private void LoadFilterLookups()
        {
            IList<LookupItem> warehouses = LoadWarehouseFilterItems();
            FillWarehouseCombo(_sourceWarehouse, warehouses);
            if (_kind == StockDocumentKind.Transfer)
                FillWarehouseCombo(_destWarehouse, warehouses);

            _groupTree.SetItems(_allowedWarehouses.Select(w => new LookupItem { Id = w.Id, Name = w.Name }).ToList());
            _groupTree.SetItemImages(_session.DatabasePath, _allowedWarehouses
                .Where(w => !string.IsNullOrEmpty(w.Id)).GroupBy(w => w.Id).ToDictionary(g => g.Key, g => g.First().ImageId));
            IList<LookupItem> employees = LoadEmployeeFilterItems();
            FillEmployees(_exportEmployee, employees);
            FillEmployees(_importEmployee, employees);
        }

        private IList<LookupItem> LoadEmployeeFilterItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            items.AddRange(LoadFilterEmployees());
            return items;
        }

        private static void FillWarehouseCombo(LookupCombo combo, IList<LookupItem> items)
        {
            combo.SetItems(items);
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

        private static void FillEmployees(LookupCombo combo, IList<LookupItem> employees)
        {
            combo.SetItems(employees);
            if (combo.Items.Count > 0)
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
