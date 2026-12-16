using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Thùng rác nhóm khách hàng (DNHOMKHACHHANG, docs/specs/thung-rac-nhom.md §2–§3):
    /// chuyển vào thùng rác (chặn khi còn khách hàng đang dùng hoặc còn nhóm con đang dùng),
    /// khôi phục (áp luật kiểm của Save; cha đã xóa/trong thùng rác thì về gốc cây).
    /// </summary>
    public sealed partial class CustomerGroupRepository
    {
        /// <summary>Mọi nhóm khách hàng trong thùng rác (STATUS = -30), xếp theo SORTORDER rồi NAME.</summary>
        public List<CustomerGroupRow> LoadRecycled()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + SelectColumns + " FROM DNHOMKHACHHANG WHERE STATUS = @S ORDER BY SORTORDER, NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<CustomerGroupRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa nhóm khách hàng vào thùng rác (STATUS = -30); chặn khi còn khách hàng hoặc nhóm con đang dùng.</summary>
        public string MoveToRecycle(string groupId, string actorId)
        {
            return MoveToRecycle(groupId, actorId, null);
        }

        /// <summary>Đưa nhóm khách hàng vào thùng rác (STATUS = -30) kèm ghi lưu vết cùng transaction.</summary>
        public string MoveToRecycle(
            string groupId,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(groupId))
                return "Không có nhóm khách hàng để xóa.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, STATUS FROM DNHOMKHACHHANG WHERE ID = @I", "@I", groupId);
                if (dt.Rows.Count == 0 || DbHelper.Int(dt.Rows[0]["STATUS"]) != ActiveStatus)
                {
                    error = "Nhóm khách hàng không còn tồn tại.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                int customers = DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM DKHACHHANG WHERE DNHOMKHACHHANGID = @G AND STATUS = @S",
                    "@G", groupId, "@S", ActiveStatus));
                if (customers > 0)
                {
                    error = ReferenceChecker.BlockedMessage("nhóm khách hàng", name, customers);
                    return;
                }
                int children = DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM DNHOMKHACHHANG WHERE PARENTID = @G AND STATUS = @S",
                    "@G", groupId, "@S", ActiveStatus));
                if (children > 0)
                {
                    error = ReferenceChecker.BlockedMessage("nhóm khách hàng", name, children);
                    return;
                }
                if (RecycleBin.MoveIn(conn, tx, "DNHOMKHACHHANG", groupId, actorId) == 0)
                {
                    error = "Nhóm khách hàng không còn tồn tại.";
                    return;
                }
                ClearDefaultIfMatches(conn, tx, groupId);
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
        /// Khôi phục nhóm khách hàng từ thùng rác (STATUS = 30):
        /// áp luật hợp lệ và trùng tên đang dùng của <see cref="Save"/>;
        /// nếu cha đã bị xóa hoặc đang trong thùng rác thì khôi phục về gốc cây.
        /// </summary>
        public string Restore(string groupId, string actorId)
        {
            if (string.IsNullOrEmpty(groupId))
                return "Không có nhóm khách hàng để khôi phục.";
            string error = null;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                CustomerGroupRow row = LoadIn(conn, tx, groupId);
                if (row == null || row.Status != RecycleBin.RecycledStatus)
                {
                    error = "Nhóm khách hàng không còn tồn tại.";
                    return;
                }

                string name = row.Name ?? "";
                if (string.IsNullOrWhiteSpace(name))
                {
                    error = CustomerText.GroupNameEmpty;
                    return;
                }
                if (name.Length > CustomerText.MaxTextLength)
                {
                    error = CustomerText.FieldTooLong("Tên nhóm khách hàng", CustomerText.MaxTextLength);
                    return;
                }
                if (row.Note != null && row.Note.Length > CustomerText.MaxTextLength)
                {
                    error = CustomerText.FieldTooLong("Ghi chú", CustomerText.MaxTextLength);
                    return;
                }
                if (row.LoyaltyPoints < 0m)
                {
                    error = CustomerText.GroupPointsInvalid;
                    return;
                }
                string rateErr = ValidateDiscountRate(row.DiscountTotal, "Tỉ lệ giảm giá")
                    ?? ValidateDiscountRate(row.DiscountGoods, "Tỉ lệ giảm giá tiền hàng")
                    ?? ValidateDiscountRate(row.DiscountHour, "Tỉ lệ giảm giá tiền giờ")
                    ?? ValidateDiscountRate(row.DiscountFood, "Tỉ lệ giảm đồ ăn")
                    ?? ValidateDiscountRate(row.DiscountDrink, "Tỉ lệ giảm đồ uống")
                    ?? ValidateDiscountRate(row.DiscountService, "Tỉ lệ giảm dịch vụ")
                    ?? ValidateDiscountRate(row.DiscountOther, "Tỉ lệ giảm đồ khác");
                if (rateErr != null)
                {
                    error = rateErr;
                    return;
                }
                if (IsNameTakenIn(conn, tx, name, groupId))
                {
                    error = RecycleText.RestoreDuplicate("nhóm khách hàng", name);
                    return;
                }

                string oldParentId = row.ParentId ?? "";
                string oldParentDir = row.ParentDir ?? "";
                string newParentId = "";
                string newParentDir = "";
                if (oldParentId.Length > 0 && !string.Equals(oldParentId, groupId, StringComparison.Ordinal))
                {
                    DataTable p = DbHelper.Table(conn, tx,
                        "SELECT PARENTDIR FROM DNHOMKHACHHANG WHERE ID = @I AND STATUS = @S",
                        "@I", oldParentId, "@S", ActiveStatus);
                    if (p.Rows.Count > 0)
                    {
                        newParentId = oldParentId;
                        newParentDir = (DbHelper.Str(p.Rows[0]["PARENTDIR"]) ?? "") + oldParentId + ":";
                    }
                }

                if (RecycleBin.RestoreIn(conn, tx, "DNHOMKHACHHANG", groupId, actorId) == 0)
                {
                    error = "Nhóm khách hàng không còn tồn tại.";
                    return;
                }
                if (!string.Equals(newParentId, oldParentId, StringComparison.Ordinal)
                    || !string.Equals(newParentDir, oldParentDir, StringComparison.Ordinal))
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE DNHOMKHACHHANG SET PARENTID = @PID, PARENTDIR = @PDIR WHERE ID = @I",
                        "@PID", newParentId, "@PDIR", newParentDir, "@I", groupId);
                }
            });
            return error;
        }
    }
}
