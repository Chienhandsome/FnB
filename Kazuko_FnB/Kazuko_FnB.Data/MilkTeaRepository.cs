using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc/ghi dữ liệu trà sữa trong tệp phụ &lt;CSDL&gt;_TRASUA.FDB và nạp thông tin mặt hàng trực tiếp từ CSDL chính (DMATHANG).
    /// Chưa có tệp phụ thì mọi hàm đọc trả danh sách rỗng và KHÔNG tạo tệp. Mọi SQL tham số hóa.
    /// Phần ghi nằm ở MilkTeaRepository.Write.cs.
    /// </summary>
    public sealed partial class MilkTeaRepository
    {
        private readonly string _mainDatabasePath;
        private readonly string _storePath;

        public MilkTeaRepository(string mainDatabasePath)
        {
            if (string.IsNullOrWhiteSpace(mainDatabasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL chính.", "mainDatabasePath");
            _mainDatabasePath = mainDatabasePath;
            _storePath = MilkTeaStore.PathFor(mainDatabasePath);
        }

        public string StorePath
        {
            get { return _storePath; }
        }

        // ------------------------------------------------------------------ Đọc danh mục trà sữa

        /// <summary>
        /// Đọc danh sách món gốc kèm size và topping.
        /// Tên, giá, trạng thái mặt hàng luôn đọc từ DMATHANG ở CSDL chính.
        /// Khi <paramref name="forSale"/> = true: bỏ món tắt, bỏ size/topping đã xóa hoặc STATUS khác 30;
        /// giữ mặt hàng TAMKHOA khác 0 kèm cờ IsOutOfStock = true ("Hết").
        /// </summary>
        public List<MilkTeaProduct> LoadProducts(bool forSale = false)
        {
            if (!MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return new List<MilkTeaProduct>();

            List<MilkTeaProduct> products = null;
            List<MilkTeaSize> sizes = null;
            List<KeyValuePair<string, string>> productToppings = null;
            HashSet<string> definedToppings = null;

            DbHelper.Read(_storePath, conn =>
            {
                products = LoadProductsRawIn(conn, null);
                sizes = LoadSizesRawIn(conn, null);
                productToppings = LoadProductToppingsRawIn(conn, null);
                definedToppings = LoadToppingIdSetIn(conn, null);
                return 0;
            });

            Dictionary<string, MilkTeaItemLookup> mainItems = LoadMainItemMap(includeInactive: true);
            AssembleProducts(products, sizes, productToppings, definedToppings, mainItems, forSale);
            return products;
        }

        /// <summary>Đọc một món gốc theo ID (chế độ quản trị, kèm dữ liệu DMATHANG); null nếu không tồn tại hoặc chưa có tệp phụ.</summary>
        public MilkTeaProduct LoadProduct(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId) || !MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return null;

            MilkTeaProduct product = null;
            List<MilkTeaSize> sizes = null;
            List<string> toppingIds = null;

            DbHelper.Read(_storePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, TEN, SIMAGEID, THUTU, DANGDUNG, DUNGDUONG, DUNGDA FROM TS_MON WHERE ID = @I",
                    "@I", productId);
                if (dt.Rows.Count == 0)
                    return 0;
                product = ProductFrom(dt.Rows[0]);
                sizes = LoadSizesForProductIn(conn, null, productId);
                toppingIds = LoadToppingIdsForProductIn(conn, null, productId);
                return 0;
            });

            if (product == null)
                return null;

            Dictionary<string, MilkTeaItemLookup> mainItems = LoadMainItemMap(includeInactive: true);
            for (int i = 0; i < sizes.Count; i++)
                EnrichSize(sizes[i], mainItems);

            product.Sizes = sizes;
            product.ToppingProductIds = toppingIds;
            return product;
        }

        /// <summary>Đọc danh sách nhóm lựa chọn (Đường, Đá). Chưa có tệp phụ trả rỗng, không tạo tệp.</summary>
        public List<MilkTeaOptionGroup> LoadOptionGroups()
        {
            if (!MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return new List<MilkTeaOptionGroup>();

            return DbHelper.Read(_storePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT NHOM, TEN, BATBUOC FROM TS_NHOMLUACHON ORDER BY NHOM");
                var list = new List<MilkTeaOptionGroup>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new MilkTeaOptionGroup
                    {
                        Group = NormalizeGroupKind(DbHelper.Int(r["NHOM"])),
                        Name = DbHelper.Str(r["TEN"]) ?? "",
                        IsRequired = DbHelper.Int(r["BATBUOC"]) != 0
                    });
                }
                return list;
            });
        }

        /// <summary>Đọc toàn bộ mức lựa chọn sắp theo nhóm, thứ tự, tên. Chưa có tệp phụ trả rỗng, không tạo tệp.</summary>
        public List<MilkTeaOption> LoadOptions()
        {
            if (!MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return new List<MilkTeaOption>();

            return DbHelper.Read(_storePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NHOM, TEN, THUTU, MACDINH FROM TS_LUACHON ORDER BY NHOM, THUTU, TEN");
                var list = new List<MilkTeaOption>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new MilkTeaOption
                    {
                        Id = DbHelper.Str(r["ID"]) ?? "",
                        Group = NormalizeGroupKind(DbHelper.Int(r["NHOM"])),
                        Name = DbHelper.Str(r["TEN"]) ?? "",
                        SortOrder = DbHelper.Int(r["THUTU"]),
                        IsDefault = DbHelper.Int(r["MACDINH"]) != 0
                    });
                }
                return list;
            });
        }

        /// <summary>
        /// Đọc danh sách topping kèm tên, giá, trạng thái từ DMATHANG.
        /// Khi <paramref name="forSale"/> = true: bỏ topping đã xóa hoặc STATUS khác 30;
        /// giữ topping TAMKHOA khác 0 kèm cờ IsOutOfStock = true ("Hết").
        /// </summary>
        public List<MilkTeaTopping> LoadToppings(bool forSale = false)
        {
            if (!MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return new List<MilkTeaTopping>();

            List<MilkTeaTopping> raw = DbHelper.Read(_storePath, conn => LoadToppingsRawIn(conn, null));
            Dictionary<string, MilkTeaItemLookup> mainItems = LoadMainItemMap(includeInactive: true);

            var result = new List<MilkTeaTopping>(raw.Count);
            for (int i = 0; i < raw.Count; i++)
            {
                MilkTeaTopping t = raw[i];
                EnrichTopping(t, mainItems);
                if (forSale && !t.IsAvailable)
                    continue;
                result.Add(t);
            }
            return result;
        }

        /// <summary>Đọc bản chụp đầy đủ (món gốc, nhóm lựa chọn, mức lựa chọn, topping). Chưa có tệp phụ trả rỗng.</summary>
        public MilkTeaCatalogSnapshot LoadCatalog(bool forSale = false)
        {
            var snap = new MilkTeaCatalogSnapshot();
            if (!MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return snap;

            List<MilkTeaProduct> products = null;
            List<MilkTeaSize> sizes = null;
            List<KeyValuePair<string, string>> productToppings = null;
            List<MilkTeaTopping> toppings = null;
            List<MilkTeaOptionGroup> groups = null;
            List<MilkTeaOption> options = null;

            DbHelper.Read(_storePath, conn =>
            {
                products = LoadProductsRawIn(conn, null);
                sizes = LoadSizesRawIn(conn, null);
                productToppings = LoadProductToppingsRawIn(conn, null);
                toppings = LoadToppingsRawIn(conn, null);
                groups = LoadOptionGroupsIn(conn, null);
                options = LoadOptionsIn(conn, null);
                return 0;
            });

            Dictionary<string, MilkTeaItemLookup> mainItems = LoadMainItemMap(includeInactive: true);
            var definedToppings = new HashSet<string>(StringComparer.Ordinal);
            var filteredToppings = new List<MilkTeaTopping>(toppings.Count);
            for (int i = 0; i < toppings.Count; i++)
            {
                MilkTeaTopping t = toppings[i];
                EnrichTopping(t, mainItems);
                definedToppings.Add(t.ProductId);
                if (!forSale || t.IsAvailable)
                    filteredToppings.Add(t);
            }

            AssembleProducts(products, sizes, productToppings, definedToppings, mainItems, forSale);
            snap.Products = products;
            snap.OptionGroups = groups;
            snap.Options = options;
            snap.Toppings = filteredToppings;
            return snap;
        }

        /// <summary>Đọc danh sách mặt hàng đang bán (STATUS = 30, trừ 'KM') từ CSDL chính để chọn làm size hoặc topping.</summary>
        public List<MilkTeaItemLookup> LoadSelectableMainItems()
        {
            Dictionary<string, MilkTeaItemLookup> map = LoadMainItemMap(includeInactive: false);
            var list = new List<MilkTeaItemLookup>(map.Count);
            foreach (MilkTeaItemLookup item in map.Values)
            {
                if (!string.Equals(item.ProductId, ProductRepository.SystemProductId, StringComparison.OrdinalIgnoreCase))
                    list.Add(item);
            }
            var cmp = AppCulture.Vi.CompareInfo;
            list.Sort(delegate (MilkTeaItemLookup a, MilkTeaItemLookup b)
            {
                int c = cmp.Compare(a.Name ?? "", b.Name ?? "", System.Globalization.CompareOptions.IgnoreCase);
                return c != 0 ? c : string.CompareOrdinal(a.Code ?? "", b.Code ?? "");
            });
            return list;
        }

        /// <summary>Đọc tập DMATHANGID đã khai báo làm size trà sữa trong _TRASUA.FDB (chưa có tệp trả rỗng, không tạo tệp).</summary>
        public HashSet<string> LoadDeclaredSizeProductIds()
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (!MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return set;

            return DbHelper.Read(_storePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null, "SELECT DISTINCT DMATHANGID FROM TS_SIZE");
                foreach (DataRow r in dt.Rows)
                {
                    string id = DbHelper.Str(r["DMATHANGID"]);
                    if (!string.IsNullOrEmpty(id))
                        set.Add(id);
                }
                return set;
            });
        }

        // ------------------------------------------------------------------ Helpers đọc CSDL chính & ghép dữ liệu

        internal Dictionary<string, MilkTeaItemLookup> LoadMainItemMap(bool includeInactive)
        {
            return DbHelper.Read(_mainDatabasePath, conn =>
            {
                string sql =
                    "SELECT M.ID, M.CODE, M.NAME, M.DNHOMMATHANGID, G.NAME AS GROUPNAME, " +
                    "COALESCE(M.GIABAN, 0) AS GIABAN, COALESCE(M.GIABAN2, 0) AS GIABAN2, " +
                    "COALESCE(M.GIABAN3, 0) AS GIABAN3, COALESCE(M.GIABAN4, 0) AS GIABAN4, " +
                    "M.STATUS, M.TAMKHOA " +
                    "FROM DMATHANG M " +
                    "LEFT JOIN DNHOMMATHANG G ON G.ID = M.DNHOMMATHANGID " +
                    (includeInactive ? "" : "WHERE M.STATUS = @S ");
                DataTable dt = includeInactive
                    ? DbHelper.Table(conn, null, sql)
                    : DbHelper.Table(conn, null, sql, "@S", MilkTeaConstants.ActiveProductStatus);

                DataTable recipeDt = DbHelper.Table(conn, null,
                    "SELECT DISTINCT DMATHANGID FROM DDINHLUONG WHERE STATUS = @S",
                    "@S", MilkTeaConstants.ActiveProductStatus);
                var hasRecipeSet = new HashSet<string>(StringComparer.Ordinal);
                foreach (DataRow rr in recipeDt.Rows)
                {
                    string pid = DbHelper.Str(rr["DMATHANGID"]);
                    if (!string.IsNullOrEmpty(pid))
                        hasRecipeSet.Add(pid);
                }

                var map = new Dictionary<string, MilkTeaItemLookup>(dt.Rows.Count, StringComparer.Ordinal);
                foreach (DataRow r in dt.Rows)
                {
                    string id = DbHelper.Str(r["ID"]) ?? "";
                    if (id.Length == 0)
                        continue;
                    map[id] = new MilkTeaItemLookup
                    {
                        ProductId = id,
                        Code = DbHelper.Str(r["CODE"]) ?? "",
                        Name = DbHelper.Str(r["NAME"]) ?? "",
                        GroupId = DbHelper.Str(r["DNHOMMATHANGID"]) ?? "",
                        GroupName = DbHelper.Str(r["GROUPNAME"]) ?? "",
                        SellPrice = DbHelper.Dec(r["GIABAN"]),
                        SellPrice2 = DbHelper.Dec(r["GIABAN2"]),
                        SellPrice3 = DbHelper.Dec(r["GIABAN3"]),
                        SellPrice4 = DbHelper.Dec(r["GIABAN4"]),
                        Status = DbHelper.Int(r["STATUS"]),
                        IsOutOfStock = DbHelper.Int(r["TAMKHOA"]) != 0,
                        HasRecipe = hasRecipeSet.Contains(id)
                    };
                }
                return map;
            });
        }

        private static void AssembleProducts(
            List<MilkTeaProduct> products,
            List<MilkTeaSize> sizes,
            List<KeyValuePair<string, string>> productToppings,
            HashSet<string> definedToppings,
            Dictionary<string, MilkTeaItemLookup> mainItems,
            bool forSale)
        {
            var byId = new Dictionary<string, MilkTeaProduct>(products.Count, StringComparer.Ordinal);
            for (int i = 0; i < products.Count; i++)
                byId[products[i].Id] = products[i];

            for (int i = 0; i < sizes.Count; i++)
            {
                MilkTeaSize sz = sizes[i];
                EnrichSize(sz, mainItems);
                if (forSale && !sz.IsAvailable)
                    continue;
                MilkTeaProduct parent;
                if (byId.TryGetValue(sz.MilkTeaProductId, out parent))
                    parent.Sizes.Add(sz);
            }

            for (int i = 0; i < productToppings.Count; i++)
            {
                string monId = productToppings[i].Key;
                string topId = productToppings[i].Value;
                if (definedToppings != null && !definedToppings.Contains(topId))
                    continue;
                if (forSale)
                {
                    MilkTeaItemLookup info;
                    if (!mainItems.TryGetValue(topId, out info) || info.Status != MilkTeaConstants.ActiveProductStatus)
                        continue;
                }
                MilkTeaProduct parent;
                if (byId.TryGetValue(monId, out parent) && !parent.ToppingProductIds.Contains(topId))
                    parent.ToppingProductIds.Add(topId);
            }

            if (forSale)
            {
                for (int i = products.Count - 1; i >= 0; i--)
                {
                    if (!products[i].IsActive || products[i].Sizes.Count == 0)
                        products.RemoveAt(i);
                }
            }
        }

        private static void EnrichSize(MilkTeaSize sz, Dictionary<string, MilkTeaItemLookup> mainItems)
        {
            MilkTeaItemLookup info;
            if (mainItems != null && !string.IsNullOrEmpty(sz.ProductId) && mainItems.TryGetValue(sz.ProductId, out info))
            {
                sz.ProductExists = true;
                sz.ProductCode = info.Code;
                sz.ProductName = info.Name;
                sz.Price = info.SellPrice;
                sz.Price2 = info.SellPrice2;
                sz.Price3 = info.SellPrice3;
                sz.Price4 = info.SellPrice4;
                sz.ProductStatus = info.Status;
                sz.IsAvailable = info.Status == MilkTeaConstants.ActiveProductStatus;
                sz.IsOutOfStock = info.IsOutOfStock;
                sz.HasRecipe = info.HasRecipe;
            }
            else
            {
                sz.ProductExists = false;
                sz.ProductCode = "";
                sz.ProductName = "";
                sz.Price = 0m;
                sz.Price2 = 0m;
                sz.Price3 = 0m;
                sz.Price4 = 0m;
                sz.ProductStatus = 0;
                sz.IsAvailable = false;
                sz.IsOutOfStock = false;
                sz.HasRecipe = false;
            }
        }

        private static void EnrichTopping(MilkTeaTopping top, Dictionary<string, MilkTeaItemLookup> mainItems)
        {
            MilkTeaItemLookup info;
            if (mainItems != null && !string.IsNullOrEmpty(top.ProductId) && mainItems.TryGetValue(top.ProductId, out info))
            {
                top.ProductExists = true;
                top.ProductCode = info.Code;
                top.ProductName = info.Name;
                top.Price = info.SellPrice;
                top.Price2 = info.SellPrice2;
                top.Price3 = info.SellPrice3;
                top.Price4 = info.SellPrice4;
                top.ProductStatus = info.Status;
                top.IsAvailable = info.Status == MilkTeaConstants.ActiveProductStatus;
                top.IsOutOfStock = info.IsOutOfStock;
            }
            else
            {
                top.ProductExists = false;
                top.ProductCode = "";
                top.ProductName = "";
                top.Price = 0m;
                top.Price2 = 0m;
                top.Price3 = 0m;
                top.Price4 = 0m;
                top.ProductStatus = 0;
                top.IsAvailable = false;
                top.IsOutOfStock = false;
            }
        }
    }
}
