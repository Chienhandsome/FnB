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

            string[] captions = { "Từ ngày", "Đến ngày", "Kho nhập", "Nhân viên nhập", "Nhà cung cấp", "Tìm kiếm" };
            int lblColW = MeasureMaxWidth(captions, bodyFont, (int)Math.Ceiling(16 * s));
            _filterPaneWidth = lblColW + (int)Math.Ceiling(190 * s);

            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 2,
                RowCount = 6,
                Padding = new Padding((int)(8 * s), (int)(4 * s), (int)(8 * s), (int)(8 * s)),
                Height = (int)(6 * 40 * s) + (int)(12 * s)
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, lblColW));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int i = 0; i < 6; i++)
                panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40 * s));

            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); // mặc định "Tháng này"
            _dtFrom.Value = monthStart;
            _dtTo.Value = monthStart.AddMonths(1).AddDays(-1);
            _txtSearch.Placeholder = "Số phiếu, kho, NCC, ghi chú...";
            _dtFrom.Inner.KeyDown += OnKeyDown;
            _dtTo.Inner.KeyDown += OnKeyDown;
            _warehouse.KeyDown += OnKeyDown;
            _supplier.KeyDown += OnKeyDown;
            _importEmployee.KeyDown += OnKeyDown;
            _importEmployee.SelectedIndexChanged += delegate { if (!_loading) Reload(); };
            _txtSearch.Inner.KeyDown += OnKeyDown;
            _warehouse.SelectedIndexChanged += delegate { if (!_loading) Reload(); };
            _supplier.ValueChanged += delegate { if (!_loading) Reload(); };
            _txtSearch.TextChanged += delegate { if (!_loading) Reload(); };

            AddFilterRow(panel, 0, "Từ ngày", _dtFrom, bodyFont, s);
            AddFilterRow(panel, 1, "Đến ngày", _dtTo, bodyFont, s);
            AddFilterRow(panel, 2, "Kho nhập", _warehouse, bodyFont, s);
            AddFilterRow(panel, 3, "Nhân viên nhập", _importEmployee, bodyFont, s);
            AddFilterRow(panel, 4, "Nhà cung cấp", _supplier, bodyFont, s);
            AddFilterRow(panel, 5, "Tìm kiếm", _txtSearch, bodyFont, s);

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

            _warehouse.Items.Clear();
            _warehouse.Items.Add(new LookupItem { Id = "", Name = "Tất cả kho" });
            foreach (WarehouseRow w in _allowedWarehouses)
                _warehouse.Items.Add(new LookupItem { Id = w.Id, Name = w.Name });
            _warehouse.DisplayMember = "Name";
            if (_warehouse.Items.Count > 0)
                _warehouse.SelectedIndex = 0;

            var suppliers = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            try
            {
                suppliers.AddRange(_formRepo.LoadAll("DNHACUNGCAP"));
            }
            catch (DataAccessException)
            {
                // Ô lọc NCC để trống nếu lỗi đọc.
            }
            _supplier.SetItems(suppliers);
            if (_supplier.Items.Count > 0)
                _supplier.SelectedIndex = 0;

            _groupTree.SetItems(_allowedWarehouses.Select(w => new LookupItem { Id = w.Id, Name = w.Name }).ToList());
            _groupTree.SetItemImages(_session.DatabasePath, _allowedWarehouses
                .Where(w => !string.IsNullOrEmpty(w.Id)).GroupBy(w => w.Id).ToDictionary(g => g.Key, g => g.First().ImageId));
            FillEmployees(_importEmployee, LoadFilterEmployees());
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
