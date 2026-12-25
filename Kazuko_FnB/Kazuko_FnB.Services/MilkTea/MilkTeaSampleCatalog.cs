using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.MilkTea
{
    /// <summary>
    /// Khai báo sẵn menu trà sữa mẫu (3 món gốc, 6 size, 4 topping) cho CSDL vừa tạo mới từ TEMPLATE.FDB bản trà sữa
    /// (docs/specs/kivaro-tra-sua/nghiem-thu.md tiêu chí A6).
    /// Chỉ chạy khi: bản trà sữa, chưa có tệp _TRASUA cạnh CSDL mới, và CSDL có đủ 10 mặt hàng mẫu.
    /// Lỗi ở bước này không làm hỏng việc tạo CSDL: ghi <see cref="UserError"/> và trả câu cảnh báo để nối vào thông báo.
    /// </summary>
    public static class MilkTeaSampleCatalog
    {
        private const string IdPrefix = "7ea50000-0004-4000-8000-0000000000";

        public const string TraditionalMId = IdPrefix + "01";
        public const string TraditionalLId = IdPrefix + "02";
        public const string OolongMId = IdPrefix + "03";
        public const string OolongLId = IdPrefix + "04";
        public const string PeachMId = IdPrefix + "05";
        public const string PeachLId = IdPrefix + "06";
        public const string BlackPearlId = IdPrefix + "07";
        public const string WhitePearlId = IdPrefix + "08";
        public const string CoconutJellyId = IdPrefix + "09";
        public const string EggPuddingId = IdPrefix + "0a";

        private static readonly string[] RequiredProductIds =
        {
            TraditionalMId, TraditionalLId,
            OolongMId, OolongLId,
            PeachMId, PeachLId,
            BlackPearlId, WhitePearlId, CoconutJellyId, EggPuddingId
        };

        /// <summary>
        /// Khai báo dữ liệu trà sữa mẫu cho CSDL vừa tạo mới. Trả null nếu bỏ qua hoặc thành công;
        /// trả một câu cảnh báo nếu xảy ra lỗi (để nối vào thông báo tạo CSDL, không làm hỏng việc tạo CSDL).
        /// </summary>
        public static string TrySeedForNewDatabase(string databasePath, bool? isMilkTeaOverride = null)
        {
            bool isMilkTea = isMilkTeaOverride ?? MilkTeaService.IsMilkTeaEdition;
            if (!isMilkTea || string.IsNullOrWhiteSpace(databasePath) || MilkTeaStore.Exists(databasePath))
                return null;

            try
            {
                var repo = new MilkTeaRepository(databasePath);
                List<MilkTeaItemLookup> mainItems = repo.LoadSelectableMainItems();
                var idMap = new Dictionary<string, string>(mainItems.Count, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < mainItems.Count; i++)
                {
                    string id = mainItems[i] != null ? (mainItems[i].ProductId ?? "").Trim() : "";
                    if (id.Length > 0 && !idMap.ContainsKey(id))
                        idMap[id] = id;
                }

                for (int i = 0; i < RequiredProductIds.Length; i++)
                {
                    if (!idMap.ContainsKey(RequiredProductIds[i]))
                        return null;
                }

                string topBlack = idMap[BlackPearlId];
                string topWhite = idMap[WhitePearlId];
                string topJelly = idMap[CoconutJellyId];
                string topPudding = idMap[EggPuddingId];
                var toppingIds = new List<string> { topBlack, topWhite, topJelly, topPudding };

                var toppings = new List<MilkTeaTopping>
                {
                    new MilkTeaTopping { ProductId = topBlack, MaxPerCup = MilkTeaConstants.DefaultMaxToppingPerCup },
                    new MilkTeaTopping { ProductId = topWhite, MaxPerCup = MilkTeaConstants.DefaultMaxToppingPerCup },
                    new MilkTeaTopping { ProductId = topJelly, MaxPerCup = MilkTeaConstants.DefaultMaxToppingPerCup },
                    new MilkTeaTopping { ProductId = topPudding, MaxPerCup = MilkTeaConstants.DefaultMaxToppingPerCup }
                };

                string err;
                if (!repo.SaveToppings(toppings, out err))
                    throw new InvalidOperationException(string.IsNullOrEmpty(err) ? "Không lưu được danh sách topping mẫu." : err);

                MilkTeaProduct[] products =
                {
                    BuildProduct("Trà sữa truyền thống", 1, idMap[TraditionalMId], idMap[TraditionalLId], toppingIds),
                    BuildProduct("Trà sữa ô long", 2, idMap[OolongMId], idMap[OolongLId], toppingIds),
                    BuildProduct("Trà đào cam sả", 3, idMap[PeachMId], idMap[PeachLId], toppingIds)
                };

                for (int i = 0; i < products.Length; i++)
                {
                    string savedId = repo.SaveProduct(products[i], out err);
                    if (string.IsNullOrEmpty(savedId) || err != null)
                        throw new InvalidOperationException(string.IsNullOrEmpty(err) ? ("Không lưu được món mẫu " + products[i].Name + ".") : err);
                }

                return null;
            }
            catch (Exception ex)
            {
                UserError.WriteLog(ex);
                return DatabaseMaintenanceService.ShortErrorMessage("Chưa khai báo sẵn dữ liệu trà sữa mẫu", ex);
            }
        }

        private static MilkTeaProduct BuildProduct(
            string name,
            int sortOrder,
            string sizeMProductId,
            string sizeLProductId,
            List<string> toppingIds)
        {
            return new MilkTeaProduct
            {
                Name = name,
                SortOrder = sortOrder,
                IsActive = true,
                UsesSugar = true,
                UsesIce = true,
                Sizes = new List<MilkTeaSize>
                {
                    new MilkTeaSize { ProductId = sizeMProductId, SizeName = "M", SortOrder = 1, IsDefault = true },
                    new MilkTeaSize { ProductId = sizeLProductId, SizeName = "L", SortOrder = 2, IsDefault = false }
                },
                ToppingProductIds = new List<string>(toppingIds)
            };
        }
    }
}
