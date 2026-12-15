using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác nhà cung cấp (DNHACUNGCAP, docs/specs/thung-rac-danh-muc.md §3).</summary>
    public sealed partial class SupplierRepository
    {
        /// <summary>Mọi nhà cung cấp trong thùng rác (STATUS = -30), xếp theo tên — cùng câu SELECT như <see cref="LoadAll"/>.</summary>
        public List<SupplierRow> LoadRecycledSuppliers()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    SelectSql + "WHERE N.STATUS = @S ORDER BY N.NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<SupplierRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                FillTaxCodes(conn, list);
                return list;
            });
        }

        /// <summary>Đưa nhà cung cấp vào thùng rác (STATUS = -30); không chặn vì đang được dùng.</summary>
        public SupplierDeleteResult MoveSupplierToRecycle(string id, string actorId)
        {
            return MoveSupplierToRecycle(id, actorId, null);
        }

        /// <summary>Đưa nhà cung cấp vào thùng rác (STATUS = -30); không chặn vì đang được dùng. Ghi lưu vết cùng transaction.</summary>
        public SupplierDeleteResult MoveSupplierToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new SupplierDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = SupplierText.NotFound;
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT NAME FROM DNHACUNGCAP WHERE ID = @I", "@I", id));
                if (name == null || RecycleBin.MoveIn(conn, tx, "DNHACUNGCAP", id, actorId) == 0)
                {
                    result.ErrorMessage = SupplierText.NotFound;
                    return;
                }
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

        /// <summary>Khôi phục nhà cung cấp từ thùng rác; chặn khi đã có nhà cung cấp đang dùng trùng tên hoặc mã.</summary>
        public SupplierDeleteResult RestoreSupplier(string id, string actorId)
        {
            var result = new SupplierDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có nhà cung cấp để khôi phục.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, MANHACUNGCAP FROM DNHACUNGCAP WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Nhà cung cấp không còn trong thùng rác.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                string code = DbHelper.Str(dt.Rows[0]["MANHACUNGCAP"]) ?? "";
                if ((name.Length > 0 && IsNameTakenIn(conn, tx, name, id))
                    || (code.Length > 0 && IsCodeTakenIn(conn, tx, code, id)))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("nhà cung cấp", name);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, "DNHACUNGCAP", id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
