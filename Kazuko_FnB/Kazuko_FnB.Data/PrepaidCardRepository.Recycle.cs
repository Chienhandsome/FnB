using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác thẻ trả trước (DTHETRATRUOC, docs/specs/thung-rac-danh-muc.md §3).</summary>
    public sealed partial class PrepaidCardRepository
    {
        /// <summary>Mọi thẻ trả trước trong thùng rác (STATUS = -30), cùng cột và số dư như <see cref="LoadAll"/>.</summary>
        public List<PrepaidCardRow> LoadRecycled()
        {
            return LoadByStatus(RecycleBin.RecycledStatus);
        }

        /// <summary>Đưa thẻ trả trước vào thùng rác (STATUS = -30); không đổi số dư, lịch sử nạp/tiêu.</summary>
        public PrepaidCardDeleteResult MoveToRecycle(string id, string actorId)
        {
            return MoveToRecycle(id, actorId, null);
        }

        /// <summary>Đưa thẻ trả trước vào thùng rác (STATUS = -30); không đổi số dư/lịch sử; ghi lưu vết cùng transaction.</summary>
        public PrepaidCardDeleteResult MoveToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(id))
                return PrepaidCardDeleteResult.Fail(PrepaidCardText.NotFound);
            var result = new PrepaidCardDeleteResult();
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string code = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT NAME FROM DTHETRATRUOC WHERE ID = @I", "@I", id));
                if (code == null || RecycleBin.MoveIn(conn, tx, PrepaidCardText.TableName, id, actorId) == 0)
                {
                    result.ErrorMessage = PrepaidCardText.NotFound;
                    return;
                }
                DbHelper.Exec(conn, tx,
                    "UPDATE STABLEDESC SET DEFAULTID = NULL WHERE NAME = @T AND DEFAULTID = @I",
                    "@T", PrepaidCardText.TableName, "@I", id);
                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(code);
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
                result.Ok = true;
            });
            return result;
        }

        /// <summary>Khôi phục thẻ trả trước từ thùng rác về đúng nhóm cũ; chặn khi đã có thẻ đang dùng trùng mã.</summary>
        public PrepaidCardDeleteResult Restore(string id, string actorId)
        {
            if (string.IsNullOrEmpty(id))
                return PrepaidCardDeleteResult.Fail("Không có thẻ trả trước để khôi phục.");
            var result = new PrepaidCardDeleteResult();
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME FROM DTHETRATRUOC WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Thẻ trả trước không còn trong thùng rác.";
                    return;
                }
                string code = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                if (code.Length > 0 && IsCodeTakenIn(conn, tx, code, id))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("thẻ trả trước", code);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, PrepaidCardText.TableName, id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
