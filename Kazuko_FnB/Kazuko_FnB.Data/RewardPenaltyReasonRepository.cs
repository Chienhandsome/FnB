using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Danh mục Lý do thưởng phạt (DLYDOTHUONGPHAT), spec docs/specs/danh-muc-ly-do-thuong-phat/. Danh sách phẳng: chỉ ITEMTYPE 0/trống.
    /// Xóa = đưa vào thùng rác (STATUS -30); xóa vĩnh viễn chặn khi còn tham chiếu. Giá trị mặc định nằm ở STABLEDESC.DEFAULTID (dùng chung app gốc).
    /// </summary>
    public sealed class RewardPenaltyReasonRepository
    {
        private const string TableName = "DLYDOTHUONGPHAT";
        private const string ReasonFilter = "(ITEMTYPE IS NULL OR ITEMTYPE = 0)";

        public const string NameEmpty = "Trường \"Tên lý do thưởng phạt\" không được trống!";
        public const string Gone = "Lý do thưởng phạt không còn tồn tại.";

        private readonly string _databasePath;

        public RewardPenaltyReasonRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        public static string NameDuplicate(string name)
        {
            return "Lý do thưởng phạt '" + name + "' đã tồn tại trong hệ thống!";
        }

        public List<RewardPenaltyReasonRow> LoadAll()
        {
            return LoadByStatus(RecycleBin.ActiveStatus);
        }

        public List<RewardPenaltyReasonRow> LoadRecycled()
        {
            return LoadByStatus(RecycleBin.RecycledStatus);
        }

        private List<RewardPenaltyReasonRow> LoadByStatus(int status)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, NOTE FROM DLYDOTHUONGPHAT WHERE STATUS = @S AND " + ReasonFilter + " ORDER BY SORTORDER, NAME",
                    "@S", status);
                var list = new List<RewardPenaltyReasonRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        public RewardPenaltyReasonRow Load(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null, "SELECT ID, NAME, NOTE FROM DLYDOTHUONGPHAT WHERE ID = @I", "@I", id);
                return dt.Rows.Count == 0 ? null : RowFrom(dt.Rows[0]);
            });
        }

        /// <summary>
        /// Mục cho ô chọn. <paramref name="keepId"/> là lý do phiếu đang giữ: vẫn đưa vào danh sách dù không còn hiện
        /// (đã vào thùng rác, thư mục), để lưu lại không mất giá trị.
        /// </summary>
        public List<LookupItem> LoadLookup(string keepId)
        {
            var list = new List<LookupItem>();
            bool found = string.IsNullOrEmpty(keepId);
            foreach (RewardPenaltyReasonRow row in LoadAll())
            {
                list.Add(new LookupItem { Id = row.Id, Name = row.Name });
                found = found || row.Id == keepId;
            }
            if (!found)
            {
                RewardPenaltyReasonRow kept = Load(keepId);
                if (kept != null)
                    list.Add(new LookupItem { Id = kept.Id, Name = kept.Name });
            }
            return list;
        }

        /// <summary>Thêm (Id rỗng) hoặc sửa. Trả Id đã lưu; lỗi nghiệp vụ trả null và đặt <paramref name="error"/>.</summary>
        public string Save(
            RewardPenaltyReasonRow row,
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
                    object maxAuto = DbHelper.Scalar(conn, tx, "SELECT MAX(AUTOID) FROM DLYDOTHUONGPHAT");
                    long autoId = maxAuto == null || maxAuto is DBNull ? 1 : Convert.ToInt64(maxAuto) + 1;
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DLYDOTHUONGPHAT (ID, NAME, NOTE, STATUS, USERCREATEDID, TIMECREATED, SORTORDER, PARENTID, PARENTDIR, " +
                        "ITEMTYPE, AUTOID) VALUES (@ID, @NAME, @NOTE, @STATUS, @UC, @TC, @SORT, '', '', 0, @AUTO)",
                        "@ID", id, "@NAME", name, "@NOTE", note, "@STATUS", RecycleBin.ActiveStatus, "@UC", actorId,
                        "@TC", DbHelper.Now(), "@SORT", NextSortOrder(conn, tx), "@AUTO", autoId);
                }
                else
                {
                    int updated = DbHelper.Exec(conn, tx,
                        "UPDATE DLYDOTHUONGPHAT SET NAME = @NAME, NOTE = @NOTE, USERMODIFIEDID = @UM, TIMEMODIFIED = @TM " +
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

        /// <summary>Khôi phục từ thùng rác; chặn khi đã có lý do đang dùng trùng tên.</summary>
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
                    error = RecycleText.RestoreDuplicate("lý do thưởng phạt", name);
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
                int refs = DbHelper.Int(DbHelper.Scalar(conn, tx, "SELECT COUNT(*) FROM TTHUONGPHAT WHERE DLYDOTHUONGPHATID = @I", "@I", id))
                    + DbHelper.Int(DbHelper.Scalar(conn, tx,
                        "SELECT COUNT(*) FROM DLYDOTHUONGPHAT WHERE PARENTID = @I AND STATUS = @S", "@I", id, "@S", RecycleBin.ActiveStatus));
                if (refs > 0)
                {
                    error = ReferenceChecker.BlockedMessage("lý do thưởng phạt", name, refs);
                    return;
                }
                DbHelper.Exec(conn, tx, "DELETE FROM DLYDOTHUONGPHAT WHERE ID = @I", "@I", id);
                ClearDefaultIfMatches(conn, tx, id);
                InsertAudit(conn, tx, auditEntriesFactory, name);
            });
            return error;
        }

        private static bool IsNameTakenIn(FbConnection conn, FbTransaction tx, string name, string excludeId)
        {
            return DbHelper.Int(DbHelper.Scalar(conn, tx,
                "SELECT COUNT(*) FROM DLYDOTHUONGPHAT WHERE STATUS = @S AND " + ReasonFilter + " AND NAME = @N AND ID <> @I",
                "@S", RecycleBin.ActiveStatus, "@N", name, "@I", excludeId ?? "")) > 0;
        }

        private static string NameOf(FbConnection conn, FbTransaction tx, string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT NAME FROM DLYDOTHUONGPHAT WHERE ID = @I", "@I", id));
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
            string max = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT MAX(SORTORDER) FROM DLYDOTHUONGPHAT"));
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

        private static RewardPenaltyReasonRow RowFrom(DataRow r)
        {
            return new RewardPenaltyReasonRow
            {
                Id = DbHelper.Str(r["ID"]),
                Name = DbHelper.Str(r["NAME"]) ?? "",
                Note = DbHelper.Str(r["NOTE"])
            };
        }
    }
}
