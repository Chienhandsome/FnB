using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc bill từ DATA.FDB cho hóa đơn điện tử (chỉ đọc). Dòng hàng lấy như bill in
    /// (<see cref="ServicePrintRepository"/>: bỏ XUATVATTU, chỉ dòng cha, số lượng = SLXUAT - SLNHAP).
    /// </summary>
    public sealed class EInvoiceBillRepository
    {
        public const int PaidFlag = 30;
        public const int ActiveStatus = 30;

        private readonly string _databasePath;

        public EInvoiceBillRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        /// <summary>Bill thanh toán xong (LOAI = 0, DATHANHTOAN = 30, STATUS = 30) có NGAY trong [from, to + 1 ngày).</summary>
        public List<EInvoiceBillSummary> ListPaidBills(DateTime from, DateTime to, string storeId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                var args = new List<object> { "@F", from.Date, "@T", to.Date.AddDays(1), "@P", PaidFlag, "@S", ActiveStatus };
                string sql =
                    "SELECT H.ID, H.SOHD, H.NGAY, H.DCUAHANGID, B.NAME AS TABLENAME, COALESCE(H.TONGCONG, 0) AS TONGCONG " +
                    "FROM TDONHANG H LEFT JOIN DBAN B ON B.ID = H.DBANID " +
                    "WHERE H.LOAI = 0 AND H.DATHANHTOAN = @P AND H.STATUS = @S AND H.NGAY >= @F AND H.NGAY < @T";
                if (!string.IsNullOrEmpty(storeId))
                {
                    sql += " AND H.DCUAHANGID = @ST";
                    args.Add("@ST");
                    args.Add(storeId);
                }
                sql += " ORDER BY H.NGAY DESC, H.SOHD DESC";
                DataTable dt = DbHelper.Table(conn, null, sql, args.ToArray());
                var list = new List<EInvoiceBillSummary>();
                foreach (DataRow r in dt.Rows)
                    list.Add(MapSummary(r));
                return list;
            });
        }

        /// <summary>
        /// Dò bill bán hàng đã thanh toán đủ điều kiện tự xuất (docs/specs/hddt-tu-dong/nghiep-vu.md §2):
        /// LOAI = 0, DATHANHTOAN = 30, STATUS = 30, TONGCONG &gt; 0, GIOTHANHTOAN &gt;= since.
        /// storeId rỗng = kết nối dùng chung (không chia cửa hàng), bỏ qua các cửa hàng trong excludedStoreIds.
        /// </summary>
        public List<EInvoiceBillSummary> ListEligiblePaidBillsSince(
            DateTime since,
            string storeId,
            ICollection<string> excludedStoreIds = null)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                var args = new List<object>
                {
                    "@P", PaidFlag,
                    "@S", ActiveStatus,
                    "@SINCE", since
                };
                string sql =
                    "SELECT H.ID, H.DCUAHANGID " +
                    "FROM TDONHANG H " +
                    "WHERE H.LOAI = 0 AND H.DATHANHTOAN = @P AND H.STATUS = @S AND H.TONGCONG > 0 AND H.GIOTHANHTOAN >= @SINCE";
                if (!string.IsNullOrEmpty(storeId))
                {
                    sql += " AND H.DCUAHANGID = @ST";
                    args.Add("@ST");
                    args.Add(storeId);
                }
                else if (excludedStoreIds != null && excludedStoreIds.Count > 0)
                {
                    var placeholders = new List<string>();
                    int idx = 0;
                    foreach (string ex in excludedStoreIds)
                    {
                        if (string.IsNullOrEmpty(ex))
                            continue;
                        string p = "@EX" + idx++;
                        placeholders.Add(p);
                        args.Add(p);
                        args.Add(ex);
                    }
                    if (placeholders.Count > 0)
                        sql += " AND (H.DCUAHANGID IS NULL OR H.DCUAHANGID NOT IN (" + string.Join(", ", placeholders.ToArray()) + "))";
                }
                sql += " ORDER BY H.GIOTHANHTOAN ASC, H.ID ASC";
                DataTable dt = DbHelper.Table(conn, null, sql, args.ToArray());
                var list = new List<EInvoiceBillSummary>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new EInvoiceBillSummary
                    {
                        Id = DbHelper.Str(r["ID"]),
                        StoreId = DbHelper.Str(r["DCUAHANGID"]) ?? ""
                    });
                }
                return list;
            });
        }

        /// <summary>Tóm tắt các bill theo ID bất kể trạng thái (để nhận ra bill đã hủy/đổi tiền). Bill không còn thì không có trong kết quả.</summary>
        public Dictionary<string, EInvoiceBillSummary> LoadSummaries(ICollection<string> billIds)
        {
            var result = new Dictionary<string, EInvoiceBillSummary>(StringComparer.Ordinal);
            if (billIds == null || billIds.Count == 0)
                return result;
            return DbHelper.Read(_databasePath, conn =>
            {
                foreach (string id in billIds)
                {
                    DataTable dt = DbHelper.Table(conn, null,
                        "SELECT H.ID, H.SOHD, H.NGAY, H.DCUAHANGID, B.NAME AS TABLENAME, COALESCE(H.TONGCONG, 0) AS TONGCONG " +
                        "FROM TDONHANG H LEFT JOIN DBAN B ON B.ID = H.DBANID " +
                        "WHERE H.ID = @I AND H.LOAI = 0 AND H.DATHANHTOAN = @P AND H.STATUS = @S",
                        "@I", id, "@P", PaidFlag, "@S", ActiveStatus);
                    if (dt.Rows.Count > 0)
                        result[id] = MapSummary(dt.Rows[0]);
                }
                return result;
            });
        }

        /// <summary>Đầu bill, khách và dòng hàng; null nếu không có bill.</summary>
        public EInvoiceBillInfo LoadBill(string billId)
        {
            if (string.IsNullOrEmpty(billId))
                return null;
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable h = DbHelper.Table(conn, null,
                    "SELECT H.ID, H.SOHD, H.NGAY, H.DCUAHANGID, B.NAME AS TABLENAME, " +
                    "COALESCE(H.LOAI, 0) AS LOAI, COALESCE(H.STATUS, 0) AS STATUS, COALESCE(H.DATHANHTOAN, 0) AS DATHANHTOAN, " +
                    "COALESCE(H.TIENGIAMGIA, 0) AS TIENGIAMGIA, COALESCE(H.PHIDICHVU, 0) AS PHIDICHVU, " +
                    "COALESCE(H.TILETHUE, 0) AS TILETHUE, COALESCE(H.TIENTHUE, 0) AS TIENTHUE, " +
                    "COALESCE(H.TONGCONG, 0) AS TONGCONG, COALESCE(H.TIENMAT, 0) AS TIENMAT, " +
                    "COALESCE(H.CHUYENKHOAN, 0) AS CHUYENKHOAN, COALESCE(H.THE, 0) AS THE, " +
                    "H.DKHACHHANGID, K.MAKHACH, K.NAME AS KNAME, K.MASOTHUE, K.DIACHI, K.EMAIL, K.DIENTHOAI " +
                    "FROM TDONHANG H " +
                    "LEFT JOIN DBAN B ON B.ID = H.DBANID " +
                    "LEFT JOIN DKHACHHANG K ON K.ID = H.DKHACHHANGID " +
                    "WHERE H.ID = @I",
                    "@I", billId);
                if (h.Rows.Count == 0)
                    return null;
                DataRow r = h.Rows[0];
                var bill = new EInvoiceBillInfo
                {
                    Id = DbHelper.Str(r["ID"]),
                    BillNumber = DbHelper.Str(r["SOHD"]) ?? "",
                    Ngay = r["NGAY"] is DBNull ? ServerClock.Today : Convert.ToDateTime(r["NGAY"]),
                    StoreId = DbHelper.Str(r["DCUAHANGID"]) ?? "",
                    TableName = DbHelper.Str(r["TABLENAME"]) ?? "",
                    Loai = DbHelper.Int(r["LOAI"]),
                    Status = DbHelper.Int(r["STATUS"]),
                    PaidFlag = DbHelper.Int(r["DATHANHTOAN"]),
                    TienGiamGia = DbHelper.Dec(r["TIENGIAMGIA"]),
                    PhiDichVu = DbHelper.Dec(r["PHIDICHVU"]),
                    TileThue = DbHelper.Dec(r["TILETHUE"]),
                    TienThue = DbHelper.Dec(r["TIENTHUE"]),
                    TongCong = DbHelper.Dec(r["TONGCONG"]),
                    TienMat = DbHelper.Dec(r["TIENMAT"]),
                    ChuyenKhoan = DbHelper.Dec(r["CHUYENKHOAN"]),
                    The = DbHelper.Dec(r["THE"]),
                    CustomerId = DbHelper.Str(r["DKHACHHANGID"]),
                    CustomerCode = DbHelper.Str(r["MAKHACH"]),
                    CustomerName = DbHelper.Str(r["KNAME"]),
                    CustomerTaxCode = DbHelper.Str(r["MASOTHUE"]),
                    CustomerAddress = DbHelper.Str(r["DIACHI"]),
                    CustomerEmail = DbHelper.Str(r["EMAIL"]),
                    CustomerPhone = DbHelper.Str(r["DIENTHOAI"])
                };

                DataTable d = DbHelper.Table(conn, null,
                    "SELECT COALESCE(M.CODE, '') AS CODE, COALESCE(D.TENHANG, M.NAME, '') AS TENHANG, " +
                    "COALESCE(U.NAME, '') AS DVT, COALESCE(D.SLXUAT, 0) - COALESCE(D.SLNHAP, 0) AS SL, " +
                    "COALESCE(D.DONGIA, 0) AS DONGIA, COALESCE(D.THANHTIEN, 0) AS THANHTIEN, " +
                    "COALESCE(M.DNHOMMATHANGID, '') AS GROUPID, COALESCE(G.NAME, '') AS GROUPNAME " +
                    "FROM TDONHANGCHITIET D " +
                    "LEFT JOIN DMATHANG M ON M.ID = D.DMATHANGID " +
                    "LEFT JOIN DNHOMMATHANG G ON G.ID = M.DNHOMMATHANGID " +
                    "LEFT JOIN DDONVITINH U ON U.ID = D.DDONVITINHID " +
                    "WHERE D.TDONHANGID = @B AND COALESCE(D.XUATVATTU, 0) = 0 " +
                    "AND (D.COMBOPARENTID IS NULL OR TRIM(D.COMBOPARENTID) = '') " +
                    "ORDER BY D.TIMECREATED, D.ID",
                    "@B", billId);
                foreach (DataRow x in d.Rows)
                {
                    bill.Lines.Add(new EInvoiceBillLine
                    {
                        Code = DbHelper.Str(x["CODE"]) ?? "",
                        Name = DbHelper.Str(x["TENHANG"]) ?? "",
                        Unit = DbHelper.Str(x["DVT"]) ?? "",
                        Quantity = DbHelper.Dec(x["SL"]),
                        UnitPrice = DbHelper.Dec(x["DONGIA"]),
                        Amount = DbHelper.Dec(x["THANHTIEN"]),
                        GroupId = (DbHelper.Str(x["GROUPID"]) ?? "").Trim(),
                        GroupName = (DbHelper.Str(x["GROUPNAME"]) ?? "").Trim()
                    });
                }
                return bill;
            });
        }

        private static EInvoiceBillSummary MapSummary(DataRow r)
        {
            return new EInvoiceBillSummary
            {
                Id = DbHelper.Str(r["ID"]),
                BillNumber = DbHelper.Str(r["SOHD"]) ?? "",
                Ngay = r["NGAY"] is DBNull ? ServerClock.Today : Convert.ToDateTime(r["NGAY"]),
                StoreId = DbHelper.Str(r["DCUAHANGID"]) ?? "",
                TableName = DbHelper.Str(r["TABLENAME"]) ?? "",
                TongCong = DbHelper.Dec(r["TONGCONG"])
            };
        }
    }
}
