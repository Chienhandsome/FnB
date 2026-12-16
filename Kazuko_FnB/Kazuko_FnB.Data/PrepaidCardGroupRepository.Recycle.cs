using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Thùng rác nhóm thẻ trả trước (DNHOMTHETRATRUOC, docs/specs/thung-rac-nhom.md §2–§3):
    /// chuyển vào thùng rác (chặn khi còn thẻ đang dùng hoặc còn nhóm con đang dùng),
    /// khôi phục (áp luật tên rỗng, độ dài và trùng tên trong cùng nhóm cha của Save; cha đã xóa/trong thùng rác thì về gốc cây).
    /// </summary>
    public sealed partial class PrepaidCardGroupRepository
    {
        /// <summary>Mọi nhóm thẻ trả trước trong thùng rác (STATUS = -30), xếp theo SORTORDER rồi NAME.</summary>
        public List<PrepaidCardGroupRow> LoadRecycled()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + SelectColumns + " FROM DNHOMTHETRATRUOC WHERE STATUS = @S ORDER BY SORTORDER, NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<PrepaidCardGroupRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa nhóm thẻ trả trước vào thùng rác (STATUS = -30); chặn khi còn thẻ hoặc nhóm con đang dùng.</summary>
        public string MoveToRecycle(string groupId, string actorId)
        {
            return MoveToRecycle(groupId, actorId, null);
        }

        /// <summary>Đưa nhóm thẻ trả trước vào thùng rác (STATUS = -30) kèm ghi lưu vết cùng transaction.</summary>
        public string MoveToRecycle(
            string groupId,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(groupId))
                return PrepaidCardText.GroupNotFound;
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                PrepaidCardGroupRow existing = LoadByIdIn(conn, tx, groupId);
                if (existing == null || existing.Status != ActiveStatus)
                {
                    error = PrepaidCardText.GroupNotFound;
                    return;
                }
                int cards = CountCardsIn(conn, tx, groupId);
                if (cards > 0)
                {
                    error = PrepaidCardText.GroupHasCards(existing.Name, cards);
                    return;
                }
                int children = CountChildrenIn(conn, tx, groupId);
                if (children > 0)
                {
                    error = PrepaidCardText.GroupHasChildren(existing.Name, children);
                    return;
                }
                if (RecycleBin.MoveIn(conn, tx, "DNHOMTHETRATRUOC", groupId, actorId) == 0)
                {
                    error = PrepaidCardText.GroupNotFound;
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
        /// Khôi phục nhóm thẻ trả trước từ thùng rác (STATUS = 30):
        /// tính cha đích trước (cha đã xóa/trong thùng rác thì về gốc cây), rồi áp luật tên rỗng, độ dài và trùng tên trong cùng cha đích.
        /// </summary>
        public string Restore(string groupId, string actorId)
        {
            if (string.IsNullOrEmpty(groupId))
                return "Không có nhóm thẻ trả trước để khôi phục.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                PrepaidCardGroupRow existing = LoadByIdIn(conn, tx, groupId);
                if (existing == null || existing.Status != RecycleBin.RecycledStatus)
                {
                    error = PrepaidCardText.GroupNotFound;
                    return;
                }
                string name = existing.Name ?? "";
                if (string.IsNullOrWhiteSpace(name))
                {
                    error = PrepaidCardText.GroupNameEmpty;
                    return;
                }
                if (name.Length > PrepaidCardText.MaxTextLength)
                {
                    error = PrepaidCardText.FieldTooLong("Tên nhóm thẻ", PrepaidCardText.MaxTextLength);
                    return;
                }
                if (existing.Note != null && existing.Note.Length > PrepaidCardText.MaxTextLength)
                {
                    error = PrepaidCardText.FieldTooLong("Ghi chú", PrepaidCardText.MaxTextLength);
                    return;
                }

                string oldParentId = existing.ParentId ?? "";
                string oldParentDir = existing.ParentDir ?? "";
                string newParentId = "";
                string newParentDir = "";
                if (oldParentId.Length > 0 && !string.Equals(oldParentId, groupId, StringComparison.Ordinal))
                {
                    DataTable p = DbHelper.Table(conn, tx,
                        "SELECT PARENTDIR FROM DNHOMTHETRATRUOC WHERE ID = @I AND STATUS = @S",
                        "@I", oldParentId, "@S", ActiveStatus);
                    if (p.Rows.Count > 0)
                    {
                        newParentId = oldParentId;
                        newParentDir = (DbHelper.Str(p.Rows[0]["PARENTDIR"]) ?? "") + oldParentId + ":";
                    }
                }

                if (IsNameTakenIn(conn, tx, name, newParentId, groupId))
                {
                    error = RecycleText.RestoreDuplicate("nhóm thẻ trả trước", name);
                    return;
                }

                if (RecycleBin.RestoreIn(conn, tx, "DNHOMTHETRATRUOC", groupId, actorId) == 0)
                {
                    error = PrepaidCardText.GroupNotFound;
                    return;
                }
                if (!string.Equals(newParentId, oldParentId, StringComparison.Ordinal)
                    || !string.Equals(newParentDir, oldParentDir, StringComparison.Ordinal))
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE DNHOMTHETRATRUOC SET PARENTID = @PID, PARENTDIR = @PDIR WHERE ID = @I",
                        "@PID", newParentId, "@PDIR", newParentDir, "@I", groupId);
                }
            });
            return error;
        }
    }
}
