using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc/ghi bàn (DBAN, docs/specs/danh-muc-ban-khu-vuc.md §1.2/2.1/3.1/3.9/3.11).
    /// Bàn mới: STATUS = 30, CACHTINHGIO = theo khu vực, DONGIA/TIENMOBAN = 0.
    /// Khi SỬA chỉ ghi các cột có trên dialog + USERMODIFIEDID/TIMEMODIFIED — các cột thiết kế
    /// (POSLEFT, WIDTH…) và runtime (TRANGTHAI, TDONHANGID…) không nằm trong câu UPDATE nên giữ nguyên.
    /// Xóa là XÓA HẲN (Q3, Chiến 21/11 — bỏ thùng rác cả app, không STATUS = 0).
    /// Mọi câu SQL tham số hóa; không DDL.
    /// </summary>
    public sealed partial class RoomRepository
    {
        private const int ActiveStatus = 30;

        private readonly string _databasePath;

        public RoomRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        private const string SelectList =
            "R.ID, R.NAME, R.DKHUVUCID, R.DBANGGIAID, R.DONGIA, R.CACHTINHGIO, R.DNHOMHIENTHIID, " +
            "R.TIENMOBAN, R.DLOAIPHONGID, R.NOTE, R.IPCONGTAC, R.STATUS, " +
            "R.USERCREATEDID, R.TIMECREATED, R.USERMODIFIEDID, R.TIMEMODIFIED, " +
            "A.NAME AS AREANAME, G.NAME AS GROUPNAME, T.NAME AS TYPENAME, P.NAME AS PRICENAME, " +
            "UC.NAME AS CREATEDBY, UM.NAME AS MODIFIEDBY";

        private static string SelectFrom =>
            "FROM DBAN R " +
            "LEFT JOIN DKHUVUC A ON A.ID = R.DKHUVUCID " +
            "LEFT JOIN DNHOMHIENTHI G ON G.ID = R.DNHOMHIENTHIID " +
            "LEFT JOIN DLOAIPHONG T ON T.ID = R.DLOAIPHONGID " +
            "LEFT JOIN DBANGGIA P ON P.ID = R.DBANGGIAID " +
            "LEFT JOIN SUSER UC ON UC.ID = R.USERCREATEDID " +
            "LEFT JOIN SUSER UM ON UM.ID = R.USERMODIFIEDID ";

        /// <summary>Mọi bàn đang dùng (STATUS = 30), xếp theo tên — dữ liệu cho lưới bàn.</summary>
        public List<RoomRow> LoadRooms()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + SelectList + " " + SelectFrom + "WHERE R.STATUS = @S ORDER BY R.NAME",
                    "@S", ActiveStatus);
                var list = new List<RoomRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                return list;
            });
        }

        /// <summary>Một bàn (mọi STATUS); null nếu không có.</summary>
        public RoomRow LoadRoom(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT " + SelectList + " " + SelectFrom + "WHERE R.ID = @I", "@I", id);
                return dt.Rows.Count == 0 ? null : RowFrom(dt.Rows[0]);
            });
        }

        /// <summary>Bảng giá đang áp dụng cho bàn (DBANGGIATHEOBAN, trang "Bảng giá áp dụng" §1.2).</summary>
        public List<PriceAssignment> LoadPriceAssignments(string roomId)
        {
            if (string.IsNullOrEmpty(roomId))
                return new List<PriceAssignment>();
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT B.DBANGGIAID, P.NAME FROM DBANGGIATHEOBAN B " +
                    "LEFT JOIN DBANGGIA P ON P.ID = B.DBANGGIAID " +
                    "WHERE B.DBANID = @R AND B.STATUS = @S ORDER BY P.NAME",
                    "@R", roomId, "@S", ActiveStatus);
                var list = new List<PriceAssignment>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(new PriceAssignment
                    {
                        PriceListId = DbHelper.Str(r["DBANGGIAID"]),
                        PriceListName = DbHelper.Str(r["NAME"]) ?? ""
                    });
                return list;
            });
        }

        /// <summary>
        /// Tên bàn đã có trong cùng khu vực chưa (không phân biệt hoa/thường, cắt khoảng trắng)?
        /// trung-ten-ban-khu-vuc (Chiến chốt 14/12): khác khu vực thì được trùng.
        /// </summary>
        public bool IsNameTaken(string name, string excludeId, string areaId)
        {
            string norm = ProductText.NormalizeName(name);
            if (norm.Length == 0)
                return false;
            return DbHelper.Read(_databasePath, conn => IsNameTakenIn(conn, null, norm, excludeId, areaId));
        }

        private static bool IsNameTakenIn(FbConnection conn, FbTransaction tx, string name, string excludeId, string areaId)
        {
            DataTable dt = DbHelper.Table(conn, tx, "SELECT ID, NAME FROM DBAN WHERE STATUS = 30 AND DKHUVUCID = @A", "@A", areaId ?? "");
            foreach (DataRow r in dt.Rows)
            {
                if (string.Equals(DbHelper.Str(r["ID"]), excludeId ?? "", StringComparison.Ordinal))
                    continue;
                if (string.Equals(ProductText.NormalizeName(DbHelper.Str(r["NAME"])), name,
                    StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>Tên khu vực để ghép câu báo trùng tên bàn.</summary>
        private static string AreaNameIn(FbConnection conn, FbTransaction tx, string areaId)
        {
            object v = DbHelper.Scalar(conn, tx, "SELECT NAME FROM DKHUVUC WHERE ID = @A", "@A", areaId ?? "");
            return v == null || v is DBNull ? "" : Convert.ToString(v);
        }

        private static object[] RoomParams(RoomRow row)
        {
            return new object[]
            {
                "@ID", row.Id,
                "@NAME", row.Name,
                "@DKHUVUCID", string.IsNullOrEmpty(row.AreaId) ? null : row.AreaId,
                "@DBANGGIAID", string.IsNullOrEmpty(row.PriceListId) ? null : row.PriceListId,
                "@DONGIA", row.UnitPrice,
                "@CACHTINHGIO", row.CalcHour,
                "@DNHOMHIENTHIID", string.IsNullOrEmpty(row.DisplayGroupId) ? null : row.DisplayGroupId,
                "@TIENMOBAN", row.OpenAmount,
                "@DLOAIPHONGID", string.IsNullOrEmpty(row.RoomTypeId) ? null : row.RoomTypeId,
                "@NOTE", row.Note,
                "@IPCONGTAC", string.IsNullOrEmpty(row.SwitchIp) ? null : row.SwitchIp,
                "@STATUS", row.Status,
                "@USERCREATEDID", row.CreatedById,
                "@TIMECREATED", row.CreatedAt,
                "@USERMODIFIEDID", row.ModifiedById,
                "@TIMEMODIFIED", row.ModifiedAt
            };
        }

        /// <summary>
        /// Các tham chiếu đang chặn xóa bàn (Q4, mặc định tạm):
        /// đơn chưa thanh toán (TDONHANG.DATHANHTOAN = 0) trỏ tới bàn, hoặc bàn đang có TDONHANGID
        /// (đơn đang mở — trigger TDONHANG_TRIGGER giữ cột này đồng bộ với đơn chưa thanh toán).
        /// Trả đủ các mục (kể cả 0). Đơn đã thanh toán không chặn.
        /// </summary>
        public List<ReferenceBlock> CheckRoomReferences(string id)
        {
            return DbHelper.Read(_databasePath, conn => CheckRoomReferencesIn(conn, null, id));
        }

        private static List<ReferenceBlock> CheckRoomReferencesIn(FbConnection conn, FbTransaction tx, string id)
        {
            var blocks = new List<ReferenceBlock>();
            int unpaid = DbHelper.Int(DbHelper.Scalar(conn, tx,
                "SELECT COUNT(*) FROM TDONHANG WHERE DBANID = @R AND COALESCE(DATHANHTOAN, 0) = 0",
                "@R", id));
            blocks.Add(new ReferenceBlock { TableName = "TDONHANG", ColumnName = "DBANID", Count = unpaid });
            // B3: đơn đặt (TDATHANG) trỏ tới bàn mà chưa chuyển thành hóa đơn -> xóa bàn sẽ làm đơn mồ côi.
            int booked = DbHelper.Int(DbHelper.Scalar(conn, tx,
                "SELECT COUNT(*) FROM TDATHANG D WHERE D.DBANID = @R AND D.STATUS = 30 " +
                "AND NOT EXISTS (SELECT 1 FROM TDONHANG H WHERE H.TDATHANGID = D.ID)",
                "@R", id));
            blocks.Add(new ReferenceBlock { TableName = "TDATHANG", ColumnName = "DBANID", Count = booked });
            object current = DbHelper.Scalar(conn, tx,
                "SELECT TDONHANGID FROM DBAN WHERE ID = @R", "@R", id);
            string currentId = DbHelper.Str(current);
            blocks.Add(new ReferenceBlock
            {
                TableName = "DBAN",
                ColumnName = "TDONHANGID",
                Count = string.IsNullOrEmpty(currentId) ? 0 : 1
            });
            return blocks;
        }

        // ------------------------------------------------------------------ Mapping

        private static RoomRow RowFrom(DataRow r)
        {
            return new RoomRow
            {
                Id = DbHelper.Str(r["ID"]),
                Name = DbHelper.Str(r["NAME"]) ?? "",
                AreaId = DbHelper.Str(r["DKHUVUCID"]),
                PriceListId = DbHelper.Str(r["DBANGGIAID"]),
                UnitPrice = DbHelper.Dec(r["DONGIA"]),
                CalcHour = DbHelper.Int(r["CACHTINHGIO"]),
                DisplayGroupId = DbHelper.Str(r["DNHOMHIENTHIID"]),
                OpenAmount = DbHelper.Dec(r["TIENMOBAN"]),
                RoomTypeId = DbHelper.Str(r["DLOAIPHONGID"]),
                Note = DbHelper.Str(r["NOTE"]),
                SwitchIp = DbHelper.Str(r["IPCONGTAC"]),
                Status = DbHelper.Int(r["STATUS"]),
                CreatedById = DbHelper.Str(r["USERCREATEDID"]),
                CreatedAt = DateN(r["TIMECREATED"]),
                ModifiedById = DbHelper.Str(r["USERMODIFIEDID"]),
                ModifiedAt = DateN(r["TIMEMODIFIED"]),
                AreaName = DbHelper.Str(r["AREANAME"]) ?? "",
                DisplayGroupName = DbHelper.Str(r["GROUPNAME"]) ?? "",
                RoomTypeName = DbHelper.Str(r["TYPENAME"]) ?? "",
                PriceListName = DbHelper.Str(r["PRICENAME"]) ?? "",
                CreatedByName = DbHelper.Str(r["CREATEDBY"]),
                ModifiedByName = DbHelper.Str(r["MODIFIEDBY"])
            };
        }

        private static DateTime? DateN(object v)
        {
            return v == null || v is DBNull ? (DateTime?)null : Convert.ToDateTime(v);
        }
    }
}
