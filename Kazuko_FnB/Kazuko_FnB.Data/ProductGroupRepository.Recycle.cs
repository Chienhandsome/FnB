using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Thùng rác nhóm mặt hàng (DNHOMMATHANG, docs/specs/thung-rac-nhom.md §2–§3):
    /// chuyển vào thùng rác (chặn khi còn mặt hàng đang dùng hoặc còn nhóm con đang dùng),
    /// khôi phục (áp luật tên rỗng và trùng tên của Save; cha đã xóa/trong thùng rác thì về gốc cây).
    /// </summary>
    public sealed partial class ProductGroupRepository
    {
        /// <summary>Mọi nhóm mặt hàng trong thùng rác (STATUS = -30), xếp theo SORTORDER rồi tên.</summary>
        public List<ProductGroupRow> LoadRecycled()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, CODE, DLOAIDOID, SIMAGEID, PARENTID, PARENTDIR, SORTORDER, AUTOID, STATUS, " +
                    "USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED " +
                    "FROM DNHOMMATHANG WHERE STATUS = @S ORDER BY SORTORDER, NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<ProductGroupRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa nhóm mặt hàng vào thùng rác (STATUS = -30); chặn khi còn mặt hàng hoặc nhóm con đang dùng.</summary>
        public string MoveToRecycle(string id, string actorId)
        {
            return MoveToRecycle(id, actorId, null);
        }

        /// <summary>Đưa nhóm mặt hàng vào thùng rác (STATUS = -30) kèm ghi lưu vết cùng transaction.</summary>
        public string MoveToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(id))
                return "Không có nhóm để xóa.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, STATUS FROM DNHOMMATHANG WHERE ID = @I", "@I", id);
                if (dt.Rows.Count == 0 || DbHelper.Int(dt.Rows[0]["STATUS"]) != ActiveStatus)
                {
                    error = "Nhóm không còn tồn tại.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                int products = DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM DMATHANG WHERE DNHOMMATHANGID = @G AND STATUS = @S",
                    "@G", id, "@S", ActiveStatus));
                if (products > 0)
                {
                    error = ReferenceChecker.BlockedMessage("nhóm mặt hàng", name, products);
                    return;
                }
                int children = DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM DNHOMMATHANG WHERE PARENTID = @G AND STATUS = @S",
                    "@G", id, "@S", ActiveStatus));
                if (children > 0)
                {
                    error = ReferenceChecker.BlockedMessage("nhóm mặt hàng", name, children);
                    return;
                }
                if (RecycleBin.MoveIn(conn, tx, "DNHOMMATHANG", id, actorId) == 0)
                {
                    error = "Nhóm không còn tồn tại.";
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
        /// Khôi phục nhóm mặt hàng từ thùng rác (STATUS = 30):
        /// áp luật tên rỗng và trùng tên đang dùng của <see cref="Save"/>;
        /// nếu cha đã bị xóa hoặc đang trong thùng rác thì khôi phục về gốc cây.
        /// </summary>
        public string Restore(string id, string actorId)
        {
            if (string.IsNullOrEmpty(id))
                return "Không có nhóm để khôi phục.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, PARENTID, PARENTDIR FROM DNHOMMATHANG WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    error = "Nhóm không còn tồn tại.";
                    return;
                }
                string name = ProductText.NormalizeName(DbHelper.Str(dt.Rows[0]["NAME"]));
                if (name.Length == 0)
                {
                    error = "Trường \"Tên nhóm\" không được trống!";
                    return;
                }
                if (IsNameTakenIn(conn, tx, name, id))
                {
                    error = RecycleText.RestoreDuplicate("nhóm mặt hàng", name);
                    return;
                }

                string oldParentId = DbHelper.Str(dt.Rows[0]["PARENTID"]) ?? "";
                string oldParentDir = DbHelper.Str(dt.Rows[0]["PARENTDIR"]) ?? "";
                string newParentId = "";
                string newParentDir = "";
                if (oldParentId.Length > 0 && !string.Equals(oldParentId, id, StringComparison.Ordinal))
                {
                    DataTable p = DbHelper.Table(conn, tx,
                        "SELECT PARENTDIR FROM DNHOMMATHANG WHERE ID = @I AND STATUS = @S",
                        "@I", oldParentId, "@S", ActiveStatus);
                    if (p.Rows.Count > 0)
                    {
                        newParentId = oldParentId;
                        newParentDir = (DbHelper.Str(p.Rows[0]["PARENTDIR"]) ?? "") + oldParentId + ":";
                    }
                }

                if (RecycleBin.RestoreIn(conn, tx, "DNHOMMATHANG", id, actorId) == 0)
                {
                    error = "Nhóm không còn tồn tại.";
                    return;
                }
                if (!string.Equals(newParentId, oldParentId, StringComparison.Ordinal)
                    || !string.Equals(newParentDir, oldParentDir, StringComparison.Ordinal))
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE DNHOMMATHANG SET PARENTID = @PID, PARENTDIR = @PDIR WHERE ID = @I",
                        "@PID", newParentId, "@PDIR", newParentDir, "@I", id);
                }
            });
            return error;
        }
    }
}
