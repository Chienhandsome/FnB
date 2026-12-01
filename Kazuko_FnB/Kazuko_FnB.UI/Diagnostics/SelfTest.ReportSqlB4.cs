using System;
using System.Data;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest số liệu báo cáo kho SQL đợt B4 (docs/specs/bao-cao/b4-kho.md):
    /// - B4-2: TONKHO (biên 15:00 / 00:30 hôm sau, lọc kho/nhóm, GIATRIVON/GIATRIBAN, bỏ tồn 0 &amp; bill chưa TT, giữ STATUS gốc).
    /// - B4-3: XNT (ví dụ 10.000 -> 12.000 ra 120.000 / 48.000 / 72.000; Ton=0 -> GiaVon=0; biên 15:00 / 00:30; @DNHOMHANGID).
    /// - B4-4: XNT-CT (đủ các cột LOAI 97/1/4/3/0/2 và XUATVATTU 0/30, không lọc ngày, lọc kho).
    /// - B4-5: THEKHO (TỒN ĐẦU KỲ, thứ tự NGAY/TIMECREATED, diễn giải Bán hàng/Xuất vật tư/DIENGIAI, tồn cộng dồn, TỒN CUỐI KỲ, lookup &amp; bắt buộc).
    /// - B4-6: HSD-TON, HSD-HET (gồm mốc 0 giờ ngày hôm sau), HSD-THEO (biên 15:00 / 00:30).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportSqlB4Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            ReportSqlB4Fixture fx = null;
            try
            {
                UserSession adminSession = CreateReportB0AdminSession(db);
                AppSession.Current = adminSession;
                var svc = new SqlReportService(db);

                fx = SeedReportSqlB4Fixture(db);

                ReportSqlB4_TestUiAndMenu_B4_1(db);
                ReportSqlB4_TestInventoryStock_B4_2(svc, adminSession, fx);
                ReportSqlB4_TestStockInOutSummary_B4_3(svc, adminSession, fx);
                ReportSqlB4_TestStockInOutDetail_B4_4(svc, adminSession, fx);
                ReportSqlB4_TestStockCard_B4_5(db, svc, adminSession, fx);
                ReportSqlB4_TestExpiryReports_B4_6(svc, adminSession, fx);
                ReportSqlB4_TestViewCostPermission_B4_7(db, svc, fx);
                ReportSqlB4_TestPreviewPrintTotalsAndExcel_B4_8(db, fx);
                ReportSqlB4_TestArchitectureAndDecimalTypes_B4_9(svc, adminSession, fx);
            }
            finally
            {
                if (fx != null)
                    CleanupReportSqlB4Fixture(db, fx);
                AppSession.Current = savedSession;
            }
        }

        private static void ReportSqlB4_TestInventoryStock_B4_2(
            SqlReportService svc, UserSession adminSession, ReportSqlB4Fixture fx)
        {
            // Kho A + Nhóm 1 đến 10/05/1982: ProdTonId tồn 14 (10 + 5[15h] - 3 + 2[ST0]; bỏ 100[00h30 hôm sau] & -7[chưa TT]),
            // GIATRIVON = 210.000, GIATRIBAN = 350.000; bỏ ProdZeroId (tồn 0) & ProdOtherTypeId (loại '1').
            bool whAGrp1Ok;
            string detailA;
            using (SqlReportResult rA = ExecB4ToDate(svc, adminSession, SqlReportCode.InventoryStock, fx.PeriodTo, fx.WhAId, fx.Group1Id))
            {
                DataRow rTon = FindRowByString(rA.Table, "MAHANG", fx.ProdTonCode);
                DataRow rZero = FindRowByString(rA.Table, "MAHANG", fx.ProdZeroCode);
                DataRow rOther = FindRowByString(rA.Table, "MAHANG", fx.ProdOtherTypeCode);
                whAGrp1Ok = rTon != null
                    && DbHelper.Dec(rTon["TON"]) == 14m
                    && DbHelper.Dec(rTon["GIAVON"]) == 15000m
                    && DbHelper.Dec(rTon["GIATRIVON"]) == 210000m
                    && DbHelper.Dec(rTon["GIABAN"]) == 25000m
                    && DbHelper.Dec(rTon["GIATRIBAN"]) == 350000m
                    && rZero == null
                    && rOther == null;
                detailA = "whA=" + (rTon == null ? "null" : (rTon["TON"] + "/" + rTon["GIATRIVON"] + "/" + rTon["GIATRIBAN"]))
                    + ", zeroGone=" + (rZero == null) + ", otherGone=" + (rOther == null);
            }

            // Kho B + Nhóm 1: ProdTonId tồn 6 (GIATRIVON 90.000, GIATRIBAN 150.000).
            bool whBGrp1Ok;
            using (SqlReportResult rB = ExecB4ToDate(svc, adminSession, SqlReportCode.InventoryStock, fx.PeriodTo, fx.WhBId, fx.Group1Id))
            {
                DataRow rTonB = FindRowByString(rB.Table, "MAHANG", fx.ProdTonCode);
                whBGrp1Ok = rB.Table.Rows.Count == 1
                    && rTonB != null
                    && DbHelper.Dec(rTonB["TON"]) == 6m
                    && DbHelper.Dec(rTonB["GIATRIVON"]) == 90000m
                    && DbHelper.Dec(rTonB["GIATRIBAN"]) == 150000m;
            }

            // Tất cả kho + Nhóm 2: có mặt hàng loại '2' (ProdMatId tồn 5).
            bool allWhGrp2Ok;
            using (SqlReportResult rAllG2 = ExecB4ToDate(svc, adminSession, SqlReportCode.InventoryStock, fx.PeriodTo, "", fx.Group2Id))
            {
                DataRow rMat = FindRowByString(rAllG2.Table, "MAHANG", fx.ProdMatCode);
                allWhGrp2Ok = rMat != null && DbHelper.Dec(rMat["TON"]) == 5m && DbHelper.Dec(rMat["GIATRIVON"]) == 40000m;
            }

            Check("B4-2 TONKHO: tồn đến ngày (tính 15:00, bỏ 00:30 hôm sau) theo kho/nhóm, GIATRIVON/GIATRIBAN đúng, bỏ tồn 0 & loại khác 0/2 & bill chưa TT",
                whAGrp1Ok && whBGrp1Ok && allWhGrp2Ok,
                SingleLine(detailA + ", whB=" + whBGrp1Ok + ", grp2Mat=" + allWhGrp2Ok));
        }

        private static void ReportSqlB4_TestStockInOutSummary_B4_3(
            SqlReportService svc, UserSession adminSession, ReportSqlB4Fixture fx)
        {
            // Truyền tham số nhóm bằng đúng tên @DNHOMHANGID như code.cs gốc.
            var req = new SqlReportRequest { Code = SqlReportCode.StockInOutSummary };
            req.ParamValues["@FromDate"] = fx.PeriodFrom;
            req.ParamValues["@ToDate"] = fx.PeriodTo;
            req.ParamValues["@DKHOHANGID"] = fx.WhAId;
            req.ParamValues["@DNHOMHANGID"] = fx.Group1Id;

            using (SqlReportResult res = svc.Execute(req, adminSession))
            {
                DataRow rXnt = FindRowByString(res.Table, "MAHANG", fx.ProdXntCode);
                DataRow rZero = FindRowByString(res.Table, "MAHANG", fx.ProdZeroCode);
                DataRow rOther = FindRowByString(res.Table, "MAHANG", fx.ProdOtherTypeCode);

                // Ví dụ chuẩn B4-3: nhập 10 (10.000) tháng trước, xuất 4 (12.000) lúc 15:00 ngày cuối ->
                // tồn đầu 10 (120.000), xuất 4 (48.000), tồn 6 (72.000); bỏ bill chưa TT, STATUS=0, 00:30 hôm sau (GIAVON 99.000).
                bool xntOk = rXnt != null
                    && DbHelper.Dec(rXnt["GIAVON"]) == 12000m
                    && DbHelper.Dec(rXnt["TONDAU"]) == 10m
                    && DbHelper.Dec(rXnt["GIATRITONDAU"]) == 120000m
                    && DbHelper.Dec(rXnt["NHAP"]) == 0m
                    && DbHelper.Dec(rXnt["GIATRINHAP"]) == 0m
                    && DbHelper.Dec(rXnt["XUAT"]) == 4m
                    && DbHelper.Dec(rXnt["GIATRIXUAT"]) == 48000m
                    && DbHelper.Dec(rXnt["TON"]) == 6m
                    && DbHelper.Dec(rXnt["GIATRITON"]) == 72000m;

                // ProdZeroId: NHAP 4, XUAT 4, TON 0 -> GIAVON phải = 0 và GIATRITON = 0.
                bool zeroTonOk = rZero != null
                    && DbHelper.Dec(rZero["NHAP"]) == 4m
                    && DbHelper.Dec(rZero["XUAT"]) == 4m
                    && DbHelper.Dec(rZero["TON"]) == 0m
                    && DbHelper.Dec(rZero["GIAVON"]) == 0m
                    && DbHelper.Dec(rZero["GIATRITON"]) == 0m
                    && DbHelper.Dec(rZero["GIATRINHAP"]) == 44000m
                    && DbHelper.Dec(rZero["GIATRIXUAT"]) == 44000m;

                Check("B4-3 XNT: ví dụ giá vốn 10.000->12.000 (120.000/48.000/72.000), Ton=0 -> GiaVon=0 & GiaTriTon=0, biên 15:00/00:30, lọc @DNHOMHANGID",
                    xntOk && zeroTonOk && rOther == null,
                    SingleLine("xnt=" + (rXnt == null ? "null" : (rXnt["GIAVON"] + "|" + rXnt["GIATRITONDAU"] + "|" + rXnt["GIATRIXUAT"] + "|" + rXnt["GIATRITON"]))
                        + ", zeroOk=" + zeroTonOk + ", otherGone=" + (rOther == null)));
            }
        }

        private static void ReportSqlB4_TestStockInOutDetail_B4_4(
            SqlReportService svc, UserSession adminSession, ReportSqlB4Fixture fx)
        {
            bool whAOk;
            string detailA;
            var reqA = new SqlReportRequest { Code = SqlReportCode.StockInOutDetail };
            reqA.ParamValues["@DKHOHANGID"] = fx.WhAId;
            using (SqlReportResult rA = svc.Execute(reqA, adminSession))
            {
                DataRow r = FindRowByString(rA.Table, "CODE", fx.ProdXntCtCode);
                DataRow rOther = FindRowByString(rA.Table, "CODE", fx.ProdOtherTypeCode);
                whAOk = r != null
                    && DbHelper.Dec(r["TONDAU"]) == 20m
                    && DbHelper.Dec(r["SLNHAPMUA"]) == 15m
                    && DbHelper.Dec(r["SLNHAPDIEUCHINH"]) == 3m
                    && DbHelper.Dec(r["SLNHAPCHUYENKHO"]) == 4m
                    && DbHelper.Dec(r["TONGNHAP"]) == 22m
                    && DbHelper.Dec(r["SLXUATBAN"]) == 7m
                    && DbHelper.Dec(r["SLXUATVATTU"]) == 2m
                    && DbHelper.Dec(r["SLXUATDIEUCHINH"]) == 1m
                    && DbHelper.Dec(r["SLXUATCHUYENKHO"]) == 5m
                    && DbHelper.Dec(r["SLXUATKHAC"]) == 6m
                    && DbHelper.Dec(r["TONGXUAT"]) == 21m
                    && DbHelper.Dec(r["TONKHO"]) == 21m
                    && rOther == null;
                detailA = r == null ? "missingA" : ("dau=" + r["TONDAU"] + ",nhap=" + r["TONGNHAP"] + ",xuat=" + r["TONGXUAT"] + ",ton=" + r["TONKHO"]);
            }

            bool whBOk;
            var reqB = new SqlReportRequest { Code = SqlReportCode.StockInOutDetail };
            reqB.ParamValues["@DKHOHANGID"] = fx.WhBId;
            using (SqlReportResult rB = svc.Execute(reqB, adminSession))
            {
                DataRow r = FindRowByString(rB.Table, "CODE", fx.ProdXntCtCode);
                whBOk = r != null
                    && DbHelper.Dec(r["TONDAU"]) == 0m
                    && DbHelper.Dec(r["SLNHAPMUA"]) == 11m
                    && DbHelper.Dec(r["TONGNHAP"]) == 11m
                    && DbHelper.Dec(r["TONGXUAT"]) == 0m
                    && DbHelper.Dec(r["TONKHO"]) == 11m;
            }

            Check("B4-4 XNT-CT: đúng từng cột LOAI (97/1/4/3/0/2) & XUATVATTU (0/30), không lọc ngày, lọc đúng kho A/B, bỏ loại khác 0/2",
                whAOk && whBOk,
                SingleLine(detailA + ", whB=" + whBOk));
        }

        private static void ReportSqlB4_TestStockCard_B4_5(
            string db, SqlReportService svc, UserSession adminSession, ReportSqlB4Fixture fx)
        {
            bool dataOk;
            string dataDetail;
            var req = new SqlReportRequest { Code = SqlReportCode.StockCard };
            req.ParamValues["@FromDate"] = fx.PeriodFrom;
            req.ParamValues["@ToDate"] = fx.PeriodTo;
            req.ParamValues["@DMATHANGID"] = fx.ProdTheKhoId;
            req.ParamValues["@DKHOHANGID"] = fx.WhAId;

            using (SqlReportResult res = svc.Execute(req, adminSession))
            {
                DataTable dt = res.Table;
                bool countOk = dt != null && dt.Rows.Count == 5;
                bool rowsOk = false;
                if (countOk)
                {
                    DataRow r0 = dt.Rows[0];
                    DataRow r1 = dt.Rows[1];
                    DataRow r2 = dt.Rows[2];
                    DataRow r3 = dt.Rows[3];
                    DataRow r4 = dt.Rows[4];

                    bool openOk = DbHelper.Int(r0["MODE"]) == -1
                        && DbHelper.Str(r0["DIENGIAI"]) == SqlReportB4PostProcessor.RowOpeningStock
                        && DbHelper.Dec(r0["SLTON"]) == 10m
                        && DbHelper.Dec(r0["GIATRITON"]) == 0m
                        && DbHelper.Dec(r0["GIATON"]) == 0m;
                    bool p1Ok = DbHelper.Int(r1["MODE"]) == 0
                        && DbHelper.Str(r1["SOPHIEU"]) == "TK-P1"
                        && DbHelper.Str(r1["DIENGIAI"]) == "Nhập bổ sung B4"
                        && DbHelper.Dec(r1["SLNHAP"]) == 5m && DbHelper.Dec(r1["SLXUAT"]) == 0m
                        && DbHelper.Dec(r1["SLTON"]) == 15m && DbHelper.Dec(r1["GIATON"]) == 0m;
                    bool p2Ok = DbHelper.Int(r2["MODE"]) == 0
                        && DbHelper.Str(r2["SOPHIEU"]) == "TK-P2"
                        && DbHelper.Str(r2["DIENGIAI"]) == "Bán hàng"
                        && DbHelper.Dec(r2["SLNHAP"]) == 0m && DbHelper.Dec(r2["SLXUAT"]) == 3m
                        && DbHelper.Dec(r2["SLTON"]) == 12m;
                    bool p3Ok = DbHelper.Int(r3["MODE"]) == 0
                        && DbHelper.Str(r3["SOPHIEU"]) == "TK-P3"
                        && DbHelper.Str(r3["DIENGIAI"]) == "Xuất vật tư"
                        && DbHelper.Dec(r3["SLNHAP"]) == 0m && DbHelper.Dec(r3["SLXUAT"]) == 2m
                        && DbHelper.Dec(r3["SLTON"]) == 10m;
                    bool closeOk = DbHelper.Int(r4["MODE"]) == 1
                        && DbHelper.Str(r4["DIENGIAI"]) == SqlReportB4PostProcessor.RowClosingStock
                        && DbHelper.Dec(r4["SLTON"]) == 10m
                        && DbHelper.Dec(r4["GIATON"]) == 0m;

                    rowsOk = openOk && p1Ok && p2Ok && p3Ok && closeOk;
                }
                dataOk = countOk && rowsOk;
                dataDetail = "rows=" + (dt == null ? -1 : dt.Rows.Count) + ", rowsOk=" + rowsOk;
            }

            // Kiểm tra UI của THEKHO: lookup Mặt hàng không có ProdOtherTypeId (loại '1'), có ProdTheKhoId & ProdMatId (loại '0'/'2');
            // để trống mặt hàng thì báo bắt buộc, không chạy truy vấn, không văng.
            string uiDetail;
            bool uiOk = VerifyStockCardLookupAndRequiredOnUi(db, adminSession, fx, out uiDetail);

            Check("B4-5 THEKHO: dòng tồn đầu/cuối, thứ tự NGAY+TIMECREATED, tồn cộng dồn, diễn giải đúng, lookup lọc loại 0/2 & chặn thiếu mặt hàng",
                dataOk && uiOk,
                SingleLine(dataDetail + ", ui=" + uiOk + "(" + uiDetail + ")"));
        }

        private static void ReportSqlB4_TestExpiryReports_B4_6(
            SqlReportService svc, UserSession adminSession, ReportSqlB4Fixture fx)
        {
            // 1) HSD-TON đến 10/05/1982: gồm 4 lô có NGAY <= 10/05 15:00 (SL 4, 6, 5, 8); bỏ lô 5 (NGAY 11/05 00:30) & lô 6 (HSD NULL).
            bool tonOk;
            string tonDetail;
            using (SqlReportResult rTon = ExecB4ToDate(svc, adminSession, SqlReportCode.ExpiryInventoryStock, fx.PeriodTo, fx.WhAId, fx.Group2Id))
            {
                bool has1 = HasHsdRow(rTon.Table, fx.ProdHsdCode, new DateTime(1982, 4, 25, 0, 0, 0), 4m);
                bool has2 = HasHsdRow(rTon.Table, fx.ProdHsdCode, new DateTime(1982, 5, 10, 15, 0, 0), 6m);
                bool has3 = HasHsdRow(rTon.Table, fx.ProdHsdCode, new DateTime(1982, 5, 11, 0, 0, 0), 5m);
                bool has4 = HasHsdRow(rTon.Table, fx.ProdHsdCode, new DateTime(1982, 5, 11, 0, 30, 0), 8m);
                bool no5 = !HasHsdRow(rTon.Table, fx.ProdHsdCode, new DateTime(1982, 6, 1, 0, 0, 0), 9m);
                tonOk = rTon.Table.Rows.Count == 4 && has1 && has2 && has3 && has4 && no5;
                tonDetail = "hsdTon=" + rTon.Table.Rows.Count + "(1=" + has1 + ",2=" + has2 + ",3=" + has3 + ",4=" + has4 + ",no5=" + no5 + ")";
            }

            // 2) HSD-HET đến 10/05/1982 (HANSUDUNG <= 11/05 00:00): gồm 3 lô (25/04, 10/05 15:00, 11/05 00:00); bỏ 11/05 00:30 & 01/06.
            bool hetOk;
            string hetDetail;
            using (SqlReportResult rHet = ExecB4ToDate(svc, adminSession, SqlReportCode.ExpiredStock, fx.PeriodTo, fx.WhAId, fx.Group2Id))
            {
                bool has1 = HasHsdRow(rHet.Table, fx.ProdHsdCode, new DateTime(1982, 4, 25, 0, 0, 0), 4m);
                bool has2 = HasHsdRow(rHet.Table, fx.ProdHsdCode, new DateTime(1982, 5, 10, 15, 0, 0), 6m);
                bool has3 = HasHsdRow(rHet.Table, fx.ProdHsdCode, new DateTime(1982, 5, 11, 0, 0, 0), 5m);
                hetOk = rHet.Table.Rows.Count == 3 && has1 && has2 && has3;
                hetDetail = "hsdHet=" + rHet.Table.Rows.Count + "(1=" + has1 + ",2=" + has2 + ",3=" + has3 + ")";
            }

            // 3) HSD-THEO kỳ 01/05..10/05/1982 (BETWEEN 01/05 00:00 AND 10/05 23:59:59): đúng 1 lô (10/05 15:00, SL 6).
            bool theoOk;
            string theoDetail;
            var reqTheo = new SqlReportRequest { Code = SqlReportCode.StockByExpiry };
            reqTheo.ParamValues["@FromDate"] = fx.PeriodFrom;
            reqTheo.ParamValues["@ToDate"] = fx.PeriodTo;
            reqTheo.ParamValues["@DKHOHANGID"] = fx.WhAId;
            reqTheo.ParamValues["@DNHOMMATHANGID"] = fx.Group2Id;
            using (SqlReportResult rTheo = svc.Execute(reqTheo, adminSession))
            {
                bool has2 = HasHsdRow(rTheo.Table, fx.ProdHsdCode, new DateTime(1982, 5, 10, 15, 0, 0), 6m);
                theoOk = rTheo.Table.Rows.Count == 1 && has2;
                theoDetail = "hsdTheo=" + rTheo.Table.Rows.Count + "(2=" + has2 + ")";
            }

            Check("B4-6 HSD-TON, HSD-HET & HSD-THEO: đúng tập dòng theo điều kiện hạn dùng và biên ngày (gồm 15:00 ngày chọn, mốc 00:00 hôm sau ở HSD-HET, bỏ 00:30 hôm sau)",
                tonOk && hetOk && theoOk,
                SingleLine(tonDetail + "; " + hetDetail + "; " + theoDetail));
        }

        // ------------------------------------------------------------------ Helpers

        private static SqlReportResult ExecB4ToDate(
            SqlReportService svc, UserSession session, SqlReportCode code,
            DateTime toDate, string warehouseId, string groupId)
        {
            var req = new SqlReportRequest { Code = code };
            req.ParamValues["@ToDate"] = toDate.Date;
            req.ParamValues["@DKHOHANGID"] = warehouseId ?? "";
            req.ParamValues["@DNHOMMATHANGID"] = groupId ?? "";
            return svc.Execute(req, session);
        }

        private static bool HasHsdRow(DataTable dt, string maHang, DateTime expectedHsd, decimal expectedTon)
        {
            if (dt == null)
                return false;
            foreach (DataRow r in dt.Rows)
            {
                if (!string.Equals((DbHelper.Str(r["MAHANG"]) ?? "").Trim(), maHang, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (r["HANSUDUNG"] == null || r["HANSUDUNG"] is DBNull)
                    continue;
                DateTime hsd = Convert.ToDateTime(r["HANSUDUNG"]);
                if (hsd == expectedHsd && DbHelper.Dec(r["TON"]) == expectedTon)
                    return true;
            }
            return false;
        }
    }
}
