using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>
    /// Dữ liệu trà sữa mẫu thuần bộ nhớ dùng để chụp màn (--render-screen) khi CSDL chưa khai báo món trà sữa.
    /// Tuyệt đối không tạo tệp _TRASUA.FDB.
    /// </summary>
    internal static class MilkTeaPreviewSample
    {
        public static MilkTeaCatalogSnapshot LoadOrSample(UserSession session)
        {
            if (session != null && !string.IsNullOrEmpty(session.DatabasePath) && MilkTeaStore.Exists(session.DatabasePath))
            {
                try
                {
                    MilkTeaCatalogSnapshot loaded = new MilkTeaService(session.DatabasePath, isMilkTeaEnabled: true).LoadCatalog(forSale: true);
                    if (loaded != null && loaded.Products != null && loaded.Products.Count > 0)
                        return loaded;
                }
                catch
                {
                }
            }
            return CreateCatalog();
        }

        public static MilkTeaCatalogSnapshot CreateCatalog()
        {
            var tPearl = new MilkTeaTopping
            {
                ProductId = "SAMPLE-TOP-PEARL",
                ProductCode = "TP01",
                ProductName = "Trân châu đen",
                Price = 5000m,
                Price2 = 6000m,
                SortOrder = 1,
                MaxPerCup = 3,
                IsAvailable = true
            };
            var tJelly = new MilkTeaTopping
            {
                ProductId = "SAMPLE-TOP-JELLY",
                ProductCode = "TP02",
                ProductName = "Thạch dừa",
                Price = 5000m,
                Price2 = 6000m,
                SortOrder = 2,
                MaxPerCup = 3,
                IsAvailable = true
            };
            var tPudding = new MilkTeaTopping
            {
                ProductId = "SAMPLE-TOP-PUDDING",
                ProductCode = "TP03",
                ProductName = "Pudding trứng",
                Price = 7000m,
                Price2 = 8000m,
                SortOrder = 3,
                MaxPerCup = 2,
                IsAvailable = true
            };
            var tWhitePearl = new MilkTeaTopping
            {
                ProductId = "SAMPLE-TOP-WHITE",
                ProductCode = "TP04",
                ProductName = "Trân châu trắng",
                Price = 6000m,
                Price2 = 7000m,
                SortOrder = 4,
                MaxPerCup = 3,
                IsAvailable = true
            };
            var tCheese = new MilkTeaTopping
            {
                ProductId = "SAMPLE-TOP-CHEESE",
                ProductCode = "TP05",
                ProductName = "Thạch phô mai",
                Price = 8000m,
                Price2 = 9000m,
                SortOrder = 5,
                MaxPerCup = 2,
                IsAvailable = true
            };
            var tCreamOut = new MilkTeaTopping
            {
                ProductId = "SAMPLE-TOP-CREAM",
                ProductCode = "TP06",
                ProductName = "Kem cheese",
                Price = 10000m,
                Price2 = 12000m,
                SortOrder = 6,
                MaxPerCup = 2,
                IsAvailable = true,
                IsOutOfStock = true
            };

            var p1 = new MilkTeaProduct
            {
                Id = "SAMPLE-PROD-1",
                Name = "Trà sữa truyền thống",
                SortOrder = 1,
                IsActive = true,
                UsesSugar = true,
                UsesIce = true,
                Sizes = new List<MilkTeaSize>
                {
                    new MilkTeaSize
                    {
                        Id = "SAMPLE-SZ-1M", MilkTeaProductId = "SAMPLE-PROD-1",
                        ProductId = "SAMPLE-ITEM-1M", ProductCode = "TS01M", ProductName = "Trà sữa truyền thống (M)",
                        SizeName = "M", Price = 30000m, Price2 = 34000m, SortOrder = 1, IsDefault = true, IsAvailable = true, HasRecipe = true
                    },
                    new MilkTeaSize
                    {
                        Id = "SAMPLE-SZ-1L", MilkTeaProductId = "SAMPLE-PROD-1",
                        ProductId = "SAMPLE-ITEM-1L", ProductCode = "TS01L", ProductName = "Trà sữa truyền thống (L)",
                        SizeName = "L", Price = 38000m, Price2 = 42000m, SortOrder = 2, IsDefault = false, IsAvailable = true, HasRecipe = true
                    },
                    new MilkTeaSize
                    {
                        Id = "SAMPLE-SZ-1XL", MilkTeaProductId = "SAMPLE-PROD-1",
                        ProductId = "SAMPLE-ITEM-1XL", ProductCode = "TS01XL", ProductName = "Trà sữa truyền thống (XL)",
                        SizeName = "XL", Price = 45000m, Price2 = 49000m, SortOrder = 3, IsDefault = false, IsAvailable = true, IsOutOfStock = true, HasRecipe = false
                    }
                },
                ToppingProductIds = new List<string>
                {
                    tPearl.ProductId, tJelly.ProductId, tPudding.ProductId,
                    tWhitePearl.ProductId, tCheese.ProductId, tCreamOut.ProductId
                }
            };

            var p2 = new MilkTeaProduct
            {
                Id = "SAMPLE-PROD-2",
                Name = "Trà đào cam sả",
                SortOrder = 2,
                IsActive = true,
                UsesSugar = true,
                UsesIce = true,
                Sizes = new List<MilkTeaSize>
                {
                    new MilkTeaSize
                    {
                        Id = "SAMPLE-SZ-2M", MilkTeaProductId = "SAMPLE-PROD-2",
                        ProductId = "SAMPLE-ITEM-2M", ProductCode = "TD01M", ProductName = "Trà đào cam sả (M)",
                        SizeName = "M", Price = 32000m, Price2 = 36000m, SortOrder = 1, IsDefault = true, IsAvailable = true, HasRecipe = true
                    },
                    new MilkTeaSize
                    {
                        Id = "SAMPLE-SZ-2L", MilkTeaProductId = "SAMPLE-PROD-2",
                        ProductId = "SAMPLE-ITEM-2L", ProductCode = "TD01L", ProductName = "Trà đào cam sả (L)",
                        SizeName = "L", Price = 39000m, Price2 = 43000m, SortOrder = 2, IsDefault = false, IsAvailable = true, HasRecipe = false
                    }
                },
                ToppingProductIds = new List<string> { tJelly.ProductId, tWhitePearl.ProductId }
            };

            return new MilkTeaCatalogSnapshot
            {
                Products = new List<MilkTeaProduct> { p1, p2 },
                OptionGroups = MilkTeaStore.BuildDefaultOptionGroups(),
                Options = MilkTeaStore.BuildDefaultOptions(),
                Toppings = new List<MilkTeaTopping> { tPearl, tJelly, tPudding, tWhitePearl, tCheese, tCreamOut }
            };
        }

        public static MilkTeaCupChoice CreatePreviewSelection(MilkTeaCatalogSnapshot catalog, MilkTeaProduct product)
        {
            if (catalog == null || product == null || product.Sizes == null || product.Sizes.Count == 0)
                return null;
            MilkTeaSize chosenSize = product.Sizes.Find(s => s.SizeName == "L" && !s.IsOutOfStock)
                ?? product.Sizes.Find(s => !s.IsOutOfStock)
                ?? product.Sizes[0];
            MilkTeaOption sugar = catalog.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Sugar && o.Name == "50%")
                ?? catalog.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Sugar && o.IsDefault);
            MilkTeaOption ice = catalog.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.Name == "Ít đá")
                ?? catalog.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.IsDefault);
            var toppings = new List<MilkTeaToppingChoice>();
            if (catalog.Toppings != null && product.ToppingProductIds != null)
            {
                MilkTeaTopping firstTop = catalog.Toppings.Find(t => !t.IsOutOfStock && product.ToppingProductIds.Contains(t.ProductId));
                if (firstTop != null)
                    toppings.Add(new MilkTeaToppingChoice { Topping = firstTop, Quantity = 2 });
            }
            return new MilkTeaCupChoice
            {
                Product = product,
                Size = chosenSize,
                SugarOption = sugar,
                IceOption = ice,
                Toppings = toppings,
                CustomerNote = "ít ngọt",
                CupCount = 1m
            };
        }
    }
}
