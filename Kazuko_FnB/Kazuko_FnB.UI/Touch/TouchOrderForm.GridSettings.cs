using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần nút bánh răng "Thiết lập cột hiển thị" (banh-rang.md) cho 3 lưới của TouchOrderForm:
    /// Nhóm món (touch.group), Món (touch.item) và Dòng hóa đơn (touch.orderLine).
    /// </summary>
    internal sealed partial class TouchOrderForm
    {
        private void InitGridSettings()
        {
            _groupGrid.ShowSettingsButton = true;
            _itemGrid.ShowSettingsButton = true;
            _lineGrid.ShowSettingsButton = true;

            _groupGrid.SettingsRequested += delegate
            {
                ClearLineSelection();
                OpenGridSettings(
                    _groupGrid,
                    "Nhóm món",
                    TouchGridDefaults.KeyGroup,
                    TouchGridDefaults.CreateGroupDefault(),
                    BuildGroupSampleTile());
            };

            _itemGrid.SettingsRequested += delegate
            {
                ClearLineSelection();
                OpenGridSettings(
                    _itemGrid,
                    "Món",
                    TouchGridDefaults.KeyItem,
                    TouchGridDefaults.CreateItemDefault(),
                    BuildItemSampleTile());
            };

            _lineGrid.SettingsRequested += delegate
            {
                ClearLineSelection();
                OpenGridSettings(
                    _lineGrid,
                    "Dòng hóa đơn",
                    TouchGridDefaults.KeyOrderLine,
                    TouchGridDefaults.CreateOrderLineDefault(),
                    BuildOrderLineSampleTile());
            };

            ApplySavedGridConfig(_groupGrid, TouchGridDefaults.KeyGroup, TouchGridDefaults.CreateGroupDefault());
            ApplySavedGridConfig(_itemGrid, TouchGridDefaults.KeyItem, TouchGridDefaults.CreateItemDefault());
            ApplySavedGridConfig(_lineGrid, TouchGridDefaults.KeyOrderLine, TouchGridDefaults.CreateOrderLineDefault());
        }

        private static void ApplySavedGridConfig(TouchPagedGrid grid, string key, TouchGridConfig defaultTemplate)
        {
            TouchGridConfig saved = TouchGridSettingsStore.Load(key, defaultTemplate);
            if (saved != null)
                grid.ApplyGridConfig(saved);
        }

        private void OpenGridSettings(
            TouchPagedGrid grid,
            string gridTitle,
            string gridKey,
            TouchGridConfig defaultTemplate,
            TouchGridTile sampleTile)
        {
            TouchGridConfig current = grid.GridConfig != null ? grid.GridConfig.Clone() : defaultTemplate.Clone();
            current.GridKey = gridKey;

            TouchGridConfig updated = TouchColumnChooserForm.Ask(this, gridTitle, current, sampleTile, SuppressPopup);
            if (updated == null)
                return;
            updated.GridKey = gridKey;
            try
            {
                TouchGridSettingsStore.Save(updated);
            }
            catch (IOException ex)
            {
                ShowWarning("Không lưu được thiết lập lưới: " + UserError.Text(ex));
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowWarning("Không lưu được thiết lập lưới: " + UserError.Text(ex));
            }
            grid.ApplyGridConfig(updated);
        }

        private static Dictionary<string, string> BuildGroupColumnValues(ProductGroupRow g)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = g != null ? (g.Name ?? "") : "";
            return values;
        }

        private static Dictionary<string, string> BuildItemColumnValues(ServiceMenuItem item, string priceText)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = item != null ? (item.Name ?? "") : "";
            values[TouchGridDefaults.FieldGiaBan] = priceText ?? "";
            return values;
        }

        private static Dictionary<string, string> BuildLineColumnValues(
            string unitPriceStr,
            string qtyStr,
            string nameStr,
            string noteStr,
            string discountStr,
            string amountStr)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldDonGia] = unitPriceStr ?? "";
            values[TouchGridDefaults.FieldSoLuong] = qtyStr ?? "";
            values[TouchGridDefaults.FieldTenHang] = nameStr ?? "";
            values[TouchGridDefaults.FieldGhiChu] = noteStr ?? "";
            values[TouchGridDefaults.FieldTiLeGiamGia] = discountStr ?? "";
            values[TouchGridDefaults.FieldThanhTien] = amountStr ?? "";
            return values;
        }

        private TouchGridTile BuildGroupSampleTile()
        {
            string sampleName = _groups.Count > 0 && !string.IsNullOrEmpty(_groups[0].Name) ? _groups[0].Name : "Đồ uống";
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = sampleName;
            return new TouchGridTile
            {
                Title = sampleName,
                BackColor = TouchPalette.DefaultGroupBack,
                ForeColor = TouchPalette.ReadableForeColor(TouchPalette.DefaultGroupBack),
                ColumnValues = values
            };
        }

        private TouchGridTile BuildItemSampleTile()
        {
            string sampleName = "Trà đào cam sả";
            string samplePrice = _canViewPrice ? "35,000" : "";
            if (_filteredItems.Count > 0)
            {
                ServiceMenuItem it = _filteredItems[0];
                if (!string.IsNullOrEmpty(it.Name))
                    sampleName = it.Name;
                if (_canViewPrice && !it.TempLocked)
                {
                    string priceLevelId = _table != null ? _table.AreaPriceLevelId : "1";
                    decimal p = OrderCalculator.ResolveAreaPrice(it, priceLevelId);
                    samplePrice = NumberInput.FormatForDisplay(p, 0, true);
                }
            }
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = sampleName;
            values[TouchGridDefaults.FieldGiaBan] = samplePrice;
            return new TouchGridTile
            {
                IsItemRow = true,
                Title = sampleName,
                RightTopText = samplePrice,
                BackColor = TouchPalette.DefaultItemBack,
                ForeColor = TouchPalette.ReadableForeColor(TouchPalette.DefaultItemBack),
                ColumnValues = values
            };
        }

        private TouchGridTile BuildOrderLineSampleTile()
        {
            if (_bill != null && _bill.Lines.Count > 0)
            {
                ServiceOrderLine l = _bill.Lines[0];
                string note = ServiceOrderItemRules.FormatLineNote(l);
                string unitPriceStr = _canViewPrice && !l.IsComboChild
                    ? NumberInput.FormatForDisplay(l.UnitPrice, 0, true)
                    : "";
                string qtyStr = NumberInput.FormatForDisplay(l.Quantity, 2, true);
                string nameStr = ServiceOrderItemRules.FormatLineDisplayName(l);
                string amountStr = _canViewPrice ? NumberInput.FormatForDisplay(l.Amount, 0, true) : "";
                string discStr = _canViewPrice && l.DiscountRate > 0m
                    ? "-" + NumberInput.FormatForDisplay(l.DiscountRate, 2, true) + "%"
                    : "";
                return new TouchGridTile
                {
                    IsLineRow = true,
                    Title = nameStr,
                    BackColor = TouchPalette.BillSurface,
                    ForeColor = TouchPalette.TextDark,
                    ColumnValues = BuildLineColumnValues(unitPriceStr, qtyStr, nameStr, note, discStr, amountStr)
                };
            }
            return TouchGridCellRenderer.CreateOrderLinePreviewSampleTile();
        }
    }
}
