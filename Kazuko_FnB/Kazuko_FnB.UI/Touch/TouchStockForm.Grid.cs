using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Cột, bánh răng, vẽ dòng và xuất Excel của <see cref="TouchStockForm"/>.</summary>
    internal sealed partial class TouchStockForm
    {
        private TouchGridConfig _config;

        private static bool IsPriceField(string field)
        {
            return field == "GIANHAP" || field == "GIAVON" || field == "GIATRIVON" || field == "GIATRIBAN";
        }

        private static object FieldValue(InventoryItemRow r, string field)
        {
            switch (field)
            {
                case "CODE": return r.Code ?? "";
                case "DVT": return r.UnitName ?? "";
                case "TON": return r.StockQuantity;
                case "TON2": return r.TwoUnitDisplay ?? "";
                case "TONTOITHIEU": return r.MinStock;
                case "GIANHAP": return r.BuyPrice;
                case "GIAVON": return r.CostPrice;
                case "GIATRIVON": return r.CostValue;
                case "GIATRIBAN": return r.SellValue;
                default: return field == TouchGridDefaults.FieldName ? r.Name ?? "" : "";
            }
        }

        private static string FieldText(InventoryItemRow r, string field)
        {
            object value = FieldValue(r, field);
            if (!(value is decimal))
                return (string)value;
            string format = field == "TON" || field == "TONTOITHIEU" ? "#,##0.##" : "N0";
            return ((decimal)value).ToString(format, CultureInfo.CurrentCulture);
        }

        private static float FieldWeight(string field)
        {
            if (field == TouchGridDefaults.FieldName)
                return 2.6f;
            return field == "DVT" ? 0.7f : 1.1f;
        }

        /// <summary>Cột đang hiện, đã bỏ cột giá khi thiếu quyền Xem giá nhập.</summary>
        private List<TouchGridColumnConfig> VisibleColumns()
        {
            List<TouchGridColumnConfig> columns = _config.GetOrderedVisibleColumns();
            if (!_canViewPrice)
                columns.RemoveAll(c => IsPriceField(c.FieldName));
            return columns;
        }

        private void LoadGridConfig()
        {
            _config = TouchGridSettingsStore.Load(TouchGridDefaults.KeyStock, TouchGridDefaults.CreateStockDefault())
                ?? TouchGridDefaults.CreateStockDefault();
            ApplyGridConfig();
        }

        private void ApplyGridConfig()
        {
            TouchGridConfig shown = _config.Clone();
            if (!_canViewPrice)
                shown.Columns.RemoveAll(c => IsPriceField(c.FieldName));
            _itemGrid.ApplyGridConfig(shown);

            bool custom = TouchGridDefaults.HasCustomColumns(_config);
            _headerGrid.Visible = !custom;
            if (custom)
                return;

            _itemGrid.Columns = 1;
            List<TouchGridColumnConfig> columns = VisibleColumns();
            var captions = new string[columns.Count];
            var weights = new float[columns.Count];
            var right = new bool[columns.Count];
            for (int i = 0; i < columns.Count; i++)
            {
                captions[i] = columns[i].EffectiveCaption;
                weights[i] = FieldWeight(columns[i].FieldName);
                right[i] = columns[i].Align == TouchGridColumnAlign.Right;
            }
            _headerGrid.ColumnWeights = weights;
            _itemGrid.ColumnWeights = weights;
            _headerGrid.ColumnRightAlign = right;
            _itemGrid.ColumnRightAlign = right;
            _headerGrid.SetItems(new List<TouchGridTile> { new TouchGridTile { Cells = captions } }, true);
        }

        private List<InventoryItemRow> FilteredItems()
        {
            var filter = new InventoryFilter
            {
                WarehouseId = _warehouseId,
                GroupId = _groupId,
                GroupIds = _groupId.Length == 0 ? null : InventoryRules.CollectGroupSubtree(_groups, _groupId),
                SearchText = _search,
                HideZeroStock = _onlyStock
            };
            return _items.FindAll(r => InventoryRules.MatchesFilter(r, filter));
        }

        private void RenderItems(bool resetPage)
        {
            bool custom = TouchGridDefaults.HasCustomColumns(_config);
            List<TouchGridColumnConfig> columns = VisibleColumns();
            var tiles = new List<TouchGridTile>();
            foreach (InventoryItemRow r in FilteredItems())
            {
                var tile = new TouchGridTile { Tag = r, Title = r.Name ?? "", IsItemRow = true };
                if (custom)
                {
                    var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (TouchGridColumnConfig c in columns)
                        values[c.FieldName] = FieldText(r, c.FieldName);
                    tile.ColumnValues = values;
                }
                else
                {
                    var cells = new string[columns.Count];
                    for (int i = 0; i < columns.Count; i++)
                        cells[i] = FieldText(r, columns[i].FieldName);
                    tile.Cells = cells;
                    if (r.StockQuantity < 0m)
                        tile.ForeColor = TouchPalette.TotalHighlightFore;
                }
                tiles.Add(tile);
            }
            _selected = null;
            _btnDetail.Enabled = false;
            _itemGrid.SetItems(tiles, resetPage);
        }

        private void OpenGridSettings()
        {
            TouchGridConfig current = _config.Clone();
            current.GridKey = TouchGridDefaults.KeyStock;
            if (!_canViewPrice)
                current.Columns.RemoveAll(c => IsPriceField(c.FieldName));

            var sample = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (TouchGridColumnConfig c in current.Columns)
                sample[c.FieldName] = c.EffectiveCaption;
            TouchGridConfig updated = TouchColumnChooserForm.Ask(
                this, "Tồn kho", current,
                new TouchGridTile { IsItemRow = true, Title = "Tên mặt hàng", ColumnValues = sample }, false);
            if (updated == null)
                return;
            updated.GridKey = TouchGridDefaults.KeyStock;
            // Người không có quyền giá không được làm mất cột giá của người khác trên cùng máy.
            if (!_canViewPrice)
                updated.Columns.AddRange(_config.Columns.FindAll(c => IsPriceField(c.FieldName)));
            try
            {
                TouchGridSettingsStore.Save(updated);
            }
            catch (IOException ex)
            {
                Msg.Warning(this, "Không lưu được thiết lập lưới: " + UserError.Text(ex));
            }
            catch (UnauthorizedAccessException ex)
            {
                Msg.Warning(this, "Không lưu được thiết lập lưới: " + UserError.Text(ex));
            }
            _config = updated;
            ApplyGridConfig();
            RenderItems(true);
        }

        private void ExportExcel()
        {
            if (!_canViewPrice)
                return;
            using (var grid = new DataGridView { AllowUserToAddRows = false })
            {
                List<TouchGridColumnConfig> columns = VisibleColumns();
                foreach (TouchGridColumnConfig c in columns)
                    grid.Columns.Add(c.FieldName, c.EffectiveCaption);
                foreach (InventoryItemRow r in FilteredItems())
                {
                    var values = new object[columns.Count];
                    for (int i = 0; i < columns.Count; i++)
                        values[i] = FieldValue(r, columns[i].FieldName);
                    grid.Rows.Add(values);
                }
                GridExcelExporter.Export(this, grid, "TonKho", null, null);
            }
        }
    }
}
