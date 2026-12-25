using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Truy vấn đọc khu vực "Tại quầy" và danh sách "Đơn đang chờ" của bản Kivaro Trà Sữa
    /// (docs/specs/kivaro-tra-sua/nghiep-vu.md §7). Mọi SQL tham số hóa, không DDL.
    /// </summary>
    public sealed partial class ServiceOrderRepository
    {
        /// <summary>Kiểm tra khu vực "Tại quầy" (ID = MilkTeaConstants.CounterAreaId, STATUS = 30) có tồn tại không.</summary>
        public bool CounterAreaExists()
        {
            return DbHelper.Read(_databasePath, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM DKHUVUC WHERE ID = @A AND STATUS = @S",
                    "@A", MilkTeaConstants.CounterAreaId,
                    "@S", ActiveStatus)) > 0);
        }

        /// <summary>Mức giá mặc định của khu vực Tại quầy (DKHUVUC.DGIAMATHANGID), mặc định "1".</summary>
        public string LoadCounterAreaPriceLevelId()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                string level = DbHelper.Str(DbHelper.Scalar(conn, null,
                    "SELECT DGIAMATHANGID FROM DKHUVUC WHERE ID = @A AND STATUS = @S",
                    "@A", MilkTeaConstants.CounterAreaId,
                    "@S", ActiveStatus));
                return string.IsNullOrWhiteSpace(level) ? "1" : level.Trim();
            });
        }

        /// <summary>
        /// Danh sách đơn chưa thanh toán tại khu vực Tại quầy, mới nhất trước:
        /// bill id, bàn id, số hóa đơn, giờ mở, tổng số ly (không tính dòng con topping / xuất vật tư / KM), tổng tiền.
        /// </summary>
        public List<CounterOpenOrder> LoadCounterOpenOrders()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT H.ID AS BILLID, H.DBANID AS TABLEID, B.NAME AS TABLENAME, " +
                    "H.NAME AS BILLNAME, H.BATDAU, COALESCE(H.TONGCONG, 0) AS TONGCONG, " +
                    "COALESCE((" +
                    "SELECT SUM(COALESCE(D.SLXUATCHUAQUYDOI, COALESCE(D.SLXUAT, 0)) - COALESCE(D.SLNHAPCHUAQUYDOI, COALESCE(D.SLNHAP, 0))) " +
                    "FROM TDONHANGCHITIET D " +
                    "WHERE D.TDONHANGID = H.ID " +
                    "AND COALESCE(D.XUATVATTU, 0) = 0 " +
                    "AND COALESCE(D.COMBOPARENTID, '') = '' " +
                    "AND COALESCE(D.DMATHANGID, '') <> 'KM'" +
                    "), 0) AS CUPCOUNT " +
                    "FROM DBAN B " +
                    "INNER JOIN DKHUVUC A ON A.ID = B.DKHUVUCID AND A.STATUS = @S " +
                    "INNER JOIN TDONHANG H ON H.ID = B.TDONHANGID " +
                    "WHERE B.STATUS = @S " +
                    "AND B.DKHUVUCID = @AreaId " +
                    "AND COALESCE(H.DATHANHTOAN, 0) = 0 " +
                    "AND COALESCE(H.STATUS, 0) = @S " +
                    "ORDER BY H.BATDAU DESC, H.TIMECREATED DESC, H.SOHD DESC",
                    "@S", ActiveStatus,
                    "@AreaId", MilkTeaConstants.CounterAreaId);

                var list = new List<CounterOpenOrder>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new CounterOpenOrder
                    {
                        BillId = DbHelper.Str(r["BILLID"]) ?? "",
                        TableId = DbHelper.Str(r["TABLEID"]) ?? "",
                        TableName = DbHelper.Str(r["TABLENAME"]) ?? "",
                        BillName = DbHelper.Str(r["BILLNAME"]) ?? "",
                        OpenedAt = ReadDateTime(r["BATDAU"]) ?? ServerClock.Now,
                        CupCount = DbHelper.Dec(r["CUPCOUNT"]),
                        TotalAmount = DbHelper.Dec(r["TONGCONG"])
                    });
                }
                return list;
            });
        }
    }
}
