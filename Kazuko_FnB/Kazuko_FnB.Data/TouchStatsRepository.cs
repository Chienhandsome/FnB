using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Truy vấn CHỈ ĐỌC cho màn Thống kê cảm ứng (POS cảm ứng mốc 2):
    /// lọc đúng người đang đăng nhập và đúng ngày chọn; mọi tham số hóa, không ghi CSDL.
    /// </summary>
    public sealed class TouchStatsRepository
    {
        private readonly string _databasePath;

        public TouchStatsRepository(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            _databasePath = databasePath;
        }

        /// <summary>Ngày hiện tại theo máy chủ Firebird (CURRENT_TIMESTAMP).</summary>
        public DateTime GetServerDate()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                object v = DbHelper.Scalar(conn, null, "SELECT CURRENT_TIMESTAMP FROM RDB$DATABASE");
                return v == null || v is DBNull ? DbHelper.Now().Date : Convert.ToDateTime(v).Date;
            });
        }

        /// <summary>Thời điểm hiện tại theo máy chủ Firebird (dùng cho tham số Date khi in kết ca).</summary>
        public DateTime GetServerTimestamp()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                object v = DbHelper.Scalar(conn, null, "SELECT CURRENT_TIMESTAMP FROM RDB$DATABASE");
                return v == null || v is DBNull ? DbHelper.Now() : Convert.ToDateTime(v);
            });
        }

        /// <summary>Đọc đồng thời 3 tập dữ liệu (Hóa đơn, Thu chi, Mặt hàng) trong một kết nối chỉ đọc.</summary>
        public TouchStatsData LoadData(DateTime selectedDate, string userId)
        {
            DateTime day = selectedDate.Date;
            string uid = userId ?? "";

            return DbHelper.Read(_databasePath, conn => new TouchStatsData
            {
                SelectedDate = day,
                Bills = LoadBillsIn(conn, day, uid),
                CashFlows = LoadCashFlowsIn(conn, day, uid),
                Items = LoadSoldItemsIn(conn, day, uid)
            });
        }

        /// <summary>Tài khoản đang hoạt động (kể cả admin) cho ô "Tài khoản" của màn Thống kê desktop.</summary>
        public List<LookupItem> LoadUsers()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME FROM SUSER WHERE STATUS = @S ORDER BY NAME",
                    "@S", TouchStatsConstants.ActiveStatus);
                var list = new List<LookupItem>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(new LookupItem { Id = DbHelper.Str(r["ID"]), Name = DbHelper.Str(r["NAME"]) ?? "" });
                return list;
            });
        }

        /// <summary>Đọc danh sách dòng món của một hóa đơn (chỉ đọc, dùng lại cùng quy ước với màn gọi món).</summary>
        public List<ServiceOrderLine> LoadBillLines(string billId)
        {
            if (string.IsNullOrEmpty(billId))
                return new List<ServiceOrderLine>();
            return DbHelper.Read(_databasePath, conn => ServiceOrderRepository.LoadLinesIn(conn, null, billId));
        }

        /// <summary>
        /// Hóa đơn bán đã thanh toán của đúng người dùng và ngày chọn:
        /// TDONHANG LOAI = 0, STATUS = 30, DATHANHTOAN = 30, NGAY trong [day, day + 1), USERTHANHTOANID = userId.
        /// </summary>
        private static List<TouchStatsBillRow> LoadBillsIn(FbConnection conn, DateTime day, string userId)
        {
            DateTime nextDay = day.AddDays(1);
            string sql =
                "SELECT " +
                "H.ID, H.NAME, H.NGAY, H.NOTE, H.BATDAU, H.KETTHUC, H.GIOTHANHTOAN, " +
                "COALESCE(H.SOKHACH, 0) AS SOKHACH, " +
                "COALESCE(H.TIENHANG, 0) AS TIENHANG, " +
                "COALESCE(H.TIENHANGCHUAGIAM, 0) AS TIENHANGCHUAGIAM, " +
                "COALESCE(H.GIAMGIAMATHANG, 0) AS GIAMGIAMATHANG, " +
                "COALESCE(H.TIENGIAMGIA, 0) AS TIENGIAMGIA, " +
                "COALESCE(H.TILEGIAMGIA, 0) AS TILEGIAMGIA, " +
                "COALESCE(H.TIENGIAMGIATONG, 0) AS TIENGIAMGIATONG, " +
                "COALESCE(H.TIENTHUE, 0) AS TIENTHUE, " +
                "COALESCE(H.TILETHUE, 0) AS TILETHUE, " +
                "COALESCE(H.PHIDICHVU, 0) AS PHIDICHVU, " +
                "COALESCE(H.PHIVANCHUYEN, 0) AS PHIVANCHUYEN, " +
                "COALESCE(H.TONGCONG, 0) AS TONGCONG, " +
                "COALESCE(H.KHACHDUA, 0) AS KHACHDUA, " +
                "COALESCE(H.TRALAI, 0) AS TRALAI, " +
                "COALESCE(H.TIENTHANHTOAN, 0) AS TIENTHANHTOAN, " +
                "COALESCE(H.LOAITHANHTOAN, 0) AS LOAITHANHTOAN, " +
                "COALESCE(H.CONNO, 0) AS CONNO, " +
                "COALESCE(H.CONGNO, 0) AS CONGNO, " +
                "COALESCE(H.VOUCHER, 0) AS VOUCHER, " +
                "COALESCE(H.THETRATRUOC, 0) AS THETRATRUOC, " +
                "COALESCE(H.TRUTICHLUY, 0) AS TRUTICHLUY, " +
                "COALESCE(H.TIENMAT, 0) AS TIENMAT, " +
                "COALESCE(H.CHUYENKHOAN, 0) AS CHUYENKHOAN, " +
                "COALESCE(H.THE, 0) AS THE, " +
                "H.DBANID, CASE WHEN COALESCE(KV.NAME, '') = '' THEN COALESCE(B.NAME, '') ELSE KV.NAME || ' - ' || B.NAME END AS DBAN_NAME, " + // trung-ten-ban-khu-vuc §3
                "H.DKHACHHANGID, " +
                "COALESCE(K.NAME, '') AS DKHACHHANG_NAME, " +
                "COALESCE(K.MAKHACH, '') AS DKHACHHANG_MAKHACH, " +
                "COALESCE(K.DIACHI, '') AS DKHACHHANG_DIACHI, " +
                "COALESCE(K.DIENTHOAI, '') AS DKHACHHANG_DIENTHOAI " +
                "FROM TDONHANG H " +
                "LEFT OUTER JOIN DBAN B ON B.ID = H.DBANID " +
                "LEFT OUTER JOIN DKHUVUC KV ON KV.ID = B.DKHUVUCID " +
                "LEFT OUTER JOIN DKHACHHANG K ON K.ID = H.DKHACHHANGID " +
                "WHERE H.LOAI = @Loai " +
                "AND H.STATUS = @Status " +
                "AND H.DATHANHTOAN = @Paid " +
                "AND H.NGAY >= @FromDate " +
                "AND H.NGAY < @ToDateExcl " +
                "AND H.USERTHANHTOANID = @UserId " +
                "ORDER BY H.NGAY, H.NAME";

            DataTable dt = DbHelper.Table(conn, null, sql,
                "@Loai", TouchStatsConstants.SaleOrderLoai,
                "@Status", TouchStatsConstants.ActiveStatus,
                "@Paid", TouchStatsConstants.PaidFlagValue,
                "@FromDate", day,
                "@ToDateExcl", nextDay,
                "@UserId", userId);

            var list = new List<TouchStatsBillRow>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new TouchStatsBillRow
                {
                    Id = DbHelper.Str(r["ID"]) ?? "",
                    Name = DbHelper.Str(r["NAME"]) ?? "",
                    Ngay = ReadDateTime(r["NGAY"]) ?? day,
                    Note = DbHelper.Str(r["NOTE"]) ?? "",
                    BatDau = ReadDateTime(r["BATDAU"]),
                    KetThuc = ReadDateTime(r["KETTHUC"]),
                    GioThanhToan = ReadDateTime(r["GIOTHANHTOAN"]),
                    SoKhach = DbHelper.Int(r["SOKHACH"]),
                    TienHang = DbHelper.Dec(r["TIENHANG"]),
                    TienHangChuaGiam = DbHelper.Dec(r["TIENHANGCHUAGIAM"]),
                    GiamGiaMatHang = DbHelper.Dec(r["GIAMGIAMATHANG"]),
                    TienGiamGia = DbHelper.Dec(r["TIENGIAMGIA"]),
                    TileGiamGia = DbHelper.Dec(r["TILEGIAMGIA"]),
                    TienGiamGiaTong = DbHelper.Dec(r["TIENGIAMGIATONG"]),
                    TienThue = DbHelper.Dec(r["TIENTHUE"]),
                    TileThue = DbHelper.Dec(r["TILETHUE"]),
                    PhiDichVu = DbHelper.Dec(r["PHIDICHVU"]),
                    PhiVanChuyen = DbHelper.Dec(r["PHIVANCHUYEN"]),
                    TongCong = DbHelper.Dec(r["TONGCONG"]),
                    KhachDua = DbHelper.Dec(r["KHACHDUA"]),
                    TraLai = DbHelper.Dec(r["TRALAI"]),
                    TienThanhToan = DbHelper.Dec(r["TIENTHANHTOAN"]),
                    LoaiThanhToan = DbHelper.Int(r["LOAITHANHTOAN"]),
                    ConNo = DbHelper.Int(r["CONNO"]),
                    CongNo = DbHelper.Dec(r["CONGNO"]),
                    Voucher = DbHelper.Dec(r["VOUCHER"]),
                    TheTraTruoc = DbHelper.Dec(r["THETRATRUOC"]),
                    TruTichLuy = DbHelper.Dec(r["TRUTICHLUY"]),
                    TienMat = DbHelper.Dec(r["TIENMAT"]),
                    ChuyenKhoan = DbHelper.Dec(r["CHUYENKHOAN"]),
                    The = DbHelper.Dec(r["THE"]),
                    TableId = DbHelper.Str(r["DBANID"]) ?? "",
                    TableName = DbHelper.Str(r["DBAN_NAME"]) ?? "",
                    CustomerId = DbHelper.Str(r["DKHACHHANGID"]) ?? "",
                    CustomerName = DbHelper.Str(r["DKHACHHANG_NAME"]) ?? "",
                    CustomerCode = DbHelper.Str(r["DKHACHHANG_MAKHACH"]) ?? "",
                    CustomerAddress = DbHelper.Str(r["DKHACHHANG_DIACHI"]) ?? "",
                    CustomerPhone = DbHelper.Str(r["DKHACHHANG_DIENTHOAI"]) ?? ""
                });
            }
            return list;
        }

        /// <summary>
        /// Thu chi trong ngày của người dùng: TTHUCHI STATUS = 30, NGAY trong [day, day + 1), USERCREATEDID = userId.
        /// </summary>
        private static List<TouchStatsCashFlowRow> LoadCashFlowsIn(FbConnection conn, DateTime day, string userId)
        {
            DateTime nextDay = day.AddDays(1);
            string sql =
                "SELECT " +
                "T.ID, T.NAME, T.NGAY, " +
                "COALESCE(T.TENDOITUONG, '') AS TENDOITUONG, " +
                "COALESCE(T.DIENGIAI, '') AS DIENGIAI, " +
                "COALESCE(T.THU, 0) AS THU, " +
                "COALESCE(T.CHI, 0) AS CHI " +
                "FROM TTHUCHI T " +
                "WHERE T.STATUS = @Status " +
                "AND T.NGAY >= @FromDate " +
                "AND T.NGAY < @ToDateExcl " +
                "AND T.USERCREATEDID = @UserId " +
                "ORDER BY T.NGAY, T.NAME";

            DataTable dt = DbHelper.Table(conn, null, sql,
                "@Status", TouchStatsConstants.ActiveStatus,
                "@FromDate", day,
                "@ToDateExcl", nextDay,
                "@UserId", userId);

            var list = new List<TouchStatsCashFlowRow>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new TouchStatsCashFlowRow
                {
                    Id = DbHelper.Str(r["ID"]) ?? "",
                    Name = DbHelper.Str(r["NAME"]) ?? "",
                    Ngay = ReadDateTime(r["NGAY"]) ?? day,
                    ObjectName = DbHelper.Str(r["TENDOITUONG"]) ?? "",
                    Description = DbHelper.Str(r["DIENGIAI"]) ?? "",
                    Thu = DbHelper.Dec(r["THU"]),
                    Chi = DbHelper.Dec(r["CHI"])
                });
            }
            return list;
        }

        /// <summary>
        /// Mặt hàng bán trong ngày của người dùng:
        /// TDONHANGCHITIET INNER JOIN TDONHANG (cùng điều kiện hóa đơn), loại combo con và xuất vật tư như DailyActivityRepository,
        /// GROUP BY U.NAME, M.CODE, M.MASANCO, D.TILEGIAMGIA, D.DONGIA, D.TENHANG; SUM(THANHTIEN), SUM(SLXUAT).
        /// </summary>
        private static List<TouchStatsItemRow> LoadSoldItemsIn(FbConnection conn, DateTime day, string userId)
        {
            DateTime nextDay = day.AddDays(1);
            string sql =
                "SELECT " +
                "U.NAME AS DDONVITINH_NAME, " +
                "M.CODE AS DMATHANG_CODE, " +
                "M.MASANCO AS DMATHANG_MASANCO, " +
                "COALESCE(D.TILEGIAMGIA, 0) AS TILEGIAMGIA, " +
                "COALESCE(D.DONGIA, 0) AS DONGIA, " +
                "D.TENHANG, " +
                "SUM(COALESCE(D.THANHTIEN, 0)) AS THANHTIEN, " +
                "SUM(COALESCE(D.SLXUAT, 0)) AS SLXUAT " +
                "FROM TDONHANGCHITIET D " +
                "INNER JOIN TDONHANG H ON H.ID = D.TDONHANGID " +
                "LEFT OUTER JOIN DMATHANG M ON M.ID = D.DMATHANGID " +
                "LEFT OUTER JOIN DDONVITINH U ON U.ID = D.DDONVITINHID " +
                "WHERE H.LOAI = @Loai " +
                "AND H.STATUS = @Status " +
                "AND H.DATHANHTOAN = @Paid " +
                "AND H.NGAY >= @FromDate " +
                "AND H.NGAY < @ToDateExcl " +
                "AND H.USERTHANHTOANID = @UserId " +
                "AND COALESCE(D.COMBOPARENTID, '') = '' " +
                "AND COALESCE(D.XUATVATTU, 0) = 0 " +
                "GROUP BY U.NAME, M.CODE, M.MASANCO, D.TILEGIAMGIA, D.DONGIA, D.TENHANG " +
                "ORDER BY D.TENHANG, M.CODE, D.DONGIA, D.TILEGIAMGIA";

            DataTable dt = DbHelper.Table(conn, null, sql,
                "@Loai", TouchStatsConstants.SaleOrderLoai,
                "@Status", TouchStatsConstants.ActiveStatus,
                "@Paid", TouchStatsConstants.PaidFlagValue,
                "@FromDate", day,
                "@ToDateExcl", nextDay,
                "@UserId", userId);

            var list = new List<TouchStatsItemRow>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new TouchStatsItemRow
                {
                    UnitName = DbHelper.Str(r["DDONVITINH_NAME"]) ?? "",
                    ProductCode = DbHelper.Str(r["DMATHANG_CODE"]) ?? "",
                    Barcode = DbHelper.Str(r["DMATHANG_MASANCO"]) ?? "",
                    DiscountRate = DbHelper.Dec(r["TILEGIAMGIA"]),
                    UnitPrice = DbHelper.Dec(r["DONGIA"]),
                    ItemName = DbHelper.Str(r["TENHANG"]) ?? "",
                    Amount = DbHelper.Dec(r["THANHTIEN"]),
                    Quantity = DbHelper.Dec(r["SLXUAT"])
                });
            }
            return list;
        }

        private static DateTime? ReadDateTime(object v)
        {
            if (v == null || v is DBNull)
                return null;
            if (v is DateTime)
                return (DateTime)v;
            if (v is TimeSpan)
                return ServerClock.Today.Add((TimeSpan)v);
            return Convert.ToDateTime(v);
        }
    }
}
