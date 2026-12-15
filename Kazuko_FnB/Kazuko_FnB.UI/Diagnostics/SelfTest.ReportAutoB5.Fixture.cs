using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Dữ liệu mẫu cô lập (năm 1972, không trùng B1–B4/Quỹ/Nhúng) cho bộ selftest báo cáo tự sinh đợt B5
    /// (B5-1 … B5-10) và hàm dọn sạch toàn bộ bản ghi đã chèn.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class ReportAutoB5Fixture
        {
            public readonly DateTime PeriodFrom = new DateTime(1972, 11, 1);
            public readonly DateTime PeriodTo = new DateTime(1972, 11, 30);
            public readonly DateTime Day10 = new DateTime(1972, 11, 10);
            public readonly DateTime Day18 = new DateTime(1972, 11, 18);
            public readonly DateTime Day20 = new DateTime(1972, 11, 20);
            public readonly DateTime Day25 = new DateTime(1972, 11, 25);

            public string StoreAId;
            public string StoreBId;
            public string WhAId;
            public string WhBId;

            public string Area1Id;
            public string Area2Id;
            public string DispGrp1Id;
            public string DispGrp2Id;
            public string Table1Id;
            public string Table2Id;

            public string CustGrp1Id;
            public string CustGrp2Id;
            public string Emp1Id;
            public string Emp1Name;
            public string Emp2Id;
            public string Emp2Name;
            public string Cust1Id;
            public string Cust2Id;
            public string CustEmp1Id;
            public string CustEmp2Id;
            public string Cashier1Id;
            public string Cashier2Id;

            public string UnitId;
            public string ProdGrp1Id;
            public string ProdGrp2Id;
            public string Prod1Id;
            public string Prod1Name;
            public string Prod2Id;
            public string Prod2Name;

            public string OrderHd001Id;
            public string OrderHd004Id;
            public string OrderHd005Status0Id;
            public string OrderUnpaidNullId;
            public string OrderUnpaidZeroId;
            /// <summary>Tổng be2fae41 đo trước khi gieo dữ liệu thử: phần chưa thanh toán có sẵn trong DB nguồn.</summary>
            public decimal UnpaidBaseline;
            public string OrderEndDay15hId;

            public readonly List<string> OrderIds = new List<string>();
            public readonly List<string> LineIds = new List<string>();
        }

        private static ReportAutoB5Fixture SeedReportAutoB5Fixture(string db)
        {
            string tag = DbHelper.NewId().Substring(0, 6).ToUpperInvariant();
            DateTime now = DbHelper.Now();

            var fx = new ReportAutoB5Fixture
            {
                StoreAId = DbHelper.NewId(),
                StoreBId = DbHelper.NewId(),
                WhAId = DbHelper.NewId(),
                WhBId = DbHelper.NewId(),
                Area1Id = DbHelper.NewId(),
                Area2Id = DbHelper.NewId(),
                DispGrp1Id = DbHelper.NewId(),
                DispGrp2Id = DbHelper.NewId(),
                Table1Id = DbHelper.NewId(),
                Table2Id = DbHelper.NewId(),
                CustGrp1Id = DbHelper.NewId(),
                CustGrp2Id = DbHelper.NewId(),
                Emp1Id = DbHelper.NewId(),
                Emp1Name = "NV B5 Mot " + tag,
                Emp2Id = DbHelper.NewId(),
                Emp2Name = "NV B5 Hai " + tag,
                Cust1Id = DbHelper.NewId(),
                Cust2Id = DbHelper.NewId(),
                CustEmp1Id = DbHelper.NewId(),
                CustEmp2Id = DbHelper.NewId(),
                Cashier1Id = DbHelper.NewId(),
                Cashier2Id = DbHelper.NewId(),
                UnitId = DbHelper.NewId(),
                ProdGrp1Id = DbHelper.NewId(),
                ProdGrp2Id = DbHelper.NewId(),
                Prod1Id = DbHelper.NewId(),
                Prod1Name = "B5 Tra O Long " + tag,
                Prod2Id = DbHelper.NewId(),
                Prod2Name = "B5 Banh Kem " + tag
            };

            BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.StoreAId, "@N", "CH B5 A " + tag);
            BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.StoreBId, "@N", "CH B5 B " + tag);

            BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @S, 30, 'selftest', @T)",
                "@I", fx.WhAId, "@N", "Kho B5 A " + tag, "@S", fx.StoreAId, "@T", now);
            BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @S, 30, 'selftest', @T)",
                "@I", fx.WhBId, "@N", "Kho B5 B " + tag, "@S", fx.StoreBId, "@T", now);

            BookingExec(db, "INSERT INTO DKHUVUC (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest', @T)",
                "@I", fx.Area1Id, "@N", "KV B5 1 " + tag, "@T", now);
            BookingExec(db, "INSERT INTO DKHUVUC (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest', @T)",
                "@I", fx.Area2Id, "@N", "KV B5 2 " + tag, "@T", now);

            BookingExec(db, "INSERT INTO DNHOMHIENTHI (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.DispGrp1Id, "@N", "NHT B5 1 " + tag);
            BookingExec(db, "INSERT INTO DNHOMHIENTHI (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.DispGrp2Id, "@N", "NHT B5 2 " + tag);

            BookingExec(db, "INSERT INTO DBAN (ID, NAME, DKHUVUCID, DNHOMHIENTHIID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @A, @G, 30, 'selftest', @T)",
                "@I", fx.Table1Id, "@N", "Ban B5 1 " + tag, "@A", fx.Area1Id, "@G", fx.DispGrp1Id, "@T", now);
            BookingExec(db, "INSERT INTO DBAN (ID, NAME, DKHUVUCID, DNHOMHIENTHIID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @A, @G, 30, 'selftest', @T)",
                "@I", fx.Table2Id, "@N", "Ban B5 2 " + tag, "@A", fx.Area2Id, "@G", fx.DispGrp2Id, "@T", now);

            BookingExec(db, "INSERT INTO DNHOMKHACHHANG (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest', @T)",
                "@I", fx.CustGrp1Id, "@N", "NKH B5 1 " + tag, "@T", now);
            BookingExec(db, "INSERT INTO DNHOMKHACHHANG (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest', @T)",
                "@I", fx.CustGrp2Id, "@N", "NKH B5 2 " + tag, "@T", now);

            BookingExec(db, "INSERT INTO DNHANVIEN (ID, CODE, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, 30, 'selftest', @T)",
                "@I", fx.Emp1Id, "@C", "NVB51_" + tag, "@N", fx.Emp1Name, "@T", now);
            BookingExec(db, "INSERT INTO DNHANVIEN (ID, CODE, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, 30, 'selftest', @T)",
                "@I", fx.Emp2Id, "@C", "NVB52_" + tag, "@N", fx.Emp2Name, "@T", now);

            // Cust1 thuộc CustGrp1 nhưng NV phụ trách là Emp2 (khác Emp1 xuất bill) để kiểm lọc DKHACHHANG.DNHANVIENID!
            BookingExec(db, "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DNHOMKHACHHANGID, DNHANVIENID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, @G, @E, 30, 'selftest', @T)",
                "@I", fx.Cust1Id, "@C", "KHB51_" + tag, "@N", "Khach B5 1 " + tag, "@G", fx.CustGrp1Id, "@E", fx.Emp2Id, "@T", now);
            BookingExec(db, "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DNHOMKHACHHANGID, DNHANVIENID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, @G, @E, 30, 'selftest', @T)",
                "@I", fx.Cust2Id, "@C", "KHB52_" + tag, "@N", "Khach B5 2 " + tag, "@G", fx.CustGrp2Id, "@E", fx.Emp1Id, "@T", now);
            BookingExec(db, "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DNHOMKHACHHANGID, DNHANVIENID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, @G, @E, 30, 'selftest', @T)",
                "@I", fx.CustEmp1Id, "@C", "KHB5E1_" + tag, "@N", "Khach B5 E1 " + tag, "@G", fx.CustGrp1Id, "@E", fx.Emp1Id, "@T", now);
            BookingExec(db, "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DNHOMKHACHHANGID, DNHANVIENID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, @G, @E, 30, 'selftest', @T)",
                "@I", fx.CustEmp2Id, "@C", "KHB5E2_" + tag, "@N", "Khach B5 E2 " + tag, "@G", fx.CustGrp2Id, "@E", fx.Emp2Id, "@T", now);

            BookingExec(db, "INSERT INTO SUSER (ID, NAME, USERNAME, ISADMIN, STATUS, USERCREATEDID) VALUES (@I, @N, @U, 0, 30, 'selftest')",
                "@I", fx.Cashier1Id, "@N", "Thu ngan B5 1 " + tag, "@U", "b5_tn1_" + tag);
            BookingExec(db, "INSERT INTO SUSER (ID, NAME, USERNAME, ISADMIN, STATUS, USERCREATEDID) VALUES (@I, @N, @U, 0, 30, 'selftest')",
                "@I", fx.Cashier2Id, "@N", "Thu ngan B5 2 " + tag, "@U", "b5_tn2_" + tag);

            BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.UnitId, "@N", "Ly B5");
            BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, PARENTID, DLOAIDOID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, '', '0', 30, 'selftest', @T)",
                "@I", fx.ProdGrp1Id, "@N", "NMH B5 1 " + tag, "@T", now);
            BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, PARENTID, DLOAIDOID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, '', '1', 30, 'selftest', @T)",
                "@I", fx.ProdGrp2Id, "@N", "NMH B5 2 " + tag, "@T", now);

            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DNHOMMATHANGID, DLOAIMATHANGID, GIABAN, HOAHONG, STATUS, USERCREATEDID) " +
                "VALUES (@I, @C, @N, @U, @G, '0', 50000, 5000, 30, 'selftest')",
                "@I", fx.Prod1Id, "@C", "MHB51_" + tag, "@N", fx.Prod1Name, "@U", fx.UnitId, "@G", fx.ProdGrp1Id);
            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DNHOMMATHANGID, DLOAIMATHANGID, GIABAN, HOAHONG, STATUS, USERCREATEDID) " +
                "VALUES (@I, @C, @N, @U, @G, '0', 20000, 2000, 30, 'selftest')",
                "@I", fx.Prod2Id, "@C", "MHB52_" + tag, "@N", fx.Prod2Name, "@U", fx.UnitId, "@G", fx.ProdGrp2Id);

            // HD001: 10/11/1972 10:00, đã thanh toán, STATUS = 30, TONGCONG = 100.000 (Kho A / CH A, NV1, TN1, KH1 [NV phu trach Emp2], Ban 1).
            fx.OrderHd001Id = InsertB5Order(db, fx, "B5-HD001", new DateTime(1972, 11, 10, 10, 0, 0),
                0, 30, 30, 100000m, 110000m, 5000m, 5000m, 0m, 0m, 0m,
                fx.StoreAId, fx.WhAId, fx.Emp1Id, fx.Cashier1Id, fx.Cust1Id, fx.Table1Id);
            InsertB5Line(db, fx, fx.OrderHd001Id, fx.Prod1Id, fx.Prod1Name, fx.WhAId, 2m, 0m, 50000m, 0m, 100000m, 0, "");
            InsertB5Line(db, fx, fx.OrderHd001Id, fx.Prod1Id, "B5 XVT " + tag, fx.WhAId, 3m, 0m, 10000m, 0m, 30000m, 30, "");
            InsertB5Line(db, fx, fx.OrderHd001Id, fx.Prod1Id, "B5 COMBO " + tag, fx.WhAId, 4m, 0m, 10000m, 0m, 40000m, 0, "B5-COMBO-PARENT");
            InsertB5Line(db, fx, fx.OrderHd001Id, "KM", "B5 Qua KM " + tag, fx.WhAId, 1m, 0m, 0m, 0m, 0m, 0, "");
            InsertB5Line(db, fx, fx.OrderHd001Id, fx.Prod2Id, "B5 Giam 100 " + tag, fx.WhAId, 1m, 0m, 20000m, 100m, 0m, 0, "");

            // HD004: 10/11/1972 15:00, đã thanh toán, STATUS = 30, TONGCONG = 50.000 (Kho B / CH B, NV2, TN2, KH2, Ban 2).
            // SL xuất 3, SL nhập 1 -> hoa hồng = 5000 * (3 - 1) = 10.000.
            fx.OrderHd004Id = InsertB5Order(db, fx, "B5-HD004", new DateTime(1972, 11, 10, 15, 0, 0),
                0, 30, 30, 50000m, 50000m, 0m, 0m, 0m, 0m, 0m,
                fx.StoreBId, fx.WhBId, fx.Emp2Id, fx.Cashier2Id, fx.Cust2Id, fx.Table2Id);
            InsertB5Line(db, fx, fx.OrderHd004Id, fx.Prod1Id, fx.Prod1Name, fx.WhBId, 3m, 1m, 25000m, 0m, 50000m, 0, "");

            // HD005: 20/11/1972 16:00, STATUS = 0, TONGCONG = 7.000 -> D2 loại khỏi cả 24 báo cáo!
            fx.OrderHd005Status0Id = InsertB5Order(db, fx, "B5-HD005-ST0", new DateTime(1972, 11, 20, 16, 0, 0),
                0, 30, 0, 7000m, 7000m, 0m, 0m, 0m, 0m, 0m,
                fx.StoreAId, fx.WhAId, fx.Emp1Id, fx.Cashier1Id, fx.Cust1Id, fx.Table1Id);
            InsertB5Line(db, fx, fx.OrderHd005Status0Id, fx.Prod1Id, fx.Prod1Name, fx.WhAId, 1m, 0m, 7000m, 0m, 7000m, 0, "");

            // Hóa đơn chưa TT nhưng STATUS = 0 -> be2fae41 cũng phải loại theo D2.
            string unpaidSt0 = InsertB5Order(db, fx, "B5-UNP-ST0", new DateTime(1972, 11, 20, 17, 0, 0),
                0, 0, 0, 7000m, 7000m, 0m, 0m, 0m, 0m, 0m,
                fx.StoreAId, fx.WhAId, fx.Emp1Id, fx.Cashier1Id, fx.Cust1Id, fx.Table1Id);
            InsertB5Line(db, fx, unpaidSt0, fx.Prod1Id, fx.Prod1Name, fx.WhAId, 1m, 0m, 7000m, 0m, 7000m, 0, "");

            // Ngày 18/11/1972: 2 hóa đơn thuần để kiểm aa5ccc8d (cả NV xuất và NV phụ trách khách trùng nhau):
            // Emp2: Prod1 (HOAHONG 5000) * (3 - 1) = 10.000; Emp1: Prod2 (HOAHONG 2000) * (4 - 1) = 6.000.
            string hh2 = InsertB5Order(db, fx, "B5-HH-E2", new DateTime(1972, 11, 18, 10, 0, 0),
                0, 30, 30, 50000m, 50000m, 0m, 0m, 0m, 0m, 0m,
                fx.StoreBId, fx.WhBId, fx.Emp2Id, fx.Cashier2Id, fx.CustEmp2Id, fx.Table2Id);
            InsertB5Line(db, fx, hh2, fx.Prod1Id, fx.Prod1Name, fx.WhBId, 3m, 1m, 25000m, 0m, 50000m, 0, "");
            string hh1 = InsertB5Order(db, fx, "B5-HH-E1", new DateTime(1972, 11, 18, 11, 0, 0),
                0, 30, 30, 60000m, 60000m, 0m, 0m, 0m, 0m, 0m,
                fx.StoreAId, fx.WhAId, fx.Emp1Id, fx.Cashier1Id, fx.CustEmp1Id, fx.Table1Id);
            InsertB5Line(db, fx, hh1, fx.Prod2Id, fx.Prod2Name, fx.WhAId, 4m, 1m, 20000m, 0m, 60000m, 0, "");

            // Chưa thanh toán (DATHANHTOAN NULL và DATHANHTOAN = 0) cho be2fae41.
            fx.OrderUnpaidNullId = InsertB5Order(db, fx, "B5-UNP-NULL", new DateTime(1972, 11, 15, 11, 0, 0),
                0, null, 30, 80000m, 80000m, 0m, 0m, 0m, 0m, 0m,
                fx.StoreAId, fx.WhAId, fx.Emp1Id, fx.Cashier1Id, fx.Cust1Id, fx.Table1Id);
            InsertB5Line(db, fx, fx.OrderUnpaidNullId, fx.Prod2Id, fx.Prod2Name, fx.WhAId, 4m, 0m, 20000m, 0m, 80000m, 0, "");

            fx.OrderUnpaidZeroId = InsertB5Order(db, fx, "B5-UNP-ZERO", new DateTime(1972, 11, 15, 14, 0, 0),
                0, 0, 30, 35000m, 35000m, 0m, 0m, 0m, 0m, 0m,
                fx.StoreBId, fx.WhBId, fx.Emp2Id, fx.Cashier2Id, fx.Cust2Id, fx.Table2Id);
            InsertB5Line(db, fx, fx.OrderUnpaidZeroId, fx.Prod2Id, fx.Prod2Name, fx.WhBId, 1m, 0m, 35000m, 0m, 35000m, 0, "");

            // Hóa đơn 15:00 ngày 25/11/1972 để kiểm D3 (lọc đến ngày 25/11 có hóa đơn 15:00).
            fx.OrderEndDay15hId = InsertB5Order(db, fx, "B5-HD-25-15H", new DateTime(1972, 11, 25, 15, 0, 0),
                0, 30, 30, 40000m, 40000m, 0m, 0m, 0m, 0m, 0m,
                fx.StoreAId, fx.WhAId, fx.Emp1Id, fx.Cashier1Id, fx.Cust1Id, fx.Table1Id);
            InsertB5Line(db, fx, fx.OrderEndDay15hId, fx.Prod2Id, fx.Prod2Name, fx.WhAId, 2m, 0m, 20000m, 0m, 40000m, 0, "");

            return fx;
        }

        private static string InsertB5Order(
            string db, ReportAutoB5Fixture fx, string name, DateTime ngay, int loai, int? daThanhToan, int status,
            decimal tongCong, decimal tienHangChuaGiam, decimal tienGiamGiaTong, decimal giamGiaMatHang,
            decimal tienGio, decimal phiDichVu, decimal tienThue,
            string storeId, string whId, string empId, string cashierId, string custId, string tableId)
        {
            string id = DbHelper.NewId();
            fx.OrderIds.Add(id);
            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, NGAY, GIOTHANHTOAN, LOAI, DATHANHTOAN, STATUS, " +
                "TONGCONG, TIENHANG, TIENHANGCHUAGIAM, TIENGIAMGIA, TIENGIAMGIATONG, GIAMGIAMATHANG, " +
                "TIENGIO, PHIDICHVU, TIENTHUE, CONGNO, DCUAHANGID, DKHOXUATID, DNHANVIENXUATID, " +
                "USERTHANHTOANID, DKHACHHANGID, DBANID, USERCREATEDID) " +
                "VALUES (@I, @N, @NG, @NG, @L, @P, @S, @TC, @TH, @THCG, @GG, @GGT, @GGMH, @TG, @PDV, @TT, 0, " +
                "@CH, @WH, @NV, @TN, @KH, @BAN, 'selftest')",
                "@I", id, "@N", name, "@NG", ngay, "@L", loai,
                "@P", daThanhToan.HasValue ? (object)daThanhToan.Value : null,
                "@S", status,
                "@TC", tongCong, "@TH", tongCong, "@THCG", tienHangChuaGiam,
                "@GG", tienGiamGiaTong, "@GGT", tienGiamGiaTong, "@GGMH", giamGiaMatHang,
                "@TG", tienGio, "@PDV", phiDichVu, "@TT", tienThue,
                "@CH", storeId, "@WH", whId, "@NV", empId, "@TN", cashierId, "@KH", custId, "@BAN", tableId);
            return id;
        }

        private static void InsertB5Line(
            string db, ReportAutoB5Fixture fx, string orderId, string prodId, string tenHang, string whId,
            decimal slXuat, decimal slNhap, decimal donGia, decimal tileGiamGia, decimal thanhTien,
            int xuatVatTu, string comboParentId)
        {
            string id = DbHelper.NewId();
            fx.LineIds.Add(id);
            BookingExec(db,
                "INSERT INTO TDONHANGCHITIET (ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, DKHOHANGID, " +
                "SLXUAT, SLNHAP, SLXUATCHUAQUYDOI, SLNHAPCHUAQUYDOI, DONGIA, TILEGIAMGIA, TIENGIAMGIA, THANHTIEN, " +
                "XUATVATTU, COMBOPARENTID, STATUS, USERCREATEDID) " +
                "VALUES (@I, @O, @P, @TH, @U, @W, @SX, @SN, @SX, @SN, @DG, @CK, 0, @TT, @XVT, @CP, 30, 'selftest')",
                "@I", id, "@O", orderId, "@P", prodId, "@TH", tenHang, "@U", fx.UnitId, "@W", whId,
                "@SX", slXuat, "@SN", slNhap, "@DG", donGia, "@CK", tileGiamGia, "@TT", thanhTien,
                "@XVT", xuatVatTu, "@CP", comboParentId ?? "");
        }

        private static void CleanupReportAutoB5Fixture(string db, ReportAutoB5Fixture fx)
        {
            foreach (string id in fx.LineIds)
                SafeDeleteById(db, "TDONHANGCHITIET", id);
            foreach (string id in fx.OrderIds)
                SafeDeleteById(db, "TDONHANG", id);

            SafeDeleteById(db, "DMATHANG", fx.Prod1Id);
            SafeDeleteById(db, "DMATHANG", fx.Prod2Id);
            SafeDeleteById(db, "DNHOMMATHANG", fx.ProdGrp1Id);
            SafeDeleteById(db, "DNHOMMATHANG", fx.ProdGrp2Id);
            SafeDeleteById(db, "DDONVITINH", fx.UnitId);

            SafeDeleteById(db, "SUSER", fx.Cashier1Id);
            SafeDeleteById(db, "SUSER", fx.Cashier2Id);
            SafeDeleteById(db, "DKHACHHANG", fx.Cust1Id);
            SafeDeleteById(db, "DKHACHHANG", fx.Cust2Id);
            SafeDeleteById(db, "DKHACHHANG", fx.CustEmp1Id);
            SafeDeleteById(db, "DKHACHHANG", fx.CustEmp2Id);
            SafeDeleteById(db, "DNHANVIEN", fx.Emp1Id);
            SafeDeleteById(db, "DNHANVIEN", fx.Emp2Id);
            SafeDeleteById(db, "DNHOMKHACHHANG", fx.CustGrp1Id);
            SafeDeleteById(db, "DNHOMKHACHHANG", fx.CustGrp2Id);

            SafeDeleteById(db, "DBAN", fx.Table1Id);
            SafeDeleteById(db, "DBAN", fx.Table2Id);
            SafeDeleteById(db, "DNHOMHIENTHI", fx.DispGrp1Id);
            SafeDeleteById(db, "DNHOMHIENTHI", fx.DispGrp2Id);
            SafeDeleteById(db, "DKHUVUC", fx.Area1Id);
            SafeDeleteById(db, "DKHUVUC", fx.Area2Id);

            SafeDeleteById(db, "DKHOHANG", fx.WhAId);
            SafeDeleteById(db, "DKHOHANG", fx.WhBId);
            SafeDeleteById(db, "DCUAHANG", fx.StoreAId);
            SafeDeleteById(db, "DCUAHANG", fx.StoreBId);
        }
    }
}
