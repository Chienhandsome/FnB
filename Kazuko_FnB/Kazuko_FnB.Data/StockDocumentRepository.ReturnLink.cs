using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Phiếu xuất trả NCC (LOAI = 2) gắn phiếu nhập gốc qua TDONHANG.TDONHANGGOCID
    /// (tra-no-ncc-theo-phieu.md §2b; cột thêm 14/12 qua nang-cap-csdl §2, CSDL chưa có cột thì bỏ qua).
    /// </summary>
    public sealed partial class StockDocumentRepository
    {
        public bool ReturnLinkSupported
        {
            get { return MainDbUpgrade.HasReturnSourceLink(_databasePath); }
        }

        /// <summary>Phiếu nhập (LOAI = 1) còn hiệu lực của NCC, mới nhất trước, để chọn "Trả cho phiếu nhập".</summary>
        public List<LookupItem> LoadPurchasesOfSupplier(string supplierId)
        {
            var list = new List<LookupItem>();
            if (string.IsNullOrEmpty(supplierId))
                return list;
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME, NGAY, COALESCE(TONGCONG, 0) AS TONGCONG FROM TDONHANG " +
                    "WHERE DNHACUNGCAPID = @S AND COALESCE(LOAI, 0) = 1 AND COALESCE(STATUS, 0) = 30 " +
                    "ORDER BY NGAY DESC, TIMECREATED DESC, NAME DESC",
                    "@S", supplierId);
                CultureInfo vi = CultureInfo.GetCultureInfo("vi-VN");
                foreach (DataRow r in dt.Rows)
                {
                    object ngay = r["NGAY"];
                    string date = ngay == null || ngay is DBNull ? "" : Convert.ToDateTime(ngay).ToString("dd/MM/yyyy");
                    list.Add(new LookupItem
                    {
                        Id = DbHelper.Str(r["ID"]),
                        Name = string.Format("{0} — {1} — {2}", DbHelper.Str(r["NAME"]) ?? "", date,
                            DbHelper.Dec(r["TONGCONG"]).ToString("#,##0", vi))
                    });
                }
                return list;
            });
        }

        public string LoadReturnSourceId(string documentId)
        {
            if (string.IsNullOrEmpty(documentId) || !ReturnLinkSupported)
                return null;
            return DbHelper.Read(_databasePath, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT TDONHANGGOCID FROM TDONHANG WHERE ID = @I", "@I", documentId)));
        }

        /// <summary>Phiếu nhập gốc hợp lệ: LOAI = 1, còn hiệu lực, cùng NCC. Trả số phiếu hoặc null.</summary>
        public static string FindPurchaseOfSupplierIn(FbConnection conn, FbTransaction tx, string purchaseId, string supplierId)
        {
            if (string.IsNullOrEmpty(purchaseId) || string.IsNullOrEmpty(supplierId))
                return null;
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT NAME FROM TDONHANG WHERE ID = @I AND DNHACUNGCAPID = @S " +
                "AND COALESCE(LOAI, 0) = 1 AND COALESCE(STATUS, 0) = 30",
                "@I", purchaseId, "@S", supplierId);
            return dt.Rows.Count == 0 ? null : (DbHelper.Str(dt.Rows[0]["NAME"]) ?? "");
        }

        public static void SaveReturnSourceIn(FbConnection conn, FbTransaction tx, string documentId, string sourceId)
        {
            DbHelper.Exec(conn, tx,
                "UPDATE TDONHANG SET TDONHANGGOCID = @G WHERE ID = @I",
                "@G", string.IsNullOrEmpty(sourceId) ? null : sourceId,
                "@I", documentId);
        }
    }
}
