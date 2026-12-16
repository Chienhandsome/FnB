using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác tài khoản ngân hàng (DTAIKHOANNGANHANG, docs/specs/thung-rac-danh-muc.md §3).</summary>
    public sealed partial class BankAccountRepository
    {
        /// <summary>Mọi tài khoản ngân hàng trong thùng rác (STATUS = -30), xếp theo tên — cùng câu SELECT như <see cref="LoadAll"/>.</summary>
        public List<BankAccountRow> LoadRecycledBankAccounts()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    BuildSelectSql(conn, null) + "WHERE B.STATUS = @S AND " + AliasItemFilter + " ORDER BY B.NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<BankAccountRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa tài khoản ngân hàng vào thùng rác (STATUS = -30); không chặn vì đang được dùng.</summary>
        public SimpleCatalogDeleteResult MoveBankAccountToRecycle(string id, string actorId)
        {
            return MoveBankAccountToRecycle(id, actorId, null);
        }

        /// <summary>Đưa tài khoản ngân hàng vào thùng rác (STATUS = -30) kèm ghi lưu vết cùng transaction.</summary>
        public SimpleCatalogDeleteResult MoveBankAccountToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new SimpleCatalogDeleteResult();
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = VoucherConstants.BankNotFound;
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT NAME FROM DTAIKHOANNGANHANG WHERE ID = @I", "@I", id));
                if (name == null || RecycleBin.MoveIn(conn, tx, "DTAIKHOANNGANHANG", id, actorId) == 0)
                {
                    result.ErrorMessage = VoucherConstants.BankNotFound;
                    return;
                }
                ClearDefaultIfMatchesIn(conn, tx, id);
                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(name);
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
                result.Ok = true;
            });
            return result;
        }

        /// <summary>Khôi phục tài khoản ngân hàng từ thùng rác; chặn khi đã có tài khoản đang dùng trùng tên.</summary>
        public SimpleCatalogDeleteResult RestoreBankAccount(string id, string actorId)
        {
            var result = new SimpleCatalogDeleteResult();
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có tài khoản ngân hàng để khôi phục.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME FROM DTAIKHOANNGANHANG WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Tài khoản ngân hàng không còn trong thùng rác.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                if (name.Length > 0 && IsNameTakenIn(conn, tx, name, id))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("tài khoản ngân hàng", name);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, "DTAIKHOANNGANHANG", id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
