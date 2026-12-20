using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Phần sửa chữa và đặt bàn của sơ đồ bàn (§3.1), mỗi phần đọc một lần cho mọi bàn. Trước đây là câu con chạy lại
    /// cho từng bàn, chiếm gần hết thời gian đọc sơ đồ (docs/specs/giam-thoi-gian-nap-tab/su-dung-dich-vu.md).
    /// </summary>
    public sealed partial class ServiceOrderRepository
    {
        /// <summary>DBAN.ID → số phiếu sửa chữa chưa xong.</summary>
        private static Dictionary<string, int> LoadOpenRepairCounts(FbConnection conn)
        {
            DataTable dt = DbHelper.Table(conn, null,
                "SELECT DBANID, COUNT(*) AS CNT FROM TSUACHUA " +
                "WHERE DBANID IS NOT NULL AND COALESCE(DASUAXONG, 0) = 0 GROUP BY DBANID");
            var map = new Dictionary<string, int>(dt.Rows.Count, StringComparer.Ordinal);
            foreach (DataRow r in dt.Rows)
                map[DbHelper.Str(r["DBANID"])] = DbHelper.Int(r["CNT"]);
            return map;
        }

        /// <summary>DBAN.ID → phiếu đặt sớm nhất trong ±30 phút, chưa mở thành hóa đơn.</summary>
        private static Dictionary<string, DataRow> LoadUpcomingBookings(FbConnection conn)
        {
            DataTable dt = DbHelper.Table(conn, null,
                "SELECT D.DBANID, D.ID, D.TENKHACH, D.DIENTHOAI, D.TUGIO FROM TDATHANG D " +
                "WHERE D.DBANID IS NOT NULL AND D.STATUS = @S " +
                "AND NOT EXISTS (SELECT 1 FROM TDONHANG H2 WHERE H2.TDATHANGID = D.ID) " +
                "AND D.TUGIO BETWEEN DATEADD(-30 MINUTE TO CURRENT_TIMESTAMP) AND DATEADD(30 MINUTE TO CURRENT_TIMESTAMP) " +
                "ORDER BY D.TUGIO",
                "@S", ActiveStatus);
            var map = new Dictionary<string, DataRow>(dt.Rows.Count, StringComparer.Ordinal);
            foreach (DataRow r in dt.Rows)
            {
                string tableId = DbHelper.Str(r["DBANID"]);
                if (!map.ContainsKey(tableId))
                    map.Add(tableId, r);
            }
            return map;
        }
    }
}
