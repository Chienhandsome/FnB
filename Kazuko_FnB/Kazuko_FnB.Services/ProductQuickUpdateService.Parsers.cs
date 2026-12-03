using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Phân tích giá trị từng ô, thuộc tính chung và dựng bảng tra cứu cho Cập nhật nhanh mặt hàng.</summary>
    public sealed partial class ProductQuickUpdateService
    {
        private static string ParseCellValue(
            ProductQuickUpdateFieldSpec spec,
            QuoteExcelCell cell,
            string rawText,
            Dictionary<string, LookupItem> groupByName,
            Dictionary<string, ProductTypeInfo> typeByName,
            Dictionary<string, LookupItem> unitByName,
            out object parsedValue)
        {
            parsedValue = null;
            switch (spec.Kind)
            {
                case ProductQuickUpdateFieldKind.Lookup:
                    if (spec.Field == ProductQuickUpdateField.Group)
                    {
                        LookupItem g;
                        if (!groupByName.TryGetValue(rawText, out g))
                            return ProductQuickUpdateText.NotFound(spec.DisplayName, rawText);
                        parsedValue = g.Id;
                        return null;
                    }
                    if (spec.Field == ProductQuickUpdateField.Type)
                    {
                        ProductTypeInfo t;
                        if (!typeByName.TryGetValue(rawText, out t))
                            return ProductQuickUpdateText.NotFound(spec.DisplayName, rawText);
                        parsedValue = t.Id;
                        return null;
                    }
                    LookupItem u;
                    if (!unitByName.TryGetValue(rawText, out u))
                        return ProductQuickUpdateText.NotFound(spec.DisplayName, rawText);
                    parsedValue = u.Id;
                    return null;

                case ProductQuickUpdateFieldKind.Money:
                case ProductQuickUpdateFieldKind.Quantity:
                    decimal num;
                    bool allowThousands = spec.Kind == ProductQuickUpdateFieldKind.Money;
                    if (!QuoteExcelImporter.TryParseExcelNumber(cell, allowThousands, out num))
                        return ProductQuickUpdateText.InvalidNumber(spec.DisplayName, rawText);
                    if (num < 0m)
                        return ProductQuickUpdateText.NegativeNumber(spec.DisplayName, rawText);
                    parsedValue = num;
                    return null;

                case ProductQuickUpdateFieldKind.Bool:
                    bool flag;
                    if (!TryParseBool(rawText, out flag))
                        return ProductQuickUpdateText.InvalidBool(spec.DisplayName, rawText);
                    parsedValue = flag ? 30 : 0;
                    return null;

                case ProductQuickUpdateFieldKind.Text:
                    if (rawText.Length > 255)
                        return "Trường '" + spec.DisplayName + "' vượt quá 255 ký tự!";
                    parsedValue = rawText;
                    return null;
            }
            return null;
        }

        private static string ValidateCommonValue(ProductQuickUpdateFieldSpec spec, object commonVal, out object resolved)
        {
            resolved = null;
            switch (spec.Kind)
            {
                case ProductQuickUpdateFieldKind.Lookup:
                    string id = Convert.ToString(commonVal, CultureInfo.InvariantCulture);
                    if (string.IsNullOrEmpty(id))
                        return ProductQuickUpdateText.RequiredEmpty(spec.DisplayName);
                    resolved = id;
                    return null;

                case ProductQuickUpdateFieldKind.Money:
                case ProductQuickUpdateFieldKind.Quantity:
                    decimal dec = commonVal == null ? 0m : Convert.ToDecimal(commonVal, CultureInfo.InvariantCulture);
                    if (dec < 0m)
                        return ProductQuickUpdateText.NegativeNumber(spec.DisplayName, dec.ToString(CultureInfo.InvariantCulture));
                    resolved = dec;
                    return null;

                case ProductQuickUpdateFieldKind.Bool:
                    bool b = commonVal is bool && (bool)commonVal;
                    resolved = b ? 30 : 0;
                    return null;

                case ProductQuickUpdateFieldKind.Text:
                    string txt = (Convert.ToString(commonVal, CultureInfo.InvariantCulture) ?? "").Trim();
                    if (txt.Length > 255)
                        return "Trường '" + spec.DisplayName + "' vượt quá 255 ký tự!";
                    resolved = txt;
                    return null;
            }
            return null;
        }

        private static bool TryParseBool(string text, out bool value)
        {
            string folded = CatalogRepository.Fold(text ?? "");
            if (folded == "1" || folded == "30" || folded == "true" || folded == "co" || folded == "x" || folded == "yes" || text == "✓")
            {
                value = true;
                return true;
            }
            if (folded == "0" || folded == "false" || folded == "khong" || folded == "no" || folded == "-")
            {
                value = false;
                return true;
            }
            value = false;
            return false;
        }

        private static QuoteExcelCell ReadCell(QuoteExcelCell[] row, int index)
        {
            if (row == null || index < 0 || index >= row.Length)
                return null;
            return row[index];
        }

        private static Dictionary<string, List<ProductRow>> BuildProductMap(IList<ProductRow> products)
        {
            var map = new Dictionary<string, List<ProductRow>>(StringComparer.OrdinalIgnoreCase);
            if (products == null)
                return map;
            for (int i = 0; i < products.Count; i++)
            {
                string key = ProductText.NormalizeName(products[i].Name);
                if (key.Length == 0)
                    continue;
                List<ProductRow> bucket;
                if (!map.TryGetValue(key, out bucket))
                {
                    bucket = new List<ProductRow>();
                    map[key] = bucket;
                }
                bucket.Add(products[i]);
            }
            return map;
        }

        private static Dictionary<string, LookupItem> BuildLookupMap(IList<LookupItem> items)
        {
            var map = new Dictionary<string, LookupItem>(StringComparer.OrdinalIgnoreCase);
            if (items == null)
                return map;
            for (int i = 0; i < items.Count; i++)
            {
                string key = ProductText.NormalizeName(items[i].Name);
                if (key.Length > 0 && !map.ContainsKey(key))
                    map[key] = items[i];
            }
            return map;
        }

        private static Dictionary<string, ProductTypeInfo> BuildTypeMap(IList<ProductTypeInfo> types)
        {
            var map = new Dictionary<string, ProductTypeInfo>(StringComparer.OrdinalIgnoreCase);
            if (types == null)
                return map;
            for (int i = 0; i < types.Count; i++)
            {
                string key = ProductText.NormalizeName(types[i].Name);
                if (key.Length > 0 && !map.ContainsKey(key))
                    map[key] = types[i];
            }
            return map;
        }

        private static Dictionary<string, ProductTypeInfo> BuildTypeIdMap(IList<ProductTypeInfo> types)
        {
            var map = new Dictionary<string, ProductTypeInfo>(StringComparer.Ordinal);
            if (types == null)
                return map;
            for (int i = 0; i < types.Count; i++)
            {
                if (!string.IsNullOrEmpty(types[i].Id) && !map.ContainsKey(types[i].Id))
                    map[types[i].Id] = types[i];
            }
            return map;
        }
    }
}
