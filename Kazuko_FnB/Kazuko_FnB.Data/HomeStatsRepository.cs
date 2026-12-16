using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Truy vấn chỉ đọc cho các ô thống kê màn Truy cập nhanh (docs/specs/o-thong-ke-trang-chu/nghiep-vu.md).
    /// Không đặt công thức mới: bill dùng <see cref="BillReportScopeSql"/>, tồn dùng
    /// <see cref="InventoryRepository.LoadStockBalancesByWarehouseIn"/>. Mọi giá trị truyền bằng tham số.
    /// </summary>
    public sealed class HomeStatsRepository
    {
        private const int ActiveStatus = InventoryConstants.ActiveStatus;

        private readonly string _databasePath;

        public HomeStatsRepository(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            _databasePath = databasePath;
        }

        /// <summary>Ngày hôm nay theo giờ máy chủ CSDL.</summary>
        public DateTime GetServerDate()
        {
            return DbHelper.Read(_databasePath, conn =>
                Convert.ToDateTime(DbHelper.Scalar(conn, null, "SELECT CURRENT_TIMESTAMP FROM RDB$DATABASE")).Date);
        }

        /// <summary>
        /// Doanh thu (Σ TONGCONG) và số bill trong phạm vi <paramref name="scope"/>
        /// (LOAI = 0, DATHANHTOAN = 30, STATUS = 30, khoảng ngày, cửa hàng, quyền).
        /// </summary>
        public void LoadSales(BillReportScope scope, out decimal revenue, out int orderCount)
        {
            if (scope == null)
                throw new ArgumentNullException("scope");
            var conditions = new List<string>();
            var args = new List<object>();
            BillReportScopeSql.AppendWhere("H", scope, conditions, args);
            string sql =
                "SELECT COALESCE(SUM(COALESCE(H.TONGCONG, 0)), 0) AS DOANHTHU, COUNT(*) AS SODON " +
                "FROM TDONHANG H WHERE " + string.Join(" AND ", conditions.ToArray());

            DataTable dt = DbHelper.Read(_databasePath, conn => DbHelper.Table(conn, null, sql, args.ToArray()));
            revenue = 0m;
            orderCount = 0;
            if (dt.Rows.Count > 0)
            {
                revenue = DbHelper.Dec(dt.Rows[0]["DOANHTHU"]);
                orderCount = DbHelper.Int(dt.Rows[0]["SODON"]);
            }
        }

        /// <summary>
        /// Tổng bàn đang dùng (DBAN.STATUS = 30, DKHUVUC.STATUS = 30, như màn Chọn bàn) và số bàn
        /// có bill chưa thanh toán (DBAN.TDONHANGID trỏ bill COALESCE(DATHANHTOAN, 0) = 0).
        /// </summary>
        public void LoadTableCounts(out int serving, out int total)
        {
            DataTable dt = DbHelper.Read(_databasePath, conn => DbHelper.Table(conn, null,
                "SELECT COUNT(*) AS TONG, COUNT(H.ID) AS DANGPHUCVU " +
                "FROM DBAN B " +
                "INNER JOIN DKHUVUC K ON K.ID = B.DKHUVUCID AND K.STATUS = @S " +
                "LEFT JOIN TDONHANG H ON H.ID = B.TDONHANGID AND COALESCE(H.DATHANHTOAN, 0) = 0 " +
                "WHERE B.STATUS = @S",
                "@S", ActiveStatus));
            serving = 0;
            total = 0;
            if (dt.Rows.Count > 0)
            {
                serving = DbHelper.Int(dt.Rows[0]["DANGPHUCVU"]);
                total = DbHelper.Int(dt.Rows[0]["TONG"]);
            }
        }

        /// <summary>
        /// Đếm mặt hàng đang dùng có TONTOITHIEU &gt; 0 và tồn hiện tại (cộng các kho STATUS = 30
        /// có DCUAHANGID = <paramref name="storeId"/>) ≤ TONTOITHIEU. Kho không gắn cửa hàng không tính.
        /// </summary>
        public int CountLowStock(string storeId)
        {
            if (string.IsNullOrEmpty(storeId))
                return 0;

            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable whs = DbHelper.Table(conn, null,
                    "SELECT ID FROM DKHOHANG WHERE DCUAHANGID = @C AND STATUS = @S AND " + WarehouseRepository.WarehouseItemFilter,
                    "@C", storeId, "@S", ActiveStatus);
                if (whs.Rows.Count == 0)
                    return 0;

                var stock = new Dictionary<string, decimal>(StringComparer.Ordinal);
                foreach (DataRow w in whs.Rows)
                {
                    string whId = DbHelper.Str(w["ID"]);
                    if (string.IsNullOrEmpty(whId))
                        continue;
                    foreach (KeyValuePair<string, decimal> kv in InventoryRepository.LoadStockBalancesByWarehouseIn(conn, null, whId))
                    {
                        decimal acc;
                        stock.TryGetValue(kv.Key, out acc);
                        stock[kv.Key] = acc + kv.Value;
                    }
                }

                DataTable items = DbHelper.Table(conn, null,
                    "SELECT ID, TONTOITHIEU FROM DMATHANG WHERE STATUS = @S AND COALESCE(TONTOITHIEU, 0) > 0",
                    "@S", ActiveStatus);
                int count = 0;
                foreach (DataRow r in items.Rows)
                {
                    string id = DbHelper.Str(r["ID"]) ?? "";
                    decimal qty;
                    stock.TryGetValue(id, out qty);
                    if (qty <= DbHelper.Dec(r["TONTOITHIEU"]))
                        count++;
                }
                return count;
            });
        }
    }
}
