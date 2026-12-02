using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Phần phân tích trường lookup, số và boolean của <see cref="ProductQuickAddService"/>.</summary>
    public static partial class ProductQuickAddService
    {
        private static readonly CultureInfo ViCulture = new CultureInfo("vi-VN");

        private static void ResolveGroup(
            QuoteExcelCell[] rawRow,
            IDictionary<ProductExcelField, int> columnMap,
            ProductQuickAddCommonValues common,
            Dictionary<string, ProductGroupRow> groupByName,
            ProductQuickAddParsedRow parsed,
            HashSet<string> newGroupKeys,
            List<string> newGroupNames,
            out string groupCodePrefix)
        {
            groupCodePrefix = "";
            string raw = ProductText.NormalizeName(ReadText(rawRow, columnMap, ProductExcelField.GroupName));
            if (raw.Length == 0 && common.UseGroup)
            {
                if (!string.IsNullOrEmpty(common.GroupId))
                {
                    ProductGroupRow foundById = FindGroupById(groupByName.Values, common.GroupId);
                    if (foundById != null)
                    {
                        parsed.Product.GroupId = foundById.Id;
                        parsed.ResolvedGroupName = foundById.Name;
                        parsed.DisplayValues[ProductExcelField.GroupName] = foundById.Name;
                        groupCodePrefix = foundById.Code ?? "";
                        return;
                    }
                }
                raw = ProductText.NormalizeName(common.GroupName);
            }

            parsed.DisplayValues[ProductExcelField.GroupName] = raw;
            if (raw.Length == 0)
                return;
            if (raw.Length > ProductQuickAddText.MaxTextLength)
            {
                parsed.Errors.Add(ProductQuickAddText.FieldTooLong("Nhóm mặt hàng", ProductQuickAddText.MaxTextLength));
                return;
            }

            ProductGroupRow existing;
            if (groupByName.TryGetValue(raw, out existing))
            {
                parsed.Product.GroupId = existing.Id;
                parsed.ResolvedGroupName = existing.Name;
                parsed.DisplayValues[ProductExcelField.GroupName] = existing.Name;
                groupCodePrefix = existing.Code ?? "";
            }
            else
            {
                parsed.Product.GroupId = null;
                parsed.ResolvedGroupName = raw;
                parsed.NeedsNewGroup = true;
                if (newGroupKeys.Add(raw))
                    newGroupNames.Add(raw);
            }
        }

        private static void ResolveType(
            QuoteExcelCell[] rawRow,
            IDictionary<ProductExcelField, int> columnMap,
            ProductQuickAddCommonValues common,
            Dictionary<string, ProductTypeInfo> typeByName,
            ProductQuickAddParsedRow parsed)
        {
            string raw = ProductText.NormalizeName(ReadText(rawRow, columnMap, ProductExcelField.TypeName));
            if (raw.Length == 0 && common.UseType)
            {
                if (!string.IsNullOrEmpty(common.TypeId))
                {
                    ProductTypeInfo byId = FindTypeById(typeByName.Values, common.TypeId);
                    if (byId != null)
                    {
                        parsed.Product.TypeId = byId.Id;
                        parsed.DisplayValues[ProductExcelField.TypeName] = byId.Name;
                        return;
                    }
                }
                raw = ProductText.NormalizeName(common.TypeName);
            }

            parsed.DisplayValues[ProductExcelField.TypeName] = raw;
            if (raw.Length == 0)
            {
                parsed.Errors.Add(ProductQuickAddText.TypeEmpty);
                return;
            }

            ProductTypeInfo matched;
            if (!typeByName.TryGetValue(raw, out matched))
            {
                parsed.Errors.Add(ProductQuickAddText.TypeNotFound(raw));
                return;
            }
            parsed.Product.TypeId = matched.Id;
            parsed.DisplayValues[ProductExcelField.TypeName] = matched.Name;
        }

        private static void ResolveUnit(
            QuoteExcelCell[] rawRow,
            IDictionary<ProductExcelField, int> columnMap,
            ProductExcelField field,
            bool useCommon,
            string commonId,
            string commonName,
            Dictionary<string, LookupItem> unitByName,
            ProductQuickAddParsedRow parsed,
            bool isBigUnit,
            HashSet<string> newUnitKeys,
            List<string> newUnitNames)
        {
            string raw = ProductText.NormalizeName(ReadText(rawRow, columnMap, field));
            if (raw.Length == 0 && useCommon)
            {
                if (!string.IsNullOrEmpty(commonId))
                {
                    LookupItem byId = FindLookupById(unitByName.Values, commonId);
                    if (byId != null)
                    {
                        AssignUnit(parsed, isBigUnit, byId.Id, byId.Name, false);
                        parsed.DisplayValues[field] = byId.Name;
                        return;
                    }
                }
                raw = ProductText.NormalizeName(commonName);
            }

            parsed.DisplayValues[field] = raw;
            if (raw.Length == 0)
                return;
            ProductExcelFieldSpec spec = ProductQuickAddSchema.GetSpec(field);
            if (raw.Length > ProductQuickAddText.MaxTextLength)
            {
                parsed.Errors.Add(ProductQuickAddText.FieldTooLong(spec != null ? spec.Header : "Đơn vị tính", ProductQuickAddText.MaxTextLength));
                return;
            }

            LookupItem existing;
            if (unitByName.TryGetValue(raw, out existing))
            {
                AssignUnit(parsed, isBigUnit, existing.Id, existing.Name, false);
                parsed.DisplayValues[field] = existing.Name;
            }
            else
            {
                AssignUnit(parsed, isBigUnit, null, raw, true);
                if (newUnitKeys.Add(raw))
                    newUnitNames.Add(raw);
            }
        }

        private static void AssignUnit(ProductQuickAddParsedRow parsed, bool isBigUnit, string id, string name, bool isNew)
        {
            if (isBigUnit)
            {
                parsed.Product.BigUnitId = id;
                parsed.ResolvedBigUnitName = name;
                parsed.NeedsNewBigUnit = isNew;
            }
            else
            {
                parsed.Product.UnitId = id;
                parsed.ResolvedUnitName = name;
                parsed.NeedsNewUnit = isNew;
            }
        }

        private static void ResolveConsignment(
            QuoteExcelCell[] rawRow,
            IDictionary<ProductExcelField, int> columnMap,
            ProductQuickAddCommonValues common,
            Dictionary<string, LookupItem> consignByName,
            ProductQuickAddParsedRow parsed)
        {
            string raw = ProductText.NormalizeName(ReadText(rawRow, columnMap, ProductExcelField.ConsignmentName));
            if (raw.Length == 0 && common.UseConsignment)
            {
                if (!string.IsNullOrEmpty(common.ConsignmentId))
                {
                    LookupItem byId = FindLookupById(consignByName.Values, common.ConsignmentId);
                    if (byId != null)
                    {
                        parsed.Product.ConsignmentId = byId.Id;
                        parsed.DisplayValues[ProductExcelField.ConsignmentName] = byId.Name;
                        return;
                    }
                }
                raw = ProductText.NormalizeName(common.ConsignmentName);
            }

            parsed.DisplayValues[ProductExcelField.ConsignmentName] = raw;
            if (raw.Length == 0)
            {
                parsed.Product.ConsignmentId = null;
                return;
            }

            LookupItem matched;
            if (!consignByName.TryGetValue(raw, out matched))
            {
                parsed.Errors.Add(ProductQuickAddText.ConsignmentNotFound(raw));
                return;
            }
            parsed.Product.ConsignmentId = matched.Id;
            parsed.DisplayValues[ProductExcelField.ConsignmentName] = matched.Name;
        }

        private static bool ParseDecimalField(
            QuoteExcelCell[] rawRow,
            IDictionary<ProductExcelField, int> columnMap,
            ProductExcelField field,
            bool allowThousands,
            bool useCommon,
            decimal commonValue,
            bool max100,
            ProductQuickAddParsedRow parsed,
            out decimal value)
        {
            decimal? nullable;
            if (!ParseNullableDecimalField(rawRow, columnMap, field, allowThousands, useCommon, commonValue, max100, parsed, out nullable))
            {
                value = 0m;
                return false;
            }
            value = nullable ?? 0m;
            if (!nullable.HasValue)
                parsed.DisplayValues[field] = FormatNumber(0m);
            return true;
        }

        private static bool ParseNullableDecimalField(
            QuoteExcelCell[] rawRow,
            IDictionary<ProductExcelField, int> columnMap,
            ProductExcelField field,
            bool allowThousands,
            bool useCommon,
            decimal commonValue,
            bool max100,
            ProductQuickAddParsedRow parsed,
            out decimal? value)
        {
            value = null;
            ProductExcelFieldSpec spec = ProductQuickAddSchema.GetSpec(field);
            string header = spec != null ? spec.Header : field.ToString();

            QuoteExcelCell cell = ReadCell(rawRow, columnMap, field);
            string raw = cell == null ? "" : (cell.Text ?? "").Trim();
            if (raw.Length == 0)
            {
                if (useCommon)
                {
                    if (commonValue < 0m)
                    {
                        parsed.DisplayValues[field] = FormatNumber(commonValue);
                        parsed.Errors.Add(ProductQuickAddText.NegativeValue(header));
                        return false;
                    }
                    if (max100 && commonValue > 100m)
                    {
                        parsed.DisplayValues[field] = FormatNumber(commonValue);
                        parsed.Errors.Add(ProductQuickAddText.DiscountOutOfRange(header));
                        return false;
                    }
                    value = commonValue;
                    parsed.DisplayValues[field] = FormatNumber(commonValue);
                    return true;
                }
                parsed.DisplayValues[field] = "";
                return true;
            }

            decimal parsedNum;
            if (!QuoteExcelImporter.TryParseExcelNumber(cell, allowThousands, out parsedNum))
            {
                parsed.DisplayValues[field] = raw;
                parsed.Errors.Add(ProductQuickAddText.InvalidNumber(raw, header));
                return false;
            }
            if (parsedNum < 0m)
            {
                parsed.DisplayValues[field] = FormatNumber(parsedNum);
                parsed.Errors.Add(ProductQuickAddText.NegativeValue(header));
                return false;
            }
            if (max100 && parsedNum > 100m)
            {
                parsed.DisplayValues[field] = FormatNumber(parsedNum);
                parsed.Errors.Add(ProductQuickAddText.DiscountOutOfRange(header));
                return false;
            }

            value = parsedNum;
            parsed.DisplayValues[field] = FormatNumber(parsedNum);
            return true;
        }

        private static bool ParseBoolField(
            QuoteExcelCell[] rawRow,
            IDictionary<ProductExcelField, int> columnMap,
            ProductExcelField field,
            bool useCommon,
            bool commonValue,
            ProductQuickAddParsedRow parsed,
            out bool value)
        {
            value = false;
            QuoteExcelCell cell = ReadCell(rawRow, columnMap, field);
            string raw = cell == null ? "" : (cell.Text ?? "").Trim();
            if (raw.Length == 0)
            {
                value = useCommon ? commonValue : false;
                parsed.DisplayValues[field] = value ? "Có" : "Không";
                return true;
            }

            if (!TryParseBool(raw, out value))
            {
                ProductExcelFieldSpec spec = ProductQuickAddSchema.GetSpec(field);
                parsed.DisplayValues[field] = raw;
                parsed.Errors.Add(ProductQuickAddText.InvalidBool(raw, spec != null ? spec.Header : field.ToString()));
                return false;
            }
            parsed.DisplayValues[field] = value ? "Có" : "Không";
            return true;
        }

        public static bool TryParseBool(string raw, out bool value)
        {
            value = false;
            string key = ProductQuickAddText.FoldKey(raw);
            if (key.Length == 0)
                return true;
            switch (key)
            {
                case "1":
                case "30":
                case "true":
                case "co":
                case "yes":
                case "y":
                case "x":
                    value = true;
                    return true;
                case "0":
                case "false":
                case "khong":
                case "no":
                case "n":
                    value = false;
                    return true;
                default:
                    return false;
            }
        }

        private static QuoteExcelCell ReadCell(QuoteExcelCell[] row, IDictionary<ProductExcelField, int> map, ProductExcelField field)
        {
            if (row == null || map == null)
                return null;
            int idx;
            if (!map.TryGetValue(field, out idx) || idx < 0 || idx >= row.Length)
                return null;
            return row[idx];
        }

        private static string ReadText(QuoteExcelCell[] row, IDictionary<ProductExcelField, int> map, ProductExcelField field)
        {
            QuoteExcelCell c = ReadCell(row, map, field);
            return c == null ? "" : (c.Text ?? "");
        }

        private static string FormatNumber(decimal v)
        {
            return v.ToString("#,##0.##", ViCulture);
        }

        private static Dictionary<string, ProductGroupRow> BuildGroupLookup(IList<ProductGroupRow> groups)
        {
            var dict = new Dictionary<string, ProductGroupRow>(StringComparer.OrdinalIgnoreCase);
            if (groups == null) return dict;
            for (int i = 0; i < groups.Count; i++)
            {
                ProductGroupRow g = groups[i];
                if (g == null) continue;
                string k = ProductText.NormalizeName(g.Name);
                if (k.Length > 0 && !dict.ContainsKey(k))
                    dict[k] = g;
            }
            return dict;
        }

        private static Dictionary<string, LookupItem> BuildLookupMap(IList<LookupItem> items)
        {
            var dict = new Dictionary<string, LookupItem>(StringComparer.OrdinalIgnoreCase);
            if (items == null) return dict;
            for (int i = 0; i < items.Count; i++)
            {
                LookupItem item = items[i];
                if (item == null) continue;
                string k = ProductText.NormalizeName(item.Name);
                if (k.Length > 0 && !dict.ContainsKey(k))
                    dict[k] = item;
            }
            return dict;
        }

        private static Dictionary<string, ProductTypeInfo> BuildTypeLookup(IList<ProductTypeInfo> types)
        {
            var dict = new Dictionary<string, ProductTypeInfo>(StringComparer.OrdinalIgnoreCase);
            if (types == null) return dict;
            for (int i = 0; i < types.Count; i++)
            {
                ProductTypeInfo t = types[i];
                if (t == null) continue;
                string k = ProductText.NormalizeName(t.Name);
                if (k.Length > 0 && !dict.ContainsKey(k))
                    dict[k] = t;
            }
            return dict;
        }

        private static ProductGroupRow FindGroupById(IEnumerable<ProductGroupRow> items, string id)
        {
            foreach (ProductGroupRow g in items)
                if (string.Equals(g.Id, id, StringComparison.Ordinal))
                    return g;
            return null;
        }

        private static ProductTypeInfo FindTypeById(IEnumerable<ProductTypeInfo> items, string id)
        {
            foreach (ProductTypeInfo t in items)
                if (string.Equals(t.Id, id, StringComparison.Ordinal))
                    return t;
            return null;
        }

        private static LookupItem FindLookupById(IEnumerable<LookupItem> items, string id)
        {
            foreach (LookupItem item in items)
                if (string.Equals(item.Id, id, StringComparison.Ordinal))
                    return item;
            return null;
        }
    }
}
