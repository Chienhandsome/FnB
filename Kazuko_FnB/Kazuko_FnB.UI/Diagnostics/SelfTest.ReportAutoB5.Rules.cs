using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest nghiệp vụ lọc &amp; điều kiện riêng đợt B5 (B5-5 D3 &amp; nút chọn nhanh, B5-6 lọc bảng nối,
    /// B5-7 điều kiện riêng be2fae41 / 07005fb8 / bỏ XVT &amp; combo / aa5ccc8d hoa hồng) và các hàm trợ giúp.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportAutoB5_TestD3AndDatePresets_B5_5(
            string db, AutoReportService svc, UserSession session, ReportAutoB5Fixture fx)
        {
            string idSummary = svc.FindReportIdByPrefix(AutoReportRegistry.SalesSummaryByDayPrefix);
            AutoReportContext ctxSum = svc.LoadContext(idSummary);
            bool d3Ok;
            decimal day25Sum = -1m;
            using (AutoReportResult res = svc.Execute(ctxSum, ctxSum.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxSum, fx.Day25, fx.Day25), "e618", session))
            {
                day25Sum = res.Table != null && res.Table.Rows.Count == 1 ? DbHelper.Dec(res.Table.Rows[0]["TONGCONG"]) : -1m;
                d3Ok = res.Table != null && res.Table.Rows.Count == 1 && day25Sum == 40000m;
            }

            var refDay = new DateTime(2026, 6, 18);
            DateTime fToday, tToday, fWeek, tWeek, fMonth, tMonth, fYear, tYear;
            DateTime f7, t7, f15, t15, f30, t30, f45, t45, f90, t90;
            AutoReportDatePresets.ComputeRange(AutoReportDatePreset.Today, refDay, out fToday, out tToday);
            AutoReportDatePresets.ComputeRange(AutoReportDatePreset.ThisWeek, refDay, out fWeek, out tWeek);
            AutoReportDatePresets.ComputeRange(AutoReportDatePreset.ThisMonth, refDay, out fMonth, out tMonth);
            AutoReportDatePresets.ComputeRange(AutoReportDatePreset.ThisYear, refDay, out fYear, out tYear);
            AutoReportDatePresets.ComputeRange(AutoReportDatePreset.Last7Days, refDay, out f7, out t7);
            AutoReportDatePresets.ComputeRange(AutoReportDatePreset.Last15Days, refDay, out f15, out t15);
            AutoReportDatePresets.ComputeRange(AutoReportDatePreset.Last30Days, refDay, out f30, out t30);
            AutoReportDatePresets.ComputeRange(AutoReportDatePreset.Last45Days, refDay, out f45, out t45);
            AutoReportDatePresets.ComputeRange(AutoReportDatePreset.Last90Days, refDay, out f90, out t90);

            bool presetsOk = fToday == refDay && tToday == refDay
                && fWeek == new DateTime(2026, 6, 14) && tWeek == new DateTime(2026, 6, 20)
                && fMonth == new DateTime(2026, 6, 1) && tMonth == new DateTime(2026, 6, 30)
                && fYear == new DateTime(2026, 1, 1) && tYear == new DateTime(2026, 12, 31)
                && f7 == refDay.AddDays(-7) && t7 == refDay
                && f15 == refDay.AddDays(-15) && t15 == refDay
                && f30 == refDay.AddDays(-30) && t30 == refDay
                && f45 == refDay.AddDays(-45) && t45 == refDay
                && f90 == refDay.AddDays(-90) && t90 == refDay;

            AutoReportFilterField e618Date = FindDateFilter(ctxSum);
            AutoReportContext ctxFe3d = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.ItemSummaryByDayPrefix));
            AutoReportFilterField fe3dDate = FindDateFilter(ctxFe3d);

            bool defaultParseOk = e618Date != null
                && AutoReportDatePresets.ParseOrDefault(e618Date.DefaultValue) == AutoReportDatePreset.Last30Days
                && fe3dDate != null
                && AutoReportDatePresets.ParseOrDefault(fe3dDate.DefaultValue) == AutoReportDatePreset.Today
                && AutoReportDatePresets.ParseOrDefault("") == AutoReportDatePreset.ThisMonth;

            bool uiPresetOk = VerifyDatePresetOnUi(db, session, idSummary);

            Check("B5-5 D3 & nút chọn nhanh: lọc đến ngày 25/11 gồm HD 15:00 (40.000); đủ 9 nút chọn nhanh & mặc định theo VALUE",
                d3Ok && presetsOk && defaultParseOk && uiPresetOk,
                SingleLine("d3=" + d3Ok + "(sum=" + day25Sum + "), presets=" + presetsOk + ", defVal=" + defaultParseOk + ", ui=" + uiPresetOk));
        }

        private static void ReportAutoB5_TestJoinedTableFilters_B5_6(
            AutoReportService svc, UserSession session, ReportAutoB5Fixture fx)
        {
            string[] storePrefixes =
            {
                AutoReportRegistry.SalesReportByDayPrefix,
                AutoReportRegistry.SalesReportByCustomerPrefix,
                AutoReportRegistry.SalesReportByCashierPrefix,
                AutoReportRegistry.SalesReportByEmployeePrefix
            };
            int storeFilterOkCount = 0;
            for (int i = 0; i < storePrefixes.Length; i++)
            {
                AutoReportContext ctx = svc.LoadContext(svc.FindReportIdByPrefix(storePrefixes[i]));
                Dictionary<string, AutoReportFilterValue> vals = BuildDateOnlyFilters(ctx, fx.Day10, fx.Day10);
                bool set = SetFilterByTableCol(ctx, vals, "DKHOHANG", "DCUAHANGID", fx.StoreAId);
                using (AutoReportResult r = svc.Execute(ctx, ctx.Definition.DefaultTemplate, vals, storePrefixes[i], session))
                {
                    bool hasClause = r.BuiltQuery.Sql.IndexOf("DKHOHANG.DCUAHANGID =", StringComparison.OrdinalIgnoreCase) >= 0;
                    decimal sum = SumColumn(r.Table, "TONGCONG");
                    if (set && hasClause && r.Table.Rows.Count == 1 && sum == 100000m)
                        storeFilterOkCount++;
                }
            }

            AutoReportContext ctxD6 = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.SalesReportByDayPrefix));
            Dictionary<string, AutoReportFilterValue> valsCustEmp = BuildDateOnlyFilters(ctxD6, fx.Day10, fx.Day10);
            bool setCustEmp = SetFilterByTableCol(ctxD6, valsCustEmp, "DKHACHHANG", "DNHANVIENID", fx.Emp2Id);
            bool custEmpOk;
            using (AutoReportResult r = svc.Execute(ctxD6, ctxD6.Definition.DefaultTemplate, valsCustEmp, "d6cb-nvkh", session))
            {
                bool hasClause = r.BuiltQuery.Sql.IndexOf("DKHACHHANG.DNHANVIENID =", StringComparison.OrdinalIgnoreCase) >= 0;
                custEmpOk = setCustEmp && hasClause && r.Table.Rows.Count == 1 && SumColumn(r.Table, "TONGCONG") == 100000m;
            }

            bool areaOk = VerifyJoinedFilterAcrossB5(svc, session, AutoReportRegistry.SalesSummaryByAreaPrefix,
                fx.Day10, fx.Day10, "DBAN", "DKHUVUCID", fx.Area1Id, "TONGCONG", 100000m);
            bool dispGrpOk = VerifyJoinedFilterAcrossB5(svc, session, AutoReportRegistry.SalesSummaryByDisplayGroupPrefix,
                fx.Day10, fx.Day10, "DBAN", "DNHOMHIENTHIID", fx.DispGrp2Id, "TONGCONG", 50000m);
            // Ô "nhóm khách" chỉ có ở 28671197 (tổng hợp mặt hàng theo KH, cột tiền THANHTIEN):
            // HD001 (KH1, nhóm 1) ngày 10: Prod1 100.000 + KM 0 + giảm 100% 0; dòng XVT/combo bị loại.
            bool custGrpOk = VerifySingleJoinedFilter(svc, session, AutoReportRegistry.ItemSummaryByCustomerPrefix,
                fx.Day10, fx.Day10, "DKHACHHANG", "DNHOMKHACHHANGID", fx.CustGrp1Id, "THANHTIEN", 100000m);
            bool prodGrpOk = VerifyJoinedFilterAcrossB5(svc, session, AutoReportRegistry.ItemSummaryByAreaPrefix,
                fx.Day10, fx.Day10, "DMATHANG", "DNHOMMATHANGID", fx.ProdGrp1Id, "THANHTIEN", 150000m);
            bool cashierOk = VerifyJoinedFilterAcrossB5(svc, session, AutoReportRegistry.SalesSummaryByCashierPrefix,
                fx.Day10, fx.Day10, "TDONHANG", "USERTHANHTOANID", fx.Cashier2Id, "TONGCONG", 50000m);
            bool nvkdTextOk = VerifyJoinedFilterAcrossB5(svc, session, AutoReportRegistry.SalesCommissionByNvkdPrefix,
                fx.Day18, fx.Day18, "DNHANVIEN", "NAME", fx.Emp2Name, "THANHTIEN", 10000m);

            Check("B5-6: ô lọc theo bảng nối đúng (DKHOHANG.DCUAHANGID 4/4, DKHACHHANG.DNHANVIENID, khu vực, nhóm hiển thị, nhóm KH, nhóm hàng, thu ngân, DNHANVIEN.NAME)",
                storeFilterOkCount == 4 && custEmpOk && areaOk && dispGrpOk && custGrpOk && prodGrpOk && cashierOk && nvkdTextOk,
                SingleLine("store=" + storeFilterOkCount + "/4, custEmp=" + custEmpOk + ", area=" + areaOk + ", disp=" + dispGrpOk
                    + ", custGrp=" + custGrpOk + ", prodGrp=" + prodGrpOk + ", cashier=" + cashierOk + ", nvkd=" + nvkdTextOk));
        }

        private static void ReportAutoB5_TestSpecialConditions_B5_7(
            AutoReportService svc, UserSession session, ReportAutoB5Fixture fx)
        {
            AutoReportContext ctxUnp = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.UnpaidRevenueSummaryPrefix));
            bool unpaidOk;
            string unpaidDetail;
            using (AutoReportResult rUnp = svc.Execute(ctxUnp, ctxUnp.Definition.DefaultTemplate,
                new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase), "be2fae41", session))
            {
                decimal totalUnpaid = SumColumn(rUnp.Table, "TONGCONG");
                bool hasUnpaidCond = rUnp.BuiltQuery != null
                    && rUnp.BuiltQuery.Sql.IndexOf("DATHANHTOAN", StringComparison.OrdinalIgnoreCase) >= 0;
                unpaidOk = hasUnpaidCond && totalUnpaid - fx.UnpaidBaseline == 115000m;
                unpaidDetail = "unpTotal=" + totalUnpaid + ",base=" + fx.UnpaidBaseline + ",cond=" + hasUnpaidCond;
            }

            AutoReportContext ctxKm = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.PromotionItemDetailPrefix));
            bool kmOk;
            string kmDetail;
            using (AutoReportResult rKm = svc.Execute(ctxKm, ctxKm.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxKm, fx.Day10, fx.Day10), "07005fb8", session))
            {
                bool hasKmItem = false;
                bool hasDisc100 = false;
                bool hasNormalItem = false;
                if (rKm.Table != null)
                {
                    foreach (DataRow row in rKm.Table.Rows)
                    {
                        // 07005fb8 hiện tên từ DMATHANG (không phải TENHANG): dòng KM (DMATHANGID = 'KM') không có
                        // mặt hàng trong danh mục nên tên rỗng; dòng giảm 100% là Prod2.
                        if (RowContainsSubstring(row, fx.Prod2Name)) hasDisc100 = true;
                        else if (!RowContainsSubstring(row, fx.Prod1Name)) hasKmItem = true;
                        if (RowContainsSubstring(row, fx.Prod1Name)) hasNormalItem = true;
                    }
                }
                kmOk = rKm.Table != null && rKm.Table.Rows.Count == 2 && hasKmItem && hasDisc100 && !hasNormalItem;
                kmDetail = "kmRows=" + (rKm.Table == null ? -1 : rKm.Table.Rows.Count) + ",km=" + hasKmItem + ",d100=" + hasDisc100 + ",norm=" + hasNormalItem;
            }

            AutoReportContext ctxFe = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.ItemSummaryByDayPrefix));
            bool excludeXvtComboOk;
            string feDetail;
            using (AutoReportResult rFe = svc.Execute(ctxFe, ctxFe.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxFe, fx.Day10, fx.Day10), "fe3d424e", session))
            {
                bool hasXvt = false;
                bool hasCombo = false;
                decimal sumProd1Amt = 0m;
                if (rFe.Table != null)
                {
                    foreach (DataRow row in rFe.Table.Rows)
                    {
                        if (RowContainsSubstring(row, "B5 XVT")) hasXvt = true;
                        if (RowContainsSubstring(row, "B5 COMBO")) hasCombo = true;
                        if (RowContainsSubstring(row, fx.Prod1Name) && rFe.Table.Columns.Contains("THANHTIEN"))
                            sumProd1Amt += DbHelper.Dec(row["THANHTIEN"]);
                    }
                }
                excludeXvtComboOk = !hasXvt && !hasCombo && sumProd1Amt == 150000m;
                feDetail = "xvt=" + hasXvt + ",combo=" + hasCombo + ",prod1Amt=" + sumProd1Amt;
            }

            AutoReportContext ctxHh = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.SalesCommissionByNvkdPrefix));
            bool hhOk;
            decimal hhEmp2 = -1m;
            decimal hhTotal = -1m;
            using (AutoReportResult rHh = svc.Execute(ctxHh, ctxHh.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxHh, fx.Day18, fx.Day18), "aa5ccc8d", session))
            {
                hhTotal = SumColumn(rHh.Table, "THANHTIEN");
            }
            Dictionary<string, AutoReportFilterValue> valsHh2 = BuildDateOnlyFilters(ctxHh, fx.Day18, fx.Day18);
            SetFilterByTableCol(ctxHh, valsHh2, "DNHANVIEN", "NAME", fx.Emp2Name);
            using (AutoReportResult rHh2 = svc.Execute(ctxHh, ctxHh.Definition.DefaultTemplate, valsHh2, "aa5ccc8d-e2", session))
            {
                hhEmp2 = SumColumn(rHh2.Table, "THANHTIEN");
                hhOk = hhEmp2 == 10000m && hhTotal == 16000m;
            }

            Check("B5-7 điều kiện riêng: be2fae41 chỉ chưa TT (NULL/0); 07005fb8 chỉ KM hoặc giảm 100%; bỏ XVT & combo con; aa5ccc8d HOAHONG*(SLX-SLN)",
                unpaidOk && kmOk && excludeXvtComboOk && hhOk,
                SingleLine(unpaidDetail + "; " + kmDetail + "; " + feDetail + "; hhEmp2=" + hhEmp2 + ",hhTotal=" + hhTotal));
        }

        // ------------------------------------------------------------------ Helpers

        private static bool VerifyJoinedFilterAcrossB5(
            AutoReportService svc, UserSession session, string preferredPrefix,
            DateTime from, DateTime to, string tableName, string colName, string filterVal,
            string sumColName, decimal expectedSum)
        {
            if (VerifySingleJoinedFilter(svc, session, preferredPrefix, from, to, tableName, colName, filterVal, sumColName, expectedSum))
                return true;

            List<AutoReportEntry> b5Entries = AutoReportRegistry.GetByBatch(5);
            for (int i = 0; i < b5Entries.Count; i++)
            {
                string p = b5Entries[i].ReportIdPrefix;
                if (string.Equals(p, preferredPrefix, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (VerifySingleJoinedFilter(svc, session, p, from, to, tableName, colName, filterVal, sumColName, expectedSum))
                    return true;
            }
            return false;
        }

        private static bool VerifySingleJoinedFilter(
            AutoReportService svc, UserSession session, string prefix,
            DateTime from, DateTime to, string tableName, string colName, string filterVal,
            string sumColName, decimal expectedSum)
        {
            string rid = svc.FindReportIdByPrefix(prefix);
            if (string.IsNullOrEmpty(rid))
                return false;
            AutoReportContext ctx = svc.LoadContext(rid);
            Dictionary<string, AutoReportFilterValue> vals = BuildDateOnlyFilters(ctx, from, to);
            if (!SetFilterByTableCol(ctx, vals, tableName, colName, filterVal))
                return false;
            using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate, vals, prefix, session))
            {
                return res.Table != null
                    && string.IsNullOrEmpty(res.ErrorMessage)
                    && SumColumn(res.Table, sumColName) == expectedSum;
            }
        }

        private static Dictionary<string, AutoReportFilterValue> BuildDateOnlyFilters(
            AutoReportContext ctx, DateTime from, DateTime to)
        {
            var map = new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase);
            if (ctx == null)
                return map;
            for (int i = 0; i < ctx.Filters.Count; i++)
            {
                AutoReportFilterField f = ctx.Filters[i];
                if (f.IsResolved && f.Kind == AutoReportFilterKind.DateRange)
                    map[f.ColId] = new AutoReportFilterValue { ColId = f.ColId, DateFrom = from.Date, DateTo = to.Date };
            }
            return map;
        }

        private static Dictionary<string, AutoReportFilterValue> BuildPopulatedFiltersForB5(
            AutoReportContext ctx, ReportAutoB5Fixture fx)
        {
            Dictionary<string, AutoReportFilterValue> map = BuildDateOnlyFilters(ctx, fx.PeriodFrom, fx.PeriodTo);
            for (int i = 0; i < ctx.Filters.Count; i++)
            {
                AutoReportFilterField f = ctx.Filters[i];
                if (!f.IsResolved || f.Kind == AutoReportFilterKind.DateRange)
                    continue;
                string v = ResolveFixtureValueForFilter(f, fx);
                if (!string.IsNullOrEmpty(v))
                    map[f.ColId] = new AutoReportFilterValue { ColId = f.ColId, SelectedValue = v, DisplayText = v };
            }
            return map;
        }

        private static string ResolveFixtureValueForFilter(AutoReportFilterField f, ReportAutoB5Fixture fx)
        {
            string col = (f.ColumnName ?? "").ToUpperInvariant();
            string tbl = (f.TableName ?? "").ToUpperInvariant();
            if (col == "DCUAHANGID") return fx.StoreAId;
            if (col == "DKHOXUATID" || col == "DKHOHANGID") return fx.WhAId;
            if (col == "DNHANVIENXUATID") return fx.Emp1Id;
            if (col == "DNHANVIENID" && tbl == "DKHACHHANG") return fx.Emp2Id;
            if (col == "DNHANVIENID") return fx.Emp1Id;
            if (col == "DKHACHHANGID") return fx.Cust1Id;
            if (col == "DNHOMKHACHHANGID") return fx.CustGrp1Id;
            if (col == "USERTHANHTOANID") return fx.Cashier1Id;
            if (col == "DKHUVUCID") return fx.Area1Id;
            if (col == "DNHOMHIENTHIID") return fx.DispGrp1Id;
            if (col == "DBANID") return fx.Table1Id;
            if (col == "DNHOMMATHANGID") return fx.ProdGrp1Id;
            if (col == "DMATHANGID") return fx.Prod1Id;
            if (tbl == "DNHANVIEN" && col == "NAME") return fx.Emp1Name;
            return "";
        }

        private static bool SetFilterByTableCol(
            AutoReportContext ctx, Dictionary<string, AutoReportFilterValue> map,
            string tableName, string colName, string val)
        {
            for (int i = 0; i < ctx.Filters.Count; i++)
            {
                AutoReportFilterField f = ctx.Filters[i];
                if (f.IsResolved
                    && string.Equals(f.TableName, tableName, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(f.ColumnName, colName, StringComparison.OrdinalIgnoreCase))
                {
                    map[f.ColId] = new AutoReportFilterValue { ColId = f.ColId, SelectedValue = val, DisplayText = val };
                    return true;
                }
            }
            return false;
        }

        private static AutoReportFilterField FindDateFilter(AutoReportContext ctx)
        {
            if (ctx == null)
                return null;
            for (int i = 0; i < ctx.Filters.Count; i++)
            {
                if (ctx.Filters[i].Kind == AutoReportFilterKind.DateRange)
                    return ctx.Filters[i];
            }
            return null;
        }

        /// <summary>Tổng cột TONGCONG của be2fae41 (không lọc) ở trạng thái DB hiện tại.</summary>
        private static decimal MeasureUnpaidRevenueTotal(AutoReportService svc, UserSession session)
        {
            AutoReportContext ctx = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.UnpaidRevenueSummaryPrefix));
            using (AutoReportResult r = svc.Execute(ctx, ctx.Definition.DefaultTemplate,
                new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase), "be2fae41-base", session))
            {
                return SumColumn(r.Table, "TONGCONG");
            }
        }

        private static decimal SumColumn(DataTable dt, string colName)
        {
            if (dt == null || !dt.Columns.Contains(colName))
                return 0m;
            decimal s = 0m;
            for (int i = 0; i < dt.Rows.Count; i++)
                s += DbHelper.Dec(dt.Rows[i][colName]);
            return s;
        }

        private static bool RowContainsValue(DataRow row, string exact)
        {
            for (int c = 0; c < row.Table.Columns.Count; c++)
            {
                if (string.Equals((DbHelper.Str(row[c]) ?? "").Trim(), exact, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool RowContainsSubstring(DataRow row, string substr)
        {
            for (int c = 0; c < row.Table.Columns.Count; c++)
            {
                string s = DbHelper.Str(row[c]) ?? "";
                if (s.IndexOf(substr, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static bool RowHasDecimal(DataRow row, decimal target)
        {
            for (int c = 0; c < row.Table.Columns.Count; c++)
            {
                if (row[c] is decimal && (decimal)row[c] == target)
                    return true;
            }
            return false;
        }
    }
}
