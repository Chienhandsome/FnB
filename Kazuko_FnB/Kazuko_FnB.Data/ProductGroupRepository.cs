using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc/ghi nhóm mặt hàng (DNHOMMATHANG, spec 1.1/1.3/3.1b/3.3).
    /// Nhóm mới: STATUS = 30, SORTORDER = 'ZZZZ' (gốc) hoặc SORTORDER của nhóm cha, PARENTID/PARENTDIR '' ở gốc,
    /// AUTOID = MAX + 1, DLOAIDOID mặc định '1' (Đồ uống). Xóa nhóm bị chặn khi còn mặt hàng hoặc còn nhóm con.
    /// Mọi câu SQL tham số hóa; không DDL.
    /// </summary>
    public sealed partial class ProductGroupRepository
    {
        public const string TableName = "DNHOMMATHANG";
        private const int ActiveStatus = 30;

        private readonly string _databasePath;

        public ProductGroupRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        /// <summary>Mọi nhóm đang dùng (STATUS = 30), xếp theo SORTORDER rồi tên — dữ liệu cho cây nhóm.</summary>
        public List<ProductGroupRow> LoadAll()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, CODE, DLOAIDOID, SIMAGEID, PARENTID, PARENTDIR, SORTORDER, AUTOID, STATUS, " +
                    "USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED " +
                    "FROM DNHOMMATHANG WHERE STATUS = @S ORDER BY SORTORDER, NAME", "@S", ActiveStatus);
                var list = new List<ProductGroupRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Bản đồ ID nhóm -> PARENTID (DNHOMMATHANG STATUS = 30) để duyệt nhóm cha khi áp khuyến mại theo nhóm.</summary>
        public static Dictionary<string, string> LoadParentMapIn(FbConnection conn, FbTransaction tx)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT ID, COALESCE(PARENTID, '') AS PARENTID FROM DNHOMMATHANG WHERE STATUS = @S",
                "@S", ActiveStatus);
            var map = new Dictionary<string, string>(dt.Rows.Count, StringComparer.Ordinal);
            foreach (DataRow r in dt.Rows)
            {
                string id = DbHelper.Str(r["ID"]) ?? "";
                if (id.Length > 0)
                    map[id] = (DbHelper.Str(r["PARENTID"]) ?? "").Trim();
            }
            return map;
        }

        /// <summary>
        /// Tra lô DMATHANG.ID -> DNHOMMATHANGID bằng truy vấn SQL tham số hóa (dùng cho bộ tra thuế suất theo nhóm
        /// khi dòng hóa đơn trong bộ nhớ chưa gán sẵn ProductGroupId).
        /// </summary>
        public static Dictionary<string, string> LoadProductGroupIdsByProductIds(string databasePath, ICollection<string> productIds)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || productIds == null || productIds.Count == 0)
                return new Dictionary<string, string>(StringComparer.Ordinal);
            return DbHelper.Read(databasePath, conn => LoadProductGroupIdsByProductIdsIn(conn, null, productIds));
        }

        /// <summary>Phiên bản dùng lại kết nối/transaction đang mở của <see cref="LoadProductGroupIdsByProductIds"/>.</summary>
        public static Dictionary<string, string> LoadProductGroupIdsByProductIdsIn(
            FbConnection conn,
            FbTransaction tx,
            ICollection<string> productIds)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            if (conn == null || productIds == null || productIds.Count == 0)
                return map;

            var distinct = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string rawId in productIds)
            {
                if (string.IsNullOrWhiteSpace(rawId))
                    continue;
                string id = rawId.Trim();
                if (seen.Add(id))
                    distinct.Add(id);
            }
            if (distinct.Count == 0)
                return map;

            // Firebird 2.5 hỗ trợ tối đa 1.500 phần tử trong mệnh đề IN; tách lô 500 để một hóa đơn thông thường chỉ chạy 1 câu SQL.
            const int batchSize = 500;
            for (int offset = 0; offset < distinct.Count; offset += batchSize)
            {
                int count = Math.Min(batchSize, distinct.Count - offset);
                var paramNames = new string[count];
                var args = new object[count * 2];
                for (int i = 0; i < count; i++)
                {
                    string name = "@P" + i;
                    paramNames[i] = name;
                    args[i * 2] = name;
                    args[i * 2 + 1] = distinct[offset + i];
                }
                string sql = "SELECT ID, COALESCE(DNHOMMATHANGID, '') AS GID FROM DMATHANG WHERE ID IN ("
                    + string.Join(", ", paramNames) + ")";
                DataTable dt = DbHelper.Table(conn, tx, sql, args);
                foreach (DataRow r in dt.Rows)
                {
                    string pid = DbHelper.Str(r["ID"]) ?? "";
                    if (pid.Length > 0)
                        map[pid] = (DbHelper.Str(r["GID"]) ?? "").Trim();
                }
            }
            return map;
        }

        /// <summary>Một nhóm (mọi STATUS); null nếu không có.</summary>
        public ProductGroupRow Load(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, CODE, DLOAIDOID, SIMAGEID, PARENTID, PARENTDIR, SORTORDER, AUTOID, STATUS, " +
                    "USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED " +
                    "FROM DNHOMMATHANG WHERE ID = @I", "@I", id);
                return dt.Rows.Count == 0 ? null : RowFrom(dt.Rows[0]);
            });
        }

        /// <summary>Tên nhóm đã tồn tại chưa (không phân biệt hoa/thường, giữ dấu tiếng Việt, cắt khoảng trắng, trùng toàn bảng)?</summary>
        public bool IsNameTaken(string name, string excludeId)
        {
            string norm = ProductText.NormalizeName(name);
            if (norm.Length == 0)
                return false;
            return DbHelper.Read(_databasePath, conn => IsNameTakenIn(conn, null, norm, excludeId));
        }

        /// <summary>Số mặt hàng đang dùng thuộc nhóm (để chặn xóa nhóm còn hàng).</summary>
        public int CountProducts(string groupId)
        {
            if (string.IsNullOrEmpty(groupId))
                return 0;
            return DbHelper.Read(_databasePath, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM DMATHANG WHERE DNHOMMATHANGID = @G AND STATUS = @S",
                    "@G", groupId, "@S", ActiveStatus)));
        }

        /// <summary>Nhóm có nhóm con đang dùng không (để chặn xóa nhóm còn con)?</summary>
        public bool HasChildren(string groupId)
        {
            if (string.IsNullOrEmpty(groupId))
                return false;
            return DbHelper.Read(_databasePath, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM DNHOMMATHANG WHERE PARENTID = @G AND STATUS = @S",
                    "@G", groupId, "@S", ActiveStatus)) > 0);
        }

        /// <summary>
        /// Lưu nhóm (thêm/sửa) trong một transaction; kiểm trùng tên trong cùng transaction.
        /// Trả ID đã lưu; lỗi thì trả ErrorMessage (null khi lưu được).
        /// </summary>
        public string Save(ProductGroupRow row, string actorId, out string errorMessage)
        {
            return Save(row, actorId, out errorMessage, null);
        }

        /// <summary>Lưu nhóm hàng kèm ghi lưu vết trong cùng transaction.</summary>
        public string Save(
            ProductGroupRow row,
            string actorId,
            out string errorMessage,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            errorMessage = null;
            if (row == null)
            {
                errorMessage = "Không có dữ liệu nhóm.";
                return null;
            }
            string savedId = null;
            string error = null;
            bool wasNew = string.IsNullOrEmpty(row.Id);
            try
            {
                DbHelper.InTransaction(_databasePath, (conn, tx) =>
                {
                    savedId = SaveIn(conn, tx, row, actorId, out error);
                    if (error == null && savedId != null && auditEntriesFactory != null)
                    {
                        IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(savedId);
                        if (entries != null)
                            ActivityLogRepository.InsertBatch(conn, tx, entries);
                    }
                });
            }
            catch
            {
                if (wasNew)
                    row.Id = null;
                throw;
            }
            if (error != null && wasNew)
                row.Id = null;
            errorMessage = error;
            return error == null ? savedId : null;
        }

        /// <summary>Lưu nhóm trong transaction đã mở sẵn (dùng chung cho Save và Thêm nhanh mặt hàng từ Excel).</summary>
        public static string SaveIn(FbConnection conn, FbTransaction tx, ProductGroupRow row, string actorId, out string errorMessage)
        {
            errorMessage = null;
            if (row == null)
            {
                errorMessage = "Không có dữ liệu nhóm.";
                return null;
            }
            bool isNew = string.IsNullOrEmpty(row.Id);
            bool idAssigned = false;
            try
            {
                string name = ProductText.NormalizeName(row.Name);
                if (name.Length == 0)
                {
                    errorMessage = "Trường \"Tên nhóm\" không được trống!";
                    return null;
                }
                row.Name = name;
                if (IsNameTakenIn(conn, tx, name, row.Id))
                {
                    errorMessage = string.Format("Giá trị \"{0}\" ở trường \"Tên nhóm\" đã tồn tại!", name);
                    return null;
                }

                if (isNew)
                {
                    row.Id = DbHelper.NewId();
                    idAssigned = true;
                    row.Status = ActiveStatus;
                    row.CreatedById = actorId;
                    row.CreatedAt = DbHelper.Now();
                    row.ModifiedById = null;
                    row.ModifiedAt = null;
                    row.AutoId = NextAutoId(conn, tx);
                    string parentId = string.IsNullOrEmpty(row.ParentId) ? "" : row.ParentId;
                    row.ParentId = parentId;
                    if (parentId.Length == 0)
                    {
                        row.ParentDir = "";
                        row.SortOrder = "ZZZZ";
                    }
                    else
                    {
                        ProductGroupRow parent = LoadIn(conn, tx, parentId);
                        if (parent != null && parent.Status != ActiveStatus)
                            parent = null;
                        row.ParentDir = parent == null ? "" : (parent.ParentDir ?? "") + parent.Id + ":";
                        row.SortOrder = parent == null ? "ZZZZ" : (parent.SortOrder ?? "ZZZZ");
                    }
                    if (string.IsNullOrEmpty(row.DrinkTypeId))
                        row.DrinkTypeId = "1";
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, SIMAGEID, PARENTID, PARENTDIR, SORTORDER, AUTOID, STATUS, " +
                        "USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED) " +
                        "VALUES (@ID, @NAME, @CODE, @DLOAIDOID, @SIMAGEID, @PARENTID, @PARENTDIR, @SORTORDER, @AUTOID, @STATUS, " +
                        "@USERCREATEDID, @TIMECREATED, NULL, NULL)",
                        GroupParams(row));
                }
                else
                {
                    row.ModifiedById = actorId;
                    row.ModifiedAt = DbHelper.Now();
                    int updated = DbHelper.Exec(conn, tx,
                        "UPDATE DNHOMMATHANG SET NAME = @NAME, CODE = @CODE, DLOAIDOID = @DLOAIDOID, SIMAGEID = @SIMAGEID, " +
                        "USERMODIFIEDID = @USERMODIFIEDID, TIMEMODIFIED = @TIMEMODIFIED WHERE ID = @ID",
                        GroupParams(row));
                    if (updated == 0)
                    {
                        errorMessage = "Nhóm không còn tồn tại.";
                        return null;
                    }
                }
                return row.Id;
            }
            catch
            {
                if (idAssigned)
                    row.Id = null;
                throw;
            }
        }

        /// <summary>
        /// Xóa hẳn nhóm. Bị chặn khi còn mặt hàng (STATUS = 30) hoặc còn nhóm con.
        /// Trả null khi xóa được, ngược lại trả thông báo chặn (mẫu framework).
        /// </summary>
        public string Delete(string groupId)
        {
            return Delete(groupId, null);
        }

        /// <summary>Xóa hẳn nhóm hàng kèm ghi lưu vết trong cùng transaction.</summary>
        public string Delete(string groupId, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(groupId))
                return "Không có nhóm để xóa.";
            ProductGroupRow row = Load(groupId);
            if (row == null)
                return "Nhóm không còn tồn tại.";
            // M6: đếm + xóa trong CÙNG một transaction (không để mặt hàng/nhóm con chen vào giữa).
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                int products = DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM DMATHANG WHERE DNHOMMATHANGID = @G AND STATUS = @S",
                    "@G", groupId, "@S", ActiveStatus));
                if (products > 0)
                {
                    error = ReferenceChecker.BlockedMessage("nhóm mặt hàng", row.Name, products);
                    return;
                }
                int children = DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM DNHOMMATHANG WHERE PARENTID = @G AND STATUS = @S",
                    "@G", groupId, "@S", ActiveStatus));
                if (children > 0)
                {
                    error = ReferenceChecker.BlockedMessage("nhóm mặt hàng", row.Name, children);
                    return;
                }
                if (DbHelper.Exec(conn, tx, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", groupId) == 0)
                {
                    error = "Nhóm không còn tồn tại.";
                    return;
                }
                ClearDefaultIfMatches(conn, tx, groupId);
                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(row.Name);
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
            });
            return error;
        }

        public string LoadDefaultId()
        {
            return DbHelper.Read(_databasePath, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT FIRST 1 DEFAULTID FROM STABLEDESC WHERE NAME = @T", "@T", TableName)));
        }

        public void SaveDefaultId(string id)
        {
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DbHelper.Exec(conn, tx, "UPDATE STABLEDESC SET DEFAULTID = @D WHERE NAME = @T",
                    "@D", string.IsNullOrEmpty(id) ? null : id, "@T", TableName);
            });
        }

        private static void ClearDefaultIfMatches(FbConnection conn, FbTransaction tx, string id)
        {
            DbHelper.Exec(conn, tx,
                "UPDATE STABLEDESC SET DEFAULTID = NULL WHERE NAME = @T AND DEFAULTID = @I",
                "@T", TableName, "@I", id);
        }

        private static bool IsNameTakenIn(FbConnection conn, FbTransaction tx, string name, string excludeId)
        {
            string norm = ProductText.NormalizeName(name);
            if (norm.Length == 0)
                return false;
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT ID, NAME FROM DNHOMMATHANG WHERE STATUS = @S",
                "@S", ActiveStatus);
            foreach (DataRow r in dt.Rows)
            {
                if (string.Equals(DbHelper.Str(r["ID"]), excludeId ?? "", StringComparison.Ordinal))
                    continue;
                if (string.Equals(ProductText.NormalizeName(DbHelper.Str(r["NAME"])), norm,
                    StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static int NextAutoId(FbConnection conn, FbTransaction tx)
        {
            object v = DbHelper.Scalar(conn, tx, "SELECT MAX(AUTOID) FROM DNHOMMATHANG");
            return v == null ? 1 : Convert.ToInt32(v) + 1;
        }

        private static ProductGroupRow LoadIn(FbConnection conn, FbTransaction tx, string id)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT ID, NAME, CODE, DLOAIDOID, SIMAGEID, PARENTID, PARENTDIR, SORTORDER, AUTOID, STATUS, " +
                "USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED FROM DNHOMMATHANG WHERE ID = @I", "@I", id);
            return dt.Rows.Count == 0 ? null : RowFrom(dt.Rows[0]);
        }

        private static object[] GroupParams(ProductGroupRow row)
        {
            return new object[]
            {
                "@ID", row.Id,
                "@NAME", row.Name,
                "@CODE", string.IsNullOrEmpty(row.Code) ? "" : row.Code,
                "@DLOAIDOID", string.IsNullOrEmpty(row.DrinkTypeId) ? "1" : row.DrinkTypeId,
                "@SIMAGEID", string.IsNullOrEmpty(row.ImageId) ? null : row.ImageId,
                "@PARENTID", string.IsNullOrEmpty(row.ParentId) ? "" : row.ParentId,
                "@PARENTDIR", string.IsNullOrEmpty(row.ParentDir) ? "" : row.ParentDir,
                "@SORTORDER", string.IsNullOrEmpty(row.SortOrder) ? "ZZZZ" : row.SortOrder,
                "@AUTOID", row.AutoId,
                "@STATUS", row.Status,
                "@USERCREATEDID", row.CreatedById,
                "@TIMECREATED", row.CreatedAt,
                "@USERMODIFIEDID", row.ModifiedById,
                "@TIMEMODIFIED", row.ModifiedAt
            };
        }

        private static ProductGroupRow RowFrom(DataRow r)
        {
            return new ProductGroupRow
            {
                Id = DbHelper.Str(r["ID"]),
                Name = DbHelper.Str(r["NAME"]),
                Code = DbHelper.Str(r["CODE"]) ?? "",
                DrinkTypeId = DbHelper.Str(r["DLOAIDOID"]) ?? "",
                ImageId = DbHelper.Str(r["SIMAGEID"]),
                ParentId = DbHelper.Str(r["PARENTID"]) ?? "",
                ParentDir = DbHelper.Str(r["PARENTDIR"]) ?? "",
                SortOrder = DbHelper.Str(r["SORTORDER"]) ?? "",
                AutoId = DbHelper.Int(r["AUTOID"]),
                Status = DbHelper.Int(r["STATUS"]),
                CreatedById = DbHelper.Str(r["USERCREATEDID"]),
                CreatedAt = r["TIMECREATED"] is DBNull ? (DateTime?)null : Convert.ToDateTime(r["TIMECREATED"]),
                ModifiedById = DbHelper.Str(r["USERMODIFIEDID"]),
                ModifiedAt = r["TIMEMODIFIED"] is DBNull ? (DateTime?)null : Convert.ToDateTime(r["TIMEMODIFIED"])
            };
        }
    }
}
