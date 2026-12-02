using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Dữ liệu mẫu cô lập (tháng 05/1962, không trùng B1–B5) cho bộ selftest báo cáo kho tự sinh đợt B6
    /// (B6-1 … B6-9) và hàm dọn sạch toàn bộ bản ghi đã chèn.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class ReportAutoB6Fixture
        {
            public readonly DateTime PeriodFrom = new DateTime(1962, 5, 1);
            public readonly DateTime PeriodTo = new DateTime(1962, 5, 31);
            public readonly DateTime Day10 = new DateTime(1962, 5, 10);
            public readonly DateTime Day20 = new DateTime(1962, 5, 20);
            public readonly DateTime Day25 = new DateTime(1962, 5, 25);

            public string StoreId;
            public string WhSrcId;
            public string WhSrcName;
            public string WhDstId;
            public string WhDstName;

            public string Supp1Id;
            public string Supp1Name;
            public string Supp2Id;
            public string Supp2Name;

            public string EmpOutId;
            public string EmpOutName;
            public string EmpInId;
            public string EmpInName;

            public string UnitId;
            public string ProdGrp1Id;
            public string ProdGrp2Id;

            public string ProdGoodsId;
            public string ProdGoodsName;
            public string ProdMatId;
            public string ProdMatName;
            public string ProdServiceId;
            public string ProdServiceName;

            public string Pn10ANumber;
            public string Pn10BNumber;
            public string PnSt0Number;
            public string Pn25Number;

            public string Px10ANumber;
            public string Px10BNumber;
            public string PxSt0Number;
            public string Px25Number;

            public string Ck10ANumber;
            public string Ck10BNumber;
            public string CkSt0Number;
            public string Ck25Number;

            public string Kk10ANumber;
            public string Kk10BNumber;
            public string KkSt0Number;
            public string Kk25Number;

            public string Xb10ANumber;
            public string Xb10BNumber;
            public string XbUnpaidNumber;
            public string XbSt0Number;
            public string Xb25Number;

            public readonly List<string> OrderIds = new List<string>();
            public readonly List<string> LineIds = new List<string>();
        }

        private static ReportAutoB6Fixture SeedReportAutoB6Fixture(string db)
        {
            string tag = DbHelper.NewId().Substring(0, 6).ToUpperInvariant();
            DateTime now = DbHelper.Now();

            var fx = new ReportAutoB6Fixture
            {
                StoreId = DbHelper.NewId(),
                WhSrcId = DbHelper.NewId(),
                WhSrcName = "Kho Xuat B6 " + tag,
                WhDstId = DbHelper.NewId(),
                WhDstName = "Kho Nhap B6 " + tag,

                Supp1Id = DbHelper.NewId(),
                Supp1Name = "NCC B6 Mot " + tag,
                Supp2Id = DbHelper.NewId(),
                Supp2Name = "NCC B6 Hai " + tag,

                EmpOutId = DbHelper.NewId(),
                EmpOutName = "NV Xuat B6 " + tag,
                EmpInId = DbHelper.NewId(),
                EmpInName = "NV Nhap B6 " + tag,

                UnitId = DbHelper.NewId(),
                ProdGrp1Id = DbHelper.NewId(),
                ProdGrp2Id = DbHelper.NewId(),

                ProdGoodsId = DbHelper.NewId(),
                ProdGoodsName = "B6 Hang Hoa " + tag,
                ProdMatId = DbHelper.NewId(),
                ProdMatName = "B6 Nguyen Lieu " + tag,
                ProdServiceId = DbHelper.NewId(),
                ProdServiceName = "B6 Dich Vu " + tag,

                Pn10ANumber = "B6-PN10A-" + tag,
                Pn10BNumber = "B6-PN10B-" + tag,
                PnSt0Number = "B6-PNST0-" + tag,
                Pn25Number = "B6-PN25-" + tag,

                Px10ANumber = "B6-PX10A-" + tag,
                Px10BNumber = "B6-PX10B-" + tag,
                PxSt0Number = "B6-PXST0-" + tag,
                Px25Number = "B6-PX25-" + tag,

                Ck10ANumber = "B6-CK10A-" + tag,
                Ck10BNumber = "B6-CK10B-" + tag,
                CkSt0Number = "B6-CKST0-" + tag,
                Ck25Number = "B6-CK25-" + tag,

                Kk10ANumber = "B6-KK10A-" + tag,
                Kk10BNumber = "B6-KK10B-" + tag,
                KkSt0Number = "B6-KKST0-" + tag,
                Kk25Number = "B6-KK25-" + tag,

                Xb10ANumber = "B6-XB10A-" + tag,
                Xb10BNumber = "B6-XB10B-" + tag,
                XbUnpaidNumber = "B6-XBUNP-" + tag,
                XbSt0Number = "B6-XBST0-" + tag,
                Xb25Number = "B6-XB25-" + tag
            };

            BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.StoreId, "@N", "CH B6 " + tag);
            BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @S, 30, 'selftest', @T)",
                "@I", fx.WhSrcId, "@N", fx.WhSrcName, "@S", fx.StoreId, "@T", now);
            BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @S, 30, 'selftest', @T)",
                "@I", fx.WhDstId, "@N", fx.WhDstName, "@S", fx.StoreId, "@T", now);

            BookingExec(db, "INSERT INTO DNHACUNGCAP (ID, MANHACUNGCAP, NAME, STATUS, USERCREATEDID) VALUES (@I, @C, @N, 30, 'selftest')",
                "@I", fx.Supp1Id, "@C", "NCCB61_" + tag, "@N", fx.Supp1Name);
            BookingExec(db, "INSERT INTO DNHACUNGCAP (ID, MANHACUNGCAP, NAME, STATUS, USERCREATEDID) VALUES (@I, @C, @N, 30, 'selftest')",
                "@I", fx.Supp2Id, "@C", "NCCB62_" + tag, "@N", fx.Supp2Name);

            BookingExec(db, "INSERT INTO DNHANVIEN (ID, CODE, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, 30, 'selftest', @T)",
                "@I", fx.EmpOutId, "@C", "NVB6X_" + tag, "@N", fx.EmpOutName, "@T", now);
            BookingExec(db, "INSERT INTO DNHANVIEN (ID, CODE, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, 30, 'selftest', @T)",
                "@I", fx.EmpInId, "@C", "NVB6N_" + tag, "@N", fx.EmpInName, "@T", now);

            BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.UnitId, "@N", "Hop B6");
            BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, PARENTID, DLOAIDOID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, '', '0', 30, 'selftest', @T)",
                "@I", fx.ProdGrp1Id, "@N", "NMH B6 1 " + tag, "@T", now);
            BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, PARENTID, DLOAIDOID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, '', '4', 30, 'selftest', @T)",
                "@I", fx.ProdGrp2Id, "@N", "NMH B6 2 " + tag, "@T", now);

            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DNHOMMATHANGID, DLOAIMATHANGID, GIANHAP, GIABAN, GIAVON, STATUS, USERCREATEDID) " +
                "VALUES (@I, @C, @N, @U, @G, '0', 20000, 50000, 15000, 30, 'selftest')",
                "@I", fx.ProdGoodsId, "@C", "B6HH_" + tag, "@N", fx.ProdGoodsName, "@U", fx.UnitId, "@G", fx.ProdGrp1Id);
            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DNHOMMATHANGID, DLOAIMATHANGID, GIANHAP, GIABAN, GIAVON, STATUS, USERCREATEDID) " +
                "VALUES (@I, @C, @N, @U, @G, '2', 12000, 0, 7000, 30, 'selftest')",
                "@I", fx.ProdMatId, "@C", "B6NL_" + tag, "@N", fx.ProdMatName, "@U", fx.UnitId, "@G", fx.ProdGrp2Id);
            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DNHOMMATHANGID, DLOAIMATHANGID, GIANHAP, GIABAN, GIAVON, STATUS, USERCREATEDID) " +
                "VALUES (@I, @C, @N, @U, @G, '1', 5000, 10000, 9000, 30, 'selftest')",
                "@I", fx.ProdServiceId, "@C", "B6DV_" + tag, "@N", fx.ProdServiceName, "@U", fx.UnitId, "@G", fx.ProdGrp1Id);

            SeedB6PurchaseDocs(db, fx);
            SeedB6OtherOutDocs(db, fx);
            SeedB6TransferDocs(db, fx);
            SeedB6StockTakeDocs(db, fx);
            SeedB6SalesOutDocs(db, fx);

            return fx;
        }

        private static void SeedB6PurchaseDocs(string db, ReportAutoB6Fixture fx)
        {
            // 10/05 10:00: NCC1, WhDst, EmpIn, ProdGoods SL=4, DG=20.000, TT=80.000; Thue=3.000, Phi=2.000 -> TongCong=85.000.
            string pn10A = InsertB6Order(db, fx, fx.Pn10ANumber, new DateTime(1962, 5, 10, 10, 0, 0),
                1, 0, 30, 85000m, 80000m, 0m, 3000m, 2000m,
                null, fx.WhDstId, null, fx.EmpInId, fx.Supp1Id);
            InsertB6Line(db, fx, pn10A, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhDstId,
                4m, 0m, 0m, 0m, 20000m, 80000m, 15000m, 0);

            // 10/05 15:00: NCC2, WhSrc, EmpOut, ProdGoods SL=6, DG=25.000, TT=150.000 -> TongCong=150.000.
            // Tổng ngày 10/05: TongCong=235.000; mặt hàng ProdGoods: SUM(SLNHAP)=10, SUM(DONGIA)=45.000, SUM(THANHTIEN)=230.000.
            string pn10B = InsertB6Order(db, fx, fx.Pn10BNumber, new DateTime(1962, 5, 10, 15, 0, 0),
                1, 0, 30, 150000m, 150000m, 0m, 0m, 0m,
                null, fx.WhSrcId, null, fx.EmpOutId, fx.Supp2Id);
            InsertB6Line(db, fx, pn10B, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                6m, 0m, 0m, 0m, 25000m, 150000m, 15000m, 0);

            // 20/05 STATUS=0 (phải bị loại bởi D2).
            string pnSt0 = InsertB6Order(db, fx, fx.PnSt0Number, new DateTime(1962, 5, 20, 10, 0, 0),
                1, 0, 0, 77000m, 77000m, 0m, 0m, 0m,
                null, fx.WhDstId, null, fx.EmpInId, fx.Supp1Id);
            InsertB6Line(db, fx, pnSt0, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhDstId,
                7m, 0m, 0m, 0m, 11000m, 77000m, 11000m, 0);

            // 25/05 15:00 (kiểm D3 đến cuối ngày).
            string pn25 = InsertB6Order(db, fx, fx.Pn25Number, new DateTime(1962, 5, 25, 15, 0, 0),
                1, 0, 30, 30000m, 30000m, 0m, 0m, 0m,
                null, fx.WhDstId, null, fx.EmpInId, fx.Supp1Id);
            InsertB6Line(db, fx, pn25, fx.ProdMatId, fx.ProdMatName, fx.WhDstId,
                2m, 0m, 0m, 0m, 15000m, 30000m, 7000m, 0);
        }

        private static void SeedB6OtherOutDocs(string db, ReportAutoB6Fixture fx)
        {
            string px10A = InsertB6Order(db, fx, fx.Px10ANumber, new DateTime(1962, 5, 10, 10, 0, 0),
                2, 0, 30, 54000m, 54000m, 0m, 0m, 0m,
                fx.WhSrcId, null, fx.EmpOutId, null, null);
            InsertB6Line(db, fx, px10A, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                0m, 3m, 0m, 0m, 18000m, 54000m, 15000m, 0);

            string px10B = InsertB6Order(db, fx, fx.Px10BNumber, new DateTime(1962, 5, 10, 15, 0, 0),
                2, 0, 30, 24000m, 24000m, 0m, 0m, 0m,
                fx.WhDstId, null, fx.EmpInId, null, null);
            InsertB6Line(db, fx, px10B, fx.ProdMatId, fx.ProdMatName, fx.WhDstId,
                0m, 2m, 0m, 0m, 12000m, 24000m, 7000m, 0);

            string pxSt0 = InsertB6Order(db, fx, fx.PxSt0Number, new DateTime(1962, 5, 20, 11, 0, 0),
                2, 0, 0, 66000m, 66000m, 0m, 0m, 0m,
                fx.WhSrcId, null, fx.EmpOutId, null, null);
            InsertB6Line(db, fx, pxSt0, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                0m, 6m, 0m, 0m, 11000m, 66000m, 11000m, 0);

            string px25 = InsertB6Order(db, fx, fx.Px25Number, new DateTime(1962, 5, 25, 15, 0, 0),
                2, 0, 30, 18000m, 18000m, 0m, 0m, 0m,
                fx.WhSrcId, null, fx.EmpOutId, null, null);
            InsertB6Line(db, fx, px25, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                0m, 1m, 0m, 0m, 18000m, 18000m, 15000m, 0);
        }

        private static void SeedB6TransferDocs(string db, ReportAutoB6Fixture fx)
        {
            // 10/05 10:00: WhSrc -> WhDst, EmpOut -> EmpIn; 1 dòng nhập (SLNHAP=5) + 1 dòng xuất đối ứng (SLXUAT=5, SLNHAP=0).
            string ck10A = InsertB6Order(db, fx, fx.Ck10ANumber, new DateTime(1962, 5, 10, 10, 0, 0),
                3, 0, 30, 90000m, 90000m, 0m, 0m, 0m,
                fx.WhSrcId, fx.WhDstId, fx.EmpOutId, fx.EmpInId, null);
            InsertB6Line(db, fx, ck10A, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhDstId,
                5m, 0m, 0m, 0m, 18000m, 90000m, 15000m, 0);
            InsertB6Line(db, fx, ck10A, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                0m, 5m, 0m, 0m, 18000m, 0m, 15000m, 0);

            // 10/05 15:00: chiều ngược lại WhDst -> WhSrc, EmpIn -> EmpOut, SLNHAP=2.
            string ck10B = InsertB6Order(db, fx, fx.Ck10BNumber, new DateTime(1962, 5, 10, 15, 0, 0),
                3, 0, 30, 40000m, 40000m, 0m, 0m, 0m,
                fx.WhDstId, fx.WhSrcId, fx.EmpInId, fx.EmpOutId, null);
            InsertB6Line(db, fx, ck10B, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                2m, 0m, 0m, 0m, 20000m, 40000m, 15000m, 0);
            InsertB6Line(db, fx, ck10B, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhDstId,
                0m, 2m, 0m, 0m, 20000m, 0m, 15000m, 0);

            string ckSt0 = InsertB6Order(db, fx, fx.CkSt0Number, new DateTime(1962, 5, 20, 12, 0, 0),
                3, 0, 0, 55000m, 55000m, 0m, 0m, 0m,
                fx.WhSrcId, fx.WhDstId, fx.EmpOutId, fx.EmpInId, null);
            InsertB6Line(db, fx, ckSt0, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhDstId,
                5m, 0m, 0m, 0m, 11000m, 55000m, 11000m, 0);

            string ck25 = InsertB6Order(db, fx, fx.Ck25Number, new DateTime(1962, 5, 25, 15, 0, 0),
                3, 0, 30, 36000m, 36000m, 0m, 0m, 0m,
                fx.WhSrcId, fx.WhDstId, fx.EmpOutId, fx.EmpInId, null);
            InsertB6Line(db, fx, ck25, fx.ProdMatId, fx.ProdMatName, fx.WhDstId,
                3m, 0m, 0m, 0m, 12000m, 36000m, 7000m, 0);
        }

        private static void SeedB6StockTakeDocs(string db, ReportAutoB6Fixture fx)
        {
            string kk10A = InsertB6Order(db, fx, fx.Kk10ANumber, new DateTime(1962, 5, 10, 10, 0, 0),
                4, 0, 30, 0m, 0m, 0m, 0m, 0m,
                fx.WhSrcId, fx.WhSrcId, fx.EmpOutId, fx.EmpInId, null);
            InsertB6Line(db, fx, kk10A, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                2m, 0m, 12m, 10m, 0m, 0m, 15000m, 0);

            string kk10B = InsertB6Order(db, fx, fx.Kk10BNumber, new DateTime(1962, 5, 10, 15, 0, 0),
                4, 0, 30, 0m, 0m, 0m, 0m, 0m,
                fx.WhDstId, fx.WhDstId, fx.EmpInId, fx.EmpOutId, null);
            InsertB6Line(db, fx, kk10B, fx.ProdMatId, fx.ProdMatName, fx.WhDstId,
                0m, 3m, 8m, 11m, 0m, 0m, 7000m, 0);

            string kkSt0 = InsertB6Order(db, fx, fx.KkSt0Number, new DateTime(1962, 5, 20, 13, 0, 0),
                4, 0, 0, 0m, 0m, 0m, 0m, 0m,
                fx.WhSrcId, fx.WhSrcId, fx.EmpOutId, fx.EmpInId, null);
            InsertB6Line(db, fx, kkSt0, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                9m, 0m, 19m, 10m, 0m, 0m, 15000m, 0);

            string kk25 = InsertB6Order(db, fx, fx.Kk25Number, new DateTime(1962, 5, 25, 15, 0, 0),
                4, 0, 30, 0m, 0m, 0m, 0m, 0m,
                fx.WhSrcId, fx.WhSrcId, fx.EmpOutId, fx.EmpInId, null);
            InsertB6Line(db, fx, kk25, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                1m, 0m, 11m, 10m, 0m, 0m, 15000m, 0);
        }

        private static void SeedB6SalesOutDocs(string db, ReportAutoB6Fixture fx)
        {
            // Bill 10/05 10:00: ProdGoods (loại 0, SL=3, GV=15k -> 45k), ProdMat (loại 2, XVT=30, SL=4, GV=7k -> 28k),
            // ProdService (loại 1 -> bị loại khỏi báo cáo xuất bán).
            string xb10A = InsertB6Order(db, fx, fx.Xb10ANumber, new DateTime(1962, 5, 10, 10, 0, 0),
                0, 30, 30, 200000m, 200000m, 0m, 0m, 0m,
                fx.WhSrcId, null, fx.EmpOutId, null, null);
            InsertB6Line(db, fx, xb10A, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                0m, 3m, 0m, 0m, 50000m, 150000m, 15000m, 0);
            InsertB6Line(db, fx, xb10A, fx.ProdMatId, fx.ProdMatName, fx.WhSrcId,
                0m, 4m, 0m, 0m, 0m, 0m, 7000m, 30);
            InsertB6Line(db, fx, xb10A, fx.ProdServiceId, fx.ProdServiceName, fx.WhSrcId,
                0m, 5m, 0m, 0m, 10000m, 50000m, 9000m, 0);

            // Bill 10/05 15:00: ProdGoods SL=2, GV=15k -> 30k. Tổng xuất bán 10/05 = 45k + 28k + 30k = 103.000.
            string xb10B = InsertB6Order(db, fx, fx.Xb10BNumber, new DateTime(1962, 5, 10, 15, 0, 0),
                0, 30, 30, 100000m, 100000m, 0m, 0m, 0m,
                fx.WhDstId, null, fx.EmpInId, null, null);
            InsertB6Line(db, fx, xb10B, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhDstId,
                0m, 2m, 0m, 0m, 50000m, 100000m, 15000m, 0);

            // Bill chưa thanh toán (DATHANHTOAN = 0) -> bị loại khỏi xuất bán.
            string xbUnp = InsertB6Order(db, fx, fx.XbUnpaidNumber, new DateTime(1962, 5, 10, 16, 0, 0),
                0, 0, 30, 99000m, 99000m, 0m, 0m, 0m,
                fx.WhSrcId, null, fx.EmpOutId, null, null);
            InsertB6Line(db, fx, xbUnp, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                0m, 9m, 0m, 0m, 11000m, 99000m, 15000m, 0);

            // Bill STATUS = 0 -> bị loại bởi D2.
            string xbSt0 = InsertB6Order(db, fx, fx.XbSt0Number, new DateTime(1962, 5, 20, 14, 0, 0),
                0, 30, 0, 88000m, 88000m, 0m, 0m, 0m,
                fx.WhSrcId, null, fx.EmpOutId, null, null);
            InsertB6Line(db, fx, xbSt0, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                0m, 8m, 0m, 0m, 11000m, 88000m, 11000m, 0);

            // Bill 25/05 15:00 (kiểm D3).
            string xb25 = InsertB6Order(db, fx, fx.Xb25Number, new DateTime(1962, 5, 25, 15, 0, 0),
                0, 30, 30, 50000m, 50000m, 0m, 0m, 0m,
                fx.WhSrcId, null, fx.EmpOutId, null, null);
            InsertB6Line(db, fx, xb25, fx.ProdGoodsId, fx.ProdGoodsName, fx.WhSrcId,
                0m, 1m, 0m, 0m, 50000m, 50000m, 15000m, 0);
        }

        private static string InsertB6Order(
            string db, ReportAutoB6Fixture fx, string name, DateTime ngay, int loai, int daThanhToan, int status,
            decimal tongCong, decimal tienHang, decimal tienGiamGia, decimal tienThue, decimal phiVanChuyen,
            string whOutId, string whInId, string empOutId, string empInId, string suppId)
        {
            string id = DbHelper.NewId();
            fx.OrderIds.Add(id);
            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, NGAY, LOAI, DATHANHTOAN, STATUS, " +
                "TONGCONG, TIENHANG, TIENGIAMGIA, TILEGIAMGIA, TIENTHUE, TILETHUE, PHIVANCHUYEN, " +
                "DIENGIAI, NOTE, DKHOXUATID, DKHONHAPID, DNHANVIENXUATID, DNHANVIENNHAPID, " +
                "DNHACUNGCAPID, DCUAHANGID, TIMECREATED, USERCREATEDID) " +
                "VALUES (@I, @N, @NG, @L, @P, @S, @TC, @TH, @GG, 0, @TT, 0, @PVC, " +
                "@DG, @NT, @WO, @WI, @EO, @EI, @SUP, @CH, @NG, 'selftest')",
                "@I", id, "@N", name, "@NG", ngay, "@L", loai, "@P", daThanhToan, "@S", status,
                "@TC", tongCong, "@TH", tienHang, "@GG", tienGiamGia, "@TT", tienThue, "@PVC", phiVanChuyen,
                "@DG", "Dien giai " + name, "@NT", "Ghi chu " + name,
                "@WO", whOutId, "@WI", whInId, "@EO", empOutId, "@EI", empInId,
                "@SUP", suppId, "@CH", fx.StoreId);
            return id;
        }

        private static void InsertB6Line(
            string db, ReportAutoB6Fixture fx, string orderId, string prodId, string tenHang, string whId,
            decimal slNhap, decimal slXuat, decimal slThucTe, decimal slHeThong,
            decimal donGia, decimal thanhTien, decimal giaVon, int xuatVatTu)
        {
            string id = DbHelper.NewId();
            fx.LineIds.Add(id);
            BookingExec(db,
                "INSERT INTO TDONHANGCHITIET (ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, DKHOHANGID, " +
                "SLNHAP, SLXUAT, SLNHAPCHUAQUYDOI, SLXUATCHUAQUYDOI, SLTHUCTE, SLHETHONG, " +
                "DONGIA, THANHTIEN, GIAVON, XUATVATTU, COMBOPARENTID, STATUS, TIMECREATED, USERCREATEDID) " +
                "VALUES (@I, @O, @P, @TH, @U, @W, @SN, @SX, @SN, @SX, @SLTT, @SLHT, " +
                "@DG, @TT, @GV, @XVT, '', 30, @TC, 'selftest')",
                "@I", id, "@O", orderId, "@P", prodId, "@TH", tenHang, "@U", fx.UnitId, "@W", whId,
                "@SN", slNhap, "@SX", slXuat, "@SLTT", slThucTe, "@SLHT", slHeThong,
                "@DG", donGia, "@TT", thanhTien, "@GV", giaVon, "@XVT", xuatVatTu, "@TC", DbHelper.Now());
        }

        private static void CleanupReportAutoB6Fixture(string db, ReportAutoB6Fixture fx)
        {
            foreach (string id in fx.LineIds)
                SafeDeleteById(db, "TDONHANGCHITIET", id);
            foreach (string id in fx.OrderIds)
                SafeDeleteById(db, "TDONHANG", id);

            SafeDeleteById(db, "DMATHANG", fx.ProdGoodsId);
            SafeDeleteById(db, "DMATHANG", fx.ProdMatId);
            SafeDeleteById(db, "DMATHANG", fx.ProdServiceId);
            SafeDeleteById(db, "DNHOMMATHANG", fx.ProdGrp1Id);
            SafeDeleteById(db, "DNHOMMATHANG", fx.ProdGrp2Id);
            SafeDeleteById(db, "DDONVITINH", fx.UnitId);

            SafeDeleteById(db, "DNHANVIEN", fx.EmpOutId);
            SafeDeleteById(db, "DNHANVIEN", fx.EmpInId);
            SafeDeleteById(db, "DNHACUNGCAP", fx.Supp1Id);
            SafeDeleteById(db, "DNHACUNGCAP", fx.Supp2Id);
            SafeDeleteById(db, "DKHOHANG", fx.WhSrcId);
            SafeDeleteById(db, "DKHOHANG", fx.WhDstId);
            SafeDeleteById(db, "DCUAHANG", fx.StoreId);
        }
    }
}
