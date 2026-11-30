using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Dữ liệu mẫu cô lập (năm 1998) cho toàn bộ bộ selftest đợt B2 (B2-1 … B2-9) và hàm dọn sạch sau khi chạy.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class ReportSqlB2Fixture
        {
            // Các kỳ cô lập năm 1998 (không trùng B1 1999, Quỹ 2001, TKDT 2003, CTHD 2004).
            public readonly DateTime GrossFrom = new DateTime(1998, 6, 1);
            public readonly DateTime GrossTo = new DateTime(1998, 6, 30);
            public readonly DateTime QuyDoiFrom = new DateTime(1998, 7, 1);
            public readonly DateTime QuyDoiTo = new DateTime(1998, 7, 31);
            public readonly DateTime Top20From = new DateTime(1998, 8, 1);
            public readonly DateTime Top20To = new DateTime(1998, 8, 31);
            public readonly DateTime HourFrom = new DateTime(1998, 9, 10);
            public readonly DateTime HourTo = new DateTime(1998, 9, 10);
            public readonly DateTime AnalysisFrom = new DateTime(1998, 10, 1);
            public readonly DateTime AnalysisTo = new DateTime(1998, 10, 5);

            public string StoreId;
            public string UnitLyId;
            public string UnitKgId;
            public string UnitLonId;
            public string UnitThungId;

            public string GroupRootId;
            public string GroupChildId;
            public string GroupGrandId;
            public string GroupQuyDoiId;
            public string GroupTop20Id;
            public string GroupOtherId;

            public string ProdGrossId;
            public string ProdGrossCode;
            public string ProdQuyDoiId;
            public string ProdQuyDoiCode;
            public string ProdTop1Id;
            public string ProdTop1Name;
            public string ProdInactiveId;
            public string ProdInactiveName;
            public string ProdOtherGroupId;
            public string ProdOtherGroupName;
            public string ProdAnaAId;
            public string ProdAnaAName;
            public string ProdAnaBId;
            public string ProdAnaBName;
            public string ProdAnaMatId;
            public string ProdAnaMatName;
            public decimal BaseAnalysisClosingStock;

            public readonly List<string> ExtraProductIds = new List<string>();
            public readonly List<string> OrderIds = new List<string>();
            public readonly List<string> LineIds = new List<string>();
        }

        private static ReportSqlB2Fixture SeedReportSqlB2Fixture(string db, SqlReportService svc, UserSession adminSession)
        {
            string tag = DbHelper.NewId().Substring(0, 6).ToUpperInvariant();
            DateTime now = DbHelper.Now();
            var fx = new ReportSqlB2Fixture
            {
                StoreId = DbHelper.NewId(),
                UnitLyId = DbHelper.NewId(),
                UnitKgId = DbHelper.NewId(),
                UnitLonId = DbHelper.NewId(),
                UnitThungId = DbHelper.NewId(),
                GroupRootId = DbHelper.NewId(),
                GroupChildId = DbHelper.NewId(),
                GroupGrandId = DbHelper.NewId(),
                GroupQuyDoiId = DbHelper.NewId(),
                GroupTop20Id = DbHelper.NewId(),
                GroupOtherId = DbHelper.NewId(),
                ProdGrossId = DbHelper.NewId(),
                ProdGrossCode = "B2G_" + tag,
                ProdQuyDoiId = DbHelper.NewId(),
                ProdQuyDoiCode = "B2Q_" + tag,
                ProdTop1Id = DbHelper.NewId(),
                ProdTop1Name = "B2 TOP1 " + tag,
                ProdInactiveId = DbHelper.NewId(),
                ProdInactiveName = "B2 INACTIVE " + tag,
                ProdOtherGroupId = DbHelper.NewId(),
                ProdOtherGroupName = "B2 OTHERGRP " + tag,
                ProdAnaAId = DbHelper.NewId(),
                ProdAnaAName = "B2 ANA A " + tag,
                ProdAnaBId = DbHelper.NewId(),
                ProdAnaBName = "B2 ANA B " + tag,
                ProdAnaMatId = DbHelper.NewId(),
                ProdAnaMatName = "B2 ANA MAT " + tag
            };

            BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.StoreId, "@N", "CH B2 " + tag);
            BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.UnitLyId, "@N", "ly");
            BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.UnitKgId, "@N", "kg");
            BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.UnitLonId, "@N", "lon");
            BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.UnitThungId, "@N", "thùng");

            InsertB2Group(db, fx.GroupRootId, "NHOM GOC B2 " + tag, "", now);
            InsertB2Group(db, fx.GroupChildId, "NHOM CON B2 " + tag, fx.GroupRootId, now);
            InsertB2Group(db, fx.GroupGrandId, "NHOM CHAU B2 " + tag, fx.GroupChildId, now);
            InsertB2Group(db, fx.GroupQuyDoiId, "NHOM QUYDOI B2 " + tag, "", now);
            InsertB2Group(db, fx.GroupTop20Id, "NHOM TOP20 B2 " + tag, "", now);
            InsertB2Group(db, fx.GroupOtherId, "NHOM KHAC B2 " + tag, "", now);

            // 1) B2-2, B2-3, B2-4 (tháng 06/1998): mặt hàng tttâ giá vốn 60.000, lẻ ly, chẵn kg quy đổi 12, nhóm cháu.
            InsertB2Product(db, fx.ProdGrossId, fx.ProdGrossCode, "B2 tttâ " + tag,
                fx.UnitLyId, fx.UnitKgId, 12m, fx.GroupGrandId, 55000m, 60000m, 60000m, 30);

            string hdGrossPaid = InsertB2Order(db, fx, "B2-HD-PAID", 0, 30,
                new DateTime(1998, 6, 10, 10, 0, 0), new DateTime(1998, 6, 10, 9, 30, 0), 300000m, 10000m);
            InsertB2Line(db, fx, hdGrossPaid, fx.ProdGrossId, "B2 tttâ " + tag, fx.UnitLyId, 2m, 0m, 2m, 0m, 55000m, 0m, 110000m, 0, "");
            InsertB2Line(db, fx, hdGrossPaid, fx.ProdGrossId, "B2 tttâ " + tag, fx.UnitLyId, 1m, 0m, 1m, 0m, 80000m, 0m, 80000m, 0, "");
            InsertB2Line(db, fx, hdGrossPaid, fx.ProdGrossId, "B2 tttâ " + tag, fx.UnitKgId, 1m, 0m, 12m, 0m, 120000m, 0m, 120000m, 0, "");

            // Bill chưa thanh toán cùng kỳ (giảm giá tổng 5.000) để kiểm B2-2 & B2-4.
            string hdGrossUnpaid = InsertB2Order(db, fx, "B2-HD-UNPAID", 0, 0,
                new DateTime(1998, 6, 12, 11, 0, 0), new DateTime(1998, 6, 12, 10, 30, 0), 270000m, 5000m);
            InsertB2Line(db, fx, hdGrossUnpaid, fx.ProdGrossId, "B2 tttâ " + tag, fx.UnitLyId, 5m, 0m, 5m, 0m, 55000m, 0m, 275000m, 0, "");

            // 2) B2-5 (tháng 07/1998): mặt hàng có đơn vị chẵn (GIANHAP 240.000, QUYDOI 24), bán 1 thùng giá 300.000.
            InsertB2Product(db, fx.ProdQuyDoiId, fx.ProdQuyDoiCode, "B2 Bia lon " + tag,
                fx.UnitLonId, fx.UnitThungId, 24m, fx.GroupQuyDoiId, 15000m, 240000m, 10000m, 30);
            string hdQuyDoi = InsertB2Order(db, fx, "B2-HD-QD", 0, 30,
                new DateTime(1998, 7, 10, 14, 0, 0), new DateTime(1998, 7, 10, 13, 30, 0), 300000m, 0m);
            InsertB2Line(db, fx, hdQuyDoi, fx.ProdQuyDoiId, "B2 Bia lon " + tag, fx.UnitThungId, 1m, 0m, 24m, 0m, 300000m, 0m, 300000m, 0, "");

            // 3) B2-6 TOP20 (tháng 08/1998): 22 mặt hàng hoạt động + 1 đổi trả đứng đầu (50-10=40) + 1 tắt + combo con + XUATVATTU + nhóm khác.
            string hdTop20 = InsertB2Order(db, fx, "B2-HD-TOP20", 0, 30,
                new DateTime(1998, 8, 15, 10, 0, 0), new DateTime(1998, 8, 15, 9, 45, 0), 1000000m, 0m);
            InsertB2Product(db, fx.ProdTop1Id, "B2T1_" + tag, fx.ProdTop1Name,
                fx.UnitLyId, null, null, fx.GroupTop20Id, 30000m, 10000m, 10000m, 30);
            InsertB2Line(db, fx, hdTop20, fx.ProdTop1Id, fx.ProdTop1Name, fx.UnitLyId, 50m, 10m, 50m, 10m, 30000m, 0m, 1200000m, 0, "");
            for (int i = 1; i <= 21; i++)
            {
                string pid = DbHelper.NewId();
                fx.ExtraProductIds.Add(pid);
                string pname = "B2 TOP ITEM " + i.ToString("00") + " " + tag;
                InsertB2Product(db, pid, "B2T" + i.ToString("00") + "_" + tag, pname,
                    fx.UnitLyId, null, null, fx.GroupTop20Id, 20000m + i * 1000m, 8000m, 8000m, 30);
                InsertB2Line(db, fx, hdTop20, pid, pname, fx.UnitLyId, i + 2m, 0m, i + 2m, 0m, 20000m + i * 1000m, 0m, (i + 2m) * (20000m + i * 1000m), 0, "");
            }
            InsertB2Product(db, fx.ProdInactiveId, "B2OFF_" + tag, fx.ProdInactiveName,
                fx.UnitLyId, null, null, fx.GroupTop20Id, 25000m, 10000m, 10000m, 0);
            InsertB2Line(db, fx, hdTop20, fx.ProdInactiveId, fx.ProdInactiveName, fx.UnitLyId, 999m, 0m, 999m, 0m, 25000m, 0m, 24975000m, 0, "");
            InsertB2Line(db, fx, hdTop20, fx.ProdTop1Id, "B2 COMBO CHILD " + tag, fx.UnitLyId, 888m, 0m, 888m, 0m, 0m, 0m, 0m, 0, "B2-COMBO-PARENT");
            InsertB2Line(db, fx, hdTop20, fx.ProdTop1Id, "B2 XVT LINE " + tag, fx.UnitLyId, 777m, 0m, 777m, 0m, 0m, 0m, 0m, 30, "");
            InsertB2Product(db, fx.ProdOtherGroupId, "B2OTH_" + tag, fx.ProdOtherGroupName,
                fx.UnitLyId, null, null, fx.GroupOtherId, 40000m, 15000m, 15000m, 30);
            InsertB2Line(db, fx, hdTop20, fx.ProdOtherGroupId, fx.ProdOtherGroupName, fx.UnitLyId, 500m, 0m, 500m, 0m, 40000m, 0m, 20000000m, 0, "");

            // 4) B2-6 THEOGIO (10/09/1998): 2 bill giờ 9 (150k + 50k), 1 bill giờ 14 (320k), 1 bill chưa TT giờ 9 (bỏ qua).
            InsertB2Order(db, fx, "B2-HR-09A", 0, 30, new DateTime(1998, 9, 10, 9, 40, 0), new DateTime(1998, 9, 10, 9, 15, 0), 150000m, 0m);
            InsertB2Order(db, fx, "B2-HR-09B", 0, 30, new DateTime(1998, 9, 10, 10, 5, 0), new DateTime(1998, 9, 10, 9, 45, 0), 50000m, 0m);
            InsertB2Order(db, fx, "B2-HR-14A", 0, 30, new DateTime(1998, 9, 10, 14, 50, 0), new DateTime(1998, 9, 10, 14, 20, 0), 320000m, 0m);
            InsertB2Order(db, fx, "B2-HR-UNPAID", 0, 0, new DateTime(1998, 9, 10, 9, 55, 0), new DateTime(1998, 9, 10, 9, 30, 0), 999000m, 0m);

            // 5) B2-6 PHANTICH (01/10/1998 .. 05/10/1998 = 5 ngày):
            // Đo mốc tồn cuối kỳ (NGAY <= 05/10/1998) ngay trước khối dữ liệu PHANTICH, sau khi các khối khác đã chèn xong.
            fx.BaseAnalysisClosingStock = ReadSalesAnalysisClosingStock(svc, adminSession, fx.AnalysisFrom, fx.AnalysisTo);

            // Nhập 100 -> bán paid: A@50k SL=6 (300k), A@60k SL=2 (120k), B@50k SL=2 (100k), XVT SL=5@10k (50k) -> bán unpaid SL=10.
            // Tổng SL bán Table0 = 10 -> bình quân = 10 / 5 = 2; delta tồn (kể cả unpaid & XVT) = +100 - 25 = +75.
            InsertB2Product(db, fx.ProdAnaAId, "B2AA_" + tag, fx.ProdAnaAName, fx.UnitLyId, null, null, fx.GroupOtherId, 50000m, 20000m, 20000m, 30);
            InsertB2Product(db, fx.ProdAnaBId, "B2AB_" + tag, fx.ProdAnaBName, fx.UnitLyId, null, null, fx.GroupOtherId, 50000m, 20000m, 20000m, 30);
            InsertB2Product(db, fx.ProdAnaMatId, "B2AM_" + tag, fx.ProdAnaMatName, fx.UnitLyId, null, null, fx.GroupOtherId, 10000m, 5000m, 5000m, 30);

            string pnAna = InsertB2Order(db, fx, "B2-ANA-PN", 1, 0,
                new DateTime(1998, 10, 1, 8, 0, 0), new DateTime(1998, 10, 1, 8, 0, 0), 2000000m, 0m);
            InsertB2Line(db, fx, pnAna, fx.ProdAnaAId, fx.ProdAnaAName, fx.UnitLyId, 0m, 100m, 0m, 100m, 20000m, 0m, 2000000m, 0, "");

            string hdAnaPaid = InsertB2Order(db, fx, "B2-ANA-PAID", 0, 30,
                new DateTime(1998, 10, 2, 12, 0, 0), new DateTime(1998, 10, 2, 11, 30, 0), 520000m, 0m);
            InsertB2Line(db, fx, hdAnaPaid, fx.ProdAnaAId, fx.ProdAnaAName, fx.UnitLyId, 6m, 0m, 6m, 0m, 50000m, 0m, 300000m, 0, "");
            InsertB2Line(db, fx, hdAnaPaid, fx.ProdAnaAId, fx.ProdAnaAName, fx.UnitLyId, 2m, 0m, 2m, 0m, 60000m, 0m, 120000m, 0, "");
            InsertB2Line(db, fx, hdAnaPaid, fx.ProdAnaBId, fx.ProdAnaBName, fx.UnitLyId, 2m, 0m, 2m, 0m, 50000m, 0m, 100000m, 0, "");
            InsertB2Line(db, fx, hdAnaPaid, fx.ProdAnaMatId, fx.ProdAnaMatName, fx.UnitLyId, 5m, 0m, 5m, 0m, 10000m, 0m, 50000m, 30, "");

            string hdAnaUnpaid = InsertB2Order(db, fx, "B2-ANA-UNPAID", 0, 0,
                new DateTime(1998, 10, 3, 15, 0, 0), new DateTime(1998, 10, 3, 14, 30, 0), 500000m, 0m);
            InsertB2Line(db, fx, hdAnaUnpaid, fx.ProdAnaAId, fx.ProdAnaAName, fx.UnitLyId, 10m, 0m, 10m, 0m, 50000m, 0m, 500000m, 0, "");

            return fx;
        }

        private static void InsertB2Group(string db, string id, string name, string parentId, DateTime now)
        {
            BookingExec(db,
                "INSERT INTO DNHOMMATHANG (ID, NAME, PARENTID, DLOAIDOID, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @P, '1', 30, 'selftest', @T)",
                "@I", id, "@N", name, "@P", parentId ?? "", "@T", now);
        }

        private static void InsertB2Product(
            string db, string id, string code, string name,
            string unitId, string bigUnitId, decimal? quyDoi, string groupId,
            decimal giaBan, decimal giaNhap, decimal giaVon, int status)
        {
            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DDONVITINHCHANID, QUYDOI, DNHOMMATHANGID, " +
                "DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                "VALUES (@I, @C, @N, @U, @BU, @Q, @G, '0', @GB, @GN, @GV, @ST, 'selftest')",
                "@I", id, "@C", code, "@N", name, "@U", unitId, "@BU", bigUnitId, "@Q", quyDoi,
                "@G", groupId, "@GB", giaBan, "@GN", giaNhap, "@GV", giaVon, "@ST", status);
        }

        private static string InsertB2Order(
            string db, ReportSqlB2Fixture fx, string name, int loai, int paidFlag,
            DateTime ngay, DateTime batDau, decimal tongCong, decimal tienGiamGia)
        {
            string id = DbHelper.NewId();
            fx.OrderIds.Add(id);
            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, LOAI, DATHANHTOAN, STATUS, NGAY, BATDAU, TIMECREATED, " +
                "DCUAHANGID, TONGCONG, TIENGIAMGIA, TIENTHANHTOAN, TIENMAT, USERCREATEDID) " +
                "VALUES (@I, @N, @L, @P, 30, @D, @BD, @D, @CH, @TC, @GG, @TC, @TC, 'selftest')",
                "@I", id, "@N", name, "@L", loai, "@P", paidFlag, "@D", ngay, "@BD", batDau,
                "@CH", fx.StoreId, "@TC", tongCong, "@GG", tienGiamGia);
            return id;
        }

        private static void InsertB2Line(
            string db, ReportSqlB2Fixture fx, string orderId, string prodId, string tenHang, string unitId,
            decimal slXuatChuaQd, decimal slNhapChuaQd, decimal slXuat, decimal slNhap,
            decimal donGia, decimal tileGiamGia, decimal thanhTien, int xuatVatTu, string comboParentId)
        {
            string id = DbHelper.NewId();
            fx.LineIds.Add(id);
            BookingExec(db,
                "INSERT INTO TDONHANGCHITIET (ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, " +
                "SLXUATCHUAQUYDOI, SLNHAPCHUAQUYDOI, SLXUAT, SLNHAP, DONGIA, TILEGIAMGIA, THANHTIEN, " +
                "XUATVATTU, COMBOPARENTID, STATUS, USERCREATEDID) " +
                "VALUES (@I, @O, @P, @TH, @U, @SXC, @SNC, @SX, @SN, @DG, @CK, @TT, @XVT, @CP, 30, 'selftest')",
                "@I", id, "@O", orderId, "@P", prodId, "@TH", tenHang, "@U", unitId,
                "@SXC", slXuatChuaQd, "@SNC", slNhapChuaQd, "@SX", slXuat, "@SN", slNhap,
                "@DG", donGia, "@CK", tileGiamGia, "@TT", thanhTien, "@XVT", xuatVatTu, "@CP", comboParentId ?? "");
        }

        private static void CleanupReportSqlB2Fixture(string db, ReportSqlB2Fixture fx)
        {
            foreach (string id in fx.LineIds)
                SafeDeleteById(db, "TDONHANGCHITIET", id);
            foreach (string id in fx.OrderIds)
                SafeDeleteById(db, "TDONHANG", id);
            foreach (string id in fx.ExtraProductIds)
                SafeDeleteById(db, "DMATHANG", id);
            SafeDeleteById(db, "DMATHANG", fx.ProdGrossId);
            SafeDeleteById(db, "DMATHANG", fx.ProdQuyDoiId);
            SafeDeleteById(db, "DMATHANG", fx.ProdTop1Id);
            SafeDeleteById(db, "DMATHANG", fx.ProdInactiveId);
            SafeDeleteById(db, "DMATHANG", fx.ProdOtherGroupId);
            SafeDeleteById(db, "DMATHANG", fx.ProdAnaAId);
            SafeDeleteById(db, "DMATHANG", fx.ProdAnaBId);
            SafeDeleteById(db, "DMATHANG", fx.ProdAnaMatId);

            // Xóa nhóm cháu -> con -> gốc -> các nhóm độc lập.
            SafeDeleteById(db, "DNHOMMATHANG", fx.GroupGrandId);
            SafeDeleteById(db, "DNHOMMATHANG", fx.GroupChildId);
            SafeDeleteById(db, "DNHOMMATHANG", fx.GroupRootId);
            SafeDeleteById(db, "DNHOMMATHANG", fx.GroupQuyDoiId);
            SafeDeleteById(db, "DNHOMMATHANG", fx.GroupTop20Id);
            SafeDeleteById(db, "DNHOMMATHANG", fx.GroupOtherId);

            SafeDeleteById(db, "DDONVITINH", fx.UnitLyId);
            SafeDeleteById(db, "DDONVITINH", fx.UnitKgId);
            SafeDeleteById(db, "DDONVITINH", fx.UnitLonId);
            SafeDeleteById(db, "DDONVITINH", fx.UnitThungId);
            SafeDeleteById(db, "DCUAHANG", fx.StoreId);
        }
    }
}
