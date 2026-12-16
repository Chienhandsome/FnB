using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Thùng rác nhóm voucher (DNHOMVOUCHER, docs/specs/thung-rac-nhom.md §2–§3):
    /// chuyển vào thùng rác (chặn khi còn voucher đang dùng hoặc còn nhóm con đang dùng),
    /// khôi phục (áp luật tên rỗng, độ dài và trùng tên trong cùng nhóm cha của Save; cha đã xóa/trong thùng rác thì về gốc cây).
    /// </summary>
    public sealed partial class GiftVoucherGroupRepository
    {
        /// <summary>Mọi nhóm voucher trong thùng rác (STATUS = -30), xếp theo SORTORDER rồi NAME.</summary>
        public List<GiftVoucherGroupRow> LoadRecycled()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + SelectColumns + " FROM DNHOMVOUCHER WHERE STATUS = @S ORDER BY SORTORDER, NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<GiftVoucherGroupRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa nhóm voucher vào thùng rác (STATUS = -30); chặn khi còn voucher hoặc nhóm con đang dùng.</summary>
        public string MoveToRecycle(string groupId, string actorId)
        {
            return MoveToRecycle(groupId, actorId, null);
        }

        /// <summary>Đưa nhóm voucher vào thùng rác (STATUS = -30) kèm ghi lưu vết cùng transaction.</summary>
        public string MoveToRecycle(
            string groupId,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(groupId))
                return GiftVoucherText.GroupNotFound;
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                GiftVoucherGroupRow existing = LoadByIdIn(conn, tx, groupId);
                if (existing == null || existing.Status != ActiveStatus)
                {
                    error = GiftVoucherText.GroupNotFound;
                    return;
                }
                int vouchers = CountVouchersIn(conn, tx, groupId);
                if (vouchers > 0)
                {
                    error = GiftVoucherText.GroupHasVouchers(existing.Name, vouchers);
                    return;
                }
                int children = CountChildrenIn(conn, tx, groupId);
                if (children > 0)
                {
                    error = GiftVoucherText.GroupHasChildren(existing.Name, children);
                    return;
                }
                if (RecycleBin.MoveIn(conn, tx, "DNHOMVOUCHER", groupId, actorId) == 0)
                {
                    error = GiftVoucherText.GroupNotFound;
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
        /// Khôi phục nhóm voucher từ thùng rác (STATUS = 30):
        /// tính cha đích trước (cha đã xóa/trong thùng rác thì về gốc cây), rồi áp luật tên rỗng, độ dài và trùng tên trong cùng cha đích.
        /// </summary>
        public string Restore(string groupId, string actorId)
        {
            if (string.IsNullOrEmpty(groupId))
                return "Không có nhóm voucher để khôi phục.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                GiftVoucherGroupRow existing = LoadByIdIn(conn, tx, groupId);
                if (existing == null || existing.Status != RecycleBin.RecycledStatus)
                {
                    error = GiftVoucherText.GroupNotFound;
                    return;
                }
                string name = existing.Name ?? "";
                if (string.IsNullOrWhiteSpace(name))
                {
                    error = GiftVoucherText.GroupNameEmpty;
                    return;
                }
                if (name.Length > GiftVoucherText.MaxTextLength)
                {
                    error = GiftVoucherText.FieldTooLong("Tên nhóm voucher", GiftVoucherText.MaxTextLength);
                    return;
                }
                if (existing.Note != null && existing.Note.Length > GiftVoucherText.MaxTextLength)
                {
                    error = GiftVoucherText.FieldTooLong("Ghi chú", GiftVoucherText.MaxTextLength);
                    return;
                }

                string oldParentId = existing.ParentId ?? "";
                string oldParentDir = existing.ParentDir ?? "";
                string newParentId = "";
                string newParentDir = "";
                if (oldParentId.Length > 0 && !string.Equals(oldParentId, groupId, StringComparison.Ordinal))
                {
                    DataTable p = DbHelper.Table(conn, tx,
                        "SELECT PARENTDIR FROM DNHOMVOUCHER WHERE ID = @I AND STATUS = @S",
                        "@I", oldParentId, "@S", ActiveStatus);
                    if (p.Rows.Count > 0)
                    {
                        newParentId = oldParentId;
                        newParentDir = (DbHelper.Str(p.Rows[0]["PARENTDIR"]) ?? "") + oldParentId + ":";
                    }
                }

                if (IsNameTakenIn(conn, tx, name, newParentId, groupId))
                {
                    error = RecycleText.RestoreDuplicate("nhóm voucher", name);
                    return;
                }

                if (RecycleBin.RestoreIn(conn, tx, "DNHOMVOUCHER", groupId, actorId) == 0)
                {
                    error = GiftVoucherText.GroupNotFound;
                    return;
                }
                if (!string.Equals(newParentId, oldParentId, StringComparison.Ordinal)
                    || !string.Equals(newParentDir, oldParentDir, StringComparison.Ordinal))
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE DNHOMVOUCHER SET PARENTID = @PID, PARENTDIR = @PDIR WHERE ID = @I",
                        "@PID", newParentId, "@PDIR", newParentDir, "@I", groupId);
                }
            });
            return error;
        }
    }
}
