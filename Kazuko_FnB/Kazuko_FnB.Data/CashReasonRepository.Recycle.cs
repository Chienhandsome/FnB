using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác lý do thu chi (DLYDOTHUCHI, docs/specs/thung-rac-danh-muc.md §3).</summary>
    public sealed partial class CashReasonRepository
    {
        /// <summary>Mọi lý do thu chi trong thùng rác (STATUS = -30), xếp theo tên — cùng câu SELECT như <see cref="LoadAll"/>.</summary>
        public List<CashReasonRow> LoadRecycledCashReasons()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    BuildSelectSql(conn, null) + "WHERE L.STATUS = @S AND " + AliasItemFilter + " ORDER BY L.NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<CashReasonRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa lý do thu chi vào thùng rác (STATUS = -30); chặn lý do hệ thống; không chặn vì đang được dùng.</summary>
        public SimpleCatalogDeleteResult MoveCashReasonToRecycle(string id, string actorId)
        {
            return MoveCashReasonToRecycle(id, actorId, null);
        }

        /// <summary>Đưa lý do thu chi vào thùng rác (STATUS = -30) kèm ghi lưu vết cùng transaction.</summary>
        public SimpleCatalogDeleteResult MoveCashReasonToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new SimpleCatalogDeleteResult();
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = VoucherConstants.ReasonNotFound;
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                CashReasonRow existing = LoadByIdIn(conn, tx, id);
                if (existing == null)
                {
                    result.ErrorMessage = VoucherConstants.ReasonNotFound;
                    return;
                }
                if (existing.IsSystem)
                {
                    result.ErrorMessage = VoucherConstants.SystemReasonDeleteBlocked(existing.Name);
                    return;
                }
                if (RecycleBin.MoveIn(conn, tx, "DLYDOTHUCHI", id, actorId) == 0)
                {
                    result.ErrorMessage = VoucherConstants.ReasonNotFound;
                    return;
                }
                ClearDefaultIfMatchesIn(conn, tx, id);
                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(existing.Name ?? "");
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
                result.Ok = true;
            });
            return result;
        }

        /// <summary>Khôi phục lý do thu chi từ thùng rác; chặn khi đã có lý do đang dùng trùng tên.</summary>
        public SimpleCatalogDeleteResult RestoreCashReason(string id, string actorId)
        {
            var result = new SimpleCatalogDeleteResult();
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có lý do thu chi để khôi phục.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME FROM DLYDOTHUCHI WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Lý do thu chi không còn trong thùng rác.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                if (name.Length > 0 && IsNameTakenIn(conn, tx, name, id))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("lý do thu chi", name);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, "DLYDOTHUCHI", id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
