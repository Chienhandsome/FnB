using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Dữ liệu mẫu cô lập (năm 1980–1982, không trùng B1/B2/B3/Quỹ) cho bộ selftest kho đợt B4 (B4-1 … B4-9)
    /// và hàm dọn sạch toàn bộ bản ghi đã chèn sau khi chạy.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class ReportSqlB4Fixture
        {
            public readonly DateTime PeriodFrom = new DateTime(1982, 5, 1);
            public readonly DateTime PeriodTo = new DateTime(1982, 5, 10);

            public string StoreId;
            public string WhAId;
            public string WhBId;
            public string UnitId;
            public string Group1Id;
            public string Group2Id;

            public string ProdTonId;
            public string ProdTonCode;
            public string ProdTonName;

            public string ProdMatId;
            public string ProdMatCode;
            public string ProdMatName;

            public string ProdZeroId;
            public string ProdZeroCode;
            public string ProdZeroName;

            public string ProdOtherTypeId;
            public string ProdOtherTypeCode;
            public string ProdOtherTypeName;

            public string ProdXntId;
            public string ProdXntCode;
            public string ProdXntName;

            public string ProdXntCtId;
            public string ProdXntCtCode;
            public string ProdXntCtName;

            public string ProdTheKhoId;
            public string ProdTheKhoCode;
            public string ProdTheKhoName;

            public string ProdHsdId;
            public string ProdHsdCode;
            public string ProdHsdName;

            public readonly List<string> OrderIds = new List<string>();
            public readonly List<string> LineIds = new List<string>();
        }

        private static ReportSqlB4Fixture SeedReportSqlB4Fixture(string db)
        {
            string tag = DbHelper.NewId().Substring(0, 6).ToUpperInvariant();
            DateTime now = DbHelper.Now();
            var fx = new ReportSqlB4Fixture
            {
                StoreId = DbHelper.NewId(),
                WhAId = DbHelper.NewId(),
                WhBId = DbHelper.NewId(),
                UnitId = DbHelper.NewId(),
                Group1Id = DbHelper.NewId(),
                Group2Id = DbHelper.NewId(),

                ProdTonId = DbHelper.NewId(),
                ProdTonCode = "B4T_" + tag,
                ProdTonName = "B4 Hàng tồn " + tag,

                ProdMatId = DbHelper.NewId(),
                ProdMatCode = "B4M_" + tag,
                ProdMatName = "B4 Nguyên liệu " + tag,

                ProdZeroId = DbHelper.NewId(),
                ProdZeroCode = "B4Z_" + tag,
                ProdZeroName = "B4 Hết tồn " + tag,

                ProdOtherTypeId = DbHelper.NewId(),
                ProdOtherTypeCode = "B4O_" + tag,
                ProdOtherTypeName = "B4 Dịch vụ " + tag,

                ProdXntId = DbHelper.NewId(),
                ProdXntCode = "B4X_" + tag,
                ProdXntName = "B4 Hàng XNT " + tag,

                ProdXntCtId = DbHelper.NewId(),
                ProdXntCtCode = "B4C_" + tag,
                ProdXntCtName = "B4 Hàng XNTCT " + tag,

                ProdTheKhoId = DbHelper.NewId(),
                ProdTheKhoCode = "B4K_" + tag,
                ProdTheKhoName = "B4 Hàng thẻ kho " + tag,

                ProdHsdId = DbHelper.NewId(),
                ProdHsdCode = "B4H_" + tag,
                ProdHsdName = "B4 Hàng HSD " + tag
            };

            BookingExec(db,
                "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.StoreId, "@N", "CH B4 " + tag);
            BookingExec(db,
                "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, CHOPHEPAMKHO, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @S, 30, 30, 'selftest', @T)",
                "@I", fx.WhAId, "@N", "Kho B4 A " + tag, "@S", fx.StoreId, "@T", now);
            BookingExec(db,
                "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, CHOPHEPAMKHO, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @S, 30, 30, 'selftest', @T)",
                "@I", fx.WhBId, "@N", "Kho B4 B " + tag, "@S", fx.StoreId, "@T", now);
            BookingExec(db,
                "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.UnitId, "@N", "Hộp B4");
            BookingExec(db,
                "INSERT INTO DNHOMMATHANG (ID, NAME, PARENTID, DLOAIDOID, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, '', '0', 30, 'selftest', @T)",
                "@I", fx.Group1Id, "@N", "Nhóm B4 1 " + tag, "@T", now);
            BookingExec(db,
                "INSERT INTO DNHOMMATHANG (ID, NAME, PARENTID, DLOAIDOID, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, '', '4', 30, 'selftest', @T)",
                "@I", fx.Group2Id, "@N", "Nhóm B4 2 " + tag, "@T", now);

            InsertB4Product(db, fx.ProdTonId, fx.ProdTonCode, fx.ProdTonName, fx.UnitId, fx.Group1Id, "0", 15000m, 25000m, 5m, 100m, 1m, 0);
            InsertB4Product(db, fx.ProdMatId, fx.ProdMatCode, fx.ProdMatName, fx.UnitId, fx.Group2Id, "2", 8000m, 0m, 1m, 50m, 1m, 0);
            InsertB4Product(db, fx.ProdZeroId, fx.ProdZeroCode, fx.ProdZeroName, fx.UnitId, fx.Group1Id, "0", 11000m, 20000m, 0m, 0m, 1m, 0);
            InsertB4Product(db, fx.ProdOtherTypeId, fx.ProdOtherTypeCode, fx.ProdOtherTypeName, fx.UnitId, fx.Group1Id, "1", 5000m, 10000m, 0m, 0m, 1m, 0);
            InsertB4Product(db, fx.ProdXntId, fx.ProdXntCode, fx.ProdXntName, fx.UnitId, fx.Group1Id, "0", 12000m, 20000m, 0m, 0m, 1m, 0);
            InsertB4Product(db, fx.ProdXntCtId, fx.ProdXntCtCode, fx.ProdXntCtName, fx.UnitId, fx.Group2Id, "0", 5000m, 10000m, 0m, 0m, 1m, 0);
            InsertB4Product(db, fx.ProdTheKhoId, fx.ProdTheKhoCode, fx.ProdTheKhoName, fx.UnitId, fx.Group1Id, "0", 9000m, 14000m, 0m, 0m, 1m, 0);
            InsertB4Product(db, fx.ProdHsdId, fx.ProdHsdCode, fx.ProdHsdName, fx.UnitId, fx.Group2Id, "0", 7000m, 12000m, 0m, 0m, 1m, 30);

            SeedB4TonKhoOrders(db, fx);
            SeedB4XntOrders(db, fx);
            SeedB4XntCtOrders(db, fx);
            SeedB4TheKhoOrders(db, fx);
            SeedB4HsdOrders(db, fx);

            return fx;
        }

        private static void SeedB4TonKhoOrders(string db, ReportSqlB4Fixture fx)
        {
            // ProdTonId tại WhA: +10 (02/05), +5 (10/05 15:00 đúng ngày chọn), -3 (bill đã TT), +2 (STATUS=0 nhưng TONKHO không lọc STATUS) => 14.
            // Bỏ qua: +100 (11/05 00:30 ngày hôm sau), -7 (bill chưa TT). Tại WhB: +6.
            SeedB4SingleLineDoc(db, fx, "B4-TK-N1", 1, 0, 30, new DateTime(1982, 5, 2, 8, 0, 0), new DateTime(1982, 5, 2, 8, 0, 0),
                "Nhập tồn 1", fx.WhAId, fx.ProdTonId, 10m, 0m, 15000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-TK-N15", 1, 0, 30, new DateTime(1982, 5, 10, 15, 0, 0), new DateTime(1982, 5, 10, 15, 0, 0),
                "Nhập 15h ngày chọn", fx.WhAId, fx.ProdTonId, 5m, 0m, 15000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-TK-NEXT", 1, 0, 30, new DateTime(1982, 5, 11, 0, 30, 0), new DateTime(1982, 5, 11, 0, 30, 0),
                "Nhập 00h30 hôm sau", fx.WhAId, fx.ProdTonId, 100m, 0m, 15000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-TK-BAN", 0, 30, 30, new DateTime(1982, 5, 8, 10, 0, 0), new DateTime(1982, 5, 8, 10, 0, 0),
                "Bán đã TT", fx.WhAId, fx.ProdTonId, 0m, 3m, 15000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-TK-UNP", 0, 0, 30, new DateTime(1982, 5, 8, 11, 0, 0), new DateTime(1982, 5, 8, 11, 0, 0),
                "Bán chưa TT", fx.WhAId, fx.ProdTonId, 0m, 7m, 0m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-TK-ST0", 1, 0, 0, new DateTime(1982, 5, 3, 8, 0, 0), new DateTime(1982, 5, 3, 8, 0, 0),
                "Phiếu STATUS 0", fx.WhAId, fx.ProdTonId, 2m, 0m, 0m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-TK-WHB", 1, 0, 30, new DateTime(1982, 5, 4, 8, 0, 0), new DateTime(1982, 5, 4, 8, 0, 0),
                "Nhập kho B", fx.WhBId, fx.ProdTonId, 6m, 0m, 15000m, 0, null);

            // ProdMatId (loại '2'): +5 tại WhA.
            SeedB4SingleLineDoc(db, fx, "B4-MAT-N1", 1, 0, 30, new DateTime(1982, 5, 5, 10, 0, 0), new DateTime(1982, 5, 5, 10, 0, 0),
                "Nhập nguyên liệu", fx.WhAId, fx.ProdMatId, 5m, 0m, 8000m, 0, null);

            // ProdZeroId (tồn về 0: nhập 4, xuất 4 trong kỳ): TONKHO bỏ; XNT hiện nhưng GIAVON = 0, GIATRITON = 0.
            SeedB4SingleLineDoc(db, fx, "B4-ZR-N", 1, 0, 30, new DateTime(1982, 5, 2, 9, 0, 0), new DateTime(1982, 5, 2, 9, 0, 0),
                "Nhập hàng tồn 0", fx.WhAId, fx.ProdZeroId, 4m, 0m, 11000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-ZR-X", 2, 0, 30, new DateTime(1982, 5, 6, 9, 0, 0), new DateTime(1982, 5, 6, 9, 0, 0),
                "Xuất hết hàng tồn 0", fx.WhAId, fx.ProdZeroId, 0m, 4m, 11000m, 0, null);

            // ProdOtherTypeId (loại '1'): không được xuất hiện ở bất kỳ báo cáo kho nào.
            SeedB4SingleLineDoc(db, fx, "B4-OT-N", 1, 0, 30, new DateTime(1982, 5, 2, 9, 0, 0), new DateTime(1982, 5, 2, 9, 0, 0),
                "Nhập dịch vụ", fx.WhAId, fx.ProdOtherTypeId, 9m, 0m, 5000m, 0, null);
        }

        private static void SeedB4XntOrders(string db, ReportSqlB4Fixture fx)
        {
            // B4-3: tháng trước nhập 10 giá vốn 10.000; trong kỳ 10/05 15:00 xuất 4 dòng mới giá vốn 12.000 ->
            // tồn đầu 10 (120.000), xuất 4 (48.000), tồn 6 (72.000).
            SeedB4SingleLineDoc(db, fx, "B4-XNT-OPEN", 1, 0, 30, new DateTime(1982, 4, 15, 10, 0, 0), new DateTime(1982, 4, 15, 10, 0, 0),
                "Nhập tháng trước", fx.WhAId, fx.ProdXntId, 10m, 0m, 10000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-XNT-OUT15", 0, 30, 30, new DateTime(1982, 5, 10, 15, 0, 0), new DateTime(1982, 5, 10, 15, 0, 0),
                "Bán 15h ngày cuối", fx.WhAId, fx.ProdXntId, 0m, 4m, 12000m, 0, null);
            // Nhiễu: bill chưa TT, phiếu STATUS=0, và phiếu 00:30 ngày hôm sau (GIAVON 99.000 phải bị bỏ qua).
            SeedB4SingleLineDoc(db, fx, "B4-XNT-UNP", 0, 0, 30, new DateTime(1982, 5, 6, 10, 0, 0), new DateTime(1982, 5, 6, 10, 0, 0),
                "Bán chưa TT XNT", fx.WhAId, fx.ProdXntId, 0m, 2m, 0m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-XNT-ST0", 1, 0, 0, new DateTime(1982, 5, 7, 10, 0, 0), new DateTime(1982, 5, 7, 10, 0, 0),
                "Nhập STATUS 0 XNT", fx.WhAId, fx.ProdXntId, 50m, 0m, 0m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-XNT-NEXT", 1, 0, 30, new DateTime(1982, 5, 11, 0, 30, 0), new DateTime(1982, 5, 11, 0, 30, 0),
                "Nhập 00h30 hôm sau XNT", fx.WhAId, fx.ProdXntId, 99m, 0m, 99000m, 0, null);
        }

        private static void SeedB4XntCtOrders(string db, ReportSqlB4Fixture fx)
        {
            // B4-4: đủ LOAI 97, 1, 4 (nhập/xuất), 3 (nhập/xuất), 0 (XUATVATTU=0 và =30), 2 trên WhA + 1 phiếu trên WhB.
            SeedB4SingleLineDoc(db, fx, "B4-CT-97", 97, 0, 30, new DateTime(1980, 1, 1, 8, 0, 0), new DateTime(1980, 1, 1, 8, 0, 0),
                "Tồn đầu", fx.WhAId, fx.ProdXntCtId, 20m, 0m, 5000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-CT-L1", 1, 0, 30, new DateTime(1982, 5, 2, 8, 0, 0), new DateTime(1982, 5, 2, 8, 0, 0),
                "Nhập mua", fx.WhAId, fx.ProdXntCtId, 15m, 0m, 5000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-CT-L4N", 4, 0, 30, new DateTime(1982, 5, 3, 8, 0, 0), new DateTime(1982, 5, 3, 8, 0, 0),
                "Kiểm kê nhập", fx.WhAId, fx.ProdXntCtId, 3m, 0m, 5000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-CT-L3N", 3, 0, 30, new DateTime(1982, 5, 4, 8, 0, 0), new DateTime(1982, 5, 4, 8, 0, 0),
                "Chuyển kho nhập", fx.WhAId, fx.ProdXntCtId, 4m, 0m, 5000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-CT-L0B", 0, 30, 30, new DateTime(1982, 5, 5, 8, 0, 0), new DateTime(1982, 5, 5, 8, 0, 0),
                "Bán hàng", fx.WhAId, fx.ProdXntCtId, 0m, 7m, 5000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-CT-L0V", 0, 30, 30, new DateTime(1982, 5, 5, 9, 0, 0), new DateTime(1982, 5, 5, 9, 0, 0),
                "Xuất vật tư", fx.WhAId, fx.ProdXntCtId, 0m, 2m, 5000m, 30, null);
            SeedB4SingleLineDoc(db, fx, "B4-CT-L4X", 4, 0, 30, new DateTime(1982, 5, 6, 8, 0, 0), new DateTime(1982, 5, 6, 8, 0, 0),
                "Kiểm kê xuất", fx.WhAId, fx.ProdXntCtId, 0m, 1m, 5000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-CT-L3X", 3, 0, 30, new DateTime(1982, 5, 7, 8, 0, 0), new DateTime(1982, 5, 7, 8, 0, 0),
                "Chuyển kho xuất", fx.WhAId, fx.ProdXntCtId, 0m, 5m, 5000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-CT-L2", 2, 0, 30, new DateTime(1982, 5, 8, 8, 0, 0), new DateTime(1982, 5, 8, 8, 0, 0),
                "Xuất khác", fx.WhAId, fx.ProdXntCtId, 0m, 6m, 5000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "B4-CT-WHB", 1, 0, 30, new DateTime(1982, 5, 9, 8, 0, 0), new DateTime(1982, 5, 9, 8, 0, 0),
                "Nhập kho B CT", fx.WhBId, fx.ProdXntCtId, 11m, 0m, 5000m, 0, null);
        }

        private static void SeedB4TheKhoOrders(string db, ReportSqlB4Fixture fx)
        {
            // Tồn đầu = 10; trong kỳ: TK-P1 (+5, 05/05 08:00), TK-P2 (-3 Bán hàng, 05/05 09:00), TK-P3 (-2 Xuất vật tư, 10/05 15:00) -> cuối = 10.
            // Chèn TK-P2 trước TK-P1 để chứng minh SQL ORDER BY NGAY, TIMECREATED sắp đúng theo TIMECREATED.
            SeedB4SingleLineDoc(db, fx, "B4-THE-OPEN", 1, 0, 30, new DateTime(1982, 4, 20, 9, 0, 0), new DateTime(1982, 4, 20, 9, 0, 0),
                "Nhập đầu kỳ thẻ kho", fx.WhAId, fx.ProdTheKhoId, 10m, 0m, 9000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "TK-P2", 0, 30, 30, new DateTime(1982, 5, 5, 0, 0, 0), new DateTime(1982, 5, 5, 9, 0, 0),
                "Bill bán gốc", fx.WhAId, fx.ProdTheKhoId, 0m, 3m, 9000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "TK-P1", 1, 0, 30, new DateTime(1982, 5, 5, 0, 0, 0), new DateTime(1982, 5, 5, 8, 0, 0),
                "Nhập bổ sung B4", fx.WhAId, fx.ProdTheKhoId, 5m, 0m, 9000m, 0, null);
            SeedB4SingleLineDoc(db, fx, "TK-P3", 0, 30, 30, new DateTime(1982, 5, 10, 15, 0, 0), new DateTime(1982, 5, 10, 15, 0, 0),
                "Bill XVT gốc", fx.WhAId, fx.ProdTheKhoId, 0m, 2m, 9000m, 30, null);
            // Nhiễu: bill chưa TT, phiếu STATUS=0, phiếu 00:30 hôm sau.
            SeedB4SingleLineDoc(db, fx, "TK-UNP", 0, 0, 30, new DateTime(1982, 5, 6, 10, 0, 0), new DateTime(1982, 5, 6, 10, 0, 0),
                "Chưa TT", fx.WhAId, fx.ProdTheKhoId, 0m, 4m, 0m, 0, null);
            SeedB4SingleLineDoc(db, fx, "TK-ST0", 1, 0, 0, new DateTime(1982, 5, 7, 10, 0, 0), new DateTime(1982, 5, 7, 10, 0, 0),
                "Status 0", fx.WhAId, fx.ProdTheKhoId, 7m, 0m, 0m, 0, null);
            SeedB4SingleLineDoc(db, fx, "TK-NEXT", 1, 0, 30, new DateTime(1982, 5, 11, 0, 30, 0), new DateTime(1982, 5, 11, 0, 30, 0),
                "Hôm sau 00h30", fx.WhAId, fx.ProdTheKhoId, 88m, 0m, 9000m, 0, null);
        }

        private static void SeedB4HsdOrders(string db, ReportSqlB4Fixture fx)
        {
            // Lô 1: HSD trước kỳ (25/04), SL 4.
            SeedB4SingleLineDoc(db, fx, "B4-HSD-1", 1, 0, 30, new DateTime(1982, 5, 2, 9, 0, 0), new DateTime(1982, 5, 2, 9, 0, 0),
                "HSD lô 1", fx.WhAId, fx.ProdHsdId, 4m, 0m, 7000m, 0, new DateTime(1982, 4, 25, 0, 0, 0));
            // Lô 2: NGAY & HSD lúc 15:00 đúng ngày chọn (10/05 15:00), SL 6.
            SeedB4SingleLineDoc(db, fx, "B4-HSD-2", 1, 0, 30, new DateTime(1982, 5, 10, 15, 0, 0), new DateTime(1982, 5, 10, 15, 0, 0),
                "HSD lô 2 15h", fx.WhAId, fx.ProdHsdId, 6m, 0m, 7000m, 0, new DateTime(1982, 5, 10, 15, 0, 0));
            // Lô 3: HSD đúng mốc 0 giờ ngày hôm sau (11/05 00:00) -> HSD-HET phải gồm, HSD-THEO không gồm.
            SeedB4SingleLineDoc(db, fx, "B4-HSD-3", 1, 0, 30, new DateTime(1982, 5, 3, 9, 0, 0), new DateTime(1982, 5, 3, 9, 0, 0),
                "HSD lô 3 00h", fx.WhAId, fx.ProdHsdId, 5m, 0m, 7000m, 0, new DateTime(1982, 5, 11, 0, 0, 0));
            // Lô 4: HSD 00:30 ngày hôm sau (11/05 00:30) -> HSD-HET và HSD-THEO đều bỏ, HSD-TON có (vì NGAY 03/05).
            SeedB4SingleLineDoc(db, fx, "B4-HSD-4", 1, 0, 30, new DateTime(1982, 5, 3, 10, 0, 0), new DateTime(1982, 5, 3, 10, 0, 0),
                "HSD lô 4 00h30", fx.WhAId, fx.ProdHsdId, 8m, 0m, 7000m, 0, new DateTime(1982, 5, 11, 0, 30, 0));
            // Lô 5: NGAY lúc 00:30 ngày hôm sau (11/05 00:30), HSD 01/06 -> HSD-TON phải bỏ!
            SeedB4SingleLineDoc(db, fx, "B4-HSD-5", 1, 0, 30, new DateTime(1982, 5, 11, 0, 30, 0), new DateTime(1982, 5, 11, 0, 30, 0),
                "HSD lô 5 sau ngày", fx.WhAId, fx.ProdHsdId, 9m, 0m, 7000m, 0, new DateTime(1982, 6, 1, 0, 0, 0));
            // Lô 6: HANSUDUNG NULL -> cả 3 báo cáo HSD đều bỏ.
            SeedB4SingleLineDoc(db, fx, "B4-HSD-NULL", 1, 0, 30, new DateTime(1982, 5, 4, 9, 0, 0), new DateTime(1982, 5, 4, 9, 0, 0),
                "HSD lô null", fx.WhAId, fx.ProdHsdId, 3m, 0m, 7000m, 0, null);
        }

        private static void InsertB4Product(
            string db, string id, string code, string name, string unitId, string groupId,
            string loaiMatHangId, decimal giaVon, decimal giaBan, decimal tonToiThieu, decimal tonToiDa,
            decimal quyDoi, int coHanSuDung)
        {
            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DNHOMMATHANGID, DLOAIMATHANGID, " +
                "GIAVON, GIABAN, TONTOITHIEU, TONTOIDA, QUYDOI, COHANSUDUNG, STATUS, USERCREATEDID) " +
                "VALUES (@I, @C, @N, @U, @G, @L, @GV, @GB, @TMIN, @TMAX, @QD, @HSD, 30, 'selftest')",
                "@I", id, "@C", code, "@N", name, "@U", unitId, "@G", groupId, "@L", loaiMatHangId,
                "@GV", giaVon, "@GB", giaBan, "@TMIN", tonToiThieu, "@TMAX", tonToiDa,
                "@QD", quyDoi, "@HSD", coHanSuDung);
        }

        private static void SeedB4SingleLineDoc(
            string db, ReportSqlB4Fixture fx, string docName, int loai, int paidFlag, int status,
            DateTime ngay, DateTime timeCreated, string dienGiai, string warehouseId, string productId,
            decimal slNhap, decimal slXuat, decimal giaVon, int xuatVatTu, DateTime? hanSuDung)
        {
            string orderId = DbHelper.NewId();
            string lineId = DbHelper.NewId();
            fx.OrderIds.Add(orderId);
            fx.LineIds.Add(lineId);

            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, NGAY, LOAI, DATHANHTOAN, STATUS, DIENGIAI, TIMECREATED, DCUAHANGID, USERCREATEDID) " +
                "VALUES (@I, @N, @D, @L, @P, @S, @DG, @TC, @CH, 'selftest')",
                "@I", orderId, "@N", docName, "@D", ngay, "@L", loai, "@P", paidFlag,
                "@S", status, "@DG", dienGiai ?? "", "@TC", timeCreated, "@CH", fx.StoreId);

            BookingExec(db,
                "INSERT INTO TDONHANGCHITIET (ID, TDONHANGID, DMATHANGID, DKHOHANGID, SLNHAP, SLXUAT, " +
                "SLNHAPCHUAQUYDOI, SLXUATCHUAQUYDOI, GIAVON, HANSUDUNG, XUATVATTU, COMBOPARENTID, TIMECREATED, STATUS, USERCREATEDID) " +
                "VALUES (@I, @O, @P, @W, @SN, @SX, @SN, @SX, @GV, @HSD, @XVT, '', @TC, 30, 'selftest')",
                "@I", lineId, "@O", orderId, "@P", productId, "@W", warehouseId,
                "@SN", slNhap, "@SX", slXuat, "@GV", giaVon,
                "@HSD", hanSuDung.HasValue ? (object)hanSuDung.Value : null,
                "@XVT", xuatVatTu, "@TC", timeCreated);
        }

        private static void CleanupReportSqlB4Fixture(string db, ReportSqlB4Fixture fx)
        {
            foreach (string id in fx.LineIds)
                SafeDeleteById(db, "TDONHANGCHITIET", id);
            foreach (string id in fx.OrderIds)
                SafeDeleteById(db, "TDONHANG", id);

            SafeDeleteById(db, "DMATHANG", fx.ProdTonId);
            SafeDeleteById(db, "DMATHANG", fx.ProdMatId);
            SafeDeleteById(db, "DMATHANG", fx.ProdZeroId);
            SafeDeleteById(db, "DMATHANG", fx.ProdOtherTypeId);
            SafeDeleteById(db, "DMATHANG", fx.ProdXntId);
            SafeDeleteById(db, "DMATHANG", fx.ProdXntCtId);
            SafeDeleteById(db, "DMATHANG", fx.ProdTheKhoId);
            SafeDeleteById(db, "DMATHANG", fx.ProdHsdId);

            SafeDeleteById(db, "DNHOMMATHANG", fx.Group1Id);
            SafeDeleteById(db, "DNHOMMATHANG", fx.Group2Id);
            SafeDeleteById(db, "DDONVITINH", fx.UnitId);
            SafeDeleteById(db, "DKHOHANG", fx.WhAId);
            SafeDeleteById(db, "DKHOHANG", fx.WhBId);
            SafeDeleteById(db, "DCUAHANG", fx.StoreId);
        }
    }
}
