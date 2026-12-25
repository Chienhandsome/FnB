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
    internal sealed partial class StockTakeListView
    {
        private readonly FilterTree _groupTree = new FilterTree();

        internal FilterTree GroupTreeForTest { get { return _groupTree; } }

        private void BuildFilterPanel(float s)
        {
            _dtFrom.Value = ServerClock.Today.AddDays(-30);
            _dtTo.Value = ServerClock.Today;
            _txtSearch.Placeholder = "Số phiếu, kho kiểm kê, diễn giải...";
            _dtFrom.Inner.KeyDown += OnKeyDown;
            _dtTo.Inner.KeyDown += OnKeyDown;
            _warehouse.KeyDown += OnKeyDown;
            _warehouse.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Warehouses(_session, LoadWarehouseFilterItems));
            _txtSearch.Inner.KeyDown += OnKeyDown;
            _warehouse.SelectedIndexChanged += delegate { if (!_loading && !_filter.Panel.IsBuilding) Reload(); };
            _txtSearch.TextChanged += delegate { if (!_loading) Reload(); };

            BuildWarehouseTree();
            LoadFilterLookups();

            _filter = new DocumentListFilter(this, _session.DatabasePath, "TDONHANG", StockTakeConstants.FunctionName, _service.CanEdit,
                "Quản lý kiểm kê");
            _filter.Panel.BindDate("NGAY", _dtFrom, _dtTo);
            _filter.Panel.BindControl("DKHONHAPID", _warehouse, delegate { ResetCombo(_warehouse); });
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

            _groupTree.SetItems(_allowedWarehouses.Select(w => new LookupItem { Id = w.Id, Name = w.Name }).ToList());
            _groupTree.SetItemImages(_session.DatabasePath, _allowedWarehouses
                .Where(w => !string.IsNullOrEmpty(w.Id)).GroupBy(w => w.Id).ToDictionary(g => g.Key, g => g.First().ImageId));
        }

        /// <summary>Nạp lại ô lọc và cây, giữ lựa chọn đang có.</summary>
        private void RefreshFilters()
        {
            _loading = true;
            string keep0 = SelectedItemId(_warehouse);
            LoadFilterLookups();
            SelectItem(_warehouse, keep0);
            _loading = false;
            Reload();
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
