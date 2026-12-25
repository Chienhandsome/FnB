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
    internal sealed partial class PurchaseListView
    {
        private readonly LookupCombo _importEmployee = new LookupCombo { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly FilterTree _groupTree = new FilterTree();

        internal FilterTree GroupTreeForTest { get { return _groupTree; } }
        internal ComboBox ImportEmployeeComboForTest { get { return _importEmployee; } }

        private void BuildFilterPanel(float s)
        {
            var monthStart = new DateTime(ServerClock.Today.Year, ServerClock.Today.Month, 1); // mặc định "Tháng này"
            _dtFrom.Value = monthStart;
            _dtTo.Value = monthStart.AddMonths(1).AddDays(-1);
            _txtSearch.Placeholder = "Số phiếu, kho, NCC, ghi chú...";
            _dtFrom.Inner.KeyDown += OnKeyDown;
            _dtTo.Inner.KeyDown += OnKeyDown;
            _warehouse.KeyDown += OnKeyDown;
            _warehouse.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Warehouses(_session, LoadWarehouseFilterItems));
            _supplier.KeyDown += OnKeyDown;
            _supplier.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Suppliers(_session, LoadSupplierFilterItems));
            _importEmployee.KeyDown += OnKeyDown;
            _importEmployee.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Employees(_session, LoadEmployeeFilterItems));
            _txtSearch.Inner.KeyDown += OnKeyDown;
            _warehouse.SelectedIndexChanged += delegate { if (!_loading && !_filter.Panel.IsBuilding) Reload(); };
            _importEmployee.SelectedIndexChanged += delegate { if (!_loading && !_filter.Panel.IsBuilding) Reload(); };
            _supplier.ValueChanged += delegate { if (!_loading && !_filter.Panel.IsBuilding) Reload(); };
            _txtSearch.TextChanged += delegate { if (!_loading) Reload(); };

            BuildWarehouseTree();
            LoadFilterLookups();

            _filter = new DocumentListFilter(this, _session.DatabasePath, "TDONHANG", PurchaseConstants.FunctionName, _service.CanEdit,
                "Quản lý nhập kho");
            _filter.Panel.BindDate("NGAY", _dtFrom, _dtTo);
            _filter.Panel.BindControl("DKHONHAPID", _warehouse, delegate { ResetCombo(_warehouse); });
            _filter.Panel.BindControl("DNHANVIENNHAPID", _importEmployee, delegate { ResetCombo(_importEmployee); });
            _filter.Panel.BindControl("DNHACUNGCAPID", _supplier, delegate { ResetCombo(_supplier); });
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
            _warehouse.SetItems(LoadWarehouseFilterItems());
            if (_warehouse.Items.Count > 0)
                _warehouse.SelectedIndex = 0;

            _supplier.SetItems(LoadSupplierFilterItems());
            if (_supplier.Items.Count > 0)
                _supplier.SelectedIndex = 0;

            _groupTree.SetItems(_allowedWarehouses.Select(w => new LookupItem { Id = w.Id, Name = w.Name }).ToList());
            _groupTree.SetItemImages(_session.DatabasePath, _allowedWarehouses
                .Where(w => !string.IsNullOrEmpty(w.Id)).GroupBy(w => w.Id).ToDictionary(g => g.Key, g => g.First().ImageId));
            _importEmployee.SetItems(LoadEmployeeFilterItems());
            if (_importEmployee.Items.Count > 0)
                _importEmployee.SelectedIndex = 0;
        }

        private IList<LookupItem> LoadEmployeeFilterItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            items.AddRange(LoadFilterEmployees());
            return items;
        }

        /// <summary>Danh sách cho ô lọc nhà cung cấp: mục rỗng đầu = không lọc.</summary>
        private IList<LookupItem> LoadSupplierFilterItems()
        {
            var suppliers = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            try
            {
                suppliers.AddRange(_formRepo.LoadAll("DNHACUNGCAP"));
            }
            catch (DataAccessException)
            {
                // Ô lọc NCC để trống nếu lỗi đọc.
            }
            return suppliers;
        }

        /// <summary>Nạp lại ô lọc và cây, giữ lựa chọn đang có.</summary>
        private void RefreshFilters()
        {
            _loading = true;
            string keep0 = SelectedItemId(_warehouse);
            string keep1 = SelectedItemId(_importEmployee);
            string keepSupplier = _supplier.SelectedId;
            LoadFilterLookups();
            SelectItem(_warehouse, keep0);
            SelectItem(_importEmployee, keep1);
            _supplier.SelectId(keepSupplier);
            _loading = false;
            Reload();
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
