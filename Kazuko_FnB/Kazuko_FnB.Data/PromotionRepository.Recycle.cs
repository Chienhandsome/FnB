using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác đợt khuyến mại (DDOTKHUYENMAI, docs/specs/thung-rac-danh-muc.md §3).</summary>
    public sealed partial class PromotionRepository
    {
        /// <summary>Mọi đợt khuyến mại trong thùng rác (STATUS = -30), cùng cột và thứ tự như <see cref="LoadAll"/>.</summary>
        public List<PromotionRow> LoadRecycled()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    SelectHeaderSql + "WHERE P.STATUS = @S ORDER BY P.TUNGAY DESC, P.NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<PromotionRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(HeaderFrom(r));
                return list;
            });
        }

        /// <summary>Đưa đợt khuyến mại vào thùng rác (STATUS = -30); giữ nguyên dòng chi tiết DDOTKHUYENMAICHITIET.</summary>
        public PromotionDeleteResult MoveToRecycle(string id, string actorId)
        {
            return MoveToRecycle(id, actorId, null);
        }

        /// <summary>Đưa đợt khuyến mại vào thùng rác (STATUS = -30); giữ nguyên chi tiết; ghi lưu vết cùng transaction.</summary>
        public PromotionDeleteResult MoveToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            if (string.IsNullOrEmpty(id))
                return PromotionDeleteResult.Fail(PromotionText.NotFound);
            var result = new PromotionDeleteResult();
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT NAME FROM DDOTKHUYENMAI WHERE ID = @I", "@I", id));
                if (name == null || RecycleBin.MoveIn(conn, tx, PromotionText.TableName, id, actorId) == 0)
                {
                    result.ErrorMessage = PromotionText.NotFound;
                    return;
                }
                DbHelper.Exec(conn, tx,
                    "UPDATE STABLEDESC SET DEFAULTID = NULL WHERE NAME = @T AND DEFAULTID = @I",
                    "@T", PromotionText.TableName, "@I", id);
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

        /// <summary>Khôi phục đợt khuyến mại từ thùng rác; chặn khi đã có đợt đang dùng trùng tên.</summary>
        public PromotionDeleteResult Restore(string id, string actorId)
        {
            if (string.IsNullOrEmpty(id))
                return PromotionDeleteResult.Fail("Không có đợt khuyến mại để khôi phục.");
            var result = new PromotionDeleteResult();
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME FROM DDOTKHUYENMAI WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Đợt khuyến mại không còn trong thùng rác.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                if (name.Length > 0 && IsNameTakenIn(conn, tx, name, id))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("đợt khuyến mại", name);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, PromotionText.TableName, id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
