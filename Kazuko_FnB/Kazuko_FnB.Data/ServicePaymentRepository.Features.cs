using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Truy vấn phục vụ luật bán theo gói (docs/specs/ban-theo-goi/dot-3.md).</summary>
    public sealed partial class ServicePaymentRepository
    {
        /// <summary>Hóa đơn đã có dòng xuất nguyên liệu (XUATVATTU = 30) chưa.</summary>
        public static bool HasMaterialExportsIn(FbConnection conn, FbTransaction tx, string billId)
        {
            return DbHelper.Int(DbHelper.Scalar(conn, tx,
                "SELECT COUNT(*) FROM TDONHANGCHITIET WHERE TDONHANGID = @B AND COALESCE(XUATVATTU, 0) = 30",
                "@B", billId)) > 0;
        }

        /// <summary>Trong các hóa đơn này có hóa đơn đã thanh toán từng thu kèm nợ cũ (NOCU khác 0) không.</summary>
        public static bool AnyPaidBillCollectedOldDebtIn(FbConnection conn, FbTransaction tx, IList<string> billIds)
        {
            if (billIds == null)
                return false;
            foreach (string id in billIds)
            {
                if (string.IsNullOrEmpty(id))
                    continue;
                if (DbHelper.Int(DbHelper.Scalar(conn, tx,
                    "SELECT COUNT(*) FROM TDONHANG WHERE ID = @B AND COALESCE(DATHANHTOAN, 0) = 30 AND COALESCE(NOCU, 0) <> 0",
                    "@B", id)) > 0)
                    return true;
            }
            return false;
        }

        /// <summary>Quán còn thẻ trả trước nào dùng được (chưa khóa, chưa hết hạn, còn tiền) không.</summary>
        public bool AnyUsablePrepaidCard()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DateTime today = InvoiceNumberRepository.GetServerTimestamp(conn, null).Date;
                Dictionary<string, PrepaidCardBalanceSummary> balances = LoadAllPrepaidCardBalancesIn(conn, null);
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NGAYHETHAN FROM DTHETRATRUOC WHERE STATUS = @S AND COALESCE(KHOA, 0) <> @S",
                    "@S", ActiveStatus);
                foreach (DataRow r in dt.Rows)
                {
                    PrepaidCardBalanceSummary b;
                    DateTime? expiry = ReadDateTime(r["NGAYHETHAN"]);
                    if (balances.TryGetValue(DbHelper.Str(r["ID"]) ?? "", out b) && b.Remaining > 0m
                        && (!expiry.HasValue || expiry.Value.Date >= today))
                        return true;
                }
                return false;
            });
        }
    }
}
