using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Danh mục Loại mặt hàng (DLOAIMATHANG), spec docs/specs/loai-mat-hang-khac.md. Danh sách phẳng (ITEMTYPE 0/trống).
    /// Xóa = đưa vào thùng rác (STATUS -30); xóa vĩnh viễn chặn khi còn DMATHANG.DLOAIMATHANGID tham chiếu.
    /// Giá trị mặc định ở STABLEDESC.DEFAULTID (ID 5e8762f9-c48d-4885-b647-425dbbfcb3fd) như app gốc.
    /// </summary>
    public sealed class ProductTypeRepository
    {
        private const string Filter = "(ITEMTYPE IS NULL OR ITEMTYPE = 0)";
        private const int FlagOn = 30;
        private const int FlagOff = 0;

        private readonly string _databasePath;

        public ProductTypeRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        public List<ProductTypeRow> LoadAll()
        {
            return LoadByStatus(RecycleBin.ActiveStatus);
        }

        public List<ProductTypeRow> LoadRecycled()
        {
            return LoadByStatus(RecycleBin.RecycledStatus);
        }

        private List<ProductTypeRow> LoadByStatus(int status)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, NOTE, SIMAGEID, SORTORDER, COBANHANG, COTONKHO, CODINHLUONG " +
                    "FROM DLOAIMATHANG WHERE STATUS = @S AND " + Filter,
                    "@S", status);
                var items = new List<KeyValuePair<string, ProductTypeRow>>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    items.Add(new KeyValuePair<string, ProductTypeRow>(DbHelper.Str(r["SORTORDER"]) ?? "", RowFrom(r)));
                CompareInfo vi = new CultureInfo("vi-VN").CompareInfo;
                items.Sort(delegate (KeyValuePair<string, ProductTypeRow> a, KeyValuePair<string, ProductTypeRow> b)
                {
                    return CompareTypeOrder(a.Value.Id, a.Key, a.Value.Name, b.Value.Id, b.Key, b.Value.Name, vi);
                });
                var list = new List<ProductTypeRow>(items.Count);
                foreach (KeyValuePair<string, ProductTypeRow> kv in items)
                    list.Add(kv.Value);
                return list;
            });
        }

        public ProductTypeRow Load(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, NOTE, SIMAGEID, COBANHANG, COTONKHO, CODINHLUONG FROM DLOAIMATHANG WHERE ID = @I",
                    "@I", id);
                return dt.Rows.Count == 0 ? null : RowFrom(dt.Rows[0]);
            });
        }

        /// <summary>Thêm (Id rỗng) hoặc sửa (kể cả 8 loại có sẵn 0..7). Trả Id đã lưu; lỗi nghiệp vụ trả null và đặt <paramref name="error"/>.</summary>
        public string Save(ProductTypeRow row, string actorId, out string error, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            string err = null;
            string savedId = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = ProductText.NormalizeName(row.Name);
                if (name.Length == 0)
                {
                    err = ProductTypeText.NameEmpty;
                    return;
                }
                if (IsNameTakenIn(conn, tx, name, row.Id))
                {
                    err = ProductTypeText.NameDuplicate(name);
                    return;
                }
                string image = string.IsNullOrEmpty(row.ImageId) ? null : row.ImageId;
                int canSell = row.CanSell ? FlagOn : FlagOff;
                int hasStock = row.HasStock ? FlagOn : FlagOff;
                int hasRecipe = row.HasRecipe ? FlagOn : FlagOff;
                string id = row.Id;
                if (string.IsNullOrEmpty(id))
                {
                    id = DbHelper.NewId();
                    object maxAuto = DbHelper.Scalar(conn, tx, "SELECT MAX(AUTOID) FROM DLOAIMATHANG");
                    long autoId = maxAuto == null || maxAuto is DBNull ? 1 : Convert.ToInt64(maxAuto) + 1;
                    string note = string.IsNullOrWhiteSpace(row.Note) ? null : row.Note.Trim();
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DLOAIMATHANG (ID, NAME, NOTE, SIMAGEID, COBANHANG, COTONKHO, CODINHLUONG, STATUS, " +
                        "USERCREATEDID, TIMECREATED, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE, AUTOID) " +
                        "VALUES (@ID, @NAME, @NOTE, @IMG, @CBH, @CTK, @CDL, @STATUS, @UC, @TC, @SORT, '', '', 0, @AUTO)",
                        "@ID", id, "@NAME", name, "@NOTE", note, "@IMG", image,
                        "@CBH", canSell, "@CTK", hasStock, "@CDL", hasRecipe,
                        "@STATUS", RecycleBin.ActiveStatus, "@UC", actorId, "@TC", DbHelper.Now(),
                        "@SORT", NextSortOrder(conn, tx), "@AUTO", autoId);
                }
                else
                {
                    int updated = DbHelper.Exec(conn, tx,
                        "UPDATE DLOAIMATHANG SET NAME = @NAME, SIMAGEID = @IMG, COBANHANG = @CBH, COTONKHO = @CTK, " +
                        "CODINHLUONG = @CDL, USERMODIFIEDID = @UM, TIMEMODIFIED = @TM WHERE ID = @ID AND STATUS = @S",
                        "@NAME", name, "@IMG", image, "@CBH", canSell, "@CTK", hasStock, "@CDL", hasRecipe,
                        "@UM", actorId, "@TM", DbHelper.Now(), "@ID", id, "@S", RecycleBin.ActiveStatus);
                    if (updated == 0)
                    {
                        err = ProductTypeText.Gone;
                        return;
                    }
                }
                InsertAudit(conn, tx, auditEntriesFactory, id);
                row.Name = name;
                savedId = id;
            });
            error = err;
            return err == null ? savedId : null;
        }

        /// <summary>Đưa vào thùng rác (không chặn vì đang dùng). Trả null khi được, ngược lại trả lỗi.</summary>
        public string MoveToRecycle(string id, string actorId, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = NameOf(conn, tx, id);
                if (name == null || RecycleBin.MoveIn(conn, tx, ProductTypeText.TableName, id, actorId) == 0)
                {
                    error = ProductTypeText.Gone;
                    return;
                }
                ClearDefaultIfMatches(conn, tx, id);
                InsertAudit(conn, tx, auditEntriesFactory, name);
            });
            return error;
        }

        /// <summary>Khôi phục; chặn khi đã có loại mặt hàng đang dùng trùng tên.</summary>
        public string Restore(string id, string actorId)
        {
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = NameOf(conn, tx, id);
                if (name == null)
                {
                    error = ProductTypeText.Gone;
                    return;
                }
                if (IsNameTakenIn(conn, tx, name, id))
                {
                    error = RecycleText.RestoreDuplicate("loại mặt hàng", name);
                    return;
                }
                if (RecycleBin.RestoreIn(conn, tx, ProductTypeText.TableName, id, actorId) == 0)
                    error = ProductTypeText.Gone;
            });
            return error;
        }

        /// <summary>Xóa vĩnh viễn. Trả null khi xóa được, ngược lại trả thông báo chặn nếu còn DMATHANG tham chiếu.</summary>
        public string DeletePermanently(string id, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = NameOf(conn, tx, id);
                if (name == null)
                {
                    error = ProductTypeText.Gone;
                    return;
                }
                int refs = DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM DMATHANG WHERE DLOAIMATHANGID = @I", "@I", id));
                if (refs > 0)
                {
                    error = ProductTypeText.Blocked(name, refs);
                    return;
                }
                DbHelper.Exec(conn, tx, "DELETE FROM DLOAIMATHANG WHERE ID = @I", "@I", id);
                ClearDefaultIfMatches(conn, tx, id);
                InsertAudit(conn, tx, auditEntriesFactory, name);
            });
            return error;
        }

        public string LoadDefaultId()
        {
            return DbHelper.Read(_databasePath, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT FIRST 1 DEFAULTID FROM STABLEDESC WHERE NAME = @T", "@T", ProductTypeText.TableName)));
        }

        public void SaveDefaultId(string id)
        {
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DbHelper.Exec(conn, tx, "UPDATE STABLEDESC SET DEFAULTID = @D WHERE NAME = @T",
                    "@D", string.IsNullOrEmpty(id) ? null : id, "@T", ProductTypeText.TableName);
            });
        }

        /// <summary>
        /// Thứ tự chuẩn dùng chung cho ProductRepository.LoadTypes và ProductTypeRepository:
        /// giữ 8 loại có sẵn ('0'..'7') đứng trước đúng thứ tự 0..7, sau đó đến loại tự thêm theo SORTORDER rồi tên (vi-VN).
        /// </summary>
        internal static int CompareTypeOrder(
            string idA, string sortA, string nameA,
            string idB, string sortB, string nameB,
            CompareInfo vi)
        {
            int rankA = BuiltInRank(idA);
            int rankB = BuiltInRank(idB);
            if (rankA != rankB)
                return rankA.CompareTo(rankB);
            int sortCmp = string.CompareOrdinal(sortA ?? "", sortB ?? "");
            if (sortCmp != 0)
                return sortCmp;
            int nameCmp = vi.Compare(nameA ?? "", nameB ?? "", CompareOptions.IgnoreCase);
            if (nameCmp != 0)
                return nameCmp;
            return string.CompareOrdinal(idA ?? "", idB ?? "");
        }

        private static int BuiltInRank(string id)
        {
            if (id != null && id.Length == 1 && id[0] >= '0' && id[0] <= '7')
                return id[0] - '0';
            return 100;
        }

        // Cột NAME dùng collation UNICODE_CI_AI: so không phân biệt hoa thường và dấu. Bản trong thùng rác không chặn.
        private static bool IsNameTakenIn(FbConnection conn, FbTransaction tx, string name, string excludeId)
        {
            return DbHelper.Int(DbHelper.Scalar(conn, tx,
                "SELECT COUNT(*) FROM DLOAIMATHANG WHERE STATUS = @S AND " + Filter + " AND NAME = @N AND ID <> @I",
                "@S", RecycleBin.ActiveStatus, "@N", name, "@I", excludeId ?? "")) > 0;
        }

        private static string NameOf(FbConnection conn, FbTransaction tx, string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT NAME FROM DLOAIMATHANG WHERE ID = @I", "@I", id));
        }

        private static void ClearDefaultIfMatches(FbConnection conn, FbTransaction tx, string id)
        {
            DbHelper.Exec(conn, tx,
                "UPDATE STABLEDESC SET DEFAULTID = NULL WHERE NAME = @T AND DEFAULTID = @I",
                "@T", ProductTypeText.TableName, "@I", id);
        }

        private static void InsertAudit(
            FbConnection conn, FbTransaction tx, Func<string, IEnumerable<ActivityLogEntry>> factory, string value)
        {
            if (factory == null)
                return;
            IEnumerable<ActivityLogEntry> entries = factory(value);
            if (entries != null)
                ActivityLogRepository.InsertBatch(conn, tx, entries);
        }

        // Cùng kiểu sắp xếp app gốc: ZZZZ, ZZZa, ZZZb, …
        private static string NextSortOrder(FbConnection conn, FbTransaction tx)
        {
            string max = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT MAX(SORTORDER) FROM DLOAIMATHANG"));
            if (string.IsNullOrEmpty(max))
                return "ZZZZ";
            char last = max[max.Length - 1];
            string head = max.Substring(0, max.Length - 1);
            if (last == 'Z')
                return head + "a";
            if (last < 'z')
                return head + (char)(last + 1);
            return max + "a";
        }

        private static ProductTypeRow RowFrom(DataRow r)
        {
            return new ProductTypeRow
            {
                Id = DbHelper.Str(r["ID"]),
                Name = DbHelper.Str(r["NAME"]) ?? "",
                Note = DbHelper.Str(r["NOTE"]),
                ImageId = DbHelper.Str(r["SIMAGEID"]),
                CanSell = DbHelper.Int(r["COBANHANG"]) != 0,
                HasStock = DbHelper.Int(r["COTONKHO"]) != 0,
                HasRecipe = DbHelper.Int(r["CODINHLUONG"]) != 0
            };
        }
    }
}
