using System;
using System.Collections.Generic;
using System.Globalization;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.Services
{
    public sealed partial class TableService
    {
        // ------------------------------------------------------------------ Helpers đọc tệp phụ & dựng dữ liệu ly trong giao dịch

        private sealed class ResolvedCupTopping
        {
            public ServiceMenuItem Product;
            public MilkTeaTopping Meta;
            public int Quantity;
        }

        private sealed class ResolvedCupData
        {
            public ServiceMenuItem SizeItem;
            public MilkTeaCupChoice ServerChoice;
            public MilkTeaCupSummary Summary;
            public List<ResolvedCupTopping> Toppings;
            public decimal UnitCost;
        }

        private MilkTeaCatalogSnapshot LoadMilkTeaCatalogSnapshot()
        {
            return new MilkTeaRepository(_databasePath).LoadCatalog(forSale: false);
        }

        private HashSet<string> LoadDeclaredMilkTeaSizeIds()
        {
            return new MilkTeaRepository(_databasePath).LoadDeclaredSizeProductIds();
        }

        private static HashSet<string> ExtractDeclaredSizeIds(MilkTeaCatalogSnapshot catalog)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (catalog == null || catalog.Products == null)
                return set;
            for (int i = 0; i < catalog.Products.Count; i++)
            {
                MilkTeaProduct p = catalog.Products[i];
                if (p == null || p.Sizes == null)
                    continue;
                for (int j = 0; j < p.Sizes.Count; j++)
                {
                    string pid = p.Sizes[j] != null ? (p.Sizes[j].ProductId ?? "").Trim() : "";
                    if (pid.Length > 0)
                        set.Add(pid);
                }
            }
            return set;
        }

        private static string ResolveCupChoiceFromDbIn(
            FbConnection conn,
            FbTransaction tx,
            ServiceOrderHeader header,
            MilkTeaCatalogSnapshot catalog,
            MilkTeaCupChoice input,
            out ResolvedCupData resolved)
        {
            resolved = null;
            string sizeProductId = input.Size.ProductId.Trim();
            ServiceMenuItem sizeItem = ServiceOrderRepository.LoadProductIn(conn, tx, sizeProductId);
            if (sizeItem == null || sizeItem.Status != 30)
                return ServiceOrderConstants.ProductDeleted;
            if (sizeItem.TempLocked || ServiceOrderRepository.IsProductTempLockedIn(conn, tx, sizeItem.Id))
                return ServiceOrderConstants.ProductTempLocked;
            if (sizeItem.ProductTypeId == ProductRules.TypeHourlyService)
                return ServiceOrderConstants.HourlyServiceNotSupported;
            if (!MilkTeaLineRules.IsCupProductType(sizeItem.ProductTypeId))
                return "Size không được là combo.";

            MilkTeaProduct catProduct;
            MilkTeaSize catSize;
            FindCatalogSize(catalog, sizeProductId, out catProduct, out catSize);
            Dictionary<string, MilkTeaTopping> catToppings = IndexCatalogToppings(catalog);
            List<MilkTeaOptionGroup> optionGroups = (catalog != null && catalog.OptionGroups != null && catalog.OptionGroups.Count > 0)
                ? catalog.OptionGroups
                : MilkTeaStore.BuildDefaultOptionGroups();

            decimal sizeAreaPrice = OrderCalculator.ResolveAreaPrice(sizeItem, header.PriceLevelId);
            var serverSize = new MilkTeaSize
            {
                Id = catSize != null ? catSize.Id : input.Size.Id,
                MilkTeaProductId = catSize != null ? catSize.MilkTeaProductId : input.Size.MilkTeaProductId,
                ProductId = sizeItem.Id,
                SizeName = catSize != null && !string.IsNullOrWhiteSpace(catSize.SizeName) ? catSize.SizeName : (input.Size.SizeName ?? sizeItem.Name),
                SortOrder = catSize != null ? catSize.SortOrder : input.Size.SortOrder,
                IsDefault = catSize != null && catSize.IsDefault,
                ProductCode = sizeItem.Code,
                ProductName = sizeItem.Name,
                Price = sizeAreaPrice,
                ProductStatus = sizeItem.Status,
                ProductExists = true,
                IsAvailable = true,
                IsOutOfStock = false
            };

            var serverChoice = new MilkTeaCupChoice
            {
                Product = catProduct ?? input.Product,
                Size = serverSize,
                SugarOption = ResolveOption(catalog, input.SugarOption),
                IceOption = ResolveOption(catalog, input.IceOption),
                CustomerNote = input.CustomerNote,
                CupCount = input.CupCount
            };

            var loadedTopItems = new Dictionary<string, ServiceMenuItem>(StringComparer.Ordinal);
            if (input.Toppings != null)
            {
                for (int i = 0; i < input.Toppings.Count; i++)
                {
                    MilkTeaToppingChoice item = input.Toppings[i];
                    if (item == null || item.Quantity == 0)
                        continue;
                    if (item.Quantity < 0 || item.Topping == null || string.IsNullOrWhiteSpace(item.Topping.ProductId))
                    {
                        serverChoice.Toppings.Add(item);
                        continue;
                    }

                    string tid = item.Topping.ProductId.Trim();
                    ServiceMenuItem topItem;
                    if (!loadedTopItems.TryGetValue(tid, out topItem))
                    {
                        topItem = ServiceOrderRepository.LoadProductIn(conn, tx, tid);
                        loadedTopItems[tid] = topItem;
                    }
                    bool topAvailable = topItem != null && topItem.Status == 30;
                    bool topLocked = topItem != null && (topItem.TempLocked || ServiceOrderRepository.IsProductTempLockedIn(conn, tx, topItem.Id));
                    MilkTeaTopping catTop;
                    catToppings.TryGetValue(tid, out catTop);
                    int maxPerCup = catTop != null && catTop.MaxPerCup > 0
                        ? catTop.MaxPerCup
                        : (item.Topping.MaxPerCup > 0 ? item.Topping.MaxPerCup : MilkTeaConstants.DefaultMaxToppingPerCup);
                    int sortOrder = catTop != null ? catTop.SortOrder : item.Topping.SortOrder;

                    var serverTop = new MilkTeaTopping
                    {
                        ProductId = tid,
                        SortOrder = sortOrder,
                        MaxPerCup = maxPerCup,
                        ProductCode = topItem != null ? topItem.Code : "",
                        ProductName = topItem != null ? topItem.Name : (item.Topping.ProductName ?? tid),
                        Price = topItem != null ? OrderCalculator.ResolveAreaPrice(topItem, header.PriceLevelId) : 0m,
                        ProductStatus = topItem != null ? topItem.Status : 0,
                        ProductExists = topItem != null,
                        IsAvailable = topAvailable,
                        IsOutOfStock = topLocked
                    };
                    serverChoice.Toppings.Add(new MilkTeaToppingChoice { Topping = serverTop, Quantity = item.Quantity });
                }
            }

            MilkTeaCupSummary summary = MilkTeaCupCalculator.Evaluate(serverChoice, optionGroups);
            if (!summary.IsValid)
                return summary.ErrorMessage;

            List<ResolvedCupTopping> mergedToppings = MergeAndSortResolvedToppings(serverChoice.Toppings, loadedTopItems);
            decimal unitCost = sizeItem.CostPrice;
            for (int i = 0; i < mergedToppings.Count; i++)
                unitCost += mergedToppings[i].Product.CostPrice * mergedToppings[i].Quantity;

            resolved = new ResolvedCupData
            {
                SizeItem = sizeItem,
                ServerChoice = serverChoice,
                Summary = summary,
                Toppings = mergedToppings,
                UnitCost = unitCost
            };
            return null;
        }

        private static List<ResolvedCupTopping> MergeAndSortResolvedToppings(
            IList<MilkTeaToppingChoice> toppings,
            Dictionary<string, ServiceMenuItem> loadedTopItems)
        {
            var list = new List<ResolvedCupTopping>();
            if (toppings == null || toppings.Count == 0)
                return list;

            var byId = new Dictionary<string, ResolvedCupTopping>(StringComparer.Ordinal);
            for (int i = 0; i < toppings.Count; i++)
            {
                MilkTeaToppingChoice tc = toppings[i];
                if (tc == null || tc.Topping == null || tc.Quantity <= 0 || string.IsNullOrEmpty(tc.Topping.ProductId))
                    continue;
                string tid = tc.Topping.ProductId;
                ServiceMenuItem prod;
                if (!loadedTopItems.TryGetValue(tid, out prod) || prod == null)
                    continue;
                ResolvedCupTopping existing;
                if (byId.TryGetValue(tid, out existing))
                {
                    existing.Quantity += tc.Quantity;
                }
                else
                {
                    existing = new ResolvedCupTopping { Product = prod, Meta = tc.Topping, Quantity = tc.Quantity };
                    byId[tid] = existing;
                    list.Add(existing);
                }
            }

            CompareInfo vi = AppCulture.Vi.CompareInfo;
            list.Sort(delegate (ResolvedCupTopping a, ResolvedCupTopping b)
            {
                int c = a.Meta.SortOrder.CompareTo(b.Meta.SortOrder);
                if (c != 0)
                    return c;
                c = vi.Compare((a.Product.Name ?? "").Trim(), (b.Product.Name ?? "").Trim(), CompareOptions.IgnoreCase);
                return c != 0 ? c : string.CompareOrdinal(a.Product.Id ?? "", b.Product.Id ?? "");
            });
            return list;
        }

        private static void InsertCupToppingChildrenIn(
            FbConnection conn,
            FbTransaction tx,
            ServiceOrderHeader header,
            string parentComboId,
            string warehouseId,
            decimal cupCount,
            List<ResolvedCupTopping> toppings,
            string actorId,
            DateTime now)
        {
            if (toppings == null || toppings.Count == 0)
                return;
            for (int i = 0; i < toppings.Count; i++)
            {
                ResolvedCupTopping top = toppings[i];
                var child = new ServiceOrderLine
                {
                    Id = DbHelper.NewId(),
                    OrderId = header.Id,
                    ProductId = top.Product.Id,
                    ProductGroupId = top.Product.GroupId,
                    ProductTypeId = top.Product.ProductTypeId,
                    DrinkTypeId = top.Product.DrinkTypeId,
                    ItemName = top.Product.Name,
                    UnitId = top.Product.UnitId,
                    WarehouseId = warehouseId,
                    Quantity = cupCount * top.Quantity,
                    UnitPrice = 0m,
                    CostPrice = 0m,
                    DiscountRate = 0m,
                    DiscountAmount = 0m,
                    DiscountByMoney = false,
                    Amount = 0m,
                    Note = "",
                    ComboId = DbHelper.NewId(),
                    ComboParentId = parentComboId,
                    ComboQty = top.Quantity
                };
                ServiceOrderRepository.InsertLineIn(conn, tx, child, actorId, now);
                header.Lines.Add(child);
            }
        }

        private static void UpdateChildrenQtyInMemory(List<ServiceOrderLine> lines, string parentComboId, decimal parentQty)
        {
            if (lines == null || string.IsNullOrEmpty(parentComboId))
                return;
            for (int i = 0; i < lines.Count; i++)
            {
                ServiceOrderLine ch = lines[i];
                if (ch != null && string.Equals(ch.ComboParentId, parentComboId, StringComparison.Ordinal))
                    ch.Quantity = parentQty * ch.ComboQty;
            }
        }

        private static void FindCatalogSize(
            MilkTeaCatalogSnapshot catalog,
            string sizeProductId,
            out MilkTeaProduct product,
            out MilkTeaSize size)
        {
            product = null;
            size = null;
            if (catalog == null || catalog.Products == null)
                return;
            for (int i = 0; i < catalog.Products.Count; i++)
            {
                MilkTeaProduct p = catalog.Products[i];
                if (p == null || p.Sizes == null)
                    continue;
                for (int j = 0; j < p.Sizes.Count; j++)
                {
                    MilkTeaSize s = p.Sizes[j];
                    if (s != null && string.Equals(s.ProductId, sizeProductId, StringComparison.Ordinal))
                    {
                        product = p;
                        size = s;
                        return;
                    }
                }
            }
        }

        private static Dictionary<string, MilkTeaTopping> IndexCatalogToppings(MilkTeaCatalogSnapshot catalog)
        {
            var map = new Dictionary<string, MilkTeaTopping>(StringComparer.Ordinal);
            if (catalog == null || catalog.Toppings == null)
                return map;
            for (int i = 0; i < catalog.Toppings.Count; i++)
            {
                MilkTeaTopping t = catalog.Toppings[i];
                if (t != null && !string.IsNullOrEmpty(t.ProductId) && !map.ContainsKey(t.ProductId))
                    map[t.ProductId] = t;
            }
            return map;
        }

        private static MilkTeaOption ResolveOption(MilkTeaCatalogSnapshot catalog, MilkTeaOption input)
        {
            if (input == null || catalog == null || catalog.Options == null || catalog.Options.Count == 0)
                return input;
            for (int i = 0; i < catalog.Options.Count; i++)
            {
                MilkTeaOption o = catalog.Options[i];
                if (o == null || o.Group != input.Group)
                    continue;
                if (!string.IsNullOrEmpty(input.Id) && string.Equals(o.Id, input.Id, StringComparison.Ordinal))
                    return o;
            }
            for (int i = 0; i < catalog.Options.Count; i++)
            {
                MilkTeaOption o = catalog.Options[i];
                if (o == null || o.Group != input.Group)
                    continue;
                if (string.Equals((o.Name ?? "").Trim(), (input.Name ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                    return o;
            }
            return input;
        }

        private static string ClipAudit(string text)
        {
            text = text ?? "";
            return text.Length > 255 ? text.Substring(0, 255) : text;
        }
    }
}
