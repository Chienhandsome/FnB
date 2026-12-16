using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Bộ lọc theo cấu hình (nút bánh răng) của ba danh mục đợt 1.</summary>
    internal sealed partial class CatalogView
    {
        private const string ColFilterPass = "_flt";

        private CatalogFilterPanel _filterPanel;
        private CatalogFilterSetup _filterSetup;
        private CatalogFilterData _filterData;
        private DataTable _filterDataTable; // lưới mà _filterData ứng với; lưới nạp lại thì đọc lại

        internal CatalogFilterPanel FilterPanelForTest { get { return _filterPanel; } }

        private void SetupCatalogFilters()
        {
            if (!(_productMode || _customerMode || _supplierMode))
                return;
            _filterData = null;
            _filterDataTable = null;
            try
            {
                _filterSetup = new CatalogFilterService(_databasePath).Load(_def.TableName);
            }
            catch (Exception ex)
            {
                _filterSetup = null;
                Msg.Warning(this, "Không đọc được cấu hình bộ lọc: " + ex.Message);
                return;
            }

            if (_filterPanel == null)
            {
                _filterPanel = new CatalogFilterPanel();
                _filterPanel.CriteriaChanged += delegate { ApplyFilter(); };
                _filterPanel.ConfigureClicked += delegate { ConfigureFilters(); };
                Control host = (Control)_treeCard ?? _split.Panel1;
                host.Controls.Add(_filterPanel);
                // Thứ tự từ trên xuống: tiêu đề, ô lọc, thanh nút của cây, cây.
                if (_treeCard != null)
                    host.Controls.SetChildIndex(_filterPanel, host.Controls.GetChildIndex(_treeHeader));
                host.Resize += delegate { _filterPanel.FitHeight(); };

                FlatButton gear = _filterPanel.Gear;
                gear.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                gear.Location = new Point(_treeHeader.Width - gear.Width - 4, (_treeHeader.Height - gear.Height) / 2);
                _treeHeader.Controls.Add(gear);
            }
            _filterPanel.CanConfigure = _canEdit;
            _filterPanel.SetFields(_filterSetup, DateTime.Today);
            _filterPanel.ApplyTheme(_theme, _page);
        }

        private void ConfigureFilters()
        {
            if (!_canEdit || _filterSetup == null)
                return;
            try
            {
                var service = new CatalogFilterService(_databasePath);
                CatalogFilterSetup latest = service.Load(_def.TableName);
                using (var dialog = new CatalogFilterDialog(latest))
                {
                    if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                        return;
                    string function = _productMode ? ProductText.FunctionName
                        : _customerMode ? CustomerText.FunctionName : SupplierText.FunctionName;
                    service.Save(latest, dialog.Items, AppSession.Current, function);
                }
                SetupCatalogFilters();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không lưu được cấu hình bộ lọc: " + ex.Message);
            }
        }

        private void AppendCatalogFilterParts(List<string> parts)
        {
            if (_filterPanel == null || _filterSetup == null || _table == null)
                return;
            List<CatalogFilterCriterion> criteria = _filterPanel.Criteria();
            if (criteria.Count == 0)
                return;
            try
            {
                if (_filterData == null || _filterDataTable != _table)
                {
                    _filterData = new CatalogFilterService(_databasePath).LoadData(_filterSetup);
                    _filterDataTable = _table;
                }
            }
            catch (Exception ex)
            {
                Msg.Warning(this, "Không đọc được dữ liệu để lọc: " + ex.Message);
                return;
            }

            if (!_table.Columns.Contains(ColFilterPass))
                _table.Columns.Add(ColFilterPass, typeof(bool));
            _view.RowFilter = "";
            foreach (DataRow row in _table.Rows)
                row[ColFilterPass] = CatalogFilterService.Matches(_filterData, Convert.ToString(row[ColId]), criteria);
            parts.Add("[" + ColFilterPass + "] = true");
        }
    }
}
