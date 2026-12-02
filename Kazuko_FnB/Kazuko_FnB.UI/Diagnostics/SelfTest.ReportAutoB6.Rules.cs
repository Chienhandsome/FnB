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
    /// Selftest điều kiện riêng (B6-5: xuất bán, định lượng, SUM(DONGIA) + chú thích trên màn, SLNHAPCHUAQUYDOI)
    /// và các ô lọc B6 (B6-6: kho nhập/xuất, NV nhập/xuất, NCC, nhóm hàng, mặt hàng, kho chi tiết, tên kho, số phiếu,
    /// và 4 báo cáo không có FILTERCONFIG) kèm các hàm trợ giúp B6.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportAutoB6_TestSpecialConditions_B6_5(
            string db, AutoReportService svc, UserSession session, ReportAutoB6Fixture fx)
        {
            // 1) Xuất bán theo ngày (2e7fc029) & theo đơn (718fa999):
            // ProdGoods (loại 0): (3+2)*15.000 = 75.000; ProdMat (loại 2, XVT=30): 4*7.000 = 28.000; tổng = 103.000.
            // ProdService (loại 1) & bill chưa TT phải bị loại.
            bool salesByDayOk;
            decimal xbDayTotal = -1m;
            AutoReportContext ctxXbDay = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.StockSalesOutByDayPrefix));
            using (AutoReportResult r = svc.Execute(ctxXbDay, ctxXbDay.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxXbDay, fx.Day10, fx.Day10), "2e7fc029", session))
            {
                xbDayTotal = SumColumn(r.Table, "THANHTIEN");
                bool noSvc = FindRowBySubstring(r.Table, fx.ProdServiceName) == null;
                bool hasGoods = FindRowBySubstring(r.Table, fx.ProdGoodsName) != null;
                bool hasMat = FindRowBySubstring(r.Table, fx.ProdMatName) != null;
                salesByDayOk = xbDayTotal == 103000m && noSvc && hasGoods && hasMat;
            }

            bool salesByOrderOk;
            decimal xbOrdTotal = -1m;
            AutoReportContext ctxXbOrd = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.StockSalesOutByOrderPrefix));
            using (AutoReportResult r = svc.Execute(ctxXbOrd, ctxXbOrd.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxXbOrd, fx.Day10, fx.Day10), "718fa999", session))
            {
                xbOrdTotal = SumColumn(r.Table, "THANHTIEN");
                bool noSvc = FindRowBySubstring(r.Table, fx.ProdServiceName) == null;
                bool noUnp = FindRowBySubstring(r.Table, fx.XbUnpaidNumber) == null;
                salesByOrderOk = xbOrdTotal == 103000m && noSvc && noUnp;
            }

            // 2) Xuất định lượng theo đơn (14273915): chỉ dòng XUATVATTU = 30 (ProdMat, SL=4, 28.000), không tổng.
            bool materialOk;
            decimal matTotal = -1m;
            AutoReportContext ctxMat = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.StockMaterialOutByOrderPrefix));
            using (AutoReportResult r = svc.Execute(ctxMat, ctxMat.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxMat, fx.Day10, fx.Day10), "14273915", session))
            {
                matTotal = SumColumn(r.Table, "THANHTIEN");
                bool onlyMat = r.Table != null && r.Table.Rows.Count == 1
                    && FindRowBySubstring(r.Table, fx.ProdMatName) != null
                    && FindRowBySubstring(r.Table, fx.ProdGoodsName) == null;
                materialOk = !r.HasGroupBy && onlyMat && matTotal == 28000m;
            }

            // 3) Tổng hợp mặt hàng nhập (cfded01e, 40f739fa, e91fe369): giữ SUM(DONGIA) = 20.000 + 25.000 = 45.000
            // và hiện chú thích "Đơn giá là tổng đơn giá các dòng" trên màn.
            bool sumDonGiaOk;
            decimal sumDg = -1m;
            decimal sumTt = -1m;
            AutoReportContext ctxPnItem = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.StockPurchaseItemByDayPrefix));
            using (AutoReportResult r = svc.Execute(ctxPnItem, ctxPnItem.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxPnItem, fx.Day10, fx.Day10), "e91fe369", session))
            {
                bool sqlHasSumDg = r.BuiltQuery != null
                    && r.BuiltQuery.Sql.IndexOf("SUM(", StringComparison.OrdinalIgnoreCase) >= 0
                    && r.BuiltQuery.Sql.IndexOf("DONGIA", StringComparison.OrdinalIgnoreCase) >= 0;
                sumDg = SumColumnWhereRowMatches(r.Table, fx.ProdGoodsName, "DONGIA");
                sumTt = SumColumnWhereRowMatches(r.Table, fx.ProdGoodsName, "THANHTIEN");
                sumDonGiaOk = sqlHasSumDg && sumDg == 45000m && sumTt == 230000m;
            }
            bool notesOk = VerifyPurchaseItemScreenNotesOnUi(db, session);

            // 4) Chuyển kho mặt hàng (f139fd9c, 281af06c, d7c873b9): SL lấy SLNHAPCHUAQUYDOI = 5 + 2 = 7 (không cộng dòng xuất đối ứng).
            bool transferQtyOk;
            decimal ckQty = -1m;
            AutoReportContext ctxCkItem = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.StockTransferItemByDayPrefix));
            using (AutoReportResult r = svc.Execute(ctxCkItem, ctxCkItem.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxCkItem, fx.Day10, fx.Day10), "f139fd9c", session))
            {
                ckQty = SumColumnWhereRowMatches(r.Table, fx.ProdGoodsName, "SLNHAPCHUAQUYDOI");
                transferQtyOk = r.Table != null && r.Table.Columns.Contains("SLNHAPCHUAQUYDOI") && ckQty == 7m;
            }

            Check("B6-5 điều kiện riêng: xuất bán (103.000, loại 0/2), định lượng (XVT=30, 28.000), SUM(DONGIA)=45.000 + chú thích màn 3/3, chuyển kho SLNHAPCHUAQUYDOI=7",
                salesByDayOk && salesByOrderOk && materialOk && sumDonGiaOk && notesOk && transferQtyOk,
                SingleLine("xbDay=" + xbDayTotal + ", xbOrd=" + xbOrdTotal + ", mat=" + matTotal + "(" + materialOk
                    + "), sumDg=" + sumDg + "/" + sumTt + ", notes=" + notesOk + ", ckQty=" + ckQty));
        }

        private static bool VerifyPurchaseItemScreenNotesOnUi(string db, UserSession session)
        {
            string[] notedPrefixes =
            {
                AutoReportRegistry.StockPurchaseItemBySupplierPrefix,
                AutoReportRegistry.StockPurchaseItemByEmployeePrefix,
                AutoReportRegistry.StockPurchaseItemByDayPrefix
            };
            for (int i = 0; i < notedPrefixes.Length; i++)
            {
                string rid = FindReportIdByPrefix(db, notedPrefixes[i]);
                if (string.IsNullOrEmpty(rid))
                    return false;
                using (var host = MakeOffscreenHost())
                {
                    var view = new AutoReportView(session, rid, notedPrefixes[i]) { Dock = DockStyle.Fill, SuppressErrorPopup = true };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        if (!view.NoteVisibleForTest
                            || !string.Equals(view.NoteTextForTest, AutoReportRegistry.PurchaseItemUnitPriceSumNote, StringComparison.Ordinal))
                        {
                            return false;
                        }
                    }
                    finally
                    {
                        host.Close();
                    }
                }
            }

            // Báo cáo khác (vd chuyển kho 658e1891) không hiện chú thích.
            string otherId = FindReportIdByPrefix(db, AutoReportRegistry.StockTransferListByDayPrefix);
            using (var host = MakeOffscreenHost())
            {
                var view = new AutoReportView(session, otherId, "658e1891") { Dock = DockStyle.Fill, SuppressErrorPopup = true };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    return !view.NoteVisibleForTest;
                }
                finally
                {
                    host.Close();
                }
            }
        }

        private static void ReportAutoB6_TestFiltersAndNoFilterReports_B6_6(
            string db, AutoReportService svc, UserSession session, ReportAutoB6Fixture fx)
        {
            bool whInOk = VerifyB6FilterNarrowing(svc, session, AutoReportRegistry.StockPurchaseListByDayPrefix,
                fx.PeriodFrom, fx.PeriodTo, "TDONHANG", "DKHONHAPID", fx.WhDstId);
            bool whOutOk = VerifyB6FilterNarrowing(svc, session, AutoReportRegistry.StockTransferListByDayPrefix,
                fx.PeriodFrom, fx.PeriodTo, "TDONHANG", "DKHOXUATID", fx.WhSrcId);
            bool empInOk = VerifyB6FilterNarrowing(svc, session, AutoReportRegistry.StockPurchaseListByDayPrefix,
                fx.PeriodFrom, fx.PeriodTo, "TDONHANG", "DNHANVIENNHAPID", fx.EmpInId);
            bool empOutOk = VerifyB6FilterNarrowing(svc, session, AutoReportRegistry.StockOtherOutListByDayPrefix,
                fx.PeriodFrom, fx.PeriodTo, "TDONHANG", "DNHANVIENXUATID", fx.EmpOutId);
            bool suppOk = VerifyB6FilterNarrowing(svc, session, AutoReportRegistry.StockPurchaseListByDayPrefix,
                fx.PeriodFrom, fx.PeriodTo, "TDONHANG", "DNHACUNGCAPID", fx.Supp1Id);
            bool prodGrpOk = VerifyB6FilterNarrowing(svc, session, AutoReportRegistry.StockSalesOutByDayPrefix,
                fx.PeriodFrom, fx.PeriodTo, "DMATHANG", "DNHOMMATHANGID", fx.ProdGrp2Id);
            bool prodOk = VerifyB6FilterNarrowing(svc, session, AutoReportRegistry.StockSalesOutByDayPrefix,
                fx.PeriodFrom, fx.PeriodTo, "TDONHANGCHITIET", "DMATHANGID", fx.ProdMatId);
            bool detailWhOk = VerifyB6FilterNarrowing(svc, session, AutoReportRegistry.StockSalesOutByDayPrefix,
                fx.PeriodFrom, fx.PeriodTo, "TDONHANGCHITIET", "DKHOHANGID", fx.WhDstId);
            bool whNameOk = VerifySingleB6Filter(svc, session, AutoReportRegistry.StockPurchaseListBySupplierPrefix,
                fx.Day10, fx.Day10, "DKHOHANG", "NAME", fx.WhDstName, "TONGCONG", 85000m)
                || VerifyB6FilterNarrowing(svc, session, AutoReportRegistry.StockPurchaseListBySupplierPrefix,
                    fx.PeriodFrom, fx.PeriodTo, "DKHOHANG", "NAME", fx.WhDstName);

            // Số phiếu (TDONHANG.NAME) là ô nhập chữ (TextInput), kiểm cả tầng Service và UI thật (gõ chữ + bấm Tải dữ liệu).
            bool docNoSvcOk = VerifySingleB6Filter(svc, session, AutoReportRegistry.StockPurchaseListByDayPrefix,
                fx.Day10, fx.Day10, "TDONHANG", "NAME", fx.Pn10ANumber, "TONGCONG", 85000m);
            bool docNoUiOk = VerifyDocNumberTextInputOnUi(db, session, fx);

            // 4 báo cáo không có FILTERCONFIG: không có ô lọc trên UI và vẫn chạy ra dữ liệu.
            string[] noFilterPrefixes =
            {
                AutoReportRegistry.StockTakeListByDayPrefix,
                AutoReportRegistry.StockTakeListByEmployeePrefix,
                AutoReportRegistry.StockTakeItemSummaryByEmployeePrefix,
                AutoReportRegistry.StockOtherOutListByEmployeePrefix
            };
            int noFilterOk = 0;
            for (int i = 0; i < noFilterPrefixes.Length; i++)
            {
                string rid = svc.FindReportIdByPrefix(noFilterPrefixes[i]);
                AutoReportContext ctx = svc.LoadContext(rid);
                using (var host = MakeOffscreenHost())
                {
                    var view = new AutoReportView(session, rid, noFilterPrefixes[i]) { Dock = DockStyle.Fill, SuppressErrorPopup = true };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        bool zeroFilters = ctx.Filters.Count == 0 && view.FilterCountForTest == 0;
                        bool ranOk = view.LoadedResultForTest != null
                            && string.IsNullOrEmpty(view.LastErrorMessageForTest)
                            && view.LoadedResultForTest.Table != null
                            && view.LoadedResultForTest.Table.Rows.Count >= 1;
                        if (zeroFilters && ranOk)
                            noFilterOk++;
                    }
                    finally
                    {
                        host.Close();
                    }
                }
            }

            Check("B6-6 ô lọc: kho nhập/xuất, NV nhập/xuất, NCC, nhóm hàng, mặt hàng, kho chi tiết, tên kho (DKHOHANG.NAME), số phiếu (TDONHANG.NAME ô nhập chữ) & 4/4 báo cáo không FILTERCONFIG",
                whInOk && whOutOk && empInOk && empOutOk && suppOk && prodGrpOk && prodOk && detailWhOk
                    && whNameOk && docNoSvcOk && docNoUiOk && noFilterOk == 4,
                SingleLine("whIn=" + whInOk + ",whOut=" + whOutOk + ",empIn=" + empInOk + ",empOut=" + empOutOk
                    + ",supp=" + suppOk + ",pGrp=" + prodGrpOk + ",prod=" + prodOk + ",dWh=" + detailWhOk
                    + ",whName=" + whNameOk + ",docNo=" + docNoSvcOk + "/" + docNoUiOk + ",noCfg=" + noFilterOk + "/4"));
        }

        private static bool VerifyDocNumberTextInputOnUi(string db, UserSession session, ReportAutoB6Fixture fx)
        {
            string rid = FindReportIdByPrefix(db, AutoReportRegistry.StockPurchaseListByDayPrefix);
            if (string.IsNullOrEmpty(rid))
                return false;
            using (var host = MakeOffscreenHost())
            {
                var view = new AutoReportView(session, rid, "6f05434d") { Dock = DockStyle.Fill, SuppressErrorPopup = true };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    bool hasTextBox = view.FindTextFilterForTest("TDONHANG", "NAME") != null;
                    view.SetDateRangeForTest(fx.Day10, fx.Day10);
                    bool setTxt = view.SetTextFilterForTest("TDONHANG", "NAME", fx.Pn10ANumber);
                    view.GridButtonForTest.PerformClick();
                    view.LoadButtonForTest.PerformClick();
                    Application.DoEvents();

                    AutoReportResult res = view.LoadedResultForTest;
                    return hasTextBox && setTxt && res != null && res.Table != null
                        && res.Table.Rows.Count == 1
                        && SumColumn(res.Table, "TONGCONG") == 85000m
                        && res.BuiltQuery != null
                        && res.BuiltQuery.Sql.IndexOf("TDONHANG.NAME = @P", StringComparison.OrdinalIgnoreCase) >= 0;
                }
                finally
                {
                    host.Close();
                }
            }
        }

        // ------------------------------------------------------------------ Helpers B6

        private static bool VerifyB6FilterNarrowing(
            AutoReportService svc, UserSession session, string preferredPrefix,
            DateTime from, DateTime to, string tableName, string colName, string val)
        {
            if (TryVerifySingleFilterNarrowing(svc, session, preferredPrefix, from, to, tableName, colName, val))
                return true;

            List<AutoReportEntry> b6Entries = AutoReportRegistry.GetByBatch(6);
            for (int i = 0; i < b6Entries.Count; i++)
            {
                string p = b6Entries[i].ReportIdPrefix;
                if (string.Equals(p, preferredPrefix, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (TryVerifySingleFilterNarrowing(svc, session, p, from, to, tableName, colName, val))
                    return true;
            }
            return false;
        }

        private static bool TryVerifySingleFilterNarrowing(
            AutoReportService svc, UserSession session, string prefix,
            DateTime from, DateTime to, string tableName, string colName, string val)
        {
            string rid = svc.FindReportIdByPrefix(prefix);
            if (string.IsNullOrEmpty(rid))
                return false;
            AutoReportContext ctx = svc.LoadContext(rid);
            Dictionary<string, AutoReportFilterValue> baseVals = BuildDateOnlyFilters(ctx, from, to);
            Dictionary<string, AutoReportFilterValue> filteredVals = BuildDateOnlyFilters(ctx, from, to);
            if (!SetFilterByTableCol(ctx, filteredVals, tableName, colName, val))
                return false;

            int baseRows;
            using (AutoReportResult rBase = svc.Execute(ctx, ctx.Definition.DefaultTemplate, baseVals, prefix, session))
            {
                if (rBase.Table == null || !string.IsNullOrEmpty(rBase.ErrorMessage))
                    return false;
                baseRows = rBase.Table.Rows.Count;
            }
            using (AutoReportResult rFilt = svc.Execute(ctx, ctx.Definition.DefaultTemplate, filteredVals, prefix, session))
            {
                bool hasParamClause = rFilt.BuiltQuery != null
                    && rFilt.BuiltQuery.Sql.IndexOf("." + colName + " = @P", StringComparison.OrdinalIgnoreCase) >= 0;
                return hasParamClause
                    && rFilt.Table != null
                    && string.IsNullOrEmpty(rFilt.ErrorMessage)
                    && rFilt.Table.Rows.Count > 0
                    && rFilt.Table.Rows.Count < baseRows;
            }
        }

        private static decimal SumColumnWhereRowMatches(DataTable dt, string substr, string colName)
        {
            if (dt == null || !dt.Columns.Contains(colName))
                return -1m;
            decimal sum = 0m;
            bool matchedAny = false;
            for (int r = 0; r < dt.Rows.Count; r++)
            {
                if (RowContainsSubstring(dt.Rows[r], substr))
                {
                    sum += DbHelper.Dec(dt.Rows[r][colName]);
                    matchedAny = true;
                }
            }
            return matchedAny ? sum : -1m;
        }

        private static bool VerifySingleB6Filter(
            AutoReportService svc, UserSession session, string prefix,
            DateTime from, DateTime to, string tableName, string colName, string val,
            string sumColName, decimal expectedSum)
        {
            string rid = svc.FindReportIdByPrefix(prefix);
            if (string.IsNullOrEmpty(rid))
                return false;
            AutoReportContext ctx = svc.LoadContext(rid);
            Dictionary<string, AutoReportFilterValue> vals = BuildDateOnlyFilters(ctx, from, to);
            if (!SetFilterByTableCol(ctx, vals, tableName, colName, val))
                return false;
            using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate, vals, prefix, session))
            {
                return res.Table != null
                    && string.IsNullOrEmpty(res.ErrorMessage)
                    && SumColumn(res.Table, sumColName) == expectedSum;
            }
        }

        private static Dictionary<string, AutoReportFilterValue> BuildPopulatedFiltersForB6(
            AutoReportContext ctx, ReportAutoB6Fixture fx)
        {
            Dictionary<string, AutoReportFilterValue> map = BuildDateOnlyFilters(ctx, fx.PeriodFrom, fx.PeriodTo);
            for (int i = 0; i < ctx.Filters.Count; i++)
            {
                AutoReportFilterField f = ctx.Filters[i];
                if (!f.IsResolved || f.Kind == AutoReportFilterKind.DateRange)
                    continue;
                string v = ResolveFixtureValueForB6Filter(f, fx);
                if (!string.IsNullOrEmpty(v))
                    map[f.ColId] = new AutoReportFilterValue { ColId = f.ColId, SelectedValue = v, DisplayText = v };
            }
            return map;
        }

        private static string ResolveFixtureValueForB6Filter(AutoReportFilterField f, ReportAutoB6Fixture fx)
        {
            string col = (f.ColumnName ?? "").ToUpperInvariant();
            string tbl = (f.TableName ?? "").ToUpperInvariant();
            if (col == "DKHONHAPID") return fx.WhDstId;
            if (col == "DKHOXUATID" || col == "DKHOHANGID") return fx.WhSrcId;
            if (col == "DNHANVIENNHAPID") return fx.EmpInId;
            if (col == "DNHANVIENXUATID") return fx.EmpOutId;
            if (col == "DNHACUNGCAPID") return fx.Supp1Id;
            if (col == "DNHOMMATHANGID") return fx.ProdGrp1Id;
            if (col == "DMATHANGID") return fx.ProdGoodsId;
            if (tbl == "DKHOHANG" && col == "NAME") return fx.WhDstName;
            if (tbl == "TDONHANG" && col == "NAME") return fx.Pn10ANumber;
            if (col == "DCUAHANGID") return fx.StoreId;
            return "";
        }

        private static DataRow FindRowBySubstring(DataTable dt, string substr)
        {
            if (dt == null || string.IsNullOrEmpty(substr))
                return null;
            for (int r = 0; r < dt.Rows.Count; r++)
            {
                if (RowContainsSubstring(dt.Rows[r], substr))
                    return dt.Rows[r];
            }
            return null;
        }

        private static int FindVisibleColIndexByDataField(
            List<AutoReportTemplateColumn> cols, string dataField)
        {
            for (int i = 0; i < cols.Count; i++)
            {
                if (string.Equals(cols[i].DataField, dataField, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        private static AutoReportDisplayRow FindDisplayDataRowByText(List<AutoReportDisplayRow> rows, string substr)
        {
            if (rows == null || string.IsNullOrEmpty(substr))
                return null;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Kind != AutoReportRowKind.Data)
                    continue;
                for (int c = 0; c < rows[i].Values.Length; c++)
                {
                    string s = DbHelper.Str(rows[i].Values[c]) ?? "";
                    if (s.IndexOf(substr, StringComparison.OrdinalIgnoreCase) >= 0)
                        return rows[i];
                }
            }
            return null;
        }

        private static string FindGroupHeaderForDataRow(List<AutoReportDisplayRow> rows, string dataSubstr)
        {
            if (rows == null || string.IsNullOrEmpty(dataSubstr))
                return "";
            string lastGroup1 = "";
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Kind == AutoReportRowKind.Group1Header)
                {
                    lastGroup1 = rows[i].GroupLabel ?? "";
                }
                else if (rows[i].Kind == AutoReportRowKind.Data)
                {
                    for (int c = 0; c < rows[i].Values.Length; c++)
                    {
                        string s = DbHelper.Str(rows[i].Values[c]) ?? "";
                        if (s.IndexOf(dataSubstr, StringComparison.OrdinalIgnoreCase) >= 0)
                            return lastGroup1;
                    }
                }
            }
            return "";
        }
    }
}
