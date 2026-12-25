using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Truy vấn chỉ đọc cho báo cáo "Topping đã bán" (Kivaro Trà Sữa đợt 4):
    /// - Chỉ tính hóa đơn đã thanh toán qua <see cref="BillReportScopeSql"/> (LOAI = 0, DATHANHTOAN = 30, STATUS = 30, ngày &amp; cửa hàng theo quyền).
    /// - Topping là dòng con có COMBOPARENTID trỏ tới COMBOID của dòng cha cùng hóa đơn,
    ///   trong đó mặt hàng cha KHÔNG phải combo thường (DMATHANG.DLOAIMATHANGID khác '4', '5').
    /// - Mọi giá trị truyền bằng tham số SQL, không ghép chuỗi.
    /// </summary>
    public sealed class ToppingSalesRepository
    {
        private readonly string _databasePath;

        public ToppingSalesRepository(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            _databasePath = databasePath;
        }

        public DateTime GetServerDate()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                object v = DbHelper.Scalar(conn, null, "SELECT CURRENT_TIMESTAMP FROM RDB$DATABASE");
                return v == null || v is DBNull ? DbHelper.Now().Date : Convert.ToDateTime(v).Date;
            });
        }

        public List<StoreRecord> LoadAllowedStores(string userId, bool isAdmin)
        {
            return new ItemSalesRepository(_databasePath).LoadAllowedStores(userId, isAdmin);
        }

        public List<ToppingSalesRawRow> LoadRawToppingLines(BillReportScope scope)
        {
            if (scope == null)
                throw new ArgumentNullException("scope");

            return DbHelper.Read(_databasePath, conn =>
            {
                var conditions = new List<string>(8);
                var args = new List<object>(16);
                BillReportScopeSql.AppendWhere("H", scope, conditions, args);

                conditions.Add("COALESCE(C.XUATVATTU, 0) = 0");
                conditions.Add("COALESCE(C.COMBOPARENTID, '') <> ''");
                conditions.Add("COALESCE(MP.DLOAIMATHANGID, '0') NOT IN (@ComboType, @OpenComboType)");
                args.Add("@ComboType");
                args.Add("4");
                args.Add("@OpenComboType");
                args.Add("5");

                string sql =
                    "SELECT " +
                    "C.DMATHANGID AS TOPPINGID, " +
                    "COALESCE(MT.NAME, C.TENHANG, '') AS TOPPINGNAME, " +
                    "P.ID AS PARENTLINEID, " +
                    "(COALESCE(C.SLXUAT, 0) - COALESCE(C.SLNHAP, 0)) AS CHILDNETQTY, " +
                    "(COALESCE(P.SLXUAT, 0) - COALESCE(P.SLNHAP, 0)) AS PARENTNETQTY " +
                    "FROM TDONHANGCHITIET C " +
                    "INNER JOIN TDONHANG H ON H.ID = C.TDONHANGID " +
                    "INNER JOIN TDONHANGCHITIET P " +
                    "  ON P.TDONHANGID = C.TDONHANGID " +
                    " AND P.COMBOID = C.COMBOPARENTID " +
                    " AND COALESCE(P.COMBOPARENTID, '') = '' " +
                    " AND COALESCE(P.XUATVATTU, 0) = 0 " +
                    "LEFT JOIN DMATHANG MP ON MP.ID = P.DMATHANGID " +
                    "LEFT JOIN DMATHANG MT ON MT.ID = C.DMATHANGID " +
                    "WHERE " + string.Join(" AND ", conditions.ToArray());

                DataTable dt = DbHelper.Table(conn, null, sql, args.ToArray());
                var list = new List<ToppingSalesRawRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new ToppingSalesRawRow
                    {
                        ToppingId = DbHelper.Str(r["TOPPINGID"]) ?? "",
                        ToppingName = (DbHelper.Str(r["TOPPINGNAME"]) ?? "").Trim(),
                        ParentLineId = DbHelper.Str(r["PARENTLINEID"]) ?? "",
                        ChildNetQty = DbHelper.Dec(r["CHILDNETQTY"]),
                        ParentNetQty = DbHelper.Dec(r["PARENTNETQTY"])
                    });
                }
                return list;
            });
        }
    }
}
