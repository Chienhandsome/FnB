using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Truy vấn dữ liệu báo cáo AppFood từ _APPFOOD.FDB (AF_DONHANG, AF_DONCHITIET); KHÔNG đọc TDONHANG (§3.4).</summary>
    public sealed partial class AppFoodRepository
    {
        public List<AppFoodReportOrderRow> LoadReportOrders(DateTime from, DateTime to, string storeId)
        {
            return DbHelper.Read(_path, conn =>
            {
                string sql =
                    "SELECT H.NENTANG, H.TRANGTHAI, COALESCE(H.TONGTHU, 0) AS TONGTHU, " +
                    "COALESCE((SELECT SUM(COALESCE(D.SOLUONG, 0)) FROM AF_DONCHITIET D WHERE D.AF_DONHANGID = H.ID), 0) AS TONGMON " +
                    "FROM AF_DONHANG H " +
                    "WHERE H.GIONHAN >= @F AND H.GIONHAN < @T";
                var args = new List<object> { "@F", from.Date, "@T", to.Date.AddDays(1) };
                string st = (storeId ?? "").Trim();
                if (st.Length > 0)
                {
                    sql += " AND H.DCUAHANGID = @S";
                    args.Add("@S");
                    args.Add(st);
                }

                DataTable dt = DbHelper.Table(conn, null, sql, args.ToArray());
                var list = new List<AppFoodReportOrderRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new AppFoodReportOrderRow
                    {
                        Platform = (AppFoodPlatform)DbHelper.Int(r["NENTANG"]),
                        Status = (AppFoodStatus)DbHelper.Int(r["TRANGTHAI"]),
                        CollectedTotal = DbHelper.Dec(r["TONGTHU"]),
                        ItemQuantity = DbHelper.Dec(r["TONGMON"])
                    });
                }
                return list;
            });
        }
    }
}
