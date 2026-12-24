using System;
using System.Collections.Generic;
using System.IO;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần nút bánh răng "Thiết lập cột hiển thị" (banh-rang-2.md) cho 2 lưới của TouchStatsForm:
    /// Danh sách hóa đơn ở tab Hóa đơn (touch.statsBills) và Dòng của hóa đơn (touch.statsLines).
    /// Hai tab Thu chi và Mặt hàng dùng chung _listGrid dạng bảng, ẩn bánh răng và không áp thiết lập touch.statsBills.
    /// </summary>
    internal sealed partial class TouchStatsForm
    {
        private TouchGridConfig _billsGridConfig;

        private void InitGridSettings()
        {
            _billsGridConfig = TouchGridSettingsStore.Load(
                TouchGridDefaults.KeyStatsBills,
                TouchGridDefaults.CreateStatsBillsDefault());

            _detailLineGrid.ShowSettingsButton = true;
            TouchGridConfig savedLines = TouchGridSettingsStore.Load(
                TouchGridDefaults.KeyStatsLines,
                TouchGridDefaults.CreateStatsLinesDefault());
            if (savedLines != null)
                _detailLineGrid.ApplyGridConfig(savedLines);

            _listGrid.SettingsRequested += delegate
            {
                if (_activeTab == TouchStatsTab.Bills)
                    OpenBillsGridSettings();
            };

            _detailLineGrid.SettingsRequested += delegate
            {
                OpenLinesGridSettings();
            };
        }

        private void ApplyBillsGridConfig()
        {
            if (_billsGridConfig != null)
            {
                _listGrid.ApplyGridConfig(_billsGridConfig);
            }
            else
            {
                _listGrid.ApplyGridConfig(null);
                _listGrid.Columns = BillGridColumns;
                _listGrid.Rows = BillGridRows;
            }
        }

        private void OpenBillsGridSettings()
        {
            TouchGridConfig defaultTemplate = TouchGridDefaults.CreateStatsBillsDefault();
            TouchGridConfig current = _billsGridConfig != null
                ? _billsGridConfig.Clone()
                : defaultTemplate.Clone();
            current.GridKey = TouchGridDefaults.KeyStatsBills;

            TouchGridConfig updated = TouchColumnChooserForm.Ask(
                this,
                "Hóa đơn",
                current,
                BuildStatsBillsSampleTile(),
                SuppressPopup);
            if (updated == null)
                return;
            updated.GridKey = TouchGridDefaults.KeyStatsBills;
            SaveGridConfigSafe(updated);
            _billsGridConfig = updated.Clone();
            if (_activeTab == TouchStatsTab.Bills)
                _listGrid.ApplyGridConfig(_billsGridConfig);
        }

        private void OpenLinesGridSettings()
        {
            TouchGridConfig defaultTemplate = TouchGridDefaults.CreateStatsLinesDefault();
            TouchGridConfig current = _detailLineGrid.GridConfig != null
                ? _detailLineGrid.GridConfig.Clone()
                : defaultTemplate.Clone();
            current.GridKey = TouchGridDefaults.KeyStatsLines;

            TouchGridConfig updated = TouchColumnChooserForm.Ask(
                this,
                "Dòng hóa đơn",
                current,
                BuildStatsLinesSampleTile(),
                SuppressPopup);
            if (updated == null)
                return;
            updated.GridKey = TouchGridDefaults.KeyStatsLines;
            SaveGridConfigSafe(updated);
            _detailLineGrid.ApplyGridConfig(updated);
        }

        private void SaveGridConfigSafe(TouchGridConfig config)
        {
            try
            {
                TouchGridSettingsStore.Save(config);
            }
            catch (IOException ex)
            {
                Warn("Không lưu được thiết lập lưới: " + UserError.Text(ex));
            }
            catch (UnauthorizedAccessException ex)
            {
                Warn("Không lưu được thiết lập lưới: " + UserError.Text(ex));
            }
        }

        private static Dictionary<string, string> BuildStatsBillColumnValues(TouchStatsBillRow b, string totalText)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = b != null ? (b.Name ?? "") : "";
            values[TouchGridDefaults.FieldBan] = b != null ? (b.TableName ?? "") : "";
            values[TouchGridDefaults.FieldTongCong] = totalText ?? "";
            return values;
        }

        private static Dictionary<string, string> BuildStatsLineColumnValues(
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

        private TouchGridTile BuildStatsBillsSampleTile()
        {
            bool isUsd = _statsService.IsUsdMode();
            string billNo = "HD0001";
            string tableName = "Bàn 01";
            string totalText = _canViewPrice ? TouchStatsCalculator.FormatMoney(150000m, isUsd) : "";

            if (_data != null && _data.Bills != null && _data.Bills.Count > 0)
            {
                TouchStatsBillRow b = _data.Bills[0];
                if (!string.IsNullOrEmpty(b.Name))
                    billNo = b.Name;
                if (!string.IsNullOrEmpty(b.TableName))
                    tableName = b.TableName;
                totalText = _canViewPrice ? TouchStatsCalculator.FormatMoney(b.TongCong, isUsd) : "";
            }

            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = billNo;
            values[TouchGridDefaults.FieldBan] = tableName;
            values[TouchGridDefaults.FieldTongCong] = totalText;

            return new TouchGridTile
            {
                IsItemRow = true,
                Title = billNo,
                Subtitle = tableName,
                RightTopText = totalText,
                BackColor = TouchPalette.StatsBillTileBack,
                ColumnValues = values
            };
        }

        private TouchGridTile BuildStatsLinesSampleTile()
        {
            bool isUsd = _statsService.IsUsdMode();
            if (_selectedBillLines != null && _selectedBillLines.Count > 0)
            {
                ServiceOrderLine l = _selectedBillLines[0];
                string note = ServiceOrderItemRules.FormatLineNote(l);
                string unitPriceStr = _canViewPrice && !l.IsComboChild
                    ? TouchStatsCalculator.FormatMoney(l.UnitPrice, isUsd)
                    : "";
                string qtyStr = NumberInput.FormatForDisplay(l.Quantity, 2, true);
                string nameStr = ServiceOrderItemRules.FormatLineDisplayName(l);
                string amountStr = _canViewPrice ? TouchStatsCalculator.FormatMoney(l.Amount, isUsd) : "";
                string discStr = _canViewPrice && l.DiscountRate > 0m
                    ? "-" + NumberInput.FormatForDisplay(l.DiscountRate, 2, true) + "%"
                    : "";
                return new TouchGridTile
                {
                    IsLineRow = true,
                    Title = nameStr,
                    BackColor = TouchPalette.BillSurface,
                    ForeColor = TouchPalette.TextDark,
                    ColumnValues = BuildStatsLineColumnValues(unitPriceStr, qtyStr, nameStr, note, discStr, amountStr)
                };
            }

            string samplePrice = _canViewPrice ? TouchStatsCalculator.FormatMoney(35000m, isUsd) : "";
            string sampleDisc = _canViewPrice ? "-10%" : "";
            string sampleAmt = _canViewPrice ? TouchStatsCalculator.FormatMoney(63000m, isUsd) : "";
            return new TouchGridTile
            {
                IsLineRow = true,
                Title = "Trà đào cam sả",
                BackColor = TouchPalette.BillSurface,
                ForeColor = TouchPalette.TextDark,
                ColumnValues = BuildStatsLineColumnValues(samplePrice, "2", "Trà đào cam sả", "Ít đá", sampleDisc, sampleAmt)
            };
        }
    }
}
