using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác cửa hàng (DCUAHANG, docs/specs/thung-rac-danh-muc.md §3).</summary>
    public sealed partial class StoreRepository
    {
        /// <summary>Mọi cửa hàng trong thùng rác (STATUS = -30), xếp theo tên — cùng câu SELECT như <see cref="LoadAll"/>.</summary>
        public List<StoreRow> LoadRecycledStores()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    SelectSql + "WHERE C.STATUS = @S ORDER BY C.NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<StoreRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa cửa hàng vào thùng rác (STATUS = -30); không chặn vì đang dùng, xóa mặc định STABLEDESC nếu trùng.</summary>
        public StoreDeleteResult MoveStoreToRecycle(string id, string actorId)
        {
            return MoveStoreToRecycle(id, actorId, null);
        }

        /// <summary>Đưa cửa hàng vào thùng rác (STATUS = -30); chặn khi là cửa hàng đang dùng cuối cùng; ghi lưu vết cùng transaction.</summary>
        public StoreDeleteResult MoveStoreToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new StoreDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = StoreText.NotFound;
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                StoreRow existing = LoadByIdIn(conn, tx, id);
                if (existing == null || existing.Status != ActiveStatus)
                {
                    result.ErrorMessage = StoreText.NotFound;
                    return;
                }
                if (CountActiveIn(conn, tx) <= 1)
                {
                    result.IsLastStore = true;
                    result.ErrorMessage = StoreText.LastStoreBlocked;
                    return;
                }
                if (RecycleBin.MoveIn(conn, tx, StoreText.TableName, id, actorId) == 0)
                {
                    result.ErrorMessage = StoreText.NotFound;
                    return;
                }
                DbHelper.Exec(conn, tx,
                    "UPDATE STABLEDESC SET DEFAULTID = NULL WHERE NAME = @T AND DEFAULTID = @I",
                    "@T", StoreText.TableName, "@I", id);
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

        /// <summary>Khôi phục cửa hàng từ thùng rác; chặn khi đã có cửa hàng đang dùng trùng tên hoặc mã.</summary>
        public StoreDeleteResult RestoreStore(string id, string actorId)
        {
            var result = new StoreDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có cửa hàng để khôi phục.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT CODE, NAME FROM DCUAHANG WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Cửa hàng không còn trong thùng rác.";
                    return;
                }
                string code = DbHelper.Str(dt.Rows[0]["CODE"]) ?? "";
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                if ((name.Length > 0 && IsNameTakenIn(conn, tx, name, id))
                    || (code.Length > 0 && IsCodeTakenIn(conn, tx, code, id)))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("cửa hàng", name);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, StoreText.TableName, id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
