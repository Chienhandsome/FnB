using System;
using System.Data;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Phần chèn dữ liệu chứng từ (phiếu thu chi, thẻ trả trước, đặt hàng, lưu vết, phân quyền)
    /// cho fixture selftest đợt B7 (<c>SelfTest.ReportB7.Fixture.cs</c>).
    /// </summary>
    public static partial class SelfTest
    {
        private static void SeedB7CashVouchers(string db, ReportB7Fixture fx)
        {
            InsertB7Voucher(db, fx, fx.Pt10ANumber, new DateTime(1952, 5, 10, 10, 0, 0),
                0, 100000m, 0m, fx.ReasonThu1Id, fx.StoreAId, null, 30);
            InsertB7Voucher(db, fx, fx.Pt10BNumber, new DateTime(1952, 5, 10, 15, 0, 0),
                0, 50000m, 0m, fx.ReasonThu2Id, fx.StoreBId, null, 30);
            InsertB7Voucher(db, fx, fx.Pc10ANumber, new DateTime(1952, 5, 10, 11, 0, 0),
                1, 0m, 40000m, fx.ReasonChi1Id, fx.StoreAId, null, 30);
            InsertB7Voucher(db, fx, fx.Pt25Number, new DateTime(1952, 5, 25, 15, 0, 0),
                0, 35000m, 0m, fx.ReasonThu1Id, fx.StoreAId, null, 30);
            InsertB7Voucher(db, fx, fx.PtSt0Number, new DateTime(1952, 5, 20, 10, 0, 0),
                0, 99000m, 0m, fx.ReasonThu1Id, fx.StoreAId, null, 0);
            InsertB7Voucher(db, fx, fx.PcSt0Number, new DateTime(1952, 5, 20, 11, 0, 0),
                1, 0m, 88000m, fx.ReasonChi1Id, fx.StoreAId, null, 0);
        }

        private static void SeedB7PrepaidCardAndUsage(string db, ReportB7Fixture fx, string tag, DateTime now)
        {
            BookingExec(db,
                "INSERT INTO DNHOMTHETRATRUOC (ID, NAME, PARENTID, PARENTDIR, ITEMTYPE, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, '', '', 0, 30, 'selftest', @T)",
                "@I", fx.CardGrpId, "@N", "Nhom The B7 " + tag, "@T", now);

            BookingExec(db,
                "INSERT INTO DTHETRATRUOC (ID, NAME, DNHOMTHETRATRUOCID, NGAYHETHAN, KHOA, STATUS, USERCREATEDID) " +
                "VALUES (@I, @N, @G, @E, 0, 30, 'selftest')",
                "@I", fx.Card1Id, "@N", fx.Card1Name, "@G", fx.CardGrpId, "@E", new DateTime(1955, 12, 31));
            BookingExec(db,
                "INSERT INTO DTHETRATRUOC (ID, NAME, DNHOMTHETRATRUOCID, NGAYHETHAN, KHOA, STATUS, USERCREATEDID) " +
                "VALUES (@I, @N, @G, @E, 0, 0, 'selftest')",
                "@I", fx.CardSt0Id, "@N", fx.CardSt0Name, "@G", fx.CardGrpId, "@E", new DateTime(1955, 12, 31));

            // Nạp 500.000 qua 2 phiếu thu (200k + 300k), năm 1953 tách khỏi kỳ quỹ 1952.
            InsertB7Voucher(db, fx, "B7-NAP1-" + tag, new DateTime(1953, 3, 10, 9, 0, 0),
                0, 200000m, 0m, fx.ReasonThu1Id, fx.StoreAId, fx.Card1Id, 30);
            InsertB7Voucher(db, fx, "B7-NAP2-" + tag, new DateTime(1953, 3, 10, 14, 0, 0),
                0, 300000m, 0m, fx.ReasonThu1Id, fx.StoreAId, fx.Card1Id, 30);

            // Dùng 120.000 qua 2 bill (50k + 70k) -> SOTIENCON = 380.000.
            string ord1 = DbHelper.NewId();
            string ord2 = DbHelper.NewId();
            fx.OrderIds.Add(ord1);
            fx.OrderIds.Add(ord2);
            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, NGAY, LOAI, DATHANHTOAN, TONGCONG, THETRATRUOC, DTHETRATRUOCID, DCUAHANGID, STATUS, USERCREATEDID) " +
                "VALUES (@I, @N, @D, 0, 30, 50000, 50000, @C, @S, 30, 'selftest')",
                "@I", ord1, "@N", "B7-THE-HD1-" + tag, "@D", new DateTime(1953, 3, 11, 10, 0, 0), "@C", fx.Card1Id, "@S", fx.StoreAId);
            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, NGAY, LOAI, DATHANHTOAN, TONGCONG, THETRATRUOC, DTHETRATRUOCID, DCUAHANGID, STATUS, USERCREATEDID) " +
                "VALUES (@I, @N, @D, 0, 30, 70000, 70000, @C, @S, 30, 'selftest')",
                "@I", ord2, "@N", "B7-THE-HD2-" + tag, "@D", new DateTime(1953, 3, 11, 15, 0, 0), "@C", fx.Card1Id, "@S", fx.StoreAId);
        }

        private static void SeedB7Bookings(string db, ReportB7Fixture fx)
        {
            string dh1 = InsertB7Booking(db, fx, fx.Dh10ANumber, new DateTime(1952, 5, 10, 10, 0, 0),
                fx.Cust1Id, fx.Cust1Name, 120000m, 30);
            InsertB7BookingLine(db, fx, dh1, fx.Prod1Id, fx.UnitId, 2m, 60000m, 120000m);

            string dh2 = InsertB7Booking(db, fx, fx.Dh10BNumber, new DateTime(1952, 5, 10, 15, 0, 0),
                fx.Cust2Id, fx.Cust2Name, 80000m, 30);
            InsertB7BookingLine(db, fx, dh2, fx.Prod2Id, fx.UnitMatId, 4m, 20000m, 80000m);

            string dh25 = InsertB7Booking(db, fx, fx.Dh25Number, new DateTime(1952, 5, 25, 15, 0, 0),
                fx.Cust1Id, fx.Cust1Name, 45000m, 30);
            InsertB7BookingLine(db, fx, dh25, fx.Prod1Id, fx.UnitId, 1m, 45000m, 45000m);

            string dhSt0 = InsertB7Booking(db, fx, fx.DhSt0Number, new DateTime(1952, 5, 20, 10, 0, 0),
                fx.Cust1Id, fx.Cust1Name, 77000m, 0);
            InsertB7BookingLine(db, fx, dhSt0, fx.Prod1Id, fx.UnitId, 7m, 11000m, 77000m);
        }

        private static void SeedB7ActivityLogs(string db, ReportB7Fixture fx)
        {
            fx.OrderIds.Add(fx.BillActiveId);
            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, NGAY, LOAI, DATHANHTOAN, TONGCONG, DCUAHANGID, STATUS, USERCREATEDID) " +
                "VALUES (@I, @N, @D, 0, 30, 100000, @S, 30, 'selftest')",
                "@I", fx.BillActiveId, "@N", fx.BillActiveName, "@D", new DateTime(1952, 5, 12, 10, 0, 0), "@S", fx.StoreAId);

            BookingExec(db,
                "INSERT INTO TDONHANGHUY (ID, NAME, STATUS, USERCREATEDID, NGAY, GIOHUY, NGAYHUY, TDONHANGID, BAN) " +
                "VALUES (@I, @N, 30, 'selftest', @D, @G, @G, @O, 'Ban B7 Huy')",
                "@I", fx.BillCancelRowId, "@N", fx.BillCancelName, "@D", fx.Day12,
                "@G", new DateTime(1952, 5, 12, 11, 0, 0), "@O", fx.BillCancelOrigId);

            InsertB7Log(db, fx, new DateTime(1952, 5, 12, 10, 15, 0), fx.BillActiveId, 5, "Ban B7 1", "B7-XoaMon",
                fx.LogDeleteItemName, 2m, 25000m, 50000m, 30);
            // STATUS = 0 để kiểm D2' không lọc TLUUVET!
            InsertB7Log(db, fx, new DateTime(1952, 5, 12, 11, 15, 0), fx.BillCancelOrigId, 6, "Ban B7 Huy", fx.LogReduceFuncName,
                fx.LogReduceItemName, 1m, 30000m, 30000m, 0);
            InsertB7Log(db, fx, new DateTime(1952, 5, 12, 12, 15, 0), fx.BillActiveId, 16, "Ban B7 1", "B7-TraLai",
                fx.LogReturnItemName, 1m, 15000m, 15000m, 30);
            // PHANLOAI = 1 phải bị loại khỏi cf342e23.
            InsertB7Log(db, fx, new DateTime(1952, 5, 12, 12, 30, 0), fx.BillActiveId, 1, "Ban B7 1", "B7-Khac",
                fx.LogOtherItemName, 1m, 10000m, 10000m, 30);
        }

        private static void SeedB7Permissions(string db, ReportB7Fixture fx, string tag, DateTime now)
        {
            BookingExec(db,
                "INSERT INTO SGROUPUSER (ID, NAME, NOTE, STATUS, USERCREATEDID, TIMECREATED, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE, AUTOID) " +
                "VALUES (@I, @N, '', 30, 'selftest', @T, 'ZZZ999', '', '', 0, 99999)",
                "@I", fx.PermGroupId, "@N", fx.PermGroupName, "@T", now);
            BookingExec(db,
                "INSERT INTO SUSER (ID, NAME, USERNAME, \"PASSWORD\", SGROUPUSERID, ISADMIN, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @U, '', @G, 0, 30, 'selftest', @T)",
                "@I", fx.PermUserId, "@N", "User B7 Test " + tag, "@U", "b7_user_" + tag, "@G", fx.PermGroupId, "@T", now);

            // Đọc chính UPPER(NAME) từ Firebird để tránh lệch hoa/thường tiếng Việt giữa C# và collation Firebird.
            DataTable dtMulti = DbHelper.Read(db, conn => DbHelper.Table(conn, null,
                "SELECT FIRST 2 ID, UPPER(NAME) AS UNAME FROM SFUNCTION WHERE STATUS = 30 AND COALESCE(NOTE, '') <> 'View' ORDER BY NAME"));
            DataTable dtView = DbHelper.Read(db, conn => DbHelper.Table(conn, null,
                "SELECT FIRST 1 ID, UPPER(NAME) AS UNAME FROM SFUNCTION WHERE STATUS = 30 AND NOTE = 'View' ORDER BY NAME"));
            DataTable dtRep = DbHelper.Read(db, conn => DbHelper.Table(conn, null,
                "SELECT FIRST 1 ID, UPPER(NAME) AS UNAME FROM SREPORT WHERE STATUS = 30 AND ITEMTYPE = 0 AND LOWER(ID) STARTING WITH '84e983b5'"));

            if (dtMulti.Rows.Count >= 1)
            {
                string fid = (DbHelper.Str(dtMulti.Rows[0]["ID"]) ?? "").Trim();
                fx.FuncMultiName = (DbHelper.Str(dtMulti.Rows[0]["UNAME"]) ?? "").Trim();
                InsertB7GroupRole(db, fx, fid, RoleModes.View | RoleModes.Add | RoleModes.Edit, now);
            }
            if (dtMulti.Rows.Count >= 2)
            {
                string fid = (DbHelper.Str(dtMulti.Rows[1]["ID"]) ?? "").Trim();
                fx.FuncNoBitName = (DbHelper.Str(dtMulti.Rows[1]["UNAME"]) ?? "").Trim();
                // MODE = 1: khác 0 nhưng không bật cờ Xem/Thêm/Sửa/Xóa nào -> BIKHOA = 'x'.
                InsertB7GroupRole(db, fx, fid, 1, now);
            }
            if (dtView.Rows.Count >= 1)
            {
                string fid = (DbHelper.Str(dtView.Rows[0]["ID"]) ?? "").Trim();
                fx.FuncViewOnlyName = (DbHelper.Str(dtView.Rows[0]["UNAME"]) ?? "").Trim();
                // NOTE = 'View' nhưng chỉ có Edit (không có View) -> SUA = 'x', BIKHOA = 'x'.
                InsertB7GroupRole(db, fx, fid, RoleModes.Edit, now);
            }
            if (dtRep.Rows.Count >= 1)
            {
                fx.PermReportId = (DbHelper.Str(dtRep.Rows[0]["ID"]) ?? "").Trim();
                fx.PermReportName = (DbHelper.Str(dtRep.Rows[0]["UNAME"]) ?? "").Trim();
                string rrId = DbHelper.NewId();
                fx.ReportRoleIds.Add(rrId);
                BookingExec(db,
                    "INSERT INTO SREPORTROLE (ID, STATUS, MODE, USERCREATEDID, TIMECREATED, SGROUPUSERID, SREPORTID) " +
                    "VALUES (@I, 30, 30, 'selftest', @T, @G, @R)",
                    "@I", rrId, "@T", now, "@G", fx.PermGroupId, "@R", fx.PermReportId);
            }
        }

        private static void InsertB7Voucher(
            string db, ReportB7Fixture fx, string name, DateTime ngay, int loai,
            decimal thu, decimal chi, string reasonId, string storeId, string cardId, int status)
        {
            string id = DbHelper.NewId();
            fx.VoucherIds.Add(id);
            BookingExec(db,
                "INSERT INTO TTHUCHI (ID, NAME, NOTE, NGAY, TENDOITUONG, DIACHI, LOAI, DLYDOTHUCHIID, DIENGIAI, CHUNGTUGOC, " +
                "THU, CHI, DCUAHANGID, DTHETRATRUOCID, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, '', @D, 'Doi tuong B7', '', @L, @R, @DG, '', @THU, @CHI, @CH, @CARD, @ST, 'selftest', @D)",
                "@I", id, "@N", name, "@D", ngay, "@L", loai, "@R", reasonId, "@DG", "Dien giai " + name,
                "@THU", thu, "@CHI", chi, "@CH", storeId, "@CARD", cardId, "@ST", status);
        }

        private static string InsertB7Booking(
            string db, ReportB7Fixture fx, string name, DateTime ngay,
            string custId, string custName, decimal tongCong, int status)
        {
            string id = DbHelper.NewId();
            fx.BookingIds.Add(id);
            BookingExec(db,
                "INSERT INTO TDATHANG (ID, NAME, NOTE, NGAY, DKHACHHANGID, TENKHACH, DIACHI, DIENTHOAI, EMAIL, " +
                "TIENHANG, TILETHUE, TIENTHUE, TILEGIAMGIA, TIENGIAMGIA, PHIVANCHUYEN, TONGCONG, LOAI, STATUS, USERCREATEDID) " +
                "VALUES (@I, @N, '', @D, @C, @TN, '', '', '', @TC, 0, 0, 0, 0, 0, @TC, 0, @ST, 'selftest')",
                "@I", id, "@N", name, "@D", ngay, "@C", custId, "@TN", custName, "@TC", tongCong, "@ST", status);
            return id;
        }

        private static void InsertB7BookingLine(
            string db, ReportB7Fixture fx, string bookingId, string prodId, string unitId,
            decimal qty, decimal price, decimal amount)
        {
            string id = DbHelper.NewId();
            fx.BookingLineIds.Add(id);
            BookingExec(db,
                "INSERT INTO TDATHANGCHITIET (ID, TDATHANGID, DMATHANGID, SOLUONG, DONGIA, THANHTIEN, TILEGIAMGIA, DDONVITINHID, STATUS, USERCREATEDID) " +
                "VALUES (@I, @B, @P, @SL, @DG, @TT, 0, @U, 30, 'selftest')",
                "@I", id, "@B", bookingId, "@P", prodId, "@SL", qty, "@DG", price, "@TT", amount, "@U", unitId);
        }

        private static void InsertB7Log(
            string db, ReportB7Fixture fx, DateTime time, string billId, int phanLoai, string ban,
            string chucNang, string tenHang, decimal sl, decimal dg, decimal tt, int status)
        {
            string id = DbHelper.NewId();
            fx.LogIds.Add(id);
            BookingExec(db,
                "INSERT INTO TLUUVET (ID, NGAY, GIO, SODONHANG, TAIKHOAN, THIETBI, PHANLOAI, BAN, CHUCNANG, " +
                "SOLUONG, DONGIA, THANHTIEN, TENHANG, NOTE, STATUS, USERCREATEDID) " +
                "VALUES (@I, @NG, @GIO, @SO, 'selftest', 'PC-B7', @PL, @BAN, @CN, @SL, @DG, @TT, @TH, '', @ST, 'selftest')",
                "@I", id, "@NG", time.Date, "@GIO", time, "@SO", billId, "@PL", phanLoai,
                "@BAN", ban, "@CN", chucNang, "@SL", sl, "@DG", dg, "@TT", tt, "@TH", tenHang, "@ST", status);
        }

        private static void InsertB7GroupRole(string db, ReportB7Fixture fx, string funcId, int mode, DateTime now)
        {
            string id = DbHelper.NewId();
            fx.GroupRoleIds.Add(id);
            BookingExec(db,
                "INSERT INTO SGROUPROLE (ID, STATUS, USERCREATEDID, TIMECREATED, SGROUPUSERID, SFUNCTIONID, MODE) " +
                "VALUES (@I, 30, 'selftest', @T, @G, @F, @M)",
                "@I", id, "@T", now, "@G", fx.PermGroupId, "@F", funcId, "@M", mode);
        }
    }
}
