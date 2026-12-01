using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest số liệu báo cáo bán hàng và biểu đồ đợt B3 (docs/specs/bao-cao/b3-ban-hang-bieu-do.md):
    /// - B3-2: CT-NGAY (LOAI=0 &amp; DATHANHTOAN=30, bỏ XUATVATTU &amp; combo con, CoTienGio bật/tắt thêm dòng trống Table1).
    /// - B3-3: CT-HD (SOLUONG = SLXUAT - SLNHAP, TOTAL = tổng TONGCONG kỳ, bỏ mẫu TEMPLATE rỗng "Mẫu 80mm").
    /// - B3-4: LOAIDO (DOAN/DOUONG/DICHVU/DOKHAC theo DLOAIDOID '0'..'3', ngày trống trả rỗng không văng).
    /// - B3-5 (phần số liệu): THANG-GT (THANHTIEN/1000) và THANG-SL (SLXUAT - SLNHAP).
    /// - B3-6: BD-NGAY (31 dòng, NGAY 1..31, gồm LOAI 0/5/6, bỏ chưa thanh toán &amp; LOAI khác).
    /// - B3-7: BD-THANG (12 dòng, NAMNAY = năm chọn, NAMNGOAI = năm trước, có tháng 12 đúng Quy tắc 7).
    /// - B3-8: BD-NHOM, BD-NV (tổng theo nhóm/NV xuất, bỏ dòng tổng 0).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportSqlB3Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            ReportSqlB3Fixture fx = null;
            try
            {
                UserSession adminSession = CreateReportB0AdminSession(db);
                AppSession.Current = adminSession;
                var svc = new SqlReportService(db);

                fx = SeedReportSqlB3Fixture(db);

                ReportSqlB3_TestUiAndMenu_B3_1(db);
                ReportSqlB3_TestSalesDetailByDay_B3_2(db, svc, adminSession, fx);
                ReportSqlB3_TestSalesDetailByInvoice_B3_3(db, svc, adminSession, fx);
                ReportSqlB3_TestRevenueByItemType_B3_4(db, svc, adminSession, fx);
                ReportSqlB3_TestMonthlySalesAndTemplateFix_B3_5(db, svc, adminSession, fx);
                ReportSqlB3_TestChartRevenueByDay_B3_6(svc, adminSession);
                ReportSqlB3_TestChartRevenueByMonth_B3_7(svc, adminSession);
                ReportSqlB3_TestChartByGroupAndEmployee_B3_8(svc, adminSession, fx);
                ReportSqlB3_TestPreviewPrintTotalsAndExcel_B3_9(db, fx);
                ReportSqlB3_TestArchitectureAndDecimalTypes_B3_10(svc, adminSession, fx);
            }
            finally
            {
                if (fx != null)
                    CleanupReportSqlB3Fixture(db, fx);
                AppSession.Current = savedSession;
            }
        }

        private static void ReportSqlB3_TestSalesDetailByDay_B3_2(
            string db, SqlReportService svc, UserSession adminSession, ReportSqlB3Fixture fx)
        {
            var cfgRepo = new ConfigRepository(db);
            int savedCoTienGio = SystemConfig.GetInt("CoTienGio");
            bool offOk = false;
            bool onOk = false;
            string detail = "";

            try
            {
                // 1) CoTienGio = 0 (tắt): không thêm dòng trống cho hóa đơn không có dòng hàng.
                cfgRepo.Save(new[] { new ConfigChange { Name = "CoTienGio", DataType = 3, IntValue = 0 } }, "selftest");
                SystemConfig.Reload(db);

                using (SqlReportResult resOff = ExecB3Date(svc, adminSession, SqlReportCode.SalesDetailByDay, fx.MayFrom, fx.MayTo))
                {
                    DataTable t0Off = resOff.Table;
                    DataTable t1Off = resOff.ExtraTables.Count > 0 ? resOff.ExtraTables[0] : null;
                    bool onlyPaidLoai0 = t0Off != null && t0Off.Rows.Count == 4
                        && FindRowByString(t0Off, "NAME", "B3-HD-01") != null
                        && FindRowByString(t0Off, "NAME", "B3-HD-EMPTY") != null
                        && FindRowByString(t0Off, "NAME", "B3-HD-UNPAID") == null
                        && FindRowByString(t0Off, "NAME", "B3-PN-LOAI1") == null;
                    bool noXvtOrCombo = t1Off != null && t1Off.Rows.Count == 5
                        && CountRowsByParentId(t1Off, fx.OrderHd01Id) == 2
                        && CountRowsByParentId(t1Off, fx.OrderHdEmptyId) == 0;
                    offOk = onlyPaidLoai0 && noXvtOrCombo;
                    detail += "off(t0=" + (t0Off == null ? -1 : t0Off.Rows.Count)
                        + ",t1=" + (t1Off == null ? -1 : t1Off.Rows.Count)
                        + ",emptyLines=" + CountRowsByParentId(t1Off, fx.OrderHdEmptyId) + "); ";
                }

                // 2) CoTienGio = 30 (bật): mỗi hóa đơn không có dòng hàng được thêm đúng 1 dòng trống vào Table1.
                cfgRepo.Save(new[] { new ConfigChange { Name = "CoTienGio", DataType = 3, IntValue = 30 } }, "selftest");
                SystemConfig.Reload(db);

                using (SqlReportResult resOn = ExecB3Date(svc, adminSession, SqlReportCode.SalesDetailByDay, fx.MayFrom, fx.MayTo))
                {
                    DataTable t1On = resOn.ExtraTables.Count > 0 ? resOn.ExtraTables[0] : null;
                    int emptyOrderChildCount = CountRowsByParentId(t1On, fx.OrderHdEmptyId);
                    int zeroOrderChildCount = CountRowsByParentId(t1On, fx.OrderHdZeroNvId);
                    DataRow emptyRow = FindRowByString(t1On, "PARENTID", fx.OrderHdEmptyId);
                    bool emptyColsNull = emptyRow != null
                        && (emptyRow["TENHANG"] == null || emptyRow["TENHANG"] is DBNull)
                        && (emptyRow["THANHTIEN"] == null || emptyRow["THANHTIEN"] is DBNull);
                    onOk = t1On != null && t1On.Rows.Count == 7
                        && emptyOrderChildCount == 1
                        && zeroOrderChildCount == 1
                        && emptyColsNull;
                    detail += "on(t1=" + (t1On == null ? -1 : t1On.Rows.Count)
                        + ",emptyLines=" + emptyOrderChildCount + ",zeroLines=" + zeroOrderChildCount + ",nullCols=" + emptyColsNull + ")";
                }
            }
            finally
            {
                cfgRepo.Save(new[] { new ConfigChange { Name = "CoTienGio", DataType = 3, IntValue = savedCoTienGio } }, "selftest");
                SystemConfig.Reload(db);
            }

            Check("B3-2 CT-NGAY: lọc LOAI=0 & đã TT, bỏ XUATVATTU/combo con; CoTienGio bật thêm dòng trống Table1, tắt thì không",
                offOk && onOk, SingleLine(detail));
        }

        private static void ReportSqlB3_TestSalesDetailByInvoice_B3_3(
            string db, SqlReportService svc, UserSession adminSession, ReportSqlB3Fixture fx)
        {
            bool numbersOk;
            string numDetail;
            using (SqlReportResult res = ExecB3Date(svc, adminSession, SqlReportCode.SalesDetailByInvoice, fx.MayFrom, fx.MayTo))
            {
                DataRow rFood = FindRowByString(res.Table, "TENHANG", fx.ProdFoodName);
                bool qtyNetOk = rFood != null
                    && DbHelper.Dec(rFood["SOLUONG"]) == 2m
                    && DbHelper.Dec(rFood["THANHTIEN"]) == 100000m
                    && DbHelper.Str(rFood["NHANVIEN"]) == fx.EmpAName;
                bool allTotalOk = res.Table.Rows.Count == 5;
                if (allTotalOk)
                {
                    foreach (DataRow row in res.Table.Rows)
                    {
                        if (DbHelper.Dec(row["TOTAL"]) != 430000m)
                            allTotalOk = false;
                    }
                }
                numbersOk = qtyNetOk && allTotalOk;
                numDetail = "rows=" + res.Table.Rows.Count + ", qtyNet=" + (rFood == null ? "-" : Convert.ToString(rFood["SOLUONG"]))
                    + ", total=" + (res.Table.Rows.Count > 0 ? Convert.ToString(res.Table.Rows[0]["TOTAL"]) : "-");
            }

            // Kiểm ô chọn mẫu CT-HD: không liệt kê mẫu có TEMPLATE rỗng ("Mẫu 80mm").
            string ctHdId = FindReportIdByPrefix(db, SqlReportB3Definitions.SalesDetailByInvoicePrefix);
            List<PrintTemplateRecord> templates = svc.LoadReportTemplates(ctHdId);
            bool noEmptyTemplate = templates.Count >= 1;
            string tplNames = "";
            for (int i = 0; i < templates.Count; i++)
            {
                if (i > 0) tplNames += ",";
                tplNames += templates[i].Name;
                if (string.IsNullOrWhiteSpace(templates[i].TemplateXml)
                    || (templates[i].Name ?? "").IndexOf("80mm", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    noEmptyTemplate = false;
                }
            }

            Check("B3-3 CT-HD: SOLUONG = SLXUAT - SLNHAP, TOTAL = tổng TONGCONG kỳ (430.000) và danh sách mẫu bỏ Mẫu 80mm rỗng",
                numbersOk && noEmptyTemplate,
                SingleLine(numDetail + ", templates=" + templates.Count + "(" + tplNames + ")"));
        }

        private static void ReportSqlB3_TestRevenueByItemType_B3_4(
            string db, SqlReportService svc, UserSession adminSession, ReportSqlB3Fixture fx)
        {
            bool dataOk;
            string dataDetail;
            using (SqlReportResult res = ExecB3Date(svc, adminSession, SqlReportCode.RevenueByItemType, fx.MayFrom, fx.MayTo))
            {
                DataRow r10 = res.Table.Rows.Count > 0 ? res.Table.Rows[0] : null;
                DataRow r12 = res.Table.Rows.Count > 1 ? res.Table.Rows[1] : null;
                bool d10Ok = r10 != null
                    && Convert.ToDateTime(r10["NGAY"]).Date == new DateTime(1997, 5, 10)
                    && DbHelper.Dec(r10["DOAN"]) == 100000m
                    && DbHelper.Dec(r10["DOUONG"]) == 150000m
                    && DbHelper.Dec(r10["DICHVU"]) == 0m
                    && DbHelper.Dec(r10["DOKHAC"]) == 0m
                    && DbHelper.Dec(r10["TONGCONG"]) == 250000m;
                bool d12Ok = r12 != null
                    && Convert.ToDateTime(r12["NGAY"]).Date == new DateTime(1997, 5, 12)
                    && DbHelper.Dec(r12["DOAN"]) == 0m
                    && DbHelper.Dec(r12["DOUONG"]) == 0m
                    && DbHelper.Dec(r12["DICHVU"]) == 80000m
                    && DbHelper.Dec(r12["DOKHAC"]) == 40000m
                    && DbHelper.Dec(r12["TONGCONG"]) == 120000m;
                dataOk = res.Table.Rows.Count == 2 && d10Ok && d12Ok;
                dataDetail = "rows=" + res.Table.Rows.Count + ", d10=" + d10Ok + ", d12=" + d12Ok;
            }

            // Để trống ngày (NULL) ở tầng Service và ở UI ReportSqlView -> ra rỗng, không văng.
            bool nullSvcOk = false;
            var nullReq = new SqlReportRequest { Code = SqlReportCode.RevenueByItemType };
            nullReq.ParamValues["@FromDate"] = null;
            nullReq.ParamValues["@ToDate"] = null;
            using (SqlReportResult resNull = svc.Execute(nullReq, adminSession))
            {
                nullSvcOk = resNull.Table != null && resNull.Table.Rows.Count == 0;
            }

            bool nullUiOk = VerifyLoaiDoEmptyDateOnUi(db, adminSession);

            Check("B3-4 LOAIDO: đúng cột Đồ ăn/Đồ uống/Dịch vụ/Đồ khác theo DLOAIDOID '0'..'3', để trống ngày ra rỗng không văng",
                dataOk && nullSvcOk && nullUiOk,
                SingleLine(dataDetail + ", nullSvc=" + nullSvcOk + ", nullUi=" + nullUiOk));
        }

        private static void ReportSqlB3_TestChartRevenueByDay_B3_6(SqlReportService svc, UserSession adminSession)
        {
            var req = new SqlReportRequest { Code = SqlReportCode.ChartRevenueByDayInMonth };
            req.ParamValues["@Year"] = ReportSqlB3Fixture.ChartDayYear;
            using (SqlReportResult res = svc.Execute(req, adminSession))
            {
                bool countOk = res.Table != null && res.Table.Rows.Count == 31;
                bool labelsOk = countOk;
                if (countOk)
                {
                    for (int d = 1; d <= 31; d++)
                    {
                        if (DbHelper.Int(res.Table.Rows[d - 1]["NGAY"]) != d)
                            labelsOk = false;
                    }
                }
                bool day15Ok = countOk
                    && DbHelper.Dec(res.Table.Rows[14]["THANG1"]) == 1500000m
                    && DbHelper.Dec(res.Table.Rows[14]["THANG2"]) == 0m;
                bool day31Ok = countOk && DbHelper.Dec(res.Table.Rows[30]["THANG3"]) == 250000m;
                bool day01ZeroOk = countOk && DbHelper.Dec(res.Table.Rows[0]["THANG1"]) == 0m;

                Check("B3-6 BD-NGAY: đủ 31 dòng NGAY 1..31, cộng đúng LOAI 0/5/6 (ngày 15 T1 = 1.500.000, ngày 31 T3 = 250.000), bỏ chưa TT & LOAI 1",
                    countOk && labelsOk && day15Ok && day31Ok && day01ZeroOk,
                    SingleLine("rows=" + (res.Table == null ? -1 : res.Table.Rows.Count) + ", labels=" + labelsOk
                        + ", d15=" + day15Ok + ", d31=" + day31Ok + ", d1Zero=" + day01ZeroOk));
            }
        }

        private static void ReportSqlB3_TestChartRevenueByMonth_B3_7(SqlReportService svc, UserSession adminSession)
        {
            var req = new SqlReportRequest { Code = SqlReportCode.ChartRevenueByMonthInYear };
            req.ParamValues["@Year"] = ReportSqlB3Fixture.ChartMonthYear;
            using (SqlReportResult res = svc.Execute(req, adminSession))
            {
                bool countOk = res.Table != null && res.Table.Rows.Count == 12;
                bool monthsOk = countOk;
                if (countOk)
                {
                    for (int m = 1; m <= 12; m++)
                    {
                        if (DbHelper.Int(res.Table.Rows[m - 1]["THANG"]) != m)
                            monthsOk = false;
                    }
                }
                bool m1Ok = countOk
                    && DbHelper.Dec(res.Table.Rows[0]["NAMNAY"]) == 12000000m
                    && DbHelper.Dec(res.Table.Rows[0]["NAMNGOAI"]) == 8000000m;
                bool m12Ok = countOk
                    && DbHelper.Dec(res.Table.Rows[11]["NAMNAY"]) == 50000000m
                    && DbHelper.Dec(res.Table.Rows[11]["NAMNGOAI"]) == 30000000m;
                bool m6ZeroOk = countOk
                    && DbHelper.Dec(res.Table.Rows[5]["NAMNAY"]) == 0m
                    && DbHelper.Dec(res.Table.Rows[5]["NAMNGOAI"]) == 0m;

                Check("B3-7 BD-THANG: đủ 12 dòng THANG 1..12, NAMNAY = năm chọn, NAMNGOAI = năm trước, có tháng 12 (50tr / 30tr)",
                    countOk && monthsOk && m1Ok && m12Ok && m6ZeroOk,
                    SingleLine("rows=" + (res.Table == null ? -1 : res.Table.Rows.Count) + ", months=" + monthsOk
                        + ", m1=" + m1Ok + ", m12=" + m12Ok + ", m6Zero=" + m6ZeroOk));
            }
        }

        private static void ReportSqlB3_TestChartByGroupAndEmployee_B3_8(
            SqlReportService svc, UserSession adminSession, ReportSqlB3Fixture fx)
        {
            bool groupOk;
            string groupDetail;
            using (SqlReportResult rGrp = ExecB3Date(svc, adminSession, SqlReportCode.ChartSalesByGroup, fx.MayFrom, fx.MayTo))
            {
                DataRow rFood = FindRowByString(rGrp.Table, "NAME", fx.GrpFoodName);
                DataRow rDrink = FindRowByString(rGrp.Table, "NAME", fx.GrpDrinkName);
                DataRow rSvc = FindRowByString(rGrp.Table, "NAME", fx.GrpServiceName);
                DataRow rOther = FindRowByString(rGrp.Table, "NAME", fx.GrpOtherName);
                DataRow rZero = FindRowByString(rGrp.Table, "NAME", fx.GrpZeroName);

                groupOk = rGrp.Table.Rows.Count == 4
                    && rFood != null && DbHelper.Dec(rFood["TONGCONG"]) == 135000m
                    && rDrink != null && DbHelper.Dec(rDrink["TONGCONG"]) == 150000m
                    && rSvc != null && DbHelper.Dec(rSvc["TONGCONG"]) == 80000m
                    && rOther != null && DbHelper.Dec(rOther["TONGCONG"]) == 40000m
                    && rZero == null;
                groupDetail = "grpRows=" + rGrp.Table.Rows.Count + ", zeroHidden=" + (rZero == null);
            }

            bool empOk;
            string empDetail;
            using (SqlReportResult rEmp = ExecB3Date(svc, adminSession, SqlReportCode.ChartSalesByEmployee, fx.MayFrom, fx.MayTo))
            {
                DataRow rA = FindRowByString(rEmp.Table, "NAME", fx.EmpAName);
                DataRow rB = FindRowByString(rEmp.Table, "NAME", fx.EmpBName);
                DataRow rZero = FindRowByString(rEmp.Table, "NAME", fx.EmpZeroName);

                empOk = rEmp.Table.Rows.Count == 2
                    && rA != null && DbHelper.Dec(rA["TONGCONG"]) == 310000m
                    && rB != null && DbHelper.Dec(rB["TONGCONG"]) == 120000m
                    && rZero == null;
                empDetail = "empRows=" + rEmp.Table.Rows.Count + ", a=" + (rA == null ? "-" : Convert.ToString(rA["TONGCONG"]))
                    + ", b=" + (rB == null ? "-" : Convert.ToString(rB["TONGCONG"])) + ", zeroHidden=" + (rZero == null);
            }

            Check("B3-8 BD-NHOM & BD-NV: tổng theo nhóm hàng và nhân viên xuất đúng, bỏ dòng tổng 0",
                groupOk && empOk, SingleLine(groupDetail + "; " + empDetail));
        }

        // ------------------------------------------------------------------ Helpers

        private static SqlReportResult ExecB3Date(
            SqlReportService svc, UserSession session, SqlReportCode code, DateTime from, DateTime to)
        {
            var req = new SqlReportRequest { Code = code };
            req.ParamValues["@FromDate"] = from.Date;
            req.ParamValues["@ToDate"] = to.Date;
            return svc.Execute(req, session);
        }

        private static SqlReportResult ExecB3MonthYear(
            SqlReportService svc, UserSession session, SqlReportCode code, int month, int year)
        {
            var req = new SqlReportRequest { Code = code };
            req.ParamValues["@MONTH"] = month;
            req.ParamValues["@YEAR"] = year;
            return svc.Execute(req, session);
        }

        private static int CountRowsByParentId(DataTable dt, string parentId)
        {
            if (dt == null || !dt.Columns.Contains("PARENTID"))
                return 0;
            int count = 0;
            foreach (DataRow r in dt.Rows)
            {
                if (string.Equals((DbHelper.Str(r["PARENTID"]) ?? "").Trim(), parentId, StringComparison.OrdinalIgnoreCase))
                    count++;
            }
            return count;
        }
    }
}
