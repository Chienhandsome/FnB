using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Dữ liệu mẫu cô lập (năm 1950–1953, không trùng B1–B6; sinh nhật dùng ngày + tháng hôm nay năm 1950)
    /// cho bộ selftest báo cáo đợt B7 (B7-1 … B7-10) và hàm dọn sạch toàn bộ bản ghi đã chèn.
    /// Phần chèn chứng từ đặt hàng, lưu vết và phân quyền nằm ở <c>SelfTest.ReportB7.Fixture2.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class ReportB7Fixture
        {
            public readonly DateTime PeriodFrom = new DateTime(1952, 5, 1);
            public readonly DateTime PeriodTo = new DateTime(1952, 5, 31);
            public readonly DateTime Day10 = new DateTime(1952, 5, 10);
            public readonly DateTime Day12 = new DateTime(1952, 5, 12);
            public readonly DateTime Day20 = new DateTime(1952, 5, 20);
            public readonly DateTime Day25 = new DateTime(1952, 5, 25);

            public string StoreAId, StoreBId;
            public string ReasonThu1Id, ReasonThu2Id, ReasonChi1Id;
            public string Pt10ANumber, Pt10BNumber, Pc10ANumber, Pt25Number, PtSt0Number, PcSt0Number;

            public string CustGrp1Id, CustGrp2Id, Emp1Id, Emp2Id;
            public string Cust1Id, Cust1Name, Cust2Id, Cust2Name, CustSt0Id, CustSt0Name;

            public string Supp1Id, Supp1Name, SuppSt0Id, SuppSt0Name;
            public string Promo1Id, Promo1Name, PromoSt0Id, PromoSt0Name;

            public string UnitId, UnitMatId, ProdGrp1Id, ProdGrp2Id;
            public string Prod1Id, Prod1Name, Prod2Id, Prod2Name, ProdSt0Id, ProdSt0Name, FormulaId;

            public string CardGrpId, Card1Id, Card1Name, CardSt0Id, CardSt0Name;
            public string Dh10ANumber, Dh10BNumber, Dh25Number, DhSt0Number;

            public string BillActiveId, BillActiveName, BillCancelRowId, BillCancelOrigId, BillCancelName;
            public string LogDeleteItemName, LogReduceItemName, LogReturnItemName, LogOtherItemName, LogReduceFuncName;

            public string PermGroupId, PermGroupName, PermUserId;
            public string FuncMultiName, FuncViewOnlyName, FuncNoBitName, PermReportId, PermReportName;

            public readonly List<string> VoucherIds = new List<string>();
            public readonly List<string> BookingIds = new List<string>();
            public readonly List<string> BookingLineIds = new List<string>();
            public readonly List<string> OrderIds = new List<string>();
            public readonly List<string> LogIds = new List<string>();
            public readonly List<string> GroupRoleIds = new List<string>();
            public readonly List<string> ReportRoleIds = new List<string>();
        }

        private static ReportB7Fixture SeedReportB7Fixture(string db)
        {
            string tag = DbHelper.NewId().Substring(0, 6).ToUpperInvariant();
            DateTime now = DbHelper.Now();
            DateTime serverToday = new AutoReportRepository(db).GetServerDate();
            DateTime bdayToday = SafeBirthdayYear1950(serverToday.Month, serverToday.Day);
            DateTime otherDay = serverToday.AddDays(3);
            DateTime bdayOther = SafeBirthdayYear1950(otherDay.Month, otherDay.Day);
            string cancelBillId = DbHelper.NewId();

            var fx = new ReportB7Fixture
            {
                StoreAId = DbHelper.NewId(),
                StoreBId = DbHelper.NewId(),
                ReasonThu1Id = DbHelper.NewId(),
                ReasonThu2Id = DbHelper.NewId(),
                ReasonChi1Id = DbHelper.NewId(),

                Pt10ANumber = "B7-PT10A-" + tag,
                Pt10BNumber = "B7-PT10B-" + tag,
                Pc10ANumber = "B7-PC10A-" + tag,
                Pt25Number = "B7-PT25-" + tag,
                PtSt0Number = "B7-PTST0-" + tag,
                PcSt0Number = "B7-PCST0-" + tag,

                CustGrp1Id = DbHelper.NewId(),
                CustGrp2Id = DbHelper.NewId(),
                Emp1Id = DbHelper.NewId(),
                Emp2Id = DbHelper.NewId(),
                Cust1Id = DbHelper.NewId(),
                Cust1Name = "Khach B7 SN " + tag,
                Cust2Id = DbHelper.NewId(),
                Cust2Name = "Khach B7 Khac " + tag,
                CustSt0Id = DbHelper.NewId(),
                CustSt0Name = "Khach B7 An " + tag,

                Supp1Id = DbHelper.NewId(),
                Supp1Name = "NCC B7 Hien " + tag,
                SuppSt0Id = DbHelper.NewId(),
                SuppSt0Name = "NCC B7 An " + tag,

                Promo1Id = DbHelper.NewId(),
                Promo1Name = "KM B7 Hien " + tag,
                PromoSt0Id = DbHelper.NewId(),
                PromoSt0Name = "KM B7 An " + tag,

                UnitId = DbHelper.NewId(),
                UnitMatId = DbHelper.NewId(),
                ProdGrp1Id = DbHelper.NewId(),
                ProdGrp2Id = DbHelper.NewId(),
                Prod1Id = DbHelper.NewId(),
                Prod1Name = "B7 Tra Sua " + tag,
                Prod2Id = DbHelper.NewId(),
                Prod2Name = "B7 Bot Sua " + tag,
                ProdSt0Id = DbHelper.NewId(),
                ProdSt0Name = "B7 Hang An " + tag,
                FormulaId = DbHelper.NewId(),

                CardGrpId = DbHelper.NewId(),
                Card1Id = DbHelper.NewId(),
                Card1Name = "B7-THE1-" + tag,
                CardSt0Id = DbHelper.NewId(),
                CardSt0Name = "B7-THEST0-" + tag,

                Dh10ANumber = "B7-DH10A-" + tag,
                Dh10BNumber = "B7-DH10B-" + tag,
                Dh25Number = "B7-DH25-" + tag,
                DhSt0Number = "B7-DHST0-" + tag,

                BillActiveId = DbHelper.NewId(),
                BillActiveName = "B7-HDACT-" + tag,
                BillCancelRowId = cancelBillId,
                BillCancelOrigId = cancelBillId,
                BillCancelName = "B7-HDHUY-" + tag,
                LogDeleteItemName = "B7 Mon Xoa " + tag,
                LogReduceItemName = "B7 Mon Giam " + tag,
                LogReturnItemName = "B7 Mon Tra " + tag,
                LogOtherItemName = "B7 Mon Khac " + tag,
                LogReduceFuncName = "B7-GiamMon-" + tag,

                PermGroupId = DbHelper.NewId(),
                PermGroupName = "NHOM B7 TEST " + tag,
                PermUserId = DbHelper.NewId()
            };

            SeedB7Catalogs(db, fx, tag, now, bdayToday, bdayOther);
            SeedB7CashVouchers(db, fx);
            SeedB7PrepaidCardAndUsage(db, fx, tag, now);
            SeedB7Bookings(db, fx);
            SeedB7ActivityLogs(db, fx);
            SeedB7Permissions(db, fx, tag, now);

            return fx;
        }

        private static void SeedB7Catalogs(
            string db, ReportB7Fixture fx, string tag, DateTime now, DateTime bdayToday, DateTime bdayOther)
        {
            BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.StoreAId, "@N", "CH B7 A " + tag);
            BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.StoreBId, "@N", "CH B7 B " + tag);

            BookingExec(db, "INSERT INTO DLYDOTHUCHI (ID, NAME, LOAILYDO, STATUS, USERCREATEDID) VALUES (@I, @N, 0, 30, 'selftest')",
                "@I", fx.ReasonThu1Id, "@N", "Ly do thu B7 1 " + tag);
            BookingExec(db, "INSERT INTO DLYDOTHUCHI (ID, NAME, LOAILYDO, STATUS, USERCREATEDID) VALUES (@I, @N, 0, 30, 'selftest')",
                "@I", fx.ReasonThu2Id, "@N", "Ly do thu B7 2 " + tag);
            BookingExec(db, "INSERT INTO DLYDOTHUCHI (ID, NAME, LOAILYDO, STATUS, USERCREATEDID) VALUES (@I, @N, 1, 30, 'selftest')",
                "@I", fx.ReasonChi1Id, "@N", "Ly do chi B7 1 " + tag);

            BookingExec(db, "INSERT INTO DNHOMKHACHHANG (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest', @T)",
                "@I", fx.CustGrp1Id, "@N", "NKH B7 1 " + tag, "@T", now);
            BookingExec(db, "INSERT INTO DNHOMKHACHHANG (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest', @T)",
                "@I", fx.CustGrp2Id, "@N", "NKH B7 2 " + tag, "@T", now);

            BookingExec(db, "INSERT INTO DNHANVIEN (ID, CODE, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, 30, 'selftest', @T)",
                "@I", fx.Emp1Id, "@C", "NVB71_" + tag, "@N", "NV B7 Mot " + tag, "@T", now);
            BookingExec(db, "INSERT INTO DNHANVIEN (ID, CODE, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, 30, 'selftest', @T)",
                "@I", fx.Emp2Id, "@C", "NVB72_" + tag, "@N", "NV B7 Hai " + tag, "@T", now);

            BookingExec(db,
                "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DNHOMKHACHHANGID, DNHANVIENID, NGAYSINH, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @C, @N, @G, @E, @B, 30, 'selftest', @T)",
                "@I", fx.Cust1Id, "@C", "KHB71_" + tag, "@N", fx.Cust1Name, "@G", fx.CustGrp1Id, "@E", fx.Emp1Id, "@B", bdayToday, "@T", now);
            BookingExec(db,
                "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DNHOMKHACHHANGID, DNHANVIENID, NGAYSINH, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @C, @N, @G, @E, @B, 30, 'selftest', @T)",
                "@I", fx.Cust2Id, "@C", "KHB72_" + tag, "@N", fx.Cust2Name, "@G", fx.CustGrp2Id, "@E", fx.Emp2Id, "@B", bdayOther, "@T", now);
            BookingExec(db,
                "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DNHOMKHACHHANGID, DNHANVIENID, NGAYSINH, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @C, @N, @G, @E, @B, 0, 'selftest', @T)",
                "@I", fx.CustSt0Id, "@C", "KHB70_" + tag, "@N", fx.CustSt0Name, "@G", fx.CustGrp1Id, "@E", fx.Emp1Id, "@B", bdayToday, "@T", now);

            BookingExec(db, "INSERT INTO DNHACUNGCAP (ID, MANHACUNGCAP, NAME, STATUS, USERCREATEDID) VALUES (@I, @C, @N, 30, 'selftest')",
                "@I", fx.Supp1Id, "@C", "NCCB71_" + tag, "@N", fx.Supp1Name);
            BookingExec(db, "INSERT INTO DNHACUNGCAP (ID, MANHACUNGCAP, NAME, STATUS, USERCREATEDID) VALUES (@I, @C, @N, 0, 'selftest')",
                "@I", fx.SuppSt0Id, "@C", "NCCB70_" + tag, "@N", fx.SuppSt0Name);

            BookingExec(db,
                "INSERT INTO DDOTKHUYENMAI (ID, NAME, TUNGAY, DENNGAY, NGUNGAPDUNG, TILEGIAMGIA, STATUS, USERCREATEDID) " +
                "VALUES (@I, @N, @F, @T, 0, 10, 30, 'selftest')",
                "@I", fx.Promo1Id, "@N", fx.Promo1Name, "@F", fx.PeriodFrom, "@T", fx.PeriodTo);
            BookingExec(db,
                "INSERT INTO DDOTKHUYENMAI (ID, NAME, TUNGAY, DENNGAY, NGUNGAPDUNG, TILEGIAMGIA, STATUS, USERCREATEDID) " +
                "VALUES (@I, @N, @F, @T, 0, 10, 0, 'selftest')",
                "@I", fx.PromoSt0Id, "@N", fx.PromoSt0Name, "@F", fx.PeriodFrom, "@T", fx.PeriodTo);

            BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.UnitId, "@N", "Ly B7");
            BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.UnitMatId, "@N", "Gram B7");

            BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, PARENTID, DLOAIDOID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, '', '0', 30, 'selftest', @T)",
                "@I", fx.ProdGrp1Id, "@N", "NMH B7 1 " + tag, "@T", now);
            BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, PARENTID, DLOAIDOID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, '', '4', 30, 'selftest', @T)",
                "@I", fx.ProdGrp2Id, "@N", "NMH B7 2 " + tag, "@T", now);

            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DNHOMMATHANGID, DLOAIMATHANGID, GIABAN, STATUS, USERCREATEDID) " +
                "VALUES (@I, @C, @N, @U, @G, '0', 60000, 30, 'selftest')",
                "@I", fx.Prod1Id, "@C", "MHB71_" + tag, "@N", fx.Prod1Name, "@U", fx.UnitId, "@G", fx.ProdGrp1Id);
            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DNHOMMATHANGID, DLOAIMATHANGID, GIABAN, STATUS, USERCREATEDID) " +
                "VALUES (@I, @C, @N, @U, @G, '2', 20000, 30, 'selftest')",
                "@I", fx.Prod2Id, "@C", "MHB72_" + tag, "@N", fx.Prod2Name, "@U", fx.UnitMatId, "@G", fx.ProdGrp2Id);
            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DNHOMMATHANGID, DLOAIMATHANGID, GIABAN, STATUS, USERCREATEDID) " +
                "VALUES (@I, @C, @N, @U, @G, '0', 10000, 0, 'selftest')",
                "@I", fx.ProdSt0Id, "@C", "MHB70_" + tag, "@N", fx.ProdSt0Name, "@U", fx.UnitId, "@G", fx.ProdGrp1Id);

            BookingExec(db,
                "INSERT INTO DDINHLUONG (ID, DMATHANGID, DVATTUID, SOLUONG, STATUS, USERCREATEDID) " +
                "VALUES (@I, @M, @V, @SL, 30, 'selftest')",
                "@I", fx.FormulaId, "@M", fx.Prod1Id, "@V", fx.Prod2Id, "@SL", 2.5m);
        }

        private static DateTime SafeBirthdayYear1950(int month, int day)
        {
            if (month == 2 && day == 29)
                return new DateTime(1952, 2, 29);
            return new DateTime(1950, month, day);
        }

        private static void CleanupReportB7Fixture(string db, ReportB7Fixture fx)
        {
            foreach (string id in fx.ReportRoleIds) SafeDeleteById(db, "SREPORTROLE", id);
            foreach (string id in fx.GroupRoleIds) SafeDeleteById(db, "SGROUPROLE", id);
            SafeDeleteById(db, "SUSER", fx.PermUserId);
            SafeDeleteById(db, "SGROUPUSER", fx.PermGroupId);

            foreach (string id in fx.LogIds) SafeDeleteById(db, "TLUUVET", id);
            SafeDeleteById(db, "TDONHANGHUY", fx.BillCancelRowId);
            foreach (string id in fx.OrderIds) SafeDeleteById(db, "TDONHANG", id);

            foreach (string id in fx.BookingLineIds) SafeDeleteById(db, "TDATHANGCHITIET", id);
            foreach (string id in fx.BookingIds) SafeDeleteById(db, "TDATHANG", id);
            foreach (string id in fx.VoucherIds) SafeDeleteById(db, "TTHUCHI", id);

            SafeDeleteById(db, "DDINHLUONG", fx.FormulaId);
            SafeDeleteById(db, "DTHETRATRUOC", fx.Card1Id);
            SafeDeleteById(db, "DTHETRATRUOC", fx.CardSt0Id);
            SafeDeleteById(db, "DNHOMTHETRATRUOC", fx.CardGrpId);

            SafeDeleteById(db, "DMATHANG", fx.Prod1Id);
            SafeDeleteById(db, "DMATHANG", fx.Prod2Id);
            SafeDeleteById(db, "DMATHANG", fx.ProdSt0Id);
            SafeDeleteById(db, "DNHOMMATHANG", fx.ProdGrp1Id);
            SafeDeleteById(db, "DNHOMMATHANG", fx.ProdGrp2Id);
            SafeDeleteById(db, "DDONVITINH", fx.UnitId);
            SafeDeleteById(db, "DDONVITINH", fx.UnitMatId);

            SafeDeleteById(db, "DDOTKHUYENMAI", fx.Promo1Id);
            SafeDeleteById(db, "DDOTKHUYENMAI", fx.PromoSt0Id);
            SafeDeleteById(db, "DNHACUNGCAP", fx.Supp1Id);
            SafeDeleteById(db, "DNHACUNGCAP", fx.SuppSt0Id);

            SafeDeleteById(db, "DKHACHHANG", fx.Cust1Id);
            SafeDeleteById(db, "DKHACHHANG", fx.Cust2Id);
            SafeDeleteById(db, "DKHACHHANG", fx.CustSt0Id);
            SafeDeleteById(db, "DNHANVIEN", fx.Emp1Id);
            SafeDeleteById(db, "DNHANVIEN", fx.Emp2Id);
            SafeDeleteById(db, "DNHOMKHACHHANG", fx.CustGrp1Id);
            SafeDeleteById(db, "DNHOMKHACHHANG", fx.CustGrp2Id);

            SafeDeleteById(db, "DLYDOTHUCHI", fx.ReasonThu1Id);
            SafeDeleteById(db, "DLYDOTHUCHI", fx.ReasonThu2Id);
            SafeDeleteById(db, "DLYDOTHUCHI", fx.ReasonChi1Id);
            SafeDeleteById(db, "DCUAHANG", fx.StoreAId);
            SafeDeleteById(db, "DCUAHANG", fx.StoreBId);
        }
    }
}
