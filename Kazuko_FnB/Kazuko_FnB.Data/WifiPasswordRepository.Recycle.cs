using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác mật khẩu wifi (DMATKHAUWIFI, docs/specs/thung-rac-danh-muc.md §3).</summary>
    public sealed partial class WifiPasswordRepository
    {
        /// <summary>Mọi mật khẩu wifi trong thùng rác (STATUS = -30), cùng cột như <see cref="LoadAll"/>.</summary>
        public List<WifiPasswordRow> LoadRecycled()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    SelectSql + "WHERE W.STATUS = @S ORDER BY W.NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<WifiPasswordRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa mật khẩu wifi vào thùng rác (STATUS = -30).</summary>
        public WifiPasswordDeleteResult MoveToRecycle(string id, string actorId)
        {
            return MoveToRecycle(id, actorId, null);
        }

        /// <summary>Đưa mật khẩu wifi vào thùng rác (STATUS = -30); ghi lưu vết cùng transaction.</summary>
        public WifiPasswordDeleteResult MoveToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(id))
                return WifiPasswordDeleteResult.Fail(WifiPasswordText.NotFound);
            var result = new WifiPasswordDeleteResult();
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT NAME FROM DMATKHAUWIFI WHERE ID = @I", "@I", id));
                if (name == null || RecycleBin.MoveIn(conn, tx, WifiPasswordText.TableName, id, actorId) == 0)
                {
                    result.ErrorMessage = WifiPasswordText.NotFound;
                    return;
                }
                DbHelper.Exec(conn, tx,
                    "UPDATE STABLEDESC SET DEFAULTID = NULL WHERE NAME = @T AND DEFAULTID = @I",
                    "@T", WifiPasswordText.TableName, "@I", id);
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

        /// <summary>Khôi phục mật khẩu wifi từ thùng rác về đúng nhóm cũ; chặn khi đã có mật khẩu đang dùng trùng tên.</summary>
        public WifiPasswordDeleteResult Restore(string id, string actorId)
        {
            if (string.IsNullOrEmpty(id))
                return WifiPasswordDeleteResult.Fail("Không có mật khẩu wifi để khôi phục.");
            var result = new WifiPasswordDeleteResult();
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME FROM DMATKHAUWIFI WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Mật khẩu wifi không còn trong thùng rác.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                if (name.Length > 0 && IsNameTakenIn(conn, tx, name, id))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("mật khẩu wifi", name);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, WifiPasswordText.TableName, id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
