using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Thùng rác khu vực (DKHUVUC, docs/specs/thung-rac-nhom.md §2–§3):
    /// chuyển vào thùng rác (chặn khi còn bàn đang dùng; giữ nguyên thiết lập bảng giá/truy cập/món mặc định để khôi phục),
    /// khôi phục (áp luật tên rỗng và trùng tên của Save; cha đã xóa/trong thùng rác thì về gốc cây).
    /// </summary>
    public sealed partial class AreaRepository
    {
        /// <summary>Mọi khu vực trong thùng rác (STATUS = -30), xếp theo tên.</summary>
        public List<AreaRow> LoadRecycled()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + SelectList + " " + SelectFrom + "WHERE K.STATUS = @S ORDER BY K.NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<AreaRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa khu vực vào thùng rác (STATUS = -30); chặn khi còn bàn đang dùng (STATUS = 30).</summary>
        public string MoveToRecycle(string areaId, string actorId)
        {
            return MoveToRecycle(areaId, actorId, null);
        }

        /// <summary>Đưa khu vực vào thùng rác (STATUS = -30) kèm ghi lưu vết cùng transaction.</summary>
        public string MoveToRecycle(
            string areaId,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(areaId))
                return "Không có khu vực để xóa.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, STATUS FROM DKHUVUC WHERE ID = @I", "@I", areaId);
                if (dt.Rows.Count == 0 || DbHelper.Int(dt.Rows[0]["STATUS"]) != ActiveStatus)
                {
                    error = RoomText.AreaGone;
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                int rooms = DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM DBAN WHERE DKHUVUCID = @A AND STATUS = @S",
                    "@A", areaId, "@S", ActiveStatus));
                if (rooms > 0)
                {
                    error = ReferenceChecker.BlockedMessage("khu vực", name, rooms);
                    return;
                }
                if (RecycleBin.MoveIn(conn, tx, "DKHUVUC", areaId, actorId) == 0)
                {
                    error = RoomText.AreaGone;
                    return;
                }
                ClearDefaultIfMatches(conn, tx, areaId);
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
        /// Khôi phục khu vực từ thùng rác (STATUS = 30):
        /// áp luật tên rỗng và trùng tên đang dùng của <see cref="Save"/>;
        /// nếu cha đã bị xóa hoặc đang trong thùng rác thì khôi phục về gốc cây.
        /// </summary>
        public string Restore(string areaId, string actorId)
        {
            if (string.IsNullOrEmpty(areaId))
                return "Không có khu vực để khôi phục.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, PARENTID, PARENTDIR FROM DKHUVUC WHERE ID = @I AND STATUS = @R",
                    "@I", areaId, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    error = RoomText.AreaGone;
                    return;
                }
                string name = ProductText.NormalizeName(DbHelper.Str(dt.Rows[0]["NAME"]));
                if (name.Length == 0)
                {
                    error = RoomText.AreaNameEmpty;
                    return;
                }
                if (IsNameTakenIn(conn, tx, name, areaId))
                {
                    error = RecycleText.RestoreDuplicate("khu vực", name);
                    return;
                }

                string oldParentId = DbHelper.Str(dt.Rows[0]["PARENTID"]) ?? "";
                string oldParentDir = DbHelper.Str(dt.Rows[0]["PARENTDIR"]) ?? "";
                string newParentId = "";
                string newParentDir = "";
                if (oldParentId.Length > 0 && !string.Equals(oldParentId, areaId, StringComparison.Ordinal))
                {
                    DataTable p = DbHelper.Table(conn, tx,
                        "SELECT PARENTDIR FROM DKHUVUC WHERE ID = @I AND STATUS = @S",
                        "@I", oldParentId, "@S", ActiveStatus);
                    if (p.Rows.Count > 0)
                    {
                        newParentId = oldParentId;
                        newParentDir = (DbHelper.Str(p.Rows[0]["PARENTDIR"]) ?? "") + oldParentId + ":";
                    }
                }

                if (RecycleBin.RestoreIn(conn, tx, "DKHUVUC", areaId, actorId) == 0)
                {
                    error = RoomText.AreaGone;
                    return;
                }
                if (!string.Equals(newParentId, oldParentId, StringComparison.Ordinal)
                    || !string.Equals(newParentDir, oldParentDir, StringComparison.Ordinal))
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE DKHUVUC SET PARENTID = @PID, PARENTDIR = @PDIR WHERE ID = @I",
                        "@PID", newParentId, "@PDIR", newParentDir, "@I", areaId);
                }
            });
            return error;
        }
    }
}
