using System;
using System.Data;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest báo cáo Quản trị đợt B2 (docs/specs/bao-cao/b2-quan-tri.md):
    /// - B2-2: LG-TH-VON khớp bảng số đã đo trên app gốc (lẻ/chẵn quy đổi 12, bill giảm giá tổng, bỏ bill chưa TT).
    /// - B2-3: LG-TH-VON / LG-TH-NHAP chọn nhóm cha không ra mặt hàng nhóm cháu (như gốc) + chú thích hiện trên màn.
    /// - B2-4: LG-CT-VON / LG-CT-NHAP dòng GIẢM GIÁ TỔNG BILL gồm cả bill chưa TT (-15.000), tổng hợp chỉ đã TT (-10.000).
    /// - B2-5: LG-TH-NHAP chia QUYDOI (240.000 / 24 = 10.000) giữ như gốc.
    /// - B2-6: TOP20, THEOGIO, PHANTICH khớp SQL và code.cs gốc.
    /// Phần UI / Menu / Quyền Xem giá nhập / Xem trước &amp; In / Gỡ Total / Kiến trúc đặt ở <c>SelfTest.ReportSqlB2.Ui.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportSqlB2Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            ReportSqlB2Fixture fx = null;
            try
            {
                UserSession adminSession = CreateReportB0AdminSession(db);
                AppSession.Current = adminSession;
                var svc = new SqlReportService(db);

                fx = SeedReportSqlB2Fixture(db, svc, adminSession);

                ReportSqlB2_TestUiAndMenu_B2_1(db);
                ReportSqlB2_TestGrossProfitCostMeasured_B2_2(svc, adminSession, fx);
                ReportSqlB2_TestParentGroupExcludesGrandchild_B2_3(db, svc, adminSession, fx);
                ReportSqlB2_TestBillDiscountPaidVsUnpaid_B2_4(svc, adminSession, fx);
                ReportSqlB2_TestSummaryBuyPriceDividesQuyDoi_B2_5(svc, adminSession, fx);
                ReportSqlB2_TestTop20TheoGioPhanTich_B2_6(svc, adminSession, fx);
                ReportSqlB2_TestViewCostPermission_B2_7(db, svc, fx);
                ReportSqlB2_TestPreviewPrintTotalsAndExcel_B2_8(db, fx);
                ReportSqlB2_TestArchitectureAndDecimalTypes_B2_9(svc, adminSession, fx);
            }
            finally
            {
                if (fx != null)
                    CleanupReportSqlB2Fixture(db, fx);
                AppSession.Current = savedSession;
            }
        }

        private static void ReportSqlB2_TestGrossProfitCostMeasured_B2_2(
            SqlReportService svc,
            UserSession adminSession,
            ReportSqlB2Fixture fx)
        {
            using (SqlReportResult res = ExecB2(svc, adminSession, SqlReportCode.GrossProfitSummaryByCost,
                fx.GrossFrom, fx.GrossTo, "@DNHOMHANGHOAID", ""))
            {
                DataRow rLy55 = FindGrossProfitRow(res.Table, "ly", 55000m);
                DataRow rLy80 = FindGrossProfitRow(res.Table, "ly", 80000m);
                DataRow rKg120 = FindGrossProfitRow(res.Table, "kg", 120000m);
                DataRow rDisc = FindRowByIntAndString(res.Table, "LOAI", 1, "TENHANG", "GIẢM GIÁ TỔNG BILL");

                bool row1Ok = rLy55 != null
                    && DbHelper.Dec(rLy55["SOLUONG"]) == 2m
                    && DbHelper.Dec(rLy55["DOANHTHU"]) == 110000m
                    && DbHelper.Dec(rLy55["GIAMGIA"]) == 0m
                    && DbHelper.Dec(rLy55["THUCTHU"]) == 110000m
                    && DbHelper.Dec(rLy55["GIANHAP"]) == 60000m
                    && DbHelper.Dec(rLy55["GIATRIVON"]) == 120000m
                    && DbHelper.Dec(rLy55["LOINHUAN"]) == -10000m;

                bool row2Ok = rLy80 != null
                    && DbHelper.Dec(rLy80["SOLUONG"]) == 1m
                    && DbHelper.Dec(rLy80["DOANHTHU"]) == 80000m
                    && DbHelper.Dec(rLy80["GIANHAP"]) == 60000m
                    && DbHelper.Dec(rLy80["GIATRIVON"]) == 60000m
                    && DbHelper.Dec(rLy80["LOINHUAN"]) == 20000m;

                bool row3Ok = rKg120 != null
                    && DbHelper.Dec(rKg120["SOLUONG"]) == 1m
                    && DbHelper.Dec(rKg120["DOANHTHU"]) == 120000m
                    && DbHelper.Dec(rKg120["GIANHAP"]) == 720000m
                    && DbHelper.Dec(rKg120["GIATRIVON"]) == 720000m
                    && DbHelper.Dec(rKg120["LOINHUAN"]) == -600000m;

                bool discOk = rDisc != null && DbHelper.Dec(rDisc["LOINHUAN"]) == -10000m;

                decimal sumSl = SumDecimalColumn(res.Table, "SOLUONG");
                decimal sumDt = SumDecimalColumn(res.Table, "DOANHTHU");
                decimal sumVon = SumDecimalColumn(res.Table, "GIATRIVON");
                decimal sumLn = SumDecimalColumn(res.Table, "LOINHUAN");
                bool totalsOk = res.Table.Rows.Count == 4
                    && sumSl == 4m && sumDt == 310000m && sumVon == 900000m && sumLn == -600000m;

                Check("Báo cáo B2 (B2-2 LG-TH-VON): khớp bảng số đã đo trên app gốc (2 ly 55k, 1 ly 80k, 1 kg 120k QĐ 12 -> vốn 720k, giảm bill -10k, tổng LN -600.000)",
                    row1Ok && row2Ok && row3Ok && discOk && totalsOk,
                    SingleLine("rows=" + res.Table.Rows.Count + ", r1=" + row1Ok + ", r2=" + row2Ok + ", r3=" + row3Ok
                        + ", disc=" + discOk + ", sumSl=" + sumSl + ", sumDt=" + sumDt + ", sumVon=" + sumVon + ", sumLn=" + sumLn));
            }
        }

        private static void ReportSqlB2_TestParentGroupExcludesGrandchild_B2_3(
            string db,
            SqlReportService svc,
            UserSession adminSession,
            ReportSqlB2Fixture fx)
        {
            // Chọn nhóm gốc (cha của nhóm con, ông của nhóm cháu): không ra dòng mặt hàng nhóm cháu; chỉ còn dòng GIẢM GIÁ TỔNG BILL = 0.
            bool vonRootEmpty;
            bool nhapRootEmpty;
            bool vonDirectParentHasRows;
            string sqlDetail;

            using (SqlReportResult rVonRoot = ExecB2(svc, adminSession, SqlReportCode.GrossProfitSummaryByCost,
                fx.GrossFrom, fx.GrossTo, "@DNHOMHANGHOAID", fx.GroupRootId))
            using (SqlReportResult rNhapRoot = ExecB2(svc, adminSession, SqlReportCode.GrossProfitSummaryByBuyPrice,
                fx.GrossFrom, fx.GrossTo, "@DNHOMHANGHOAID", fx.GroupRootId))
            using (SqlReportResult rVonChild = ExecB2(svc, adminSession, SqlReportCode.GrossProfitSummaryByCost,
                fx.GrossFrom, fx.GrossTo, "@DNHOMHANGHOAID", fx.GroupChildId))
            {
                vonRootEmpty = CountRowsByLoai(rVonRoot.Table, 0) == 0
                    && rVonRoot.Table.Rows.Count == 1
                    && DbHelper.Dec(rVonRoot.Table.Rows[0]["LOINHUAN"]) == 0m;
                nhapRootEmpty = CountRowsByLoai(rNhapRoot.Table, 0) == 0
                    && rNhapRoot.Table.Rows.Count == 1
                    && DbHelper.Dec(rNhapRoot.Table.Rows[0]["LOINHUAN"]) == 0m;
                vonDirectParentHasRows = CountRowsByLoai(rVonChild.Table, 0) == 3;
                sqlDetail = "vonRootProd=" + CountRowsByLoai(rVonRoot.Table, 0)
                    + ", nhapRootProd=" + CountRowsByLoai(rNhapRoot.Table, 0)
                    + ", directParentProd=" + CountRowsByLoai(rVonChild.Table, 0);
            }

            // Kiểm tra chú thích hiện thật trên màn hình ReportSqlView cho cả 4 báo cáo lãi gộp.
            string noteDetail;
            bool notesUiOk = VerifyGrossProfitScreenNotesOnUi(db, adminSession, out noteDetail);

            Check("Báo cáo B2 (B2-3 nhóm cha không gồm nhóm cháu + chú thích trên màn): chọn nhóm gốc ra 0 hàng nhóm cháu (như gốc), chú thích hiện đúng trên 4 màn lãi gộp",
                vonRootEmpty && nhapRootEmpty && vonDirectParentHasRows && notesUiOk,
                SingleLine(sqlDetail + ", notesUi=" + notesUiOk + " (" + noteDetail + ")"));
        }

        private static void ReportSqlB2_TestBillDiscountPaidVsUnpaid_B2_4(
            SqlReportService svc,
            UserSession adminSession,
            ReportSqlB2Fixture fx)
        {
            using (SqlReportResult ctVon = ExecB2(svc, adminSession, SqlReportCode.GrossProfitDetailByCost, fx.GrossFrom, fx.GrossTo, null, null))
            using (SqlReportResult ctNhap = ExecB2(svc, adminSession, SqlReportCode.GrossProfitDetailByBuyPrice, fx.GrossFrom, fx.GrossTo, null, null))
            using (SqlReportResult thVon = ExecB2(svc, adminSession, SqlReportCode.GrossProfitSummaryByCost, fx.GrossFrom, fx.GrossTo, "@DNHOMHANGHOAID", ""))
            using (SqlReportResult thNhap = ExecB2(svc, adminSession, SqlReportCode.GrossProfitSummaryByBuyPrice, fx.GrossFrom, fx.GrossTo, "@DNHOMHANGHOAID", ""))
            {
                decimal dCtVon = ReadBillDiscountProfit(ctVon.Table);
                decimal dCtNhap = ReadBillDiscountProfit(ctNhap.Table);
                decimal dThVon = ReadBillDiscountProfit(thVon.Table);
                decimal dThNhap = ReadBillDiscountProfit(thNhap.Table);

                bool ok = dCtVon == -15000m && dCtNhap == -15000m && dThVon == -10000m && dThNhap == -10000m;
                Check("Báo cáo B2 (B2-4 GIẢM GIÁ TỔNG BILL): chi tiết tính cả bill chưa TT (-15.000), tổng hợp chỉ tính bill đã TT (-10.000)",
                    ok,
                    SingleLine("ctVon=" + dCtVon + ", ctNhap=" + dCtNhap + ", thVon=" + dThVon + ", thNhap=" + dThNhap));
            }
        }

        private static void ReportSqlB2_TestSummaryBuyPriceDividesQuyDoi_B2_5(
            SqlReportService svc,
            UserSession adminSession,
            ReportSqlB2Fixture fx)
        {
            using (SqlReportResult thNhap = ExecB2(svc, adminSession, SqlReportCode.GrossProfitSummaryByBuyPrice,
                fx.QuyDoiFrom, fx.QuyDoiTo, "@DNHOMHANGHOAID", fx.GroupQuyDoiId))
            {
                DataRow r = FindRowByString(thNhap.Table, "MAHANG", fx.ProdQuyDoiCode);
                bool ok = r != null
                    && DbHelper.Dec(r["SOLUONG"]) == 1m
                    && DbHelper.Dec(r["GIANHAP"]) == 10000m
                    && DbHelper.Dec(r["GIATRIVON"]) == 10000m
                    && DbHelper.Dec(r["DOANHTHU"]) == 300000m
                    && DbHelper.Dec(r["LOINHUAN"]) == 290000m;
                Check("Báo cáo B2 (B2-5 LG-TH-NHAP chia QUYDOI giữ như gốc): GIANHAP 240.000, QUYDOI 24 bán 1 thùng -> vốn/đv 10.000, LN 290.000",
                    ok,
                    SingleLine(r == null ? "missing-row" : "giaNhap=" + r["GIANHAP"] + ", gtVon=" + r["GIATRIVON"] + ", ln=" + r["LOINHUAN"]));
            }
        }

        private static void ReportSqlB2_TestTop20TheoGioPhanTich_B2_6(
            SqlReportService svc,
            UserSession adminSession,
            ReportSqlB2Fixture fx)
        {
            // 1) TOP20: tối đa 20 dòng, sắp theo SLXUAT - SLNHAP giảm dần, lọc nhóm, bỏ STATUS<>30, combo con, XUATVATTU.
            bool top20Ok;
            string top20Detail;
            using (SqlReportResult top20 = ExecB2(svc, adminSession, SqlReportCode.Top20BestSellingItems,
                fx.Top20From, fx.Top20To, "@DNHOMMATHANGID", fx.GroupTop20Id))
            {
                bool descOk = true;
                bool cleanRows = true;
                decimal prev = decimal.MaxValue;
                foreach (DataRow r in top20.Table.Rows)
                {
                    decimal qty = DbHelper.Dec(r["SOLUONG"]);
                    if (qty > prev)
                        descOk = false;
                    prev = qty;
                    string name = DbHelper.Str(r["TENHANG"]) ?? "";
                    if (name == fx.ProdInactiveName || name == fx.ProdOtherGroupName
                        || name.IndexOf("COMBO CHILD", StringComparison.Ordinal) >= 0
                        || name.IndexOf("XVT LINE", StringComparison.Ordinal) >= 0)
                    {
                        cleanRows = false;
                    }
                }
                bool firstRowOk = top20.Table.Rows.Count == 20
                    && DbHelper.Str(top20.Table.Rows[0]["TENHANG"]) == fx.ProdTop1Name
                    && DbHelper.Dec(top20.Table.Rows[0]["SOLUONG"]) == 40m;
                top20Ok = firstRowOk && descOk && cleanRows;
                top20Detail = "rows=" + top20.Table.Rows.Count + ", top1="
                    + (top20.Table.Rows.Count > 0 ? DbHelper.Str(top20.Table.Rows[0]["SOLUONG"]) : "-")
                    + ", desc=" + descOk + ", clean=" + cleanRows;
            }
            Check("Báo cáo B2 (B2-6 TOP20): tối đa 20 dòng, sắp SLXUAT-SLNHAP giảm dần, lọc nhóm, bỏ STATUS<>30 / combo con / XUATVATTU",
                top20Ok, SingleLine(top20Detail));

            // 2) THEOGIO: nhóm theo EXTRACT(HOUR FROM BATDAU), đếm SOHOADON & tổng TONGCONG (bỏ bill chưa TT).
            bool hourOk;
            string hourDetail;
            using (SqlReportResult hr = ExecB2(svc, adminSession, SqlReportCode.SalesByHour, fx.HourFrom, fx.HourTo, null, null))
            {
                bool rowsOk = hr.Table.Rows.Count == 2;
                bool h9Ok = false;
                bool h14Ok = false;
                if (rowsOk)
                {
                    DataRow r0 = hr.Table.Rows[0];
                    DataRow r1 = hr.Table.Rows[1];
                    h9Ok = DbHelper.Int(r0["GIOVAO"]) == 9 && DbHelper.Int(r0[1]) == 10
                        && DbHelper.Int(r0["SOHOADON"]) == 2 && DbHelper.Dec(r0["TONGCONG"]) == 200000m;
                    h14Ok = DbHelper.Int(r1["GIOVAO"]) == 14 && DbHelper.Int(r1[1]) == 15
                        && DbHelper.Int(r1["SOHOADON"]) == 1 && DbHelper.Dec(r1["TONGCONG"]) == 320000m;
                }
                hourOk = rowsOk && h9Ok && h14Ok;
                hourDetail = "rows=" + hr.Table.Rows.Count + ", h9=" + h9Ok + ", h14=" + h14Ok;
            }
            Check("Báo cáo B2 (B2-6 THEOGIO): khớp số hóa đơn và tổng cộng theo EXTRACT(HOUR FROM BATDAU), bỏ bill chưa thanh toán",
                hourOk, SingleLine(hourDetail));

            // 3) PHANTICH: 3 bảng (Table0/Table1/Table2), tồn cuối kỳ (delta +75), tổng SL bán 10, 5 ngày, bình quân 2, cột TILE.
            bool anaOk;
            string anaDetail;
            using (SqlReportResult ana = ExecB2(svc, adminSession, SqlReportCode.SalesSituationAnalysis, fx.AnalysisFrom, fx.AnalysisTo, null, null))
            {
                DataTable t0 = ana.Table;
                DataTable t1 = ana.ExtraTables.Count > 0 ? ana.ExtraTables[0] : null;
                DataTable t2 = ana.ExtraTables.Count > 1 ? ana.ExtraTables[1] : null;

                decimal actualTon = ana.PositionalReportParams.ContainsKey(0) ? SqlReportPostProcessor.ToDecimal(ana.PositionalReportParams[0]) : decimal.MinValue;
                decimal actualTongSl = ana.PositionalReportParams.ContainsKey(1) ? SqlReportPostProcessor.ToDecimal(ana.PositionalReportParams[1]) : decimal.MinValue;
                decimal actualDays = ana.PositionalReportParams.ContainsKey(2) ? SqlReportPostProcessor.ToDecimal(ana.PositionalReportParams[2]) : decimal.MinValue;
                decimal actualAvg = ana.PositionalReportParams.ContainsKey(3) ? SqlReportPostProcessor.ToDecimal(ana.PositionalReportParams[3]) : decimal.MinValue;

                bool paramsOk = (actualTon - fx.BaseAnalysisClosingStock) == 75m
                    && actualTongSl == 10m
                    && actualDays == 5m
                    && actualAvg == 2m;

                DataRow t1A = t1 == null ? null : FindRowByString(t1, "NAME", fx.ProdAnaAName);
                DataRow t1B = t1 == null ? null : FindRowByString(t1, "NAME", fx.ProdAnaBName);
                DataRow t1M = t1 == null ? null : FindRowByString(t1, "NAME", fx.ProdAnaMatName);
                bool t1Ok = t1 != null && t1.Columns.Contains("TILE")
                    && t1A != null && DbHelper.Dec(t1A["SOLUONG"]) == 8m && DbHelper.Dec(t1A["TILE"]) == 80m
                    && t1B != null && DbHelper.Dec(t1B["SOLUONG"]) == 2m && DbHelper.Dec(t1B["TILE"]) == 20m
                    && t1M != null && DbHelper.Dec(t1M["SOLUONG"]) == 5m && DbHelper.Dec(t1M["TILE"]) == 50m;

                DataRow t2P50 = t2 == null ? null : FindRowByDecimal(t2, "DONGIA", 50000m);
                DataRow t2P60 = t2 == null ? null : FindRowByDecimal(t2, "DONGIA", 60000m);
                bool t2Ok = t2 != null && t2.Columns.Contains("TILE") && t2.Columns.Count >= 4
                    && t2P50 != null && DbHelper.Dec(t2P50["SOLUONG"]) == 8m && DbHelper.Dec(t2P50[2]) == 400000m && DbHelper.Dec(t2P50["TILE"]) == 80m
                    && t2P60 != null && DbHelper.Dec(t2P60["SOLUONG"]) == 2m && DbHelper.Dec(t2P60[2]) == 120000m && DbHelper.Dec(t2P60["TILE"]) == 20m;

                anaOk = t0 != null && t0.Rows.Count == 3 && paramsOk && t1Ok && t2Ok;
                anaDetail = "t0=" + (t0 == null ? -1 : t0.Rows.Count)
                    + ", tonDelta=" + (actualTon - fx.BaseAnalysisClosingStock) + ", tongSl=" + actualTongSl
                    + ", days=" + actualDays + ", avg=" + actualAvg + ", t1=" + t1Ok + ", t2=" + t2Ok;
            }
            Check("Báo cáo B2 (B2-6 PHANTICH): 3 bảng, tồn cuối kỳ, tổng SL 10, 5 ngày, bình quân 2/ngày và cột TILE khớp code.cs gốc",
                anaOk, SingleLine(anaDetail));
        }

        // ------------------------------------------------------------------ Helpers

        private static SqlReportResult ExecB2(
            SqlReportService svc,
            UserSession session,
            SqlReportCode code,
            DateTime from,
            DateTime to,
            string extraParamName,
            string extraParamVal)
        {
            var req = new SqlReportRequest { Code = code };
            req.ParamValues["@FromDate"] = from.Date;
            req.ParamValues["@ToDate"] = to.Date;
            if (!string.IsNullOrEmpty(extraParamName))
                req.ParamValues[extraParamName] = extraParamVal ?? "";
            return svc.Execute(req, session);
        }

        private static decimal ReadSalesAnalysisClosingStock(
            SqlReportService svc,
            UserSession session,
            DateTime from,
            DateTime to)
        {
            using (SqlReportResult r = ExecB2(svc, session, SqlReportCode.SalesSituationAnalysis, from, to, null, null))
            {
                return r.PositionalReportParams.ContainsKey(0)
                    ? SqlReportPostProcessor.ToDecimal(r.PositionalReportParams[0])
                    : 0m;
            }
        }

        private static DataRow FindGrossProfitRow(DataTable dt, string dvt, decimal donGia)
        {
            foreach (DataRow r in dt.Rows)
            {
                if (DbHelper.Int(r["LOAI"]) == 0
                    && string.Equals((DbHelper.Str(r["DVT"]) ?? "").Trim(), dvt, StringComparison.OrdinalIgnoreCase)
                    && DbHelper.Dec(r["DONGIA"]) == donGia)
                {
                    return r;
                }
            }
            return null;
        }

        private static DataRow FindRowByDecimal(DataTable dt, string col, decimal expected)
        {
            foreach (DataRow r in dt.Rows)
            {
                if (DbHelper.Dec(r[col]) == expected)
                    return r;
            }
            return null;
        }

        private static int CountRowsByLoai(DataTable dt, int loai)
        {
            int count = 0;
            foreach (DataRow r in dt.Rows)
            {
                if (DbHelper.Int(r["LOAI"]) == loai)
                    count++;
            }
            return count;
        }

        private static decimal SumDecimalColumn(DataTable dt, string colName)
        {
            decimal sum = 0m;
            foreach (DataRow r in dt.Rows)
                sum += DbHelper.Dec(r[colName]);
            return sum;
        }

        private static decimal ReadBillDiscountProfit(DataTable dt)
        {
            DataRow r = FindRowByIntAndString(dt, "LOAI", 1, "TENHANG", "GIẢM GIÁ TỔNG BILL");
            return r == null ? decimal.MinValue : DbHelper.Dec(r["LOINHUAN"]);
        }
    }
}
