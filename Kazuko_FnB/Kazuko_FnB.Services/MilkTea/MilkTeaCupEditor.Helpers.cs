using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.MilkTea
{
    /// <summary>Các hàm dựng danh sách size/topping/lựa chọn đã giải giá khu vực cho <see cref="MilkTeaCupEditor"/>.</summary>
    public sealed partial class MilkTeaCupEditor
    {
        private static MilkTeaOption FindOption(List<MilkTeaOption> options, string optionId)
        {
            for (int i = 0; i < options.Count; i++)
            {
                if (string.Equals(options[i].Id, optionId, StringComparison.Ordinal))
                    return options[i];
            }
            return null;
        }

        private static MilkTeaOption MatchExistingOption(List<MilkTeaOption> options, MilkTeaOption existing)
        {
            if (existing == null)
                return null;
            if (!string.IsNullOrEmpty(existing.Id))
            {
                MilkTeaOption byId = FindOption(options, existing.Id);
                if (byId != null)
                    return byId;
            }
            string name = (existing.Name ?? "").Trim();
            if (name.Length > 0)
            {
                for (int i = 0; i < options.Count; i++)
                {
                    if (string.Equals((options[i].Name ?? "").Trim(), name, StringComparison.OrdinalIgnoreCase))
                        return options[i];
                }
            }
            return null;
        }

        private static List<MilkTeaOptionGroup> ResolveOptionGroups(MilkTeaCatalogSnapshot catalog)
        {
            if (catalog != null && catalog.OptionGroups != null && catalog.OptionGroups.Count > 0)
                return new List<MilkTeaOptionGroup>(catalog.OptionGroups);
            return MilkTeaStore.BuildDefaultOptionGroups();
        }

        private static List<MilkTeaOption> ResolveOptions(MilkTeaCatalogSnapshot catalog)
        {
            if (catalog != null && catalog.Options != null && catalog.Options.Count > 0)
                return new List<MilkTeaOption>(catalog.Options);
            return MilkTeaStore.BuildDefaultOptions();
        }

        private static List<MilkTeaOption> FilterAndSortOptions(List<MilkTeaOption> all, MilkTeaOptionGroupKind kind)
        {
            var list = new List<MilkTeaOption>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && all[i].Group == kind)
                    list.Add(all[i]);
            }
            list.Sort(delegate (MilkTeaOption a, MilkTeaOption b)
            {
                int c = a.SortOrder.CompareTo(b.SortOrder);
                return c != 0 ? c : AppCulture.Vi.CompareInfo.Compare(a.Name ?? "", b.Name ?? "", CompareOptions.IgnoreCase);
            });
            return list;
        }

        private static List<MilkTeaSize> BuildResolvedSizes(MilkTeaProduct product, string areaPriceLevelId)
        {
            var list = new List<MilkTeaSize>();
            if (product.Sizes == null)
                return list;
            for (int i = 0; i < product.Sizes.Count; i++)
            {
                MilkTeaSize s = product.Sizes[i];
                if (s == null || !s.IsAvailable || string.IsNullOrWhiteSpace(s.ProductId))
                    continue;
                list.Add(new MilkTeaSize
                {
                    Id = s.Id,
                    MilkTeaProductId = s.MilkTeaProductId,
                    ProductId = s.ProductId,
                    SizeName = s.SizeName,
                    SortOrder = s.SortOrder,
                    IsDefault = s.IsDefault,
                    ProductCode = s.ProductCode,
                    ProductName = s.ProductName,
                    Price = ResolveAreaPrice(s.Price, s.Price2, s.Price3, s.Price4, areaPriceLevelId),
                    Price2 = s.Price2,
                    Price3 = s.Price3,
                    Price4 = s.Price4,
                    ProductStatus = s.ProductStatus,
                    ProductExists = s.ProductExists,
                    IsAvailable = s.IsAvailable,
                    IsOutOfStock = s.IsOutOfStock,
                    HasRecipe = s.HasRecipe
                });
            }
            list.Sort(delegate (MilkTeaSize a, MilkTeaSize b)
            {
                int c = a.SortOrder.CompareTo(b.SortOrder);
                return c != 0 ? c : AppCulture.Vi.CompareInfo.Compare(a.SizeName ?? "", b.SizeName ?? "", CompareOptions.IgnoreCase);
            });
            return list;
        }

        private static List<MilkTeaTopping> BuildResolvedToppings(
            MilkTeaCatalogSnapshot catalog,
            MilkTeaProduct product,
            string areaPriceLevelId)
        {
            var list = new List<MilkTeaTopping>();
            if (catalog == null || catalog.Toppings == null || product.ToppingProductIds == null || product.ToppingProductIds.Count == 0)
                return list;

            var allowed = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < product.ToppingProductIds.Count; i++)
            {
                string id = (product.ToppingProductIds[i] ?? "").Trim();
                if (id.Length > 0)
                    allowed.Add(id);
            }

            for (int i = 0; i < catalog.Toppings.Count; i++)
            {
                MilkTeaTopping t = catalog.Toppings[i];
                if (t == null || !t.IsAvailable || string.IsNullOrWhiteSpace(t.ProductId) || !allowed.Contains(t.ProductId.Trim()))
                    continue;
                list.Add(new MilkTeaTopping
                {
                    ProductId = t.ProductId.Trim(),
                    SortOrder = t.SortOrder,
                    MaxPerCup = t.MaxPerCup > 0 ? t.MaxPerCup : MilkTeaConstants.DefaultMaxToppingPerCup,
                    ProductCode = t.ProductCode,
                    ProductName = t.ProductName,
                    Price = ResolveAreaPrice(t.Price, t.Price2, t.Price3, t.Price4, areaPriceLevelId),
                    Price2 = t.Price2,
                    Price3 = t.Price3,
                    Price4 = t.Price4,
                    ProductStatus = t.ProductStatus,
                    ProductExists = t.ProductExists,
                    IsAvailable = t.IsAvailable,
                    IsOutOfStock = t.IsOutOfStock
                });
            }

            list.Sort(delegate (MilkTeaTopping a, MilkTeaTopping b)
            {
                int c = a.SortOrder.CompareTo(b.SortOrder);
                return c != 0 ? c : AppCulture.Vi.CompareInfo.Compare(a.ProductName ?? "", b.ProductName ?? "", CompareOptions.IgnoreCase);
            });
            return list;
        }

        private static decimal ResolveAreaPrice(decimal p1, decimal p2, decimal p3, decimal p4, string areaPriceLevelId)
        {
            return OrderCalculator.ResolveAreaPrice(new ServiceMenuItem
            {
                SellPrice = p1,
                SellPrice2 = p2,
                SellPrice3 = p3,
                SellPrice4 = p4
            }, areaPriceLevelId);
        }

        /// <summary>True khi topping không còn nằm trong danh sách topping được phép của món gốc.</summary>
        public bool IsToppingRemovedFromProduct(string toppingProductId)
        {
            if (string.IsNullOrWhiteSpace(toppingProductId) || _product == null)
                return false;
            string tid = toppingProductId.Trim();
            if (_product.ToppingProductIds == null || _product.ToppingProductIds.Count == 0)
                return true;
            for (int i = 0; i < _product.ToppingProductIds.Count; i++)
            {
                if (string.Equals((_product.ToppingProductIds[i] ?? "").Trim(), tid, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return true;
        }

        /// <summary>Nhãn trạng thái hiển thị cạnh size khi đang hết hoặc không còn bán; null nếu còn bán bình thường.</summary>
        public string GetSizeStatusBadge(MilkTeaSize size)
        {
            if (size == null)
                return null;
            if (!size.IsAvailable)
                return "Không còn bán";
            if (size.IsOutOfStock)
                return "Hết";
            return null;
        }

        /// <summary>Nhãn trạng thái hiển thị cạnh topping khi đang hết hoặc không còn bán / đã gỡ khỏi món; null nếu dùng bình thường.</summary>
        public string GetToppingStatusBadge(MilkTeaTopping topping)
        {
            if (topping == null)
                return null;
            if (!topping.IsAvailable || IsToppingRemovedFromProduct(topping.ProductId))
                return "Không còn bán";
            if (topping.IsOutOfStock)
                return "Hết";
            return null;
        }

        /// <summary>
        /// Dựng lựa chọn dự phòng cho chế độ SỬA khi <c>LoadCupChoice</c> trả null:
        /// giữ nguyên size theo <c>line.ProductId</c>, số ly = <c>line.Quantity</c>, ghi chú = <c>line.Note</c>,
        /// đường và đá để trống bắt người bán chọn lại.
        /// </summary>
        public static MilkTeaCupChoice BuildFallbackEditChoice(MilkTeaProduct product, ServiceOrderLine line)
        {
            if (line == null)
                return null;

            MilkTeaSize matched = null;
            if (product != null && product.Sizes != null && !string.IsNullOrEmpty(line.ProductId))
            {
                for (int i = 0; i < product.Sizes.Count; i++)
                {
                    MilkTeaSize s = product.Sizes[i];
                    if (s != null && string.Equals(s.ProductId, line.ProductId, StringComparison.Ordinal))
                    {
                        matched = s;
                        break;
                    }
                }
            }
            if (matched == null)
            {
                matched = new MilkTeaSize
                {
                    ProductId = line.ProductId ?? "",
                    ProductName = line.ItemName ?? "",
                    SizeName = line.ItemName ?? "",
                    Price = line.UnitPrice,
                    ProductExists = false,
                    IsAvailable = false
                };
            }

            return new MilkTeaCupChoice
            {
                Product = product,
                Size = matched,
                SugarOption = null,
                IceOption = null,
                CustomerNote = (line.Note ?? "").Trim(),
                CupCount = line.Quantity > 0m ? line.Quantity : 1m
            };
        }

        private MilkTeaSize CreateLegacyDisplaySize(MilkTeaSize existingSize)
        {
            string pid = (existingSize.ProductId ?? "").Trim();
            MilkTeaSize raw = null;
            if (_product.Sizes != null)
            {
                for (int i = 0; i < _product.Sizes.Count; i++)
                {
                    MilkTeaSize s = _product.Sizes[i];
                    if (s != null && string.Equals((s.ProductId ?? "").Trim(), pid, StringComparison.Ordinal))
                    {
                        raw = s;
                        break;
                    }
                }
            }

            if (raw != null)
            {
                decimal areaPrice = ResolveAreaPrice(raw.Price, raw.Price2, raw.Price3, raw.Price4, _areaPriceLevelId);
                return new MilkTeaSize
                {
                    Id = raw.Id,
                    MilkTeaProductId = raw.MilkTeaProductId,
                    ProductId = pid,
                    SizeName = !string.IsNullOrWhiteSpace(raw.SizeName) ? raw.SizeName : existingSize.SizeName,
                    SortOrder = raw.SortOrder,
                    IsDefault = false,
                    ProductCode = raw.ProductCode,
                    ProductName = !string.IsNullOrWhiteSpace(raw.ProductName) ? raw.ProductName : existingSize.ProductName,
                    Price = areaPrice > 0m ? areaPrice : existingSize.Price,
                    Price2 = raw.Price2,
                    Price3 = raw.Price3,
                    Price4 = raw.Price4,
                    ProductStatus = raw.ProductStatus,
                    ProductExists = raw.ProductExists,
                    IsAvailable = false,
                    IsOutOfStock = raw.IsOutOfStock,
                    HasRecipe = raw.HasRecipe
                };
            }

            string label = !string.IsNullOrWhiteSpace(existingSize.SizeName)
                ? existingSize.SizeName.Trim()
                : (existingSize.ProductName ?? pid).Trim();
            return new MilkTeaSize
            {
                Id = existingSize.Id,
                MilkTeaProductId = existingSize.MilkTeaProductId,
                ProductId = pid,
                SizeName = label,
                SortOrder = int.MaxValue,
                IsDefault = false,
                ProductCode = existingSize.ProductCode,
                ProductName = existingSize.ProductName ?? label,
                Price = existingSize.Price,
                ProductStatus = 0,
                ProductExists = false,
                IsAvailable = false,
                IsOutOfStock = existingSize.IsOutOfStock
            };
        }

        private MilkTeaTopping CreateLegacyDisplayTopping(MilkTeaTopping existingTop)
        {
            string pid = (existingTop.ProductId ?? "").Trim();
            MilkTeaTopping catTop = null;
            if (_catalog != null && _catalog.Toppings != null)
            {
                for (int i = 0; i < _catalog.Toppings.Count; i++)
                {
                    MilkTeaTopping t = _catalog.Toppings[i];
                    if (t != null && string.Equals((t.ProductId ?? "").Trim(), pid, StringComparison.Ordinal))
                    {
                        catTop = t;
                        break;
                    }
                }
            }

            if (catTop != null)
            {
                decimal areaPrice = ResolveAreaPrice(catTop.Price, catTop.Price2, catTop.Price3, catTop.Price4, _areaPriceLevelId);
                return new MilkTeaTopping
                {
                    ProductId = pid,
                    SortOrder = catTop.SortOrder,
                    MaxPerCup = catTop.MaxPerCup > 0 ? catTop.MaxPerCup : MilkTeaConstants.DefaultMaxToppingPerCup,
                    ProductCode = catTop.ProductCode,
                    ProductName = !string.IsNullOrWhiteSpace(catTop.ProductName) ? catTop.ProductName : existingTop.ProductName,
                    Price = areaPrice > 0m ? areaPrice : existingTop.Price,
                    Price2 = catTop.Price2,
                    Price3 = catTop.Price3,
                    Price4 = catTop.Price4,
                    ProductStatus = catTop.ProductStatus,
                    ProductExists = catTop.ProductExists,
                    IsAvailable = catTop.IsAvailable,
                    IsOutOfStock = catTop.IsOutOfStock
                };
            }

            return new MilkTeaTopping
            {
                ProductId = pid,
                SortOrder = int.MaxValue,
                MaxPerCup = existingTop.MaxPerCup > 0 ? existingTop.MaxPerCup : MilkTeaConstants.DefaultMaxToppingPerCup,
                ProductCode = existingTop.ProductCode,
                ProductName = !string.IsNullOrWhiteSpace(existingTop.ProductName) ? existingTop.ProductName : pid,
                Price = existingTop.Price,
                ProductStatus = 0,
                ProductExists = false,
                IsAvailable = false,
                IsOutOfStock = existingTop.IsOutOfStock
            };
        }
    }
}
