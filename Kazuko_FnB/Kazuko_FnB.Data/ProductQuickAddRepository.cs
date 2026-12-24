using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Ngoại lệ nội bộ để kích hoạt rollback toàn bộ giao dịch khi một mục trong đợt nhập lỗi.</summary>
    public sealed class ProductQuickAddRollbackException : Exception
    {
        public ProductQuickAddRollbackException(string message) : base(message) { }
    }

    /// <summary>
    /// Đọc dữ liệu tra cứu và ghi hàng loạt (nhóm mới, đơn vị mới, toàn bộ mặt hàng) trong MỘT transaction
    /// cho chức năng Thêm nhanh mặt hàng từ Excel (docs/specs/nhap-excel.md §3).
    /// Tái sử dụng trực tiếp ProductGroupRepository.SaveIn và ProductRepository.SaveProductIn (không chép lại SQL INSERT).
    /// </summary>
    public sealed class ProductQuickAddRepository
    {
        private const int ActiveStatus = 30;

        private readonly string _databasePath;
        private readonly ProductRepository _productRepo;
        private readonly ProductGroupRepository _groupRepo;
        private readonly FormRepository _formRepo;

        public ProductQuickAddRepository(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            _databasePath = databasePath;
            _productRepo = new ProductRepository(databasePath);
            _groupRepo = new ProductGroupRepository(databasePath);
            _formRepo = new FormRepository(databasePath);
        }

        /// <summary>Đọc bản chụp tra cứu hiện có: tên/mã mặt hàng, nhóm, đơn vị, loại, đối tác ký gửi (STATUS = 30).</summary>
        public ProductQuickAddLookupSnapshot LoadSnapshot()
        {
            var snap = new ProductQuickAddLookupSnapshot();
            DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT CODE, NAME FROM DMATHANG WHERE STATUS = @S", "@S", ActiveStatus);
                foreach (DataRow r in dt.Rows)
                {
                    string normName = ProductText.NormalizeName(DbHelper.Str(r["NAME"]));
                    if (normName.Length > 0)
                        snap.ExistingProductNames.Add(normName);
                    string code = (DbHelper.Str(r["CODE"]) ?? "").Trim();
                    if (code.Length > 0)
                        snap.ExistingProductCodes.Add(code);
                }
                return 0;
            });

            snap.ActiveGroups = _groupRepo.LoadAll();
            snap.ActiveUnits = _formRepo.LoadAll("DDONVITINH");
            snap.ActiveTypes = _productRepo.LoadTypes();
            snap.ActiveConsignments = LoadConsignmentsSafe();
            return snap;
        }

        public bool HasConsignmentTable()
        {
            return DbHelper.Read(_databasePath, conn => CatalogRepository.TableExists(conn, "DDOITACKYGUI"));
        }

        private List<LookupItem> LoadConsignmentsSafe()
        {
            return HasConsignmentTable() ? _formRepo.LoadAll("DDOITACKYGUI") : new List<LookupItem>();
        }

        /// <summary>
        /// Ghi nhóm mới, đơn vị mới và toàn bộ mặt hàng trong MỘT transaction.
        /// Bất kỳ lỗi nào giữa chừng sẽ rollback toàn bộ (không để lại nhóm, đơn vị hay mặt hàng nào trong DB).
        /// </summary>
        public ProductQuickAddSaveResult SaveBatch(
            IList<ProductQuickAddBatchItem> items,
            string actorId,
            ProductSaveOptions options,
            Func<string, Func<string, bool>, string> codeGenerator,
            Action<int> faultAfterProductIndexForTest = null)
        {
            return SaveBatch(items, actorId, options, codeGenerator, faultAfterProductIndexForTest, null);
        }

        /// <summary>
        /// Ghi nhóm mới, đơn vị mới, toàn bộ mặt hàng và gọi callback ghi lưu vết trong CÙNG một transaction.
        /// </summary>
        public ProductQuickAddSaveResult SaveBatch(
            IList<ProductQuickAddBatchItem> items,
            string actorId,
            ProductSaveOptions options,
            Func<string, Func<string, bool>, string> codeGenerator,
            Action<int> faultAfterProductIndexForTest,
            Action<FbConnection, FbTransaction> afterSaveInTx)
        {
            var result = new ProductQuickAddSaveResult();
            if (items == null || items.Count == 0)
            {
                result.ErrorMessage = ProductQuickAddText.NoData;
                return result;
            }
            if (options == null)
                options = new ProductSaveOptions();

            var savedProductIds = new List<string>();
            var createdGroupIds = new List<string>();
            var createdUnitIds = new List<string>();
            var emptyRecipes = new List<RecipeLine>();

            try
            {
                DbHelper.InTransaction(_databasePath, (conn, tx) =>
                {
                    var groupIdByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    var groupCodeById = new Dictionary<string, string>(StringComparer.Ordinal);
                    LoadActiveGroupsIn(conn, tx, groupIdByName, groupCodeById);

                    var unitIdByName = LoadActiveUnitsIn(conn, tx);
                    var usedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    // 1. Tạo các nhóm mặt hàng mới (so không phân biệt hoa/thường, giữ dấu tiếng Việt).
                    for (int i = 0; i < items.Count; i++)
                    {
                        ProductQuickAddBatchItem item = items[i];
                        if (item == null || item.Product == null)
                            continue;
                        if (!string.IsNullOrEmpty(item.Product.GroupId) || string.IsNullOrWhiteSpace(item.GroupName))
                            continue;
                        string norm = ProductText.NormalizeName(item.GroupName);
                        if (norm.Length == 0 || groupIdByName.ContainsKey(norm))
                            continue;

                        var newGroup = new ProductGroupRow
                        {
                            Name = norm,
                            Code = "",
                            DrinkTypeId = "1"
                        };
                        string gErr;
                        string newGroupId = ProductGroupRepository.SaveIn(conn, tx, newGroup, actorId, out gErr);
                        if (gErr != null || string.IsNullOrEmpty(newGroupId))
                            throw new ProductQuickAddRollbackException(gErr ?? ("Không tạo được nhóm mặt hàng '" + norm + "'."));

                        groupIdByName[norm] = newGroupId;
                        groupCodeById[newGroupId] = newGroup.Code ?? "";
                        createdGroupIds.Add(newGroupId);
                    }

                    // 2. Tạo các đơn vị tính mới (chung cho cả ĐVT lẻ và ĐVT chẵn, giữ dấu tiếng Việt).
                    for (int i = 0; i < items.Count; i++)
                    {
                        ProductQuickAddBatchItem item = items[i];
                        if (item == null || item.Product == null)
                            continue;
                        if (string.IsNullOrEmpty(item.Product.UnitId) && !string.IsNullOrWhiteSpace(item.UnitName))
                            EnsureUnitIn(conn, tx, ProductText.NormalizeName(item.UnitName), actorId, unitIdByName, createdUnitIds);
                        if (string.IsNullOrEmpty(item.Product.BigUnitId) && !string.IsNullOrWhiteSpace(item.BigUnitName))
                            EnsureUnitIn(conn, tx, ProductText.NormalizeName(item.BigUnitName), actorId, unitIdByName, createdUnitIds);
                    }

                    // 3. Lưu từng mặt hàng qua chính ProductRepository.SaveProductIn.
                    for (int i = 0; i < items.Count; i++)
                    {
                        ProductQuickAddBatchItem item = items[i];
                        if (item == null || item.Product == null)
                            continue;
                        ProductRow row = item.Product;

                        if (string.IsNullOrEmpty(row.GroupId) && !string.IsNullOrWhiteSpace(item.GroupName))
                        {
                            string gid;
                            if (groupIdByName.TryGetValue(ProductText.NormalizeName(item.GroupName), out gid))
                                row.GroupId = gid;
                        }
                        if (string.IsNullOrEmpty(row.UnitId) && !string.IsNullOrWhiteSpace(item.UnitName))
                        {
                            string uid;
                            if (unitIdByName.TryGetValue(ProductText.NormalizeName(item.UnitName), out uid))
                                row.UnitId = uid;
                        }
                        if (string.IsNullOrEmpty(row.BigUnitId) && !string.IsNullOrWhiteSpace(item.BigUnitName))
                        {
                            string buid;
                            if (unitIdByName.TryGetValue(ProductText.NormalizeName(item.BigUnitName), out buid))
                                row.BigUnitId = buid;
                        }
                        if (string.IsNullOrEmpty(row.BigUnitId))
                            row.QuyDoi = null;

                        if (codeGenerator != null && string.IsNullOrEmpty(row.Code) && !string.IsNullOrEmpty(row.GroupId))
                        {
                            string prefix;
                            if (groupCodeById.TryGetValue(row.GroupId, out prefix) && !string.IsNullOrEmpty(prefix))
                            {
                                string generated = codeGenerator(prefix, delegate (string c)
                                {
                                    return usedCodes.Contains(c) || ProductRepository.IsCodeTakenIn(conn, tx, c, "");
                                });
                                if (!string.IsNullOrEmpty(generated))
                                    row.Code = generated;
                            }
                        }

                        ProductSaveResult saved = _productRepo.SaveProductIn(conn, tx, row, emptyRecipes, actorId, options);
                        if (!saved.Ok || string.IsNullOrEmpty(saved.SavedId))
                            throw new ProductQuickAddRollbackException(saved.ErrorMessage ?? "Không lưu được mặt hàng.");

                        savedProductIds.Add(saved.SavedId);
                        if (!string.IsNullOrEmpty(row.Code))
                            usedCodes.Add(row.Code);

                        if (faultAfterProductIndexForTest != null)
                            faultAfterProductIndexForTest(i);
                    }

                    if (savedProductIds.Count > 0 && afterSaveInTx != null)
                        afterSaveInTx(conn, tx);
                });

                result.Ok = true;
                result.SavedProductIds = savedProductIds;
                result.CreatedGroupIds = createdGroupIds;
                result.CreatedUnitIds = createdUnitIds;
                return result;
            }
            catch (ProductQuickAddRollbackException ex)
            {
                ResetItemIds(items);
                result.Ok = false;
                result.ErrorMessage = UserError.Text(ex);
                return result;
            }
            catch
            {
                ResetItemIds(items);
                throw;
            }
        }

        private static void ResetItemIds(IList<ProductQuickAddBatchItem> items)
        {
            if (items == null)
                return;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].Product != null)
                {
                    items[i].Product.Id = null;
                    items[i].Product.CreatedById = null;
                    items[i].Product.CreatedAt = null;
                }
            }
        }

        private static void LoadActiveGroupsIn(
            FbConnection conn,
            FbTransaction tx,
            Dictionary<string, string> idByName,
            Dictionary<string, string> codeById)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT ID, NAME, CODE FROM DNHOMMATHANG WHERE STATUS = @S", "@S", ActiveStatus);
            foreach (DataRow r in dt.Rows)
            {
                string id = DbHelper.Str(r["ID"]) ?? "";
                string norm = ProductText.NormalizeName(DbHelper.Str(r["NAME"]));
                string code = DbHelper.Str(r["CODE"]) ?? "";
                if (id.Length > 0)
                {
                    codeById[id] = code;
                    if (norm.Length > 0 && !idByName.ContainsKey(norm))
                        idByName[norm] = id;
                }
            }
        }

        private static Dictionary<string, string> LoadActiveUnitsIn(FbConnection conn, FbTransaction tx)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT ID, NAME FROM DDONVITINH WHERE STATUS = @S", "@S", ActiveStatus);
            foreach (DataRow r in dt.Rows)
            {
                string id = DbHelper.Str(r["ID"]) ?? "";
                string norm = ProductText.NormalizeName(DbHelper.Str(r["NAME"]));
                if (id.Length > 0 && norm.Length > 0 && !map.ContainsKey(norm))
                    map[norm] = id;
            }
            return map;
        }

        private static void EnsureUnitIn(
            FbConnection conn,
            FbTransaction tx,
            string unitName,
            string actorId,
            Dictionary<string, string> unitIdByName,
            List<string> createdUnitIds)
        {
            string norm = ProductText.NormalizeName(unitName);
            if (norm.Length == 0 || unitIdByName.ContainsKey(norm))
                return;

            if (IsUnitNameTakenIn(conn, tx, norm))
                throw new ProductQuickAddRollbackException("Đơn vị tính '" + norm + "' đã tồn tại trong hệ thống!");

            string newId = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED) " +
                "VALUES (@ID, @NAME, @ST, @UC, @TC, NULL, NULL)",
                "@ID", newId,
                "@NAME", norm,
                "@ST", ActiveStatus,
                "@UC", actorId ?? "",
                "@TC", DbHelper.Now());

            unitIdByName[norm] = newId;
            createdUnitIds.Add(newId);
        }

        private static bool IsUnitNameTakenIn(FbConnection conn, FbTransaction tx, string unitName)
        {
            string norm = ProductText.NormalizeName(unitName);
            if (norm.Length == 0)
                return false;
            DataTable dt = DbHelper.Table(conn, tx, "SELECT NAME FROM DDONVITINH");
            foreach (DataRow r in dt.Rows)
            {
                if (string.Equals(ProductText.NormalizeName(DbHelper.Str(r["NAME"])), norm, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
