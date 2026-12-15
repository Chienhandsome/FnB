using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác kho hàng (DKHOHANG, docs/specs/thung-rac-danh-muc.md §3).</summary>
    public sealed partial class WarehouseRepository
    {
        /// <summary>Mọi kho hàng trong thùng rác (STATUS = -30), xếp theo tên — cùng câu SELECT như <see cref="LoadAll"/>.</summary>
        public List<WarehouseRow> LoadRecycledWarehouses()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    SelectSql + "WHERE K.STATUS = @S ORDER BY K.NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<WarehouseRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa kho hàng vào thùng rác (STATUS = -30); không chặn vì đang dùng, xóa mặc định STABLEDESC nếu trùng.</summary>
        public WarehouseDeleteResult MoveWarehouseToRecycle(string id, string actorId)
        {
            return MoveWarehouseToRecycle(id, actorId, null);
        }

        /// <summary>Đưa kho hàng vào thùng rác (STATUS = -30); chặn khi là kho đang dùng cuối cùng; ghi lưu vết cùng transaction.</summary>
        public WarehouseDeleteResult MoveWarehouseToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new WarehouseDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = WarehouseText.NotFound;
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                WarehouseRow existing = LoadByIdIn(conn, tx, id);
                if (existing == null || existing.Status != ActiveStatus)
                {
                    result.ErrorMessage = WarehouseText.NotFound;
                    return;
                }
                if (CountActiveIn(conn, tx) <= 1)
                {
                    result.IsLastWarehouse = true;
                    result.ErrorMessage = WarehouseText.LastWarehouseBlocked;
                    return;
                }
                if (RecycleBin.MoveIn(conn, tx, WarehouseText.TableName, id, actorId) == 0)
                {
                    result.ErrorMessage = WarehouseText.NotFound;
                    return;
                }
                DbHelper.Exec(conn, tx,
                    "UPDATE STABLEDESC SET DEFAULTID = NULL WHERE NAME = @T AND DEFAULTID = @I",
                    "@T", WarehouseText.TableName, "@I", id);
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

        /// <summary>Khôi phục kho hàng từ thùng rác; chặn khi đã có kho đang dùng trùng tên.</summary>
        public WarehouseDeleteResult RestoreWarehouse(string id, string actorId)
        {
            var result = new WarehouseDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có kho hàng để khôi phục.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME FROM DKHOHANG WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Kho hàng không còn trong thùng rác.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                if (name.Length > 0 && IsNameTakenIn(conn, tx, name, id))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("kho hàng", name);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, WarehouseText.TableName, id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
