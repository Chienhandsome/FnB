using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.MilkTea
{
    /// <summary>
    /// Chuyển danh sách <see cref="ServiceMenuItem"/> cho màn bán hàng bản trà sữa
    /// (docs/specs/kivaro-tra-sua/giao-dien.md §2):
    /// ẩn mặt hàng size và topping, thay bằng một dòng cho mỗi món gốc đang dùng (nhóm hàng của size mặc định,
    /// giá thấp nhất của từng mức giá, lưu danh sách mã/tên size để tìm và nhận diện quét đúng mã size).
    /// Catalog rỗng trả nguyên danh sách cũ.
    /// </summary>
    public static class MilkTeaMenuBuilder
    {
        public static List<ServiceMenuItem> Build(IList<ServiceMenuItem> rawItems, MilkTeaCatalogSnapshot catalog)
        {
            if (rawItems == null)
                return new List<ServiceMenuItem>();
            if (IsCatalogEmpty(catalog))
                return new List<ServiceMenuItem>(rawItems);

            var hiddenIds = new HashSet<string>(StringComparer.Ordinal);
            if (catalog.Toppings != null)
            {
                for (int i = 0; i < catalog.Toppings.Count; i++)
                {
                    MilkTeaTopping top = catalog.Toppings[i];
                    if (top != null && !string.IsNullOrWhiteSpace(top.ProductId))
                        hiddenIds.Add(top.ProductId.Trim());
                }
            }
            if (catalog.Products != null)
            {
                for (int i = 0; i < catalog.Products.Count; i++)
                {
                    MilkTeaProduct prod = catalog.Products[i];
                    if (prod == null || prod.Sizes == null)
                        continue;
                    for (int j = 0; j < prod.Sizes.Count; j++)
                    {
                        MilkTeaSize sz = prod.Sizes[j];
                        if (sz != null && !string.IsNullOrWhiteSpace(sz.ProductId))
                            hiddenIds.Add(sz.ProductId.Trim());
                    }
                }
            }

            var rawById = new Dictionary<string, ServiceMenuItem>(rawItems.Count, StringComparer.Ordinal);
            var result = new List<ServiceMenuItem>(rawItems.Count);
            for (int i = 0; i < rawItems.Count; i++)
            {
                ServiceMenuItem item = rawItems[i];
                if (item == null)
                    continue;
                if (!string.IsNullOrEmpty(item.Id) && !rawById.ContainsKey(item.Id))
                    rawById[item.Id] = item;
                if (!hiddenIds.Contains(item.Id ?? ""))
                    result.Add(item);
            }

            if (catalog.Products == null || catalog.Products.Count == 0)
                return result;

            var activeProducts = new List<MilkTeaProduct>();
            for (int i = 0; i < catalog.Products.Count; i++)
            {
                MilkTeaProduct p = catalog.Products[i];
                if (p != null && p.IsActive && p.Sizes != null && p.Sizes.Count > 0)
                    activeProducts.Add(p);
            }
            activeProducts.Sort(delegate (MilkTeaProduct a, MilkTeaProduct b)
            {
                int c = a.SortOrder.CompareTo(b.SortOrder);
                return c != 0 ? c : AppCulture.Vi.CompareInfo.Compare(a.Name ?? "", b.Name ?? "", CompareOptions.IgnoreCase);
            });

            for (int i = 0; i < activeProducts.Count; i++)
            {
                ServiceMenuItem parentItem = BuildParentMenuItem(activeProducts[i], rawById);
                if (parentItem != null)
                    result.Add(parentItem);
            }

            return result;
        }

        /// <summary>
        /// Kiểm tra chữ tìm (sau khi cắt khoảng trắng) có khớp ĐÚNG mã của một size trên món gốc hay không;
        /// khớp thì trả ProductId (DMATHANG.ID) của size đó để mở hộp chọn sẵn size, ngược lại trả null.
        /// </summary>
        public static string MatchExactSizeProductId(ServiceMenuItem item, string searchText)
        {
            if (item == null || !item.IsMilkTeaProduct || item.MilkTeaSizes == null || string.IsNullOrWhiteSpace(searchText))
                return null;
            string q = searchText.Trim();
            for (int i = 0; i < item.MilkTeaSizes.Count; i++)
            {
                MilkTeaSizeMenuEntry sz = item.MilkTeaSizes[i];
                if (sz == null || string.IsNullOrWhiteSpace(sz.Code))
                    continue;
                if (string.Equals(sz.Code.Trim(), q, StringComparison.OrdinalIgnoreCase))
                    return sz.ProductId;
            }
            return null;
        }

        /// <summary>
        /// Định dạng giá hiển thị trên danh sách món: món gốc có các size khác giá ở mức giá hiện tại
        /// hiện "từ 30,000"; cùng giá hoặc món thường hiện số bình thường.
        /// </summary>
        public static string FormatPriceText(ServiceMenuItem item, string areaPriceLevelId, int decimalPlaces = 0)
        {
            if (item == null)
                return "";
            if (item.IsMilkTeaProduct && item.MilkTeaSizes != null && item.MilkTeaSizes.Count > 1)
            {
                decimal minPrice = decimal.MaxValue;
                decimal maxPrice = decimal.MinValue;
                for (int i = 0; i < item.MilkTeaSizes.Count; i++)
                {
                    MilkTeaSizeMenuEntry sz = item.MilkTeaSizes[i];
                    if (sz == null)
                        continue;
                    decimal p = ResolveSizeAreaPrice(sz, areaPriceLevelId);
                    if (p < minPrice) minPrice = p;
                    if (p > maxPrice) maxPrice = p;
                }
                if (minPrice <= maxPrice)
                {
                    string formatted = NumberInput.FormatForDisplay(minPrice, decimalPlaces, true);
                    return minPrice != maxPrice ? "từ " + formatted : formatted;
                }
            }
            return NumberInput.FormatForDisplay(OrderCalculator.ResolveAreaPrice(item, areaPriceLevelId), decimalPlaces, true);
        }

        /// <summary>
        /// True khi <paramref name="line"/> là dòng con topping của một dòng ly trà sữa (không hiện riêng trên lưới đơn).
        /// Dòng con của combo thường (Combo, ComboOpen) trả false nên vẫn hiện như cũ.
        /// </summary>
        public static bool IsHiddenToppingChild(ServiceOrderLine line, IList<ServiceOrderLine> allLines)
        {
            if (line == null || !line.IsComboChild || string.IsNullOrEmpty(line.ComboParentId) || allLines == null)
                return false;
            for (int i = 0; i < allLines.Count; i++)
            {
                ServiceOrderLine parent = allLines[i];
                if (parent != null && !parent.IsComboChild && string.Equals(parent.ComboId, line.ComboParentId, StringComparison.Ordinal))
                    return MilkTeaLineRules.IsCupParentCandidate(parent);
            }
            return false;
        }

        /// <summary>Thông báo chặn gọi món size trà sữa từ điện thoại order (docs/specs/kivaro-tra-sua/nghiem-thu.md Q1).</summary>
        public const string RemoteOrderCounterOnlyMessage = "Món này gọi tại quầy";

        /// <summary>
        /// Kiểm tra một mặt hàng có đang khai báo làm size trà sữa để chặn gọi từ điện thoại order hay không.
        /// Trả null nếu không bị chặn hoặc không phải bản trà sữa.
        /// </summary>
        public static string CheckRemoteOrderProductBlocked(string databasePath, string productId, bool isMilkTeaEnabled)
        {
            if (!isMilkTeaEnabled || string.IsNullOrWhiteSpace(databasePath) || string.IsNullOrWhiteSpace(productId))
                return null;
            HashSet<string> sizeIds = new MilkTeaRepository(databasePath).LoadDeclaredSizeProductIds();
            return sizeIds.Contains(productId.Trim()) ? RemoteOrderCounterOnlyMessage : null;
        }

        /// <summary>Tìm món gốc trong bản chụp khai báo theo mã mặt hàng của một size.</summary>
        public static MilkTeaProduct FindProductBySizeProductId(MilkTeaCatalogSnapshot catalog, string sizeProductId)
        {
            if (catalog == null || catalog.Products == null || string.IsNullOrEmpty(sizeProductId))
                return null;
            for (int i = 0; i < catalog.Products.Count; i++)
            {
                MilkTeaProduct p = catalog.Products[i];
                if (p == null || p.Sizes == null)
                    continue;
                for (int j = 0; j < p.Sizes.Count; j++)
                {
                    if (p.Sizes[j] != null && string.Equals(p.Sizes[j].ProductId, sizeProductId, StringComparison.Ordinal))
                        return p;
                }
            }
            return null;
        }

        // ------------------------------------------------------------------ Helpers

        private static bool IsCatalogEmpty(MilkTeaCatalogSnapshot catalog)
        {
            if (catalog == null)
                return true;
            bool hasProducts = catalog.Products != null && catalog.Products.Count > 0;
            bool hasToppings = catalog.Toppings != null && catalog.Toppings.Count > 0;
            return !hasProducts && !hasToppings;
        }

        private static ServiceMenuItem BuildParentMenuItem(
            MilkTeaProduct product,
            Dictionary<string, ServiceMenuItem> rawById)
        {
            var matchedSizes = new List<KeyValuePair<MilkTeaSize, ServiceMenuItem>>();
            for (int i = 0; i < product.Sizes.Count; i++)
            {
                MilkTeaSize sz = product.Sizes[i];
                if (sz == null || string.IsNullOrWhiteSpace(sz.ProductId))
                    continue;
                ServiceMenuItem raw;
                if (rawById.TryGetValue(sz.ProductId.Trim(), out raw) && raw != null)
                    matchedSizes.Add(new KeyValuePair<MilkTeaSize, ServiceMenuItem>(sz, raw));
            }
            if (matchedSizes.Count == 0)
                return null;

            matchedSizes.Sort(delegate (KeyValuePair<MilkTeaSize, ServiceMenuItem> a, KeyValuePair<MilkTeaSize, ServiceMenuItem> b)
            {
                int c = a.Key.SortOrder.CompareTo(b.Key.SortOrder);
                return c != 0 ? c : AppCulture.Vi.CompareInfo.Compare(a.Key.SizeName ?? "", b.Key.SizeName ?? "", CompareOptions.IgnoreCase);
            });

            ServiceMenuItem defaultRaw = matchedSizes[0].Value;
            for (int i = 0; i < matchedSizes.Count; i++)
            {
                if (matchedSizes[i].Key.IsDefault)
                {
                    defaultRaw = matchedSizes[i].Value;
                    break;
                }
            }

            decimal min1 = decimal.MaxValue;
            decimal min2 = decimal.MaxValue;
            decimal min3 = decimal.MaxValue;
            decimal min4 = decimal.MaxValue;
            bool allTempLocked = true;
            var entries = new List<MilkTeaSizeMenuEntry>(matchedSizes.Count);

            for (int i = 0; i < matchedSizes.Count; i++)
            {
                MilkTeaSize sz = matchedSizes[i].Key;
                ServiceMenuItem raw = matchedSizes[i].Value;
                if (raw.SellPrice < min1) min1 = raw.SellPrice;
                if (raw.SellPrice2 < min2) min2 = raw.SellPrice2;
                if (raw.SellPrice3 < min3) min3 = raw.SellPrice3;
                if (raw.SellPrice4 < min4) min4 = raw.SellPrice4;
                if (!raw.TempLocked) allTempLocked = false;

                entries.Add(new MilkTeaSizeMenuEntry
                {
                    ProductId = raw.Id,
                    Code = raw.Code ?? sz.ProductCode ?? "",
                    Name = raw.Name ?? sz.ProductName ?? "",
                    SizeName = sz.SizeName ?? "",
                    SellPrice = raw.SellPrice,
                    SellPrice2 = raw.SellPrice2,
                    SellPrice3 = raw.SellPrice3,
                    SellPrice4 = raw.SellPrice4,
                    TempLocked = raw.TempLocked
                });
            }

            return new ServiceMenuItem
            {
                Id = product.Id ?? defaultRaw.Id,
                Code = defaultRaw.Code ?? "",
                Name = product.Name ?? defaultRaw.Name ?? "",
                GroupId = defaultRaw.GroupId ?? "",
                DrinkTypeId = defaultRaw.DrinkTypeId ?? "1",
                ProductTypeId = defaultRaw.ProductTypeId ?? "0",
                UnitId = defaultRaw.UnitId,
                UnitName = defaultRaw.UnitName ?? "",
                SellPrice = min1,
                SellPrice2 = min2,
                SellPrice3 = min3,
                SellPrice4 = min4,
                CostPrice = defaultRaw.CostPrice,
                PriceByTime = false,
                TempLocked = allTempLocked,
                HasStock = false,
                Status = MilkTeaConstants.ActiveProductStatus,
                ColorArgb = defaultRaw.ColorArgb,
                MilkTeaProductId = product.Id,
                MilkTeaSizes = entries
            };
        }

        private static decimal ResolveSizeAreaPrice(MilkTeaSizeMenuEntry sz, string areaPriceLevelId)
        {
            return OrderCalculator.ResolveAreaPrice(new ServiceMenuItem
            {
                SellPrice = sz.SellPrice,
                SellPrice2 = sz.SellPrice2,
                SellPrice3 = sz.SellPrice3,
                SellPrice4 = sz.SellPrice4
            }, areaPriceLevelId);
        }
    }
}
