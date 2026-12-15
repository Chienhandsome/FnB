using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác khách hàng (docs/specs/thung-rac-danh-muc.md §3). Xóa vĩnh viễn dùng <see cref="DeleteCustomer(string, Func{string, string, IEnumerable{ActivityLogEntry}})"/>.</summary>
    public sealed partial class CustomerRepository
    {
        /// <summary>Đưa khách hàng vào thùng rác (STATUS = -30); không chặn vì đang được dùng. Ghi lưu vết cùng transaction.</summary>
        public CustomerDeleteResult MoveCustomerToRecycle(
            string id,
            string actorId,
            Func<string, string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new CustomerDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có khách hàng để xóa.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, MAKHACH FROM DKHACHHANG WHERE ID = @I", "@I", id);
                if (dt.Rows.Count == 0 || RecycleBin.MoveIn(conn, tx, "DKHACHHANG", id, actorId) == 0)
                {
                    result.ErrorMessage = "Khách hàng không còn tồn tại.";
                    return;
                }
                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(
                        DbHelper.Str(dt.Rows[0]["NAME"]) ?? "", DbHelper.Str(dt.Rows[0]["MAKHACH"]) ?? "");
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
                result.Ok = true;
            });
            return result;
        }

        /// <summary>Khôi phục khách hàng từ thùng rác; chặn khi đã có khách đang dùng trùng tên hoặc mã.</summary>
        public CustomerDeleteResult RestoreCustomer(string id, string actorId)
        {
            var result = new CustomerDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có khách hàng để khôi phục.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, MAKHACH FROM DKHACHHANG WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Khách hàng không còn trong thùng rác.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                string code = DbHelper.Str(dt.Rows[0]["MAKHACH"]) ?? "";
                if ((name.Length > 0 && IsNameTakenIn(conn, tx, name, id)) || (code.Length > 0 && IsCodeTakenIn(conn, tx, code, id)))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("khách hàng", name);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, "DKHACHHANG", id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
