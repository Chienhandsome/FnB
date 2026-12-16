using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Thùng rác phương thức đặt phòng (DPHUONGTHUCDAT, docs/specs/thung-rac-danh-muc.md §3):
    /// chuyển vào thùng rác (chặn khi còn phương thức con đang dùng; không chặn khi phiếu đặt còn dùng),
    /// khôi phục (áp luật tên rỗng và trùng tên của Save; cha đã xóa/trong thùng rác thì về gốc cây).
    /// </summary>
    public sealed partial class BookingMethodRepository
    {
        /// <summary>Mọi phương thức đặt trong thùng rác (STATUS = -30), xếp theo SORTORDER rồi tên.</summary>
        public List<BookingMethodRow> LoadRecycled()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + Columns + " FROM DPHUONGTHUCDAT WHERE STATUS = @S ORDER BY SORTORDER, NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<BookingMethodRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa phương thức đặt vào thùng rác (STATUS = -30); chặn khi còn phương thức con đang dùng.</summary>
        public string MoveToRecycle(string id, string actorId)
        {
            return MoveToRecycle(id, actorId, null);
        }

        /// <summary>Đưa phương thức đặt vào thùng rác (STATUS = -30) kèm ghi lưu vết cùng transaction.</summary>
        public string MoveToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(id))
                return "Không có thư mục để xóa.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, STATUS FROM DPHUONGTHUCDAT WHERE ID = @I", "@I", id);
                if (dt.Rows.Count == 0 || DbHelper.Int(dt.Rows[0]["STATUS"]) != ActiveStatus)
                {
                    error = Gone;
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                int children = DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM DPHUONGTHUCDAT WHERE PARENTID = @I AND STATUS = @S",
                    "@I", id, "@S", ActiveStatus));
                if (children > 0)
                {
                    error = ReferenceChecker.BlockedMessage("thư mục", name, children);
                    return;
                }
                if (RecycleBin.MoveIn(conn, tx, TableName, id, actorId) == 0)
                {
                    error = Gone;
                    return;
                }
                ClearDefaultIfMatches(conn, tx, id);
                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(name);
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
            });
            return error;
        }

        /// <summary>
        /// Khôi phục phương thức đặt từ thùng rác (STATUS = 30):
        /// áp luật tên rỗng và trùng tên đang dùng của <see cref="Save"/>;
        /// nếu cha đã bị xóa hoặc đang trong thùng rác thì khôi phục về gốc cây.
        /// </summary>
        public string Restore(string id, string actorId)
        {
            if (string.IsNullOrEmpty(id))
                return "Không có thư mục để khôi phục.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, PARENTID, PARENTDIR FROM DPHUONGTHUCDAT WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    error = Gone;
                    return;
                }
                string name = ProductText.NormalizeName(DbHelper.Str(dt.Rows[0]["NAME"]));
                if (name.Length == 0)
                {
                    error = NameEmpty;
                    return;
                }
                if (IsNameTakenIn(conn, tx, name, id))
                {
                    error = RecycleText.RestoreDuplicate("phương thức đặt", name);
                    return;
                }

                string oldParentId = DbHelper.Str(dt.Rows[0]["PARENTID"]) ?? "";
                string oldParentDir = DbHelper.Str(dt.Rows[0]["PARENTDIR"]) ?? "";
                string newParentId = "";
                string newParentDir = "";
                if (oldParentId.Length > 0 && !string.Equals(oldParentId, id, StringComparison.Ordinal))
                {
                    DataTable p = DbHelper.Table(conn, tx,
                        "SELECT PARENTDIR FROM DPHUONGTHUCDAT WHERE ID = @I AND STATUS = @S",
                        "@I", oldParentId, "@S", ActiveStatus);
                    if (p.Rows.Count > 0)
                    {
                        newParentId = oldParentId;
                        newParentDir = (DbHelper.Str(p.Rows[0]["PARENTDIR"]) ?? "") + oldParentId + ":";
                    }
                }

                if (RecycleBin.RestoreIn(conn, tx, "DPHUONGTHUCDAT", id, actorId) == 0)
                {
                    error = Gone;
                    return;
                }
                if (!string.Equals(newParentId, oldParentId, StringComparison.Ordinal)
                    || !string.Equals(newParentDir, oldParentDir, StringComparison.Ordinal))
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE DPHUONGTHUCDAT SET PARENTID = @PID, PARENTDIR = @PDIR WHERE ID = @I",
                        "@PID", newParentId, "@PDIR", newParentDir, "@I", id);
                }
            });
            return error;
        }
    }
}
