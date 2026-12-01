using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Dữ liệu mẫu cô lập (các năm 1993–1997, không trùng B1/B2/Quỹ/TKDT) cho bộ selftest đợt B3 (B3-1 … B3-10)
    /// và hàm dọn sạch toàn bộ bản ghi đã chèn sau khi chạy.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class ReportSqlB3Fixture
        {
            public readonly DateTime MayFrom = new DateTime(1997, 5, 1);
            public readonly DateTime MayTo = new DateTime(1997, 5, 31);
            public const int MonthlyMonth = 6;
            public const int MonthlyYear = 1997;
            public const int ChartDayYear = 1995;
            public const int ChartMonthYear = 1994;

            public string StoreId;
            public string UnitLyId;
            public string CustGroupId;
            public string CustId;
            public string CustName;

            public string EmpAId;
            public string EmpAName;
            public string EmpBId;
            public string EmpBName;
            public string EmpZeroId;
            public string EmpZeroName;

            public string GrpFoodId;
            public string GrpFoodName;
            public string GrpDrinkId;
            public string GrpDrinkName;
            public string GrpServiceId;
            public string GrpServiceName;
            public string GrpOtherId;
            public string GrpOtherName;
            public string GrpZeroId;
            public string GrpZeroName;

            public string ProdFoodId;
            public string ProdFoodName;
            public string ProdDrinkId;
            public string ProdDrinkName;
            public string ProdServiceId;
            public string ProdServiceName;
            public string ProdOtherId;
            public string ProdOtherName;
            public string ProdZeroId;
            public string ProdZeroName;
            public string ProdMonthlyId;
            public string ProdMonthlyCode;
            public string ProdMonthlyName;

            public string OrderHd01Id;
            public string OrderHd02Id;
            public string OrderHdEmptyId;
            public string OrderHdZeroNvId;

            public readonly List<string> OrderIds = new List<string>();
            public readonly List<string> LineIds = new List<string>();
        }

        private static ReportSqlB3Fixture SeedReportSqlB3Fixture(string db)
        {
            string tag = DbHelper.NewId().Substring(0, 6).ToUpperInvariant();
            DateTime now = DbHelper.Now();
            var fx = new ReportSqlB3Fixture
            {
                StoreId = DbHelper.NewId(),
                UnitLyId = DbHelper.NewId(),
                CustGroupId = DbHelper.NewId(),
                CustId = DbHelper.NewId(),
                CustName = "Khách B3 " + tag,
                EmpAId = DbHelper.NewId(),
                EmpAName = "NV B3 A " + tag,
                EmpBId = DbHelper.NewId(),
                EmpBName = "NV B3 B " + tag,
                EmpZeroId = DbHelper.NewId(),
                EmpZeroName = "NV B3 ZERO " + tag,
                GrpFoodId = DbHelper.NewId(),
                GrpFoodName = "B3 Đồ ăn " + tag,
                GrpDrinkId = DbHelper.NewId(),
                GrpDrinkName = "B3 Đồ uống " + tag,
                GrpServiceId = DbHelper.NewId(),
                GrpServiceName = "B3 Dịch vụ " + tag,
                GrpOtherId = DbHelper.NewId(),
                GrpOtherName = "B3 Đồ khác " + tag,
                GrpZeroId = DbHelper.NewId(),
                GrpZeroName = "B3 Nhóm 0 " + tag,
                ProdFoodId = DbHelper.NewId(),
                ProdFoodName = "B3 Phở " + tag,
                ProdDrinkId = DbHelper.NewId(),
                ProdDrinkName = "B3 Trà " + tag,
                ProdServiceId = DbHelper.NewId(),
                ProdServiceName = "B3 Phục vụ " + tag,
                ProdOtherId = DbHelper.NewId(),
                ProdOtherName = "B3 Khác " + tag,
                ProdZeroId = DbHelper.NewId(),
                ProdZeroName = "B3 Miễn phí " + tag,
                ProdMonthlyId = DbHelper.NewId(),
                ProdMonthlyCode = "B3M_" + tag,
                ProdMonthlyName = "B3 Cà phê tháng " + tag
            };

            BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.StoreId, "@N", "CH B3 " + tag);
            BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.UnitLyId, "@N", "Ly");
            BookingExec(db, "INSERT INTO DNHOMKHACHHANG (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest', @T)",
                "@I", fx.CustGroupId, "@N", "Nhóm KH B3 " + tag, "@T", now);
            BookingExec(db, "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DNHOMKHACHHANGID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, @G, 30, 'selftest', @T)",
                "@I", fx.CustId, "@C", "KHB3_" + tag, "@N", fx.CustName, "@G", fx.CustGroupId, "@T", now);

            InsertB3Employee(db, fx.EmpAId, "NVB3A_" + tag, fx.EmpAName, now);
            InsertB3Employee(db, fx.EmpBId, "NVB3B_" + tag, fx.EmpBName, now);
            InsertB3Employee(db, fx.EmpZeroId, "NVB3Z_" + tag, fx.EmpZeroName, now);

            InsertB3Group(db, fx.GrpFoodId, fx.GrpFoodName, "0", now);
            InsertB3Group(db, fx.GrpDrinkId, fx.GrpDrinkName, "1", now);
            InsertB3Group(db, fx.GrpServiceId, fx.GrpServiceName, "2", now);
            InsertB3Group(db, fx.GrpOtherId, fx.GrpOtherName, "3", now);
            InsertB3Group(db, fx.GrpZeroId, fx.GrpZeroName, "0", now);

            InsertB3Product(db, fx.ProdFoodId, "B3F_" + tag, fx.ProdFoodName, fx.UnitLyId, fx.GrpFoodId, 50000m);
            InsertB3Product(db, fx.ProdDrinkId, "B3D_" + tag, fx.ProdDrinkName, fx.UnitLyId, fx.GrpDrinkId, 30000m);
            InsertB3Product(db, fx.ProdServiceId, "B3S_" + tag, fx.ProdServiceName, fx.UnitLyId, fx.GrpServiceId, 80000m);
            InsertB3Product(db, fx.ProdOtherId, "B3O_" + tag, fx.ProdOtherName, fx.UnitLyId, fx.GrpOtherId, 20000m);
            InsertB3Product(db, fx.ProdZeroId, "B3Z_" + tag, fx.ProdZeroName, fx.UnitLyId, fx.GrpZeroId, 0m);
            InsertB3Product(db, fx.ProdMonthlyId, fx.ProdMonthlyCode, fx.ProdMonthlyName, fx.UnitLyId, fx.GrpDrinkId, 1000m);

            // 1) Tháng 05/1997: CT-NGAY, CT-HD, LOAIDO, BD-NHOM, BD-NV.
            fx.OrderHd01Id = InsertB3Order(db, fx, "B3-HD-01", 0, 30, new DateTime(1997, 5, 10),
                new DateTime(1997, 5, 10, 10, 30, 0), fx.CustId, fx.EmpAId,
                250000m, 0m, 10000m, 0m, 5m, 10000m, 10000m, 250000m, 200000m, 50000m);
            InsertB3Line(db, fx, fx.OrderHd01Id, fx.ProdFoodId, fx.ProdFoodName, fx.UnitLyId, 3m, 1m, 50000m, 0m, 0m, 100000m, 0, "");
            InsertB3Line(db, fx, fx.OrderHd01Id, fx.ProdDrinkId, fx.ProdDrinkName, fx.UnitLyId, 5m, 0m, 30000m, 0m, 0m, 150000m, 0, "");
            InsertB3Line(db, fx, fx.OrderHd01Id, fx.ProdFoodId, "B3 XVT " + tag, fx.UnitLyId, 2m, 0m, 10000m, 0m, 0m, 20000m, 30, "");
            InsertB3Line(db, fx, fx.OrderHd01Id, fx.ProdFoodId, "B3 COMBO " + tag, fx.UnitLyId, 1m, 0m, 15000m, 0m, 0m, 15000m, 0, "B3-COMBO-PARENT");

            fx.OrderHd02Id = InsertB3Order(db, fx, "B3-HD-02", 0, 30, new DateTime(1997, 5, 12),
                new DateTime(1997, 5, 12, 15, 0, 0), null, fx.EmpBId,
                120000m, 0m, 0m, 0m, 0m, 0m, 0m, 120000m, 120000m, 0m);
            InsertB3Line(db, fx, fx.OrderHd02Id, fx.ProdServiceId, fx.ProdServiceName, fx.UnitLyId, 1m, 0m, 80000m, 0m, 0m, 80000m, 0, "");
            InsertB3Line(db, fx, fx.OrderHd02Id, fx.ProdOtherId, fx.ProdOtherName, fx.UnitLyId, 2m, 0m, 20000m, 0m, 0m, 40000m, 0, "");
            InsertB3Line(db, fx, fx.OrderHd02Id, fx.ProdZeroId, fx.ProdZeroName, fx.UnitLyId, 1m, 0m, 0m, 0m, 0m, 0m, 0, "");

            // Hóa đơn không có dòng hàng (tiền giờ) để kiểm CoTienGio bật/tắt ở CT-NGAY và cộng TOTAL ở CT-HD / BD-NV.
            fx.OrderHdEmptyId = InsertB3Order(db, fx, "B3-HD-EMPTY", 0, 30, new DateTime(1997, 5, 15),
                new DateTime(1997, 5, 15, 18, 0, 0), null, fx.EmpAId,
                0m, 60000m, 0m, 0m, 0m, 0m, 0m, 60000m, 60000m, 0m);

            // Hóa đơn tổng 0 để kiểm BD-NV bỏ dòng tổng 0.
            fx.OrderHdZeroNvId = InsertB3Order(db, fx, "B3-HD-ZERO-NV", 0, 30, new DateTime(1997, 5, 16),
                new DateTime(1997, 5, 16, 12, 0, 0), null, fx.EmpZeroId,
                0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m);

            // Hóa đơn chưa thanh toán và phiếu nhập LOAI=1 (đều phải bị loại ở kỳ 05/1997).
            string hdUnpaid = InsertB3Order(db, fx, "B3-HD-UNPAID", 0, 0, new DateTime(1997, 5, 11),
                null, fx.CustId, fx.EmpAId, 999000m, 0m, 0m, 0m, 0m, 0m, 0m, 999000m, 0m, 999000m);
            InsertB3Line(db, fx, hdUnpaid, fx.ProdFoodId, fx.ProdFoodName, fx.UnitLyId, 10m, 0m, 99900m, 0m, 0m, 999000m, 0, "");

            string pnLoai1 = InsertB3Order(db, fx, "B3-PN-LOAI1", 1, 30, new DateTime(1997, 5, 11),
                new DateTime(1997, 5, 11, 9, 0, 0), null, fx.EmpBId, 888000m, 0m, 0m, 0m, 0m, 0m, 0m, 888000m, 888000m, 0m);
            InsertB3Line(db, fx, pnLoai1, fx.ProdDrinkId, fx.ProdDrinkName, fx.UnitLyId, 10m, 0m, 88800m, 0m, 0m, 888000m, 0, "");

            // 2) Tháng 06/1997: THANG-GT & THANG-SL đúng ví dụ Quy tắc 5 (D18=100, D19=200, D20=300, D24=50, D25=70 -> tổng 720).
            SeedMonthlyDayOrder(db, fx, "B3-M18", new DateTime(1997, 6, 18), 100m, 0m, 100000m);
            SeedMonthlyDayOrder(db, fx, "B3-M19", new DateTime(1997, 6, 19), 210m, 10m, 200000m);
            SeedMonthlyDayOrder(db, fx, "B3-M20", new DateTime(1997, 6, 20), 300m, 0m, 300000m);
            SeedMonthlyDayOrder(db, fx, "B3-M24", new DateTime(1997, 6, 24), 50m, 0m, 50000m);
            SeedMonthlyDayOrder(db, fx, "B3-M25", new DateTime(1997, 6, 25), 70m, 0m, 70000m);

            // Dòng nhiễu tháng 06/1997 (XUATVATTU, combo con, bill chưa TT) đều phải bị loại.
            string mNoise = InsertB3Order(db, fx, "B3-M18-NOISE", 0, 30, new DateTime(1997, 6, 18),
                new DateTime(1997, 6, 18, 11, 0, 0), null, null, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m);
            InsertB3Line(db, fx, mNoise, fx.ProdMonthlyId, fx.ProdMonthlyName, fx.UnitLyId, 500m, 0m, 1000m, 0m, 0m, 500000m, 30, "");
            InsertB3Line(db, fx, mNoise, fx.ProdMonthlyId, fx.ProdMonthlyName, fx.UnitLyId, 400m, 0m, 1000m, 0m, 0m, 400000m, 0, "B3-COMBO");
            string mUnpaid = InsertB3Order(db, fx, "B3-M18-UNPAID", 0, 0, new DateTime(1997, 6, 18),
                null, null, null, 600000m, 0m, 0m, 0m, 0m, 0m, 0m, 600000m, 0m, 600000m);
            InsertB3Line(db, fx, mUnpaid, fx.ProdMonthlyId, fx.ProdMonthlyName, fx.UnitLyId, 600m, 0m, 1000m, 0m, 0m, 600000m, 0, "");

            // 3) Năm 1995: BD-NGAY (gồm LOAI 0, 5, 6; bỏ chưa TT và LOAI 1).
            InsertB3Order(db, fx, "B3-BDN-L0", 0, 30, new DateTime(1995, 1, 15), null, null, null, 1000000m, 0m, 0m, 0m, 0m, 0m, 0m, 1000000m, 1000000m, 0m);
            InsertB3Order(db, fx, "B3-BDN-L5", 5, 30, new DateTime(1995, 1, 15), null, null, null, 500000m, 0m, 0m, 0m, 0m, 0m, 0m, 500000m, 500000m, 0m);
            InsertB3Order(db, fx, "B3-BDN-L6", 6, 30, new DateTime(1995, 3, 31), null, null, null, 250000m, 0m, 0m, 0m, 0m, 0m, 0m, 250000m, 250000m, 0m);
            InsertB3Order(db, fx, "B3-BDN-UNP", 0, 0, new DateTime(1995, 1, 15), null, null, null, 999000m, 0m, 0m, 0m, 0m, 0m, 0m, 999000m, 0m, 999000m);
            InsertB3Order(db, fx, "B3-BDN-L1", 1, 30, new DateTime(1995, 1, 15), null, null, null, 888000m, 0m, 0m, 0m, 0m, 0m, 0m, 888000m, 888000m, 0m);

            // 4) Năm 1994 & 1993: BD-THANG (có tháng 12 của năm chọn 50.000.000 và năm trước 30.000.000 theo Quy tắc 7).
            InsertB3Order(db, fx, "B3-BDT-94-01", 0, 30, new DateTime(1994, 1, 10), null, null, null, 12000000m, 0m, 0m, 0m, 0m, 0m, 0m, 12000000m, 12000000m, 0m);
            InsertB3Order(db, fx, "B3-BDT-93-01", 0, 30, new DateTime(1993, 1, 10), null, null, null, 8000000m, 0m, 0m, 0m, 0m, 0m, 0m, 8000000m, 8000000m, 0m);
            InsertB3Order(db, fx, "B3-BDT-94-12", 0, 30, new DateTime(1994, 12, 20), null, null, null, 50000000m, 0m, 0m, 0m, 0m, 0m, 0m, 50000000m, 50000000m, 0m);
            InsertB3Order(db, fx, "B3-BDT-93-12", 0, 30, new DateTime(1993, 12, 20), null, null, null, 30000000m, 0m, 0m, 0m, 0m, 0m, 0m, 30000000m, 30000000m, 0m);
            InsertB3Order(db, fx, "B3-BDT-UNP", 0, 0, new DateTime(1994, 12, 21), null, null, null, 9999000m, 0m, 0m, 0m, 0m, 0m, 0m, 9999000m, 0m, 9999000m);
            InsertB3Order(db, fx, "B3-BDT-L5", 5, 30, new DateTime(1994, 12, 22), null, null, null, 7777000m, 0m, 0m, 0m, 0m, 0m, 0m, 7777000m, 7777000m, 0m);

            return fx;
        }

        private static void SeedMonthlyDayOrder(
            string db, ReportSqlB3Fixture fx, string name, DateTime ngay,
            decimal slXuat, decimal slNhap, decimal thanhTien)
        {
            string orderId = InsertB3Order(db, fx, name, 0, 30, ngay, ngay.AddHours(10), null, null,
                thanhTien, 0m, 0m, 0m, 0m, 0m, 0m, thanhTien, thanhTien, 0m);
            InsertB3Line(db, fx, orderId, fx.ProdMonthlyId, fx.ProdMonthlyName, fx.UnitLyId,
                slXuat, slNhap, 1000m, 0m, 0m, thanhTien, 0, "");
        }

        private static void InsertB3Employee(string db, string id, string code, string name, DateTime now)
        {
            BookingExec(db,
                "INSERT INTO DNHANVIEN (ID, CODE, NAME, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @C, @N, 30, 'selftest', @T)",
                "@I", id, "@C", code, "@N", name, "@T", now);
        }

        private static void InsertB3Group(string db, string id, string name, string loaiDoId, DateTime now)
        {
            BookingExec(db,
                "INSERT INTO DNHOMMATHANG (ID, NAME, PARENTID, DLOAIDOID, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, '', @L, 30, 'selftest', @T)",
                "@I", id, "@N", name, "@L", loaiDoId, "@T", now);
        }

        private static void InsertB3Product(
            string db, string id, string code, string name, string unitId, string groupId, decimal giaBan)
        {
            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DNHOMMATHANGID, DLOAIMATHANGID, GIABAN, STATUS, USERCREATEDID) " +
                "VALUES (@I, @C, @N, @U, @G, '0', @GB, 30, 'selftest')",
                "@I", id, "@C", code, "@N", name, "@U", unitId, "@G", groupId, "@GB", giaBan);
        }

        private static string InsertB3Order(
            string db, ReportSqlB3Fixture fx, string name, int loai, int paidFlag,
            DateTime ngay, DateTime? gioThanhToan, string custId, string empId,
            decimal tienHang, decimal tienGio, decimal phiDichVu, decimal tienThue,
            decimal tileGiamGia, decimal tienGiamGia, decimal tienGiamGiaTong,
            decimal tongCong, decimal tienThanhToan, decimal congNo)
        {
            string id = DbHelper.NewId();
            fx.OrderIds.Add(id);
            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, LOAI, DATHANHTOAN, STATUS, NGAY, GIOTHANHTOAN, TIMECREATED, " +
                "DCUAHANGID, DKHACHHANGID, DNHANVIENXUATID, TIENHANG, TIENGIO, PHIDICHVU, TIENTHUE, " +
                "TILEGIAMGIA, TIENGIAMGIA, TIENGIAMGIATONG, TONGCONG, TIENTHANHTOAN, CONGNO, TIENMAT, USERCREATEDID) " +
                "VALUES (@I, @N, @L, @P, 30, @D, @GTT, @D, @CH, @KH, @NV, @TH, @TG, @PDV, @TT, " +
                "@TLGG, @GG, @GGT, @TC, @TTT, @CN, @TTT, 'selftest')",
                "@I", id, "@N", name, "@L", loai, "@P", paidFlag, "@D", ngay.Date,
                "@GTT", gioThanhToan.HasValue ? (object)gioThanhToan.Value : null,
                "@CH", fx.StoreId, "@KH", custId, "@NV", empId,
                "@TH", tienHang, "@TG", tienGio, "@PDV", phiDichVu, "@TT", tienThue,
                "@TLGG", tileGiamGia, "@GG", tienGiamGia, "@GGT", tienGiamGiaTong,
                "@TC", tongCong, "@TTT", tienThanhToan, "@CN", congNo);
            return id;
        }

        private static void InsertB3Line(
            string db, ReportSqlB3Fixture fx, string orderId, string prodId, string tenHang, string unitId,
            decimal slXuat, decimal slNhap, decimal donGia, decimal tileGiamGia, decimal tienGiamGia,
            decimal thanhTien, int xuatVatTu, string comboParentId)
        {
            string id = DbHelper.NewId();
            fx.LineIds.Add(id);
            BookingExec(db,
                "INSERT INTO TDONHANGCHITIET (ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, " +
                "SLXUATCHUAQUYDOI, SLNHAPCHUAQUYDOI, SLXUAT, SLNHAP, DONGIA, TILEGIAMGIA, TIENGIAMGIA, THANHTIEN, " +
                "XUATVATTU, COMBOPARENTID, STATUS, USERCREATEDID) " +
                "VALUES (@I, @O, @P, @TH, @U, @SX, @SN, @SX, @SN, @DG, @CK, @GG, @TT, @XVT, @CP, 30, 'selftest')",
                "@I", id, "@O", orderId, "@P", prodId, "@TH", tenHang, "@U", unitId,
                "@SX", slXuat, "@SN", slNhap, "@DG", donGia, "@CK", tileGiamGia, "@GG", tienGiamGia,
                "@TT", thanhTien, "@XVT", xuatVatTu, "@CP", comboParentId ?? "");
        }

        private static void CleanupReportSqlB3Fixture(string db, ReportSqlB3Fixture fx)
        {
            foreach (string id in fx.LineIds)
                SafeDeleteById(db, "TDONHANGCHITIET", id);
            foreach (string id in fx.OrderIds)
                SafeDeleteById(db, "TDONHANG", id);

            SafeDeleteById(db, "DMATHANG", fx.ProdFoodId);
            SafeDeleteById(db, "DMATHANG", fx.ProdDrinkId);
            SafeDeleteById(db, "DMATHANG", fx.ProdServiceId);
            SafeDeleteById(db, "DMATHANG", fx.ProdOtherId);
            SafeDeleteById(db, "DMATHANG", fx.ProdZeroId);
            SafeDeleteById(db, "DMATHANG", fx.ProdMonthlyId);

            SafeDeleteById(db, "DNHOMMATHANG", fx.GrpFoodId);
            SafeDeleteById(db, "DNHOMMATHANG", fx.GrpDrinkId);
            SafeDeleteById(db, "DNHOMMATHANG", fx.GrpServiceId);
            SafeDeleteById(db, "DNHOMMATHANG", fx.GrpOtherId);
            SafeDeleteById(db, "DNHOMMATHANG", fx.GrpZeroId);

            SafeDeleteById(db, "DNHANVIEN", fx.EmpAId);
            SafeDeleteById(db, "DNHANVIEN", fx.EmpBId);
            SafeDeleteById(db, "DNHANVIEN", fx.EmpZeroId);

            SafeDeleteById(db, "DKHACHHANG", fx.CustId);
            SafeDeleteById(db, "DNHOMKHACHHANG", fx.CustGroupId);
            SafeDeleteById(db, "DDONVITINH", fx.UnitLyId);
            SafeDeleteById(db, "DCUAHANG", fx.StoreId);
        }
    }
}
