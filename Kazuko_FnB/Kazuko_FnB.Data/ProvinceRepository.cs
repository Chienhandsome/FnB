using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Danh mục Tỉnh thành (DTINHTHANH), spec docs/specs/danh-muc-tinh-thanh/. Danh sách phẳng: chỉ ITEMTYPE 0/trống.
    /// Xóa = đưa vào thùng rác (STATUS -30); xóa vĩnh viễn chặn khi còn tham chiếu. Giá trị mặc định nằm ở STABLEDESC.DEFAULTID (dùng chung app gốc).
    /// </summary>
    public sealed class ProvinceRepository
    {
        private const string TableName = "DTINHTHANH";
        private const string ProvinceFilter = "(ITEMTYPE IS NULL OR ITEMTYPE = 0)";

        public const string NameEmpty = "Trường \"Tên tỉnh thành\" không được trống!";
        public const string Gone = "Tỉnh thành không còn tồn tại.";

        private readonly string _databasePath;

        public ProvinceRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        public static string NameDuplicate(string name)
        {
            return "Tỉnh thành '" + name + "' đã tồn tại trong hệ thống!";
        }

        public List<ProvinceRow> LoadAll()
        {
            return LoadByStatus(RecycleBin.ActiveStatus);
        }

        public List<ProvinceRow> LoadRecycled()
        {
            return LoadByStatus(RecycleBin.RecycledStatus);
        }

        private List<ProvinceRow> LoadByStatus(int status)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, NOTE FROM DTINHTHANH WHERE STATUS = @S AND " + ProvinceFilter + " ORDER BY SORTORDER, NAME",
                    "@S", status);
                var list = new List<ProvinceRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        public ProvinceRow Load(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null, "SELECT ID, NAME, NOTE FROM DTINHTHANH WHERE ID = @I", "@I", id);
                return dt.Rows.Count == 0 ? null : RowFrom(dt.Rows[0]);
            });
        }

        /// <summary>
        /// Mục cho ô chọn. <paramref name="keepId"/> là tỉnh khách đang giữ: vẫn đưa vào danh sách dù không còn hiện
        /// (bỏ thùng rác ở app gốc, thư mục), để lưu lại không mất giá trị.
        /// </summary>
        public List<LookupItem> LoadLookup(string keepId)
        {
            var list = new List<LookupItem>();
            bool found = string.IsNullOrEmpty(keepId);
            foreach (ProvinceRow row in LoadAll())
            {
                list.Add(new LookupItem { Id = row.Id, Name = row.Name });
                found = found || row.Id == keepId;
            }
            if (!found)
            {
                ProvinceRow kept = Load(keepId);
                if (kept != null)
                    list.Add(new LookupItem { Id = kept.Id, Name = kept.Name });
            }
            return list;
        }

        /// <summary>Thêm (Id rỗng) hoặc sửa. Trả Id đã lưu; lỗi nghiệp vụ trả null và đặt <paramref name="error"/>.</summary>
        public string Save(
            ProvinceRow row,
            string actorId,
            out string error,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            string err = null;
            string savedId = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = ProductText.NormalizeName(row.Name);
                if (name.Length == 0)
                {
                    err = NameEmpty;
                    return;
                }
                // Cột NAME dùng collation UNICODE_CI_AI: so không phân biệt hoa thường và dấu. Bản trong thùng rác không chặn.
                if (IsNameTakenIn(conn, tx, name, row.Id))
                {
                    err = NameDuplicate(name);
                    return;
                }
                string note = string.IsNullOrWhiteSpace(row.Note) ? null : row.Note.Trim();
                string id = row.Id;
                if (string.IsNullOrEmpty(id))
                {
                    id = DbHelper.NewId();
                    object maxAuto = DbHelper.Scalar(conn, tx, "SELECT MAX(AUTOID) FROM DTINHTHANH");
                    long autoId = maxAuto == null || maxAuto is DBNull ? 1 : Convert.ToInt64(maxAuto) + 1;
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DTINHTHANH (ID, NAME, NOTE, STATUS, USERCREATEDID, TIMECREATED, SORTORDER, PARENTID, PARENTDIR, " +
                        "ITEMTYPE, AUTOID) VALUES (@ID, @NAME, @NOTE, @STATUS, @UC, @TC, @SORT, '', '', 0, @AUTO)",
                        "@ID", id, "@NAME", name, "@NOTE", note, "@STATUS", RecycleBin.ActiveStatus, "@UC", actorId,
                        "@TC", DbHelper.Now(), "@SORT", NextSortOrder(conn, tx), "@AUTO", autoId);
                }
                else
                {
                    int updated = DbHelper.Exec(conn, tx,
                        "UPDATE DTINHTHANH SET NAME = @NAME, NOTE = @NOTE, USERMODIFIEDID = @UM, TIMEMODIFIED = @TM " +
                        "WHERE ID = @ID AND STATUS = @S",
                        "@NAME", name, "@NOTE", note, "@UM", actorId, "@TM", DbHelper.Now(), "@ID", id,
                        "@S", RecycleBin.ActiveStatus);
                    if (updated == 0)
                    {
                        err = Gone;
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

        /// <summary>Đưa vào thùng rác (không chặn vì đang dùng) và xóa mặc định nếu đang chọn. Trả null khi được, ngược lại trả lỗi.</summary>
        public string MoveToRecycle(string id, string actorId, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = NameOf(conn, tx, id);
                if (name == null || RecycleBin.MoveIn(conn, tx, TableName, id, actorId) == 0)
                {
                    error = Gone;
                    return;
                }
                ClearDefaultIfMatches(conn, tx, id);
                InsertAudit(conn, tx, auditEntriesFactory, name);
            });
            return error;
        }

        /// <summary>Khôi phục từ thùng rác; chặn khi đã có tỉnh thành đang dùng trùng tên.</summary>
        public string Restore(string id, string actorId)
        {
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = NameOf(conn, tx, id);
                if (name == null)
                {
                    error = Gone;
                    return;
                }
                if (IsNameTakenIn(conn, tx, name, id))
                {
                    error = RecycleText.RestoreDuplicate("tỉnh thành", name);
                    return;
                }
                if (RecycleBin.RestoreIn(conn, tx, TableName, id, actorId) == 0)
                    error = Gone;
            });
            return error;
        }

        /// <summary>Xóa hẳn. Trả null khi xóa được, ngược lại trả thông báo chặn.</summary>
        public string Delete(string id, Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = NameOf(conn, tx, id);
                if (name == null)
                {
                    error = Gone;
                    return;
                }
                int refs = DbHelper.Int(DbHelper.Scalar(conn, tx, "SELECT COUNT(*) FROM DKHACHHANG WHERE DTINHTHANHID = @I", "@I", id))
                    + DbHelper.Int(DbHelper.Scalar(conn, tx, "SELECT COUNT(*) FROM DCHITIEUCHITIET WHERE DTINHTHANHID = @I", "@I", id))
                    + DbHelper.Int(DbHelper.Scalar(conn, tx,
                        "SELECT COUNT(*) FROM DTINHTHANH WHERE PARENTID = @I AND STATUS = @S", "@I", id, "@S", RecycleBin.ActiveStatus));
                if (refs > 0)
                {
                    error = ReferenceChecker.BlockedMessage("tỉnh thành", name, refs);
                    return;
                }
                DbHelper.Exec(conn, tx, "DELETE FROM DTINHTHANH WHERE ID = @I", "@I", id);
                ClearDefaultIfMatches(conn, tx, id);
                InsertAudit(conn, tx, auditEntriesFactory, name);
            });
            return error;
        }

        private static bool IsNameTakenIn(FbConnection conn, FbTransaction tx, string name, string excludeId)
        {
            return DbHelper.Int(DbHelper.Scalar(conn, tx,
                "SELECT COUNT(*) FROM DTINHTHANH WHERE STATUS = @S AND " + ProvinceFilter + " AND NAME = @N AND ID <> @I",
                "@S", RecycleBin.ActiveStatus, "@N", name, "@I", excludeId ?? "")) > 0;
        }

        private static string NameOf(FbConnection conn, FbTransaction tx, string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT NAME FROM DTINHTHANH WHERE ID = @I", "@I", id));
        }

        private static void ClearDefaultIfMatches(FbConnection conn, FbTransaction tx, string id)
        {
            DbHelper.Exec(conn, tx,
                "UPDATE STABLEDESC SET DEFAULTID = NULL WHERE NAME = @T AND DEFAULTID = @I", "@T", TableName, "@I", id);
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
            string max = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT MAX(SORTORDER) FROM DTINHTHANH"));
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

        private static ProvinceRow RowFrom(DataRow r)
        {
            return new ProvinceRow
            {
                Id = DbHelper.Str(r["ID"]),
                Name = DbHelper.Str(r["NAME"]) ?? "",
                Note = DbHelper.Str(r["NOTE"])
            };
        }
    }
}
