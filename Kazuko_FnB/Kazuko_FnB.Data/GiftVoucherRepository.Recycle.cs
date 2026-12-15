using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác voucher (DVOUCHER, docs/specs/thung-rac-danh-muc.md §3).</summary>
    public sealed partial class GiftVoucherRepository
    {
        /// <summary>Mọi voucher trong thùng rác (STATUS = -30), cùng cột như <see cref="LoadAll"/>.</summary>
        public List<GiftVoucherRow> LoadRecycled()
        {
            return LoadByStatus(RecycleBin.RecycledStatus);
        }

        /// <summary>Đưa voucher vào thùng rác (STATUS = -30); không chặn vì đã dùng và không đổi mệnh giá/lịch sử.</summary>
        public GiftVoucherDeleteResult MoveToRecycle(string id, string actorId)
        {
            return MoveToRecycle(id, actorId, null);
        }

        /// <summary>Đưa voucher vào thùng rác (STATUS = -30); không đổi mệnh giá/lịch sử; ghi lưu vết cùng transaction.</summary>
        public GiftVoucherDeleteResult MoveToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(id))
                return GiftVoucherDeleteResult.Fail(GiftVoucherText.NotFound);
            var result = new GiftVoucherDeleteResult();
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string code = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT NAME FROM DVOUCHER WHERE ID = @I", "@I", id));
                if (code == null || RecycleBin.MoveIn(conn, tx, GiftVoucherText.TableName, id, actorId) == 0)
                {
                    result.ErrorMessage = GiftVoucherText.NotFound;
                    return;
                }
                DbHelper.Exec(conn, tx,
                    "UPDATE STABLEDESC SET DEFAULTID = NULL WHERE NAME = @T AND DEFAULTID = @I",
                    "@T", GiftVoucherText.TableName, "@I", id);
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

        /// <summary>Khôi phục voucher từ thùng rác về đúng nhóm cũ; chặn khi đã có voucher đang dùng trùng mã.</summary>
        public GiftVoucherDeleteResult Restore(string id, string actorId)
        {
            if (string.IsNullOrEmpty(id))
                return GiftVoucherDeleteResult.Fail("Không có voucher để khôi phục.");
            var result = new GiftVoucherDeleteResult();
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME FROM DVOUCHER WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Voucher không còn trong thùng rác.";
                    return;
                }
                string code = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                if (code.Length > 0 && IsCodeTakenIn(conn, tx, code, id))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("voucher", code);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, GiftVoucherText.TableName, id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
