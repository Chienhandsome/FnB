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
    /// <summary>Bộ lọc theo cấu hình (nút bánh răng) của các danh mục có cây nhóm (đợt 1 và 2).</summary>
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
            // Chỉ màn có khung cây bên trái mới có chỗ đặt nút bánh răng và ô lọc.
            if (_split.Panel1Collapsed)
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
                Msg.Warning(this, "Không đọc được cấu hình bộ lọc: " + UserError.Text(ex));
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
            _filterPanel.CanConfigure = _canEdit && FilterFunctionName() != null;
            _filterPanel.SetFields(_filterSetup, ServerClock.Today);
            _filterPanel.ApplyTheme(_theme, _page);
        }

        private void ConfigureFilters()
        {
            string function = FilterFunctionName();
            if (!_canEdit || function == null || _filterSetup == null)
                return;
            try
            {
                var service = new CatalogFilterService(_databasePath);
                CatalogFilterSetup latest = service.Load(_def.TableName);
                using (var dialog = new CatalogFilterDialog(latest))
                {
                    if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                        return;
                    service.Save(latest, dialog.Items, AppSession.Current, function);
                }
                SetupCatalogFilters();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không lưu được cấu hình bộ lọc: " + UserError.Text(ex));
            }
        }

        /// <summary>Chức năng phân quyền (và lưu vết) của danh mục đang mở; null = không cho thiết lập.</summary>
        private string FilterFunctionName()
        {
            if (_productMode) return ProductText.FunctionName;
            if (_roomMode) return RoomRules.FunctionName;
            if (_customerMode) return CustomerText.FunctionName;
            if (_supplierMode) return SupplierText.FunctionName;
            if (_giftVoucherMode) return GiftVoucherText.FunctionName;
            if (_prepaidCardMode) return PrepaidCardText.FunctionName;
            if (_wifiPasswordMode) return WifiPasswordText.FunctionName;
            if (_promotionMode) return PromotionText.FunctionName;
            return null;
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
                Msg.Warning(this, "Không đọc được dữ liệu để lọc: " + UserError.Text(ex));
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
