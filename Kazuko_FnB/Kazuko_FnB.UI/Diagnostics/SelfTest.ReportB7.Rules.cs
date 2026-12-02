using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest các tiêu chí B7-6 (sinh nhật hôm nay), B7-7 (món xóa/giảm/trả lại cf342e23),
    /// B7-8 (2 báo cáo SQL 84e983b5 Công thức định lượng &amp; 8df4e25d Chi tiết phân quyền hệ thống + checkbox UI)
    /// và các hàm trợ giúp cho bộ test B7.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportB7_TestBirthdayReport_B7_6(
            AutoReportService svc, UserSession session, ReportB7Fixture fx)
        {
            string rid = svc.FindReportIdByPrefix(AutoReportRegistry.CustomerBirthdayTodayPrefix);
            AutoReportContext ctx = svc.LoadContext(rid);

            bool ok;
            bool hasCurrentDate = false;
            bool hasActiveBday = false;
            bool excludedOther = false;
            bool excludedInactive = false;
            using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate,
                new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase), "12d5ec21", session))
            {
                hasCurrentDate = res.BuiltQuery != null
                    && res.BuiltQuery.Sql.IndexOf("CURRENT_DATE", StringComparison.OrdinalIgnoreCase) >= 0
                    && res.BuiltQuery.Sql.IndexOf("DKHACHHANG.STATUS = 30", StringComparison.OrdinalIgnoreCase) >= 0;
                hasActiveBday = FindRowBySubstring(res.Table, fx.Cust1Name) != null;
                excludedOther = FindRowBySubstring(res.Table, fx.Cust2Name) == null;
                excludedInactive = FindRowBySubstring(res.Table, fx.CustSt0Name) == null;
                ok = string.IsNullOrEmpty(res.ErrorMessage) && hasCurrentDate
                    && hasActiveBday && excludedOther && excludedInactive;
            }

            Check("B7-6 sinh nhật (12d5ec21): giữ CURRENT_DATE, ra khách sinh hôm nay năm 1950 (STATUS=30), bỏ ngày khác & STATUS=0",
                ok,
                SingleLine("curDate=" + hasCurrentDate + ", hit=" + hasActiveBday
                    + ", noOther=" + excludedOther + ", noSt0=" + excludedInactive));
        }

        private static void ReportB7_TestDeletedReducedReturnedItems_B7_7(
            AutoReportService svc, UserSession session, ReportB7Fixture fx)
        {
            string rid = svc.FindReportIdByPrefix(AutoReportRegistry.DeletedReducedReturnedItemsPrefix);
            AutoReportContext ctx = svc.LoadContext(rid);

            AutoReportFilterField dateF = FindDateFilter(ctx);
            bool defaultTodayOk = dateF != null
                && AutoReportDatePresets.ParseOrDefault(dateF.DefaultValue) == AutoReportDatePreset.Today;

            bool mainOk = false;
            string mainDetail = "";
            using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate,
                BuildDateOnlyFilters(ctx, fx.Day12, fx.Day12), "cf342e23", session))
            {
                DataRow rDel = FindRowBySubstring(res.Table, fx.LogDeleteItemName);
                DataRow rRed = FindRowBySubstring(res.Table, fx.LogReduceItemName);
                DataRow rRet = FindRowBySubstring(res.Table, fx.LogReturnItemName);
                DataRow rOther = FindRowBySubstring(res.Table, fx.LogOtherItemName);

                bool delOk = rDel != null
                    && RowContainsSubstring(rDel, "Xóa món")
                    && RowContainsSubstring(rDel, fx.BillActiveName);
                bool redOk = rRed != null
                    && RowContainsSubstring(rRed, "Giảm món")
                    && RowContainsSubstring(rRed, fx.BillCancelName);
                bool retOk = rRet != null
                    && RowContainsSubstring(rRet, "Trả lại")
                    && RowContainsSubstring(rRet, fx.BillActiveName);
                bool countOk = res.Table != null && res.Table.Rows.Count == 3 && rOther == null;

                mainOk = string.IsNullOrEmpty(res.ErrorMessage) && countOk && delOk && redOk && retOk;
                mainDetail = "rows=" + (res.Table == null ? -1 : res.Table.Rows.Count)
                    + ", del=" + delOk + ", red=" + redOk + ", ret=" + retOk + ", noOther=" + (rOther == null);
            }

            // Lọc theo cột chức năng (TLUUVET.CHUCNANG) chỉ ra 1 dòng Giảm món.
            bool funcFilterOk = false;
            Dictionary<string, AutoReportFilterValue> fVals = BuildDateOnlyFilters(ctx, fx.Day12, fx.Day12);
            if (SetFilterByTableCol(ctx, fVals, "TLUUVET", "CHUCNANG", fx.LogReduceFuncName))
            {
                using (AutoReportResult rF = svc.Execute(ctx, ctx.Definition.DefaultTemplate, fVals, "cf342e23-cn", session))
                {
                    funcFilterOk = rF.Table != null && rF.Table.Rows.Count == 1
                        && FindRowBySubstring(rF.Table, fx.LogReduceItemName) != null;
                }
            }

            Check("B7-7 món xóa/giảm/trả (cf342e23): chỉ PHANLOAI 5/6/16, cột loại ra Xóa món/Giảm món/Trả lại, số phiếu từ TDONHANG/TDONHANGHUY, lọc chức năng & mặc định Hôm nay",
                defaultTodayOk && mainOk && funcFilterOk,
                SingleLine("defToday=" + defaultTodayOk + ", " + mainDetail + ", fChucNang=" + funcFilterOk));
        }

        private static void ReportB7_TestSqlReports_B7_8(
            string db, SqlReportService svc, UserSession adminSession, ReportB7Fixture fx)
        {
            bool purePermOk = VerifyPermissionPostProcessorPure();

            // 1) 84e983b5 Công thức định lượng: lọc nhóm 1 có công thức Prod1 -> Prod2 (SL=2.5); nhóm 2 không có; trống vẫn có.
            bool formulaOk;
            string formulaDetail;
            var reqF1 = new SqlReportRequest { Code = SqlReportCode.ProductFormula };
            reqF1.ParamValues["@DNHOMMATHANGID"] = fx.ProdGrp1Id;
            bool f1Hit;
            using (SqlReportResult r1 = svc.Execute(reqF1, adminSession))
            {
                DataRow row = FindRowByString(r1.Table, "MATHANG", fx.Prod1Name);
                f1Hit = row != null
                    && string.Equals(DbHelper.Str(row["VATTU"]), fx.Prod2Name, StringComparison.Ordinal)
                    && DbHelper.Dec(row["SOLUONG"]) == 2.5m
                    && string.Equals(DbHelper.Str(row["DVT"]), "Ly B7", StringComparison.Ordinal)
                    && string.Equals(DbHelper.Str(row["DVT_DINHLUONG"]), "Gram B7", StringComparison.Ordinal);
            }

            var reqF2 = new SqlReportRequest { Code = SqlReportCode.ProductFormula };
            reqF2.ParamValues["@DNHOMMATHANGID"] = fx.ProdGrp2Id;
            bool f2Miss;
            using (SqlReportResult r2 = svc.Execute(reqF2, adminSession))
            {
                f2Miss = FindRowByString(r2.Table, "MATHANG", fx.Prod1Name) == null;
            }

            var reqFAll = new SqlReportRequest { Code = SqlReportCode.ProductFormula };
            reqFAll.ParamValues["@DNHOMMATHANGID"] = "";
            bool fAllHit;
            using (SqlReportResult rAll = svc.Execute(reqFAll, adminSession))
            {
                fAllHit = FindRowByString(rAll.Table, "MATHANG", fx.Prod1Name) != null;
            }
            formulaOk = f1Hit && f2Miss && fAllHit;
            formulaDetail = "f1=" + f1Hit + ",f2=" + f2Miss + ",fAll=" + fAllHit;

            // 2) 8df4e25d Chi tiết phân quyền: kiểm tra cờ XEM/THEM/SUA/XOA/BIKHOA & @HienThiCaBaoCao 0 vs 30.
            bool permNoRptOk;
            var reqP0 = new SqlReportRequest { Code = SqlReportCode.SystemPermissionDetail };
            reqP0.ParamValues["@SGROUPUSERID"] = fx.PermGroupId;
            reqP0.ParamValues["@USERID"] = "";
            reqP0.ParamValues["@HienThiCaBaoCao"] = 0;
            using (SqlReportResult r0 = svc.Execute(reqP0, adminSession))
            {
                DataRow rMulti = FindRowByString(r0.Table, "NAME", fx.FuncMultiName);
                DataRow rView = FindRowByString(r0.Table, "NAME", fx.FuncViewOnlyName);
                DataRow rNoBit = FindRowByString(r0.Table, "NAME", fx.FuncNoBitName);
                bool multiOk = rMulti != null
                    && DbHelper.Str(rMulti["PHANLOAI"]) == "CHỨC NĂNG"
                    && DbHelper.Str(rMulti["XEM"]) == "x"
                    && DbHelper.Str(rMulti["THEM"]) == "x"
                    && DbHelper.Str(rMulti["SUA"]) == "x"
                    && DbHelper.Str(rMulti["XOA"]) == ""
                    && DbHelper.Str(rMulti["BIKHOA"]) == "";
                bool viewOk = rView != null
                    && DbHelper.Str(rView["XEM"]) == ""
                    && DbHelper.Str(rView["SUA"]) == "x"
                    && DbHelper.Str(rView["BIKHOA"]) == "x";
                bool noBitOk = rNoBit != null
                    && DbHelper.Str(rNoBit["XEM"]) == ""
                    && DbHelper.Str(rNoBit["THEM"]) == ""
                    && DbHelper.Str(rNoBit["SUA"]) == ""
                    && DbHelper.Str(rNoBit["XOA"]) == ""
                    && DbHelper.Str(rNoBit["BIKHOA"]) == "x";
                bool noReportRows = FindRowByString(r0.Table, "PHANLOAI", "BÁO CÁO") == null;
                permNoRptOk = multiOk && viewOk && noBitOk && noReportRows;
            }

            bool permWithRptOk;
            var reqP30 = new SqlReportRequest { Code = SqlReportCode.SystemPermissionDetail };
            reqP30.ParamValues["@SGROUPUSERID"] = "";
            reqP30.ParamValues["@USERID"] = fx.PermUserId;
            reqP30.ParamValues["@HienThiCaBaoCao"] = true;
            using (SqlReportResult r30 = svc.Execute(reqP30, adminSession))
            {
                DataRow rRep = FindRowByString(r30.Table, "NAME", fx.PermReportName);
                permWithRptOk = rRep != null
                    // UNION ALL trong Firebird đệm chuỗi hằng 'BÁO CÁO' theo độ dài 'CHỨC NĂNG' (CHAR) nên phải Trim.
                    && (DbHelper.Str(rRep["PHANLOAI"]) ?? "").Trim() == "BÁO CÁO"
                    && DbHelper.Str(rRep["XEM"]) == "x"
                    && DbHelper.Str(rRep["THEM"]) == ""
                    && DbHelper.Str(rRep["SUA"]) == ""
                    && DbHelper.Str(rRep["XOA"]) == ""
                    && DbHelper.Str(rRep["BIKHOA"]) == "";
            }

            // 3) Kiểm tra checkbox "Hiển thị cả báo cáo" thật trên ReportSqlView.
            string uiDetail;
            bool permUiOk = VerifyPermissionCheckboxOnUi(db, adminSession, fx, out uiDetail);

            Check("B7-8 báo cáo SQL: 84e983b5 Công thức định lượng & 8df4e25d Phân quyền đúng cờ Xem/Thêm/Sửa/Xóa/Bị khóa & ô đánh dấu Hiển thị cả báo cáo (0/30)",
                purePermOk && formulaOk && permNoRptOk && permWithRptOk && permUiOk,
                SingleLine("pure=" + purePermOk + ", formula=(" + formulaDetail + "), p0=" + permNoRptOk
                    + ", p30=" + permWithRptOk + ", ui=" + permUiOk + "(" + uiDetail + ")"));
        }

        private static bool VerifyPermissionPostProcessorPure()
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NHOM", typeof(string));
            dt.Columns.Add("MODE", typeof(int));
            dt.Columns.Add("NAME", typeof(string));
            dt.Columns.Add("PHANLOAI", typeof(string));
            dt.Columns.Add("NOTE", typeof(string));
            dt.Columns.Add("GROUPNAME", typeof(string));

            dt.Rows.Add("G", RoleModes.View | RoleModes.Remove, "F_VR", "CHỨC NĂNG", "", "G1");
            dt.Rows.Add("G", RoleModes.Add, "F_VIEW_LOCK", "CHỨC NĂNG", "View", "G1");
            dt.Rows.Add("G", 1, "F_NOBIT", "CHỨC NĂNG", "", "G1");
            dt.Rows.Add("G", 30, "R_ALLOW", "BÁO CÁO", "View", "G2");

            SqlReportB7PostProcessor.ApplyPermissionFlags(dt);

            bool r0 = DbHelper.Str(dt.Rows[0]["XEM"]) == "x" && DbHelper.Str(dt.Rows[0]["XOA"]) == "x"
                && DbHelper.Str(dt.Rows[0]["THEM"]) == "" && DbHelper.Str(dt.Rows[0]["BIKHOA"]) == "";
            bool r1 = DbHelper.Str(dt.Rows[1]["XEM"]) == "" && DbHelper.Str(dt.Rows[1]["THEM"]) == "x"
                && DbHelper.Str(dt.Rows[1]["BIKHOA"]) == "x";
            bool r2 = DbHelper.Str(dt.Rows[2]["XEM"]) == "" && DbHelper.Str(dt.Rows[2]["BIKHOA"]) == "x";
            bool r3 = DbHelper.Str(dt.Rows[3]["XEM"]) == "x" && DbHelper.Str(dt.Rows[3]["BIKHOA"]) == "";
            return r0 && r1 && r2 && r3;
        }

        private static bool VerifyPermissionCheckboxOnUi(
            string db, UserSession session, ReportB7Fixture fx, out string detail)
        {
            detail = "";
            string rid = FindReportIdByPrefix(db, SqlReportB7Definitions.SystemPermissionDetailPrefix);
            if (string.IsNullOrEmpty(rid))
            {
                detail = "noId";
                return false;
            }

            using (var host = MakeOffscreenHost())
            {
                var view = new ReportSqlView(session, rid, "PHANQUYEN")
                {
                    Dock = DockStyle.Fill,
                    SuppressErrorPopup = true
                };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    var chk = view.FindFilterControlForTest("@HienThiCaBaoCao") as CheckBox;
                    bool isCheckbox = chk != null;
                    bool selGroup = view.SelectLookupByIdForTest("@SGROUPUSERID", fx.PermGroupId);

                    if (chk != null) chk.Checked = false;
                    view.GridButtonForTest.PerformClick();
                    view.LoadButtonForTest.PerformClick();
                    Application.DoEvents();
                    int rowsOff = view.GridForTest.Rows.Count;
                    bool hasReportOff = view.LoadedResultForTest != null
                        && FindRowByString(view.LoadedResultForTest.Table, "PHANLOAI", "BÁO CÁO") != null;

                    if (chk != null) chk.Checked = true;
                    view.LoadButtonForTest.PerformClick();
                    Application.DoEvents();
                    int rowsOn = view.GridForTest.Rows.Count;
                    bool hasReportOn = view.LoadedResultForTest != null
                        && FindRowByString(view.LoadedResultForTest.Table, "NAME", fx.PermReportName) != null;

                    detail = "chk=" + isCheckbox + ",grp=" + selGroup + ",off=" + rowsOff + "/" + hasReportOff
                        + ",on=" + rowsOn + "/" + hasReportOn;
                    return isCheckbox && selGroup && rowsOff >= 3 && !hasReportOff && rowsOn > rowsOff && hasReportOn;
                }
                finally
                {
                    host.Close();
                }
            }
        }

        // ------------------------------------------------------------------ Helpers B7

        private static bool VerifyB7SingleFilterSum(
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

        private static bool VerifyB7FilterAcrossBookings(
            AutoReportService svc, UserSession session, string preferredPrefix,
            DateTime from, DateTime to, string tableName, string colName, string filterVal,
            string sumColName, decimal expectedSum)
        {
            if (VerifyB7SingleFilterSum(svc, session, preferredPrefix, from, to, tableName, colName, filterVal, sumColName, expectedSum))
                return true;

            string[] prefixes =
            {
                AutoReportRegistry.BookingListByDayPrefix,
                AutoReportRegistry.BookingListByCustomerPrefix,
                AutoReportRegistry.BookingSummaryByDayPrefix,
                AutoReportRegistry.BookingSummaryByCustomerPrefix,
                AutoReportRegistry.BookingItemSummaryByCustomerPrefix,
                AutoReportRegistry.BookingItemSummaryByDayPrefix
            };
            for (int i = 0; i < prefixes.Length; i++)
            {
                if (string.Equals(prefixes[i], preferredPrefix, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (VerifyB7SingleFilterSum(svc, session, prefixes[i], from, to, tableName, colName, filterVal, sumColName, expectedSum))
                    return true;
            }
            return false;
        }

        private static int CountCleanOnDay20(
            AutoReportService svc, UserSession session, string[] prefixes, DateTime day20, string expectedStatusClause)
        {
            int clean = 0;
            for (int i = 0; i < prefixes.Length; i++)
            {
                string rid = svc.FindReportIdByPrefix(prefixes[i]);
                if (string.IsNullOrEmpty(rid))
                    continue;
                AutoReportContext ctx = svc.LoadContext(rid);
                using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate, BuildDateOnlyFilters(ctx, day20, day20), prefixes[i], session))
                {
                    bool hasClause = res.BuiltQuery != null
                        && res.BuiltQuery.Sql.IndexOf(expectedStatusClause, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (hasClause && res.Table != null && res.Table.Rows.Count == 0)
                        clean++;
                }
            }
            return clean;
        }

        private static bool VerifyCatalogActiveIncludedInactiveExcluded(
            AutoReportService svc, UserSession session, string prefix,
            string expectedStatusClause, string activeMarker, string inactiveMarker)
        {
            string rid = svc.FindReportIdByPrefix(prefix);
            if (string.IsNullOrEmpty(rid))
                return false;
            AutoReportContext ctx = svc.LoadContext(rid);
            using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate,
                new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase), prefix, session))
            {
                bool hasClause = res.BuiltQuery != null
                    && res.BuiltQuery.Sql.IndexOf(expectedStatusClause, StringComparison.OrdinalIgnoreCase) >= 0;
                return hasClause
                    && res.Table != null
                    && FindRowBySubstring(res.Table, activeMarker) != null
                    && FindRowBySubstring(res.Table, inactiveMarker) == null;
            }
        }

        private static Dictionary<string, AutoReportFilterValue> BuildPopulatedFiltersForB7(
            AutoReportContext ctx, ReportB7Fixture fx)
        {
            Dictionary<string, AutoReportFilterValue> map = BuildDateOnlyFilters(ctx, fx.PeriodFrom, fx.PeriodTo);
            for (int i = 0; i < ctx.Filters.Count; i++)
            {
                AutoReportFilterField f = ctx.Filters[i];
                if (!f.IsResolved || f.Kind == AutoReportFilterKind.DateRange)
                    continue;
                string v = ResolveFixtureValueForB7Filter(f, fx);
                if (!string.IsNullOrEmpty(v))
                    map[f.ColId] = new AutoReportFilterValue { ColId = f.ColId, SelectedValue = v, DisplayText = v };
            }
            return map;
        }

        private static string ResolveFixtureValueForB7Filter(AutoReportFilterField f, ReportB7Fixture fx)
        {
            string col = (f.ColumnName ?? "").ToUpperInvariant();
            if (col == "DLYDOTHUCHIID") return fx.ReasonThu1Id;
            if (col == "DCUAHANGID") return fx.StoreAId;
            if (col == "DKHACHHANGID") return fx.Cust1Id;
            if (col == "DNHOMKHACHHANGID") return fx.CustGrp1Id;
            if (col == "DNHANVIENID") return fx.Emp1Id;
            if (col == "DNHOMMATHANGID") return fx.ProdGrp1Id;
            if (col == "DMATHANGID") return fx.Prod1Id;
            if (col == "DLOAIMATHANGID") return "0";
            if (col == "DNHOMTHETRATRUOCID") return fx.CardGrpId;
            if (col == "CHUCNANG") return fx.LogReduceFuncName;
            return "";
        }
    }
}
