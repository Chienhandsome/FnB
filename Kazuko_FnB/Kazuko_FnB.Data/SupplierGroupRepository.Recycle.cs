using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Thùng rác nhóm nhà cung cấp (DNHOMNHACUNGCAP, docs/specs/thung-rac-nhom.md §2–§3):
    /// chuyển vào thùng rác (chặn khi còn nhà cung cấp đang dùng hoặc còn nhóm con đang dùng),
    /// khôi phục (áp luật tên rỗng, độ dài và trùng tên của Save; cha đã xóa/trong thùng rác thì về gốc cây).
    /// </summary>
    public sealed partial class SupplierGroupRepository
    {
        /// <summary>Mọi nhóm nhà cung cấp trong thùng rác (STATUS = -30), xếp theo SORTORDER rồi NAME.</summary>
        public List<SupplierGroupRow> LoadRecycled()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + SelectColumns + " FROM DNHOMNHACUNGCAP WHERE STATUS = @S ORDER BY SORTORDER, NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<SupplierGroupRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa nhóm nhà cung cấp vào thùng rác (STATUS = -30); chặn khi còn NCC hoặc nhóm con đang dùng.</summary>
        public string MoveToRecycle(string groupId, string actorId)
        {
            return MoveToRecycle(groupId, actorId, null);
        }

        /// <summary>Đưa nhóm nhà cung cấp vào thùng rác (STATUS = -30) kèm ghi lưu vết cùng transaction.</summary>
        public string MoveToRecycle(
            string groupId,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(groupId))
                return SupplierText.GroupNotFound;
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                SupplierGroupRow existing = LoadByIdIn(conn, tx, groupId);
                if (existing == null || existing.Status != ActiveStatus)
                {
                    error = SupplierText.GroupNotFound;
                    return;
                }
                int suppliers = CountSuppliersIn(conn, tx, groupId);
                if (suppliers > 0)
                {
                    error = ReferenceChecker.BlockedMessage("nhóm nhà cung cấp", existing.Name, suppliers);
                    return;
                }
                int children = CountChildrenIn(conn, tx, groupId);
                if (children > 0)
                {
                    error = ReferenceChecker.BlockedMessage("nhóm nhà cung cấp", existing.Name, children);
                    return;
                }
                if (RecycleBin.MoveIn(conn, tx, "DNHOMNHACUNGCAP", groupId, actorId) == 0)
                {
                    error = SupplierText.GroupNotFound;
                    return;
                }
                ClearDefaultIfMatches(conn, tx, groupId);
                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(existing.Name ?? "");
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
            });
            return error;
        }

        /// <summary>
        /// Khôi phục nhóm nhà cung cấp từ thùng rác (STATUS = 30):
        /// áp luật tên rỗng, độ dài và trùng tên đang dùng của Save;
        /// nếu cha đã bị xóa hoặc đang trong thùng rác thì khôi phục về gốc cây.
        /// </summary>
        public string Restore(string groupId, string actorId)
        {
            if (string.IsNullOrEmpty(groupId))
                return "Không có nhóm nhà cung cấp để khôi phục.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                SupplierGroupRow existing = LoadByIdIn(conn, tx, groupId);
                if (existing == null || existing.Status != RecycleBin.RecycledStatus)
                {
                    error = SupplierText.GroupNotFound;
                    return;
                }
                string name = existing.Name ?? "";
                if (string.IsNullOrWhiteSpace(name))
                {
                    error = SupplierText.GroupNameEmpty;
                    return;
                }
                if (name.Length > SupplierText.MaxTextLength)
                {
                    error = SupplierText.FieldTooLong("Tên nhóm nhà cung cấp", SupplierText.MaxTextLength);
                    return;
                }
                if (existing.Note != null && existing.Note.Length > SupplierText.MaxTextLength)
                {
                    error = SupplierText.FieldTooLong("Ghi chú", SupplierText.MaxTextLength);
                    return;
                }
                if (IsNameTakenIn(conn, tx, name, groupId))
                {
                    error = RecycleText.RestoreDuplicate("nhóm nhà cung cấp", name);
                    return;
                }

                string oldParentId = existing.ParentId ?? "";
                string oldParentDir = existing.ParentDir ?? "";
                string newParentId = "";
                string newParentDir = "";
                if (oldParentId.Length > 0 && !string.Equals(oldParentId, groupId, StringComparison.Ordinal))
                {
                    DataTable p = DbHelper.Table(conn, tx,
                        "SELECT PARENTDIR FROM DNHOMNHACUNGCAP WHERE ID = @I AND STATUS = @S",
                        "@I", oldParentId, "@S", ActiveStatus);
                    if (p.Rows.Count > 0)
                    {
                        newParentId = oldParentId;
                        newParentDir = (DbHelper.Str(p.Rows[0]["PARENTDIR"]) ?? "") + oldParentId + ":";
                    }
                }

                if (RecycleBin.RestoreIn(conn, tx, "DNHOMNHACUNGCAP", groupId, actorId) == 0)
                {
                    error = SupplierText.GroupNotFound;
                    return;
                }
                if (!string.Equals(newParentId, oldParentId, StringComparison.Ordinal)
                    || !string.Equals(newParentDir, oldParentDir, StringComparison.Ordinal))
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE DNHOMNHACUNGCAP SET PARENTID = @PID, PARENTDIR = @PDIR WHERE ID = @I",
                        "@PID", newParentId, "@PDIR", newParentDir, "@I", groupId);
                }
            });
            return error;
        }
    }
}
