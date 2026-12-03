using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Luật thuần tự gán cột, kiểm tra ánh xạ cột, kiểm tra dữ liệu và dựng dòng chi tiết kiểm kê từ Excel
    /// (docs/specs/nhap-excel-kiem-ke.md). Dùng lại <see cref="QuoteExcelImporter.TryParseExcelNumber"/> và <see cref="StockTakeRules.RecalcLine"/>.
    /// Không phụ thuộc UI hay Aspose.Cells; số dùng decimal.
    /// </summary>
    public static class StockTakeExcelImporter
    {
        /// <summary>Kiểm tra cột bắt buộc (Mã/Tên hàng và Số lượng thực tế). Trả về null nếu hợp lệ.</summary>
        public static string ValidateMapping(StockTakeExcelColumnMap map, bool useProductCode)
        {
            if (map == null || map.ItemCol < 0)
                return useProductCode ? StockTakeConstants.SelectColumnCode : StockTakeConstants.SelectColumnName;
            if (map.ActualQtyCol < 0)
                return StockTakeConstants.SelectColumnActualQty;
            return null;
        }

        /// <summary>Tự gán cột theo tên tiêu đề.</summary>
        public static StockTakeExcelColumnMap AutoDetectColumns(IList<string> headers, bool useProductCode, bool useTwoUnits)
        {
            var map = new StockTakeExcelColumnMap();
            if (headers == null || headers.Count == 0)
                return map;

            var used = new HashSet<int>();
            string[] itemKeys = useProductCode
                ? new[] { "mã hàng", "ma hang", "mã", "code" }
                : new[] { "tên hàng", "ten hang", "mặt hàng", "mat hang", "tên", "name" };
            map.ItemCol = FindBestColumn(headers, itemKeys, used);
            if (map.ItemCol >= 0) used.Add(map.ItemCol);

            map.ActualQtyCol = FindBestColumn(headers,
                new[]
                {
                    "số lượng thực tế", "so luong thuc te",
                    "sl thực tế", "sl thuc te",
                    "thực tế", "thuc te",
                    "số lượng", "so luong", "sl", "qty", "quantity"
                },
                used);
            if (map.ActualQtyCol >= 0) used.Add(map.ActualQtyCol);

            if (useTwoUnits)
            {
                map.UnitCol = FindBestColumn(headers,
                    new[] { "đơn vị tính", "don vi tinh", "đvt", "dvt", "unit" },
                    used);
            }
            return map;
        }

        /// <summary>Tiện ích gọi Import với mọi ô là ô chữ (dùng cho test thuần ô chữ).</summary>
        public static StockTakeExcelImportResult Import(
            IList<string[]> rows,
            StockTakeExcelColumnMap map,
            bool useProductCode,
            bool useTwoUnits,
            IList<StockTakeProductItem> activeItems,
            IList<LookupItem> activeUnits,
            Func<string, decimal> getStockBalance)
        {
            var typed = new List<QuoteExcelCell[]>();
            if (rows != null)
            {
                for (int r = 0; r < rows.Count; r++)
                {
                    string[] row = rows[r];
                    if (row == null)
                    {
                        typed.Add(null);
                        continue;
                    }
                    var cells = new QuoteExcelCell[row.Length];
                    for (int c = 0; c < row.Length; c++)
                        cells[c] = QuoteExcelCell.TextCell(row[c]);
                    typed.Add(cells);
                }
            }
            return Import(typed, map, useProductCode, useTwoUnits, activeItems, activeUnits, getStockBalance);
        }

        /// <summary>
        /// Kiểm tra toàn bộ dòng dữ liệu Excel và dựng danh sách <see cref="StockTakeLine"/> (không gộp dòng).
        /// - Dòng trống mã/tên: bỏ qua.
        /// - Có bất kỳ lỗi nào (mã/tên lạ, đơn vị lạ, đơn vị không thuộc mặt hàng, số lượng thực tế trống/không đọc được/âm):
        ///   gom đủ lỗi, trả Ok = false và Lines rỗng (hủy cả lần nhập).
        /// - Số lượng thực tế quá 2 số lẻ làm tròn AwayFromZero về 2 chữ số lẻ như ô nhập tay trên lưới.
        /// - Tính quy đổi và chênh lệch qua <see cref="StockTakeRules.RecalcLine"/>.
        /// </summary>
        public static StockTakeExcelImportResult Import(
            IList<QuoteExcelCell[]> rows,
            StockTakeExcelColumnMap map,
            bool useProductCode,
            bool useTwoUnits,
            IList<StockTakeProductItem> activeItems,
            IList<LookupItem> activeUnits,
            Func<string, decimal> getStockBalance)
        {
            var result = new StockTakeExcelImportResult();
            string mapError = ValidateMapping(map, useProductCode);
            if (mapError != null)
            {
                result.Ok = false;
                result.Errors.Add(mapError);
                return result;
            }

            Dictionary<string, StockTakeProductItem> itemByKey = BuildItemLookup(activeItems, useProductCode);
            Dictionary<string, LookupItem> unitByName = BuildUnitLookup(activeUnits);
            var stockCache = new Dictionary<string, decimal>(StringComparer.Ordinal);
            var parsed = new List<StockTakeLine>();

            if (rows != null)
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    QuoteExcelCell[] row = rows[i];
                    string itemKey = ReadCellText(row, map.ItemCol).Trim();
                    if (itemKey.Length == 0)
                        continue;

                    bool rowHasError = false;

                    StockTakeProductItem item;
                    bool itemFound = itemByKey.TryGetValue(itemKey, out item);
                    if (!itemFound)
                    {
                        result.Errors.Add(QuoteText.ItemNotFound(itemKey));
                        rowHasError = true;
                    }

                    decimal rawActualQty = 0m;
                    QuoteExcelCell qtyCell = ReadCell(row, map.ActualQtyCol);
                    string rawQty = (qtyCell == null ? "" : (qtyCell.Text ?? "")).Trim();
                    if (rawQty.Length == 0)
                    {
                        result.Errors.Add(string.Format("Số lượng thực tế của mặt hàng '{0}' không được để trống", itemKey));
                        rowHasError = true;
                    }
                    else if (!QuoteExcelImporter.TryParseExcelNumber(qtyCell, false, out rawActualQty))
                    {
                        result.Errors.Add(QuoteText.ExcelInvalidNumber(rawQty, "Số lượng thực tế", itemKey));
                        rowHasError = true;
                    }
                    else if (rawActualQty < 0m)
                    {
                        result.Errors.Add(QuoteText.ExcelInvalidValue(rawQty, "Số lượng thực tế", itemKey));
                        rowHasError = true;
                    }
                    else
                    {
                        rawActualQty = Math.Round(rawActualQty, 2, MidpointRounding.AwayFromZero);
                    }

                    string unitId = itemFound ? item.UnitId : null;
                    string unitName = itemFound ? (item.UnitName ?? "") : "";
                    if (itemFound && useTwoUnits && map.UnitCol >= 0)
                    {
                        string unitText = ReadCellText(row, map.UnitCol).Trim();
                        if (unitText.Length > 0)
                        {
                            LookupItem unit;
                            if (!unitByName.TryGetValue(unitText, out unit))
                            {
                                result.Errors.Add(QuoteText.UnitNotFound(unitText, itemKey));
                                rowHasError = true;
                            }
                            else if (string.Equals(unit.Id, item.UnitId, StringComparison.Ordinal))
                            {
                                unitId = item.UnitId;
                                unitName = item.UnitName ?? unit.Name ?? "";
                            }
                            else if (item.HasTwoUnits && string.Equals(unit.Id, item.BigUnitId, StringComparison.Ordinal))
                            {
                                unitId = item.BigUnitId;
                                unitName = item.BigUnitName ?? unit.Name ?? "";
                            }
                            else
                            {
                                result.Errors.Add(QuoteText.ItemNoUnit(itemKey, unitText));
                                rowHasError = true;
                            }
                        }
                    }

                    if (rowHasError)
                        continue;

                    decimal systemQty;
                    if (!stockCache.TryGetValue(item.Id, out systemQty))
                    {
                        systemQty = getStockBalance != null ? getStockBalance(item.Id) : 0m;
                        stockCache[item.Id] = systemQty;
                    }

                    var line = new StockTakeLine
                    {
                        ProductId = item.Id,
                        ProductCode = item.Code ?? "",
                        ProductName = item.Name ?? "",
                        UnitId = unitId,
                        UnitName = unitName,
                        BaseUnitId = item.UnitId,
                        BaseUnitName = item.UnitName ?? "",
                        BigUnitId = item.BigUnitId,
                        BigUnitName = item.BigUnitName ?? "",
                        QuyDoi = item.QuyDoi,
                        SystemQuantity = systemQty,
                        RawActualQuantity = rawActualQty,
                        Note = ""
                    };
                    StockTakeRules.RecalcLine(line);
                    parsed.Add(line);
                }
            }

            if (result.Errors.Count > 0)
            {
                result.Ok = false;
                result.Lines.Clear();
                return result;
            }

            result.Ok = true;
            result.Lines = parsed;
            return result;
        }

        private static int FindBestColumn(IList<string> headers, string[] keywords, HashSet<int> used)
        {
            for (int k = 0; k < keywords.Length; k++)
            {
                string kw = keywords[k];
                for (int i = 0; i < headers.Count; i++)
                {
                    if (used.Contains(i))
                        continue;
                    string h = (headers[i] ?? "").Trim().ToLowerInvariant();
                    if (h.Length == 0)
                        continue;
                    if (h.IndexOf(kw, StringComparison.Ordinal) >= 0)
                        return i;
                }
            }
            return -1;
        }

        private static Dictionary<string, StockTakeProductItem> BuildItemLookup(
            IList<StockTakeProductItem> items,
            bool useProductCode)
        {
            var dict = new Dictionary<string, StockTakeProductItem>(StringComparer.OrdinalIgnoreCase);
            if (items == null)
                return dict;
            for (int i = 0; i < items.Count; i++)
            {
                StockTakeProductItem item = items[i];
                if (item == null)
                    continue;
                string key = ((useProductCode ? item.Code : item.Name) ?? "").Trim();
                if (key.Length > 0 && !dict.ContainsKey(key))
                    dict[key] = item;
            }
            return dict;
        }

        private static Dictionary<string, LookupItem> BuildUnitLookup(IList<LookupItem> units)
        {
            var dict = new Dictionary<string, LookupItem>(StringComparer.OrdinalIgnoreCase);
            if (units == null)
                return dict;
            for (int i = 0; i < units.Count; i++)
            {
                LookupItem u = units[i];
                if (u == null)
                    continue;
                string key = (u.Name ?? "").Trim();
                if (key.Length > 0 && !dict.ContainsKey(key))
                    dict[key] = u;
            }
            return dict;
        }

        private static QuoteExcelCell ReadCell(QuoteExcelCell[] row, int colIndex)
        {
            if (row == null || colIndex < 0 || colIndex >= row.Length)
                return null;
            return row[colIndex];
        }

        private static string ReadCellText(QuoteExcelCell[] row, int colIndex)
        {
            QuoteExcelCell cell = ReadCell(row, colIndex);
            return cell == null ? "" : (cell.Text ?? "");
        }
    }
}
