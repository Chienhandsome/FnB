using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Thùng rác nhóm wifi (DNHOMWIFI, docs/specs/thung-rac-nhom.md §2–§3):
    /// chuyển vào thùng rác (chặn khi còn mật khẩu đang dùng hoặc còn nhóm con đang dùng),
    /// khôi phục (áp luật tên rỗng, độ dài và trùng tên trong cùng nhóm cha của Save; cha đã xóa/trong thùng rác thì về gốc cây).
    /// </summary>
    public sealed partial class WifiGroupRepository
    {
        /// <summary>Mọi nhóm wifi trong thùng rác (STATUS = -30), xếp theo SORTORDER rồi NAME.</summary>
        public List<WifiGroupRow> LoadRecycled()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + SelectColumns + " FROM DNHOMWIFI WHERE STATUS = @S ORDER BY SORTORDER, NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<WifiGroupRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa nhóm wifi vào thùng rác (STATUS = -30); chặn khi còn mật khẩu hoặc nhóm con đang dùng.</summary>
        public string MoveToRecycle(string groupId, string actorId)
        {
            return MoveToRecycle(groupId, actorId, null);
        }

        /// <summary>Đưa nhóm wifi vào thùng rác (STATUS = -30) kèm ghi lưu vết cùng transaction.</summary>
        public string MoveToRecycle(
            string groupId,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(groupId))
                return WifiPasswordText.GroupNotFound;
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                WifiGroupRow existing = LoadByIdIn(conn, tx, groupId);
                if (existing == null || existing.Status != ActiveStatus)
                {
                    error = WifiPasswordText.GroupNotFound;
                    return;
                }
                int passwords = CountPasswordsIn(conn, tx, groupId);
                if (passwords > 0)
                {
                    error = WifiPasswordText.GroupHasPasswords(existing.Name, passwords);
                    return;
                }
                int children = CountChildrenIn(conn, tx, groupId);
                if (children > 0)
                {
                    error = WifiPasswordText.GroupHasChildren(existing.Name, children);
                    return;
                }
                if (RecycleBin.MoveIn(conn, tx, "DNHOMWIFI", groupId, actorId) == 0)
                {
                    error = WifiPasswordText.GroupNotFound;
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
        /// Khôi phục nhóm wifi từ thùng rác (STATUS = 30):
        /// tính cha đích trước (cha đã xóa/trong thùng rác thì về gốc cây), rồi áp luật tên rỗng, độ dài và trùng tên trong cùng cha đích.
        /// </summary>
        public string Restore(string groupId, string actorId)
        {
            if (string.IsNullOrEmpty(groupId))
                return "Không có nhóm wifi để khôi phục.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                WifiGroupRow existing = LoadByIdIn(conn, tx, groupId);
                if (existing == null || existing.Status != RecycleBin.RecycledStatus)
                {
                    error = WifiPasswordText.GroupNotFound;
                    return;
                }
                string name = existing.Name ?? "";
                if (string.IsNullOrWhiteSpace(name))
                {
                    error = WifiPasswordText.GroupNameEmpty;
                    return;
                }
                if (name.Length > WifiPasswordText.MaxTextLength)
                {
                    error = WifiPasswordText.FieldTooLong("Tên nhóm wifi", WifiPasswordText.MaxTextLength);
                    return;
                }
                if (existing.Note != null && existing.Note.Length > WifiPasswordText.MaxTextLength)
                {
                    error = WifiPasswordText.FieldTooLong("Ghi chú", WifiPasswordText.MaxTextLength);
                    return;
                }

                string oldParentId = existing.ParentId ?? "";
                string oldParentDir = existing.ParentDir ?? "";
                string newParentId = "";
                string newParentDir = "";
                if (oldParentId.Length > 0 && !string.Equals(oldParentId, groupId, StringComparison.Ordinal))
                {
                    DataTable p = DbHelper.Table(conn, tx,
                        "SELECT PARENTDIR FROM DNHOMWIFI WHERE ID = @I AND STATUS = @S",
                        "@I", oldParentId, "@S", ActiveStatus);
                    if (p.Rows.Count > 0)
                    {
                        newParentId = oldParentId;
                        newParentDir = (DbHelper.Str(p.Rows[0]["PARENTDIR"]) ?? "") + oldParentId + ":";
                    }
                }

                if (IsNameTakenIn(conn, tx, name, newParentId, groupId))
                {
                    error = RecycleText.RestoreDuplicate("nhóm wifi", name);
                    return;
                }

                if (RecycleBin.RestoreIn(conn, tx, "DNHOMWIFI", groupId, actorId) == 0)
                {
                    error = WifiPasswordText.GroupNotFound;
                    return;
                }
                if (!string.Equals(newParentId, oldParentId, StringComparison.Ordinal)
                    || !string.Equals(newParentDir, oldParentDir, StringComparison.Ordinal))
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE DNHOMWIFI SET PARENTID = @PID, PARENTDIR = @PDIR WHERE ID = @I",
                        "@PID", newParentId, "@PDIR", newParentDir, "@I", groupId);
                }
            });
            return error;
        }
    }
}
