using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác mặt hàng (docs/specs/thung-rac-danh-muc.md §3). Xóa vĩnh viễn dùng <see cref="DeleteProduct(string, Func{string, IEnumerable{ActivityLogEntry}})"/>.</summary>
    public sealed partial class ProductRepository
    {
        /// <summary>Mọi mặt hàng trong thùng rác (STATUS = -30), xếp theo tên — cùng câu SELECT như <see cref="LoadProducts"/>.</summary>
        public List<ProductRow> LoadRecycledProducts()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + SelectList + " " + SelectFrom + "WHERE M.STATUS = @S ORDER BY M.NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<ProductRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Đưa mặt hàng vào thùng rác (STATUS = -30); không chặn vì đang được dùng.</summary>
        public ProductDeleteResult MoveProductToRecycle(string id, string actorId)
        {
            return MoveProductToRecycle(id, actorId, null);
        }

        /// <summary>Đưa mặt hàng vào thùng rác (STATUS = -30); không chặn vì đang được dùng. Ghi lưu vết cùng transaction.</summary>
        public ProductDeleteResult MoveProductToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new ProductDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có mặt hàng để xóa.";
                return result;
            }
            if (string.Equals(id, SystemProductId, StringComparison.OrdinalIgnoreCase))
            {
                result.ErrorMessage = "Không xóa được mặt hàng hệ thống 'Khuyến mại tự động'.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                string name = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT NAME FROM DMATHANG WHERE ID = @I", "@I", id));
                if (name == null || RecycleBin.MoveIn(conn, tx, "DMATHANG", id, actorId) == 0)
                {
                    result.ErrorMessage = "Mặt hàng không còn tồn tại.";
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

        /// <summary>Khôi phục mặt hàng từ thùng rác; chặn khi đã có mặt hàng đang dùng trùng tên, mã hoặc mã sẵn có.</summary>
        public ProductDeleteResult RestoreProduct(string id, string actorId)
        {
            var result = new ProductDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có mặt hàng để khôi phục.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, CODE, MASANCO FROM DMATHANG WHERE ID = @I AND STATUS = @R",
                    "@I", id, "@R", RecycleBin.RecycledStatus);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Mặt hàng không còn trong thùng rác.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                string code = DbHelper.Str(dt.Rows[0]["CODE"]) ?? "";
                string barcode = (DbHelper.Str(dt.Rows[0]["MASANCO"]) ?? "").Trim();
                if ((ProductText.NormalizeName(name).Length > 0 && IsNameTakenIn(conn, tx, name, id))
                    || (code.Length > 0 && IsCodeTakenIn(conn, tx, code, id))
                    || (barcode.Length > 0 && IsBarcodeTakenIn(conn, tx, barcode, id)))
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("mặt hàng", name);
                    return;
                }
                RecycleBin.RestoreIn(conn, tx, "DMATHANG", id, actorId);
                result.Ok = true;
            });
            return result;
        }
    }
}
