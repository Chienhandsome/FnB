using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest phần lõi SQL/cấu hình cũ/LOAI/D1/D2/D3 đợt B6 (docs/specs/bao-cao/b6-kho-tu-sinh.md):
    /// - B6-2: cấu hình cũ (dòng COLID rỗng, suy cha khóa ngoại gần nhất phía trên, cột trùng DATAFIELD):
    ///   chuyển kho ra đúng Kho xuất/Kho nhập, NV xuất/NV nhập; phiếu nhập ra đúng NCC/Kho nhập/NV nhập;
    ///   chạy được cả 28 câu (lọc rỗng &amp; lọc có giá trị).
    /// - B6-3: mỗi nhóm chỉ đúng LOAI (1/2/3/4/bill bán); D2 loại STATUS = 0 ở cả 28 báo cáo.
    /// - B6-4: D1 tổng hợp theo ngày gom 2 phiếu cùng ngày thành 1 dòng; danh sách nhóm lưới theo phần ngày
    ///   (vẫn giữ giờ ở ô); D3 phiếu 15:00 ngày cuối có mặt.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportAutoB6Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            ReportAutoB6Fixture fx = null;
            Dictionary<string, string> srepBefore = SnapshotSreport(db);
            Dictionary<string, string> stplBefore = SnapshotSreportTemplate(db);
            try
            {
                UserSession adminSession = CreateReportB0AdminSession(db);
                AppSession.Current = adminSession;
                var svc = new AutoReportService(db);

                fx = SeedReportAutoB6Fixture(db);

                ReportAutoB6_TestMenuAndRouting_B6_1(db);
                ReportAutoB6_TestLegacyConfigAndDuplicateCols_B6_2(svc, adminSession, fx);
                ReportAutoB6_TestDocTypesAndD2Status30_B6_3(svc, adminSession, fx);
                ReportAutoB6_TestD1AndD3DateRules_B6_4(svc, adminSession, fx);
                ReportAutoB6_TestSpecialConditions_B6_5(db, svc, adminSession, fx);
                ReportAutoB6_TestFiltersAndNoFilterReports_B6_6(db, svc, adminSession, fx);
                ReportAutoB6_TestD4CostVisibility_B6_7(db, svc, fx);
                ReportAutoB6_TestPrintPreviewExcelAll28_B6_8(db, adminSession, fx);
                ReportAutoB6_TestArchitectureAndReadOnly_B6_9(svc, adminSession, fx, db, srepBefore, stplBefore);
            }
            finally
            {
                if (fx != null)
                    CleanupReportAutoB6Fixture(db, fx);
                AppSession.Current = savedSession;
            }
        }

        private static void ReportAutoB6_TestLegacyConfigAndDuplicateCols_B6_2(
            AutoReportService svc, UserSession session, ReportAutoB6Fixture fx)
        {
            bool pureLegacyOk = VerifyLegacyParentAndDuplicateColumnMappingPure();

            // 1) Chuyển kho 658e1891: kiểm tra cột Kho xuất vs Kho nhập, NV xuất vs NV nhập không đổ cùng giá trị.
            bool transferColsOk = false;
            string transferDetail = "";
            AutoReportContext ctxCk = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.StockTransferListByDayPrefix));
            using (AutoReportResult rCk = svc.Execute(ctxCk, ctxCk.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxCk, fx.Day10, fx.Day10), "658e1891", session))
            {
                DataRow rowA = FindRowBySubstring(rCk.Table, fx.Ck10ANumber);
                DataRow rowB = FindRowBySubstring(rCk.Table, fx.Ck10BNumber);

                int whOutIdx = FindVisibleColIndexByDataField(rCk.VisibleColumns, "DKHOHANG_NAME");
                int whInIdx = FindVisibleColIndexByDataField(rCk.VisibleColumns, "DKHOHANG_NAME2");
                int empOutIdx = FindVisibleColIndexByDataField(rCk.VisibleColumns, "DNHANVIEN_NAME");
                int empInIdx = FindVisibleColIndexByDataField(rCk.VisibleColumns, "DNHANVIEN_NAME2");

                AutoReportDisplayRow dispA = FindDisplayDataRowByText(rCk.DisplayRows, fx.Ck10ANumber);
                AutoReportDisplayRow dispB = FindDisplayDataRowByText(rCk.DisplayRows, fx.Ck10BNumber);

                bool aOk = rowA != null && dispA != null
                    && whOutIdx >= 0 && whInIdx >= 0 && empOutIdx >= 0 && empInIdx >= 0
                    && string.Equals(DbHelper.Str(dispA.Values[whOutIdx]), fx.WhSrcName, StringComparison.Ordinal)
                    && string.Equals(DbHelper.Str(dispA.Values[whInIdx]), fx.WhDstName, StringComparison.Ordinal)
                    && string.Equals(DbHelper.Str(dispA.Values[empOutIdx]), fx.EmpOutName, StringComparison.Ordinal)
                    && string.Equals(DbHelper.Str(dispA.Values[empInIdx]), fx.EmpInName, StringComparison.Ordinal);

                bool bOk = rowB != null && dispB != null
                    && whOutIdx >= 0 && whInIdx >= 0 && empOutIdx >= 0 && empInIdx >= 0
                    && string.Equals(DbHelper.Str(dispB.Values[whOutIdx]), fx.WhDstName, StringComparison.Ordinal)
                    && string.Equals(DbHelper.Str(dispB.Values[whInIdx]), fx.WhSrcName, StringComparison.Ordinal)
                    && string.Equals(DbHelper.Str(dispB.Values[empOutIdx]), fx.EmpInName, StringComparison.Ordinal)
                    && string.Equals(DbHelper.Str(dispB.Values[empInIdx]), fx.EmpOutName, StringComparison.Ordinal);

                transferColsOk = aOk && bOk;
                transferDetail = "ckA=" + aOk + ",ckB=" + bOk + ",idx=" + whOutIdx + "/" + whInIdx + "/" + empOutIdx + "/" + empInIdx;
            }

            // 2) Chuyển kho theo NV xuất (c633486e) vs theo NV nhập (e6af21c3): cùng phiếu CK10A phải nằm dưới 2 tiêu đề nhóm khác nhau.
            bool transferGroupDistinctOk = false;
            AutoReportContext ctxCkOut = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.StockTransferListByOutEmployeePrefix));
            string outGroupHeader = "";
            using (AutoReportResult rOut = svc.Execute(ctxCkOut, ctxCkOut.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxCkOut, fx.Day10, fx.Day10), "c633486e", session))
            {
                outGroupHeader = FindGroupHeaderForDataRow(rOut.DisplayRows, fx.Ck10ANumber);
            }
            AutoReportContext ctxCkIn = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.StockTransferListByInEmployeePrefix));
            string inGroupHeader = "";
            using (AutoReportResult rIn = svc.Execute(ctxCkIn, ctxCkIn.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxCkIn, fx.Day10, fx.Day10), "e6af21c3", session))
            {
                inGroupHeader = FindGroupHeaderForDataRow(rIn.DisplayRows, fx.Ck10ANumber);
            }
            // Mẫu gốc của e6af21c3 (ebd240ed) chỉ có một DATAFIELD DNHANVIEN_NAME "Nhân viên xuất" với NHOM1 = 30,
            // giống hệt mẫu c633486e: giữ y hệt nên cả hai báo cáo nhóm theo NV xuất (ghi trong brief B6).
            transferGroupDistinctOk = outGroupHeader.IndexOf(fx.EmpOutName, StringComparison.Ordinal) >= 0
                && inGroupHeader.IndexOf(fx.EmpOutName, StringComparison.Ordinal) >= 0;

            // 3) Danh sách phiếu nhập kho (6f05434d): đúng NCC, Kho nhập, NV nhập.
            bool purchaseListOk = false;
            AutoReportContext ctxPn = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.StockPurchaseListByDayPrefix));
            using (AutoReportResult rPn = svc.Execute(ctxPn, ctxPn.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxPn, fx.Day10, fx.Day10), "6f05434d", session))
            {
                DataRow rowPnA = FindRowBySubstring(rPn.Table, fx.Pn10ANumber);
                purchaseListOk = rowPnA != null
                    && RowContainsValue(rowPnA, fx.Supp1Name)
                    && RowContainsValue(rowPnA, fx.WhDstName)
                    && RowContainsValue(rowPnA, fx.EmpInName);
            }

            // 4) Cả 28 báo cáo B6 chạy không lỗi Firebird với lọc rỗng và lọc có giá trị.
            List<AutoReportEntry> b6Entries = AutoReportRegistry.GetByBatch(6);
            int emptyOk = 0;
            int filledOk = 0;
            string errRuns = "";
            for (int i = 0; i < b6Entries.Count; i++)
            {
                string prefix = b6Entries[i].ReportIdPrefix;
                string rid = svc.FindReportIdByPrefix(prefix);
                if (string.IsNullOrEmpty(rid))
                {
                    errRuns += prefix + ":noId; ";
                    continue;
                }
                AutoReportContext ctx = svc.LoadContext(rid);
                try
                {
                    var emptyVals = new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase);
                    using (AutoReportResult r1 = svc.Execute(ctx, ctx.Definition.DefaultTemplate, emptyVals, prefix, session))
                    {
                        if (string.IsNullOrEmpty(r1.ErrorMessage) && r1.Table != null)
                            emptyOk++;
                        else
                            errRuns += prefix + "(e):" + SanitizeDetailToken(r1.ErrorMessage) + "; ";
                    }
                }
                catch (Exception ex)
                {
                    errRuns += prefix + "(e):" + SanitizeDetailToken(ex.Message) + "; ";
                }
                try
                {
                    Dictionary<string, AutoReportFilterValue> filledVals = BuildPopulatedFiltersForB6(ctx, fx);
                    using (AutoReportResult r2 = svc.Execute(ctx, ctx.Definition.DefaultTemplate, filledVals, prefix, session))
                    {
                        if (string.IsNullOrEmpty(r2.ErrorMessage) && r2.Table != null)
                            filledOk++;
                        else
                            errRuns += prefix + "(f):" + SanitizeDetailToken(r2.ErrorMessage) + "; ";
                    }
                }
                catch (Exception ex)
                {
                    errRuns += prefix + "(f):" + SanitizeDetailToken(ex.Message) + "; ";
                }
            }

            Check("B6-2: cấu hình cũ & cột trùng DATAFIELD đúng (Chuyển kho: Kho xuất/Kho nhập, NV xuất/NV nhập; Nhập: NCC/Kho/NV; 28/28 chạy không lỗi)",
                pureLegacyOk && transferColsOk && transferGroupDistinctOk && purchaseListOk && emptyOk == 28 && filledOk == 28,
                SingleLine("pure=" + pureLegacyOk + ", " + transferDetail + ", grpDiff=" + transferGroupDistinctOk
                    + ", pn=" + purchaseListOk + ", empty=" + emptyOk + "/28, filled=" + filledOk + "/28"
                    + (errRuns.Length > 0 ? ", err=" + errRuns : "")));
        }

        private static bool VerifyLegacyParentAndDuplicateColumnMappingPure()
        {
            var schema = new AutoReportSchemaCatalog();
            schema.TablesById["T_DH"] = new AutoReportTableMeta { Id = "T_DH", Name = "TDONHANG" };
            schema.TablesById["T_KHO"] = new AutoReportTableMeta { Id = "T_KHO", Name = "DKHOHANG" };
            schema.TablesById["T_NV"] = new AutoReportTableMeta { Id = "T_NV", Name = "DNHANVIEN" };

            schema.ColumnsById["C_NGAY"] = new AutoReportColumnMeta { Id = "C_NGAY", Name = "NGAY", TableDescId = "T_DH" };
            schema.ColumnsById["C_KX"] = new AutoReportColumnMeta { Id = "C_KX", Name = "DKHOXUATID", TableDescId = "T_DH", RefTableId = "T_KHO" };
            schema.ColumnsById["C_KN"] = new AutoReportColumnMeta { Id = "C_KN", Name = "DKHONHAPID", TableDescId = "T_DH", RefTableId = "T_KHO" };
            schema.ColumnsById["C_KHO_NAME"] = new AutoReportColumnMeta { Id = "C_KHO_NAME", Name = "NAME", TableDescId = "T_KHO" };
            schema.ColumnsById["C_NVX"] = new AutoReportColumnMeta { Id = "C_NVX", Name = "DNHANVIENXUATID", TableDescId = "T_DH", RefTableId = "T_NV" };
            schema.ColumnsById["C_NVN"] = new AutoReportColumnMeta { Id = "C_NVN", Name = "DNHANVIENNHAPID", TableDescId = "T_DH", RefTableId = "T_NV" };
            schema.ColumnsById["C_NV_NAME"] = new AutoReportColumnMeta { Id = "C_NV_NAME", Name = "NAME", TableDescId = "T_NV" };

            var def = new AutoReportDefinition { ReportId = "pure-b6", ReportName = "Pure B6" };
            def.MasterFields.Add(new AutoReportMasterField { Checked = false, ColId = "", TableId = "T_DH", OrderIndex = 0 });
            def.MasterFields.Add(new AutoReportMasterField { Checked = true, ColId = "C_NGAY", TableId = "T_DH", OrderIndex = 1 });
            def.MasterFields.Add(new AutoReportMasterField { Checked = true, ColId = "C_KX", TableId = "T_DH", OrderIndex = 2 });
            def.MasterFields.Add(new AutoReportMasterField { Checked = true, ColId = "C_KHO_NAME", TableId = "T_KHO", OrderIndex = 3 });
            def.MasterFields.Add(new AutoReportMasterField { Checked = true, ColId = "C_KN", TableId = "T_DH", OrderIndex = 4 });
            def.MasterFields.Add(new AutoReportMasterField { Checked = true, ColId = "C_KHO_NAME", TableId = "T_KHO", OrderIndex = 5 });
            def.MasterFields.Add(new AutoReportMasterField { Checked = true, ColId = "C_NVX", TableId = "T_DH", OrderIndex = 6 });
            def.MasterFields.Add(new AutoReportMasterField { Checked = true, ColId = "C_NV_NAME", TableId = "T_NV", OrderIndex = 7 });
            def.MasterFields.Add(new AutoReportMasterField { Checked = true, ColId = "C_NVN", TableId = "T_DH", OrderIndex = 8 });
            def.MasterFields.Add(new AutoReportMasterField { Checked = true, ColId = "C_NV_NAME", TableId = "T_NV", OrderIndex = 9 });

            AutoReportBuiltQuery q = AutoReportSqlBuilder.Build(def, null, schema, null);
            bool sqlOk = q.BaseTableName == "TDONHANG"
                && q.Sql.IndexOf("LEFT OUTER JOIN DKHOHANG DKHOHANG ON DKHOHANG.ID = TDONHANG.DKHOXUATID", StringComparison.OrdinalIgnoreCase) >= 0
                && q.Sql.IndexOf("LEFT OUTER JOIN DKHOHANG DKHOHANG2 ON DKHOHANG2.ID = TDONHANG.DKHONHAPID", StringComparison.OrdinalIgnoreCase) >= 0
                && q.Sql.IndexOf("DKHOHANG.NAME AS DKHOHANG_NAME", StringComparison.OrdinalIgnoreCase) >= 0
                && q.Sql.IndexOf("DKHOHANG2.NAME AS DKHOHANG_NAME2", StringComparison.OrdinalIgnoreCase) >= 0
                && q.Sql.IndexOf("DNHANVIEN.NAME AS DNHANVIEN_NAME", StringComparison.OrdinalIgnoreCase) >= 0
                && q.Sql.IndexOf("DNHANVIEN2.NAME AS DNHANVIEN_NAME2", StringComparison.OrdinalIgnoreCase) >= 0
                && q.SelectedColumnNames.Count == 5
                && q.SelectedOriginalColumnNames.Count == 5;

            var dt = new DataTable("Table0");
            dt.Columns.Add("NGAY", typeof(DateTime));
            dt.Columns.Add("DKHOHANG_NAME", typeof(string));
            dt.Columns.Add("DKHOHANG_NAME2", typeof(string));
            dt.Columns.Add("DNHANVIEN_NAME", typeof(string));
            dt.Columns.Add("DNHANVIEN_NAME2", typeof(string));
            dt.Rows.Add(new DateTime(1962, 5, 10, 10, 0, 0), "Kho A", "Kho B", "NV Xuat", "NV Nhap");

            var tpl = new AutoReportTemplateInfo { Id = "tpl-b6", Name = "Mau" };
            tpl.Columns.Add(new AutoReportTemplateColumn { DataField = "NGAY", Caption = "Ngày", HienThi = 30, Index = 0, ControlType = "Date", OrderIndex = 0 });
            tpl.Columns.Add(new AutoReportTemplateColumn { DataField = "DKHOHANG_NAME", Caption = "Kho xuất", HienThi = 30, Index = 1, OrderIndex = 1 });
            tpl.Columns.Add(new AutoReportTemplateColumn { DataField = "DKHOHANG_NAME", Caption = "Kho nhập", HienThi = 30, Index = 2, OrderIndex = 2 });
            tpl.Columns.Add(new AutoReportTemplateColumn { DataField = "DNHANVIEN_NAME", Caption = "NV xuất", HienThi = 30, Index = 3, OrderIndex = 3 });
            tpl.Columns.Add(new AutoReportTemplateColumn { DataField = "DNHANVIEN_NAME", Caption = "NV nhập", HienThi = 30, Index = 4, Nhom1 = 30, OrderIndex = 4 });

            List<AutoReportTemplateColumn> vis;
            Dictionary<string, decimal> grand;
            List<AutoReportDisplayRow> rows = AutoReportGroupingEngine.BuildDisplayRows(dt, tpl, q, false, null, out vis, out grand);

            bool mapOk = vis.Count == 5
                && vis[1].DisplayCaption == "Kho xuất" && vis[1].DataField == "DKHOHANG_NAME"
                && vis[2].DisplayCaption == "Kho nhập" && vis[2].DataField == "DKHOHANG_NAME2"
                && vis[3].DisplayCaption == "NV xuất" && vis[3].DataField == "DNHANVIEN_NAME"
                && vis[4].DisplayCaption == "NV nhập" && vis[4].DataField == "DNHANVIEN_NAME2"
                && rows.Count == 2
                && rows[0].Kind == AutoReportRowKind.Group1Header && rows[0].GroupLabel.IndexOf("NV Nhap", StringComparison.Ordinal) >= 0
                && DbHelper.Str(rows[1].Values[1]) == "Kho A" && DbHelper.Str(rows[1].Values[2]) == "Kho B";

            return sqlOk && mapOk;
        }

        private static void ReportAutoB6_TestDocTypesAndD2Status30_B6_3(
            AutoReportService svc, UserSession session, ReportAutoB6Fixture fx)
        {
            bool loai1Ok = VerifyOnlyExpectedDocType(svc, session, AutoReportRegistry.StockPurchaseListByDayPrefix, fx.Day10,
                fx.Pn10ANumber, fx.Px10ANumber, fx.Ck10ANumber, fx.Kk10ANumber, fx.Xb10ANumber);
            bool loai2Ok = VerifyOnlyExpectedDocType(svc, session, AutoReportRegistry.StockOtherOutListByDayPrefix, fx.Day10,
                fx.Px10ANumber, fx.Pn10ANumber, fx.Ck10ANumber, fx.Kk10ANumber, fx.Xb10ANumber);
            bool loai3Ok = VerifyOnlyExpectedDocType(svc, session, AutoReportRegistry.StockTransferListByDayPrefix, fx.Day10,
                fx.Ck10ANumber, fx.Pn10ANumber, fx.Px10ANumber, fx.Kk10ANumber, fx.Xb10ANumber);
            bool loai4Ok = VerifyOnlyExpectedDocType(svc, session, AutoReportRegistry.StockTakeListByDayPrefix, fx.Day10,
                fx.Kk10ANumber, fx.Pn10ANumber, fx.Px10ANumber, fx.Ck10ANumber, fx.Xb10ANumber);
            bool salesOutOk = VerifyOnlyExpectedDocType(svc, session, AutoReportRegistry.StockSalesOutByOrderPrefix, fx.Day10,
                fx.Xb10ANumber, fx.XbUnpaidNumber, fx.Pn10ANumber, fx.Px10ANumber, fx.Ck10ANumber);

            // D2: STATUS = 0 ngày 20/05 không có ở cả 28 báo cáo B6.
            List<AutoReportEntry> b6Entries = AutoReportRegistry.GetByBatch(6);
            int cleanCount = 0;
            string leaked = "";
            string[] st0Markers = { fx.PnSt0Number, fx.PxSt0Number, fx.CkSt0Number, fx.KkSt0Number, fx.XbSt0Number };
            for (int i = 0; i < b6Entries.Count; i++)
            {
                string prefix = b6Entries[i].ReportIdPrefix;
                string rid = svc.FindReportIdByPrefix(prefix);
                if (string.IsNullOrEmpty(rid))
                {
                    leaked += prefix + ":noId; ";
                    continue;
                }
                AutoReportContext ctx = svc.LoadContext(rid);
                bool hasDate = FindDateFilter(ctx) != null;
                Dictionary<string, AutoReportFilterValue> vals = hasDate
                    ? BuildDateOnlyFilters(ctx, fx.Day20, fx.Day20)
                    : new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase);

                using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate, vals, prefix, session))
                {
                    bool hasStatus30 = res.BuiltQuery != null
                        && res.BuiltQuery.Sql.IndexOf(".STATUS = 30", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool hasLeak = false;
                    if (res.Table != null)
                    {
                        if (hasDate)
                        {
                            hasLeak = res.Table.Rows.Count > 0;
                        }
                        else
                        {
                            for (int r = 0; r < res.Table.Rows.Count && !hasLeak; r++)
                            {
                                DataRow row = res.Table.Rows[r];
                                for (int m = 0; m < st0Markers.Length; m++)
                                {
                                    if (RowContainsSubstring(row, st0Markers[m]))
                                        hasLeak = true;
                                }
                                if (RowHasDecimal(row, 66000m) || RowHasDecimal(row, 77000m) || RowHasDecimal(row, 19m))
                                    hasLeak = true;
                            }
                        }
                    }

                    if (hasStatus30 && !hasLeak)
                        cleanCount++;
                    else
                        leaked += prefix + "(st30=" + hasStatus30 + ",leak=" + hasLeak + "); ";
                }
            }

            Check("B6-3: mỗi nhóm chỉ đúng loại phiếu (LOAI 1/2/3/4, xuất bán LOAI=0 & DATHANHTOAN=30) và D2 loại STATUS=0 ở cả 28 báo cáo",
                loai1Ok && loai2Ok && loai3Ok && loai4Ok && salesOutOk && cleanCount == 28,
                SingleLine("L1=" + loai1Ok + ", L2=" + loai2Ok + ", L3=" + loai3Ok + ", L4=" + loai4Ok
                    + ", XB=" + salesOutOk + ", D2=" + cleanCount + "/28" + (leaked.Length > 0 ? ", " + leaked : "")));
        }

        private static void ReportAutoB6_TestD1AndD3DateRules_B6_4(
            AutoReportService svc, UserSession session, ReportAutoB6Fixture fx)
        {
            // D1 tổng hợp theo ngày: 2 phiếu nhập 10:00 (85k) + 15:00 (150k) -> 1 dòng 235.000.
            bool pnSumDayOk;
            decimal pnDayTotal = -1m;
            AutoReportContext ctxPnSum = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.StockPurchaseSummaryByDayPrefix));
            using (AutoReportResult rPn = svc.Execute(ctxPnSum, ctxPnSum.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxPnSum, fx.Day10, fx.Day10), "2ca28b4f", session))
            {
                pnDayTotal = rPn.Table != null && rPn.Table.Rows.Count == 1 ? DbHelper.Dec(rPn.Table.Rows[0]["TONGCONG"]) : -1m;
                pnSumDayOk = rPn.HasGroupBy && rPn.Table != null && rPn.Table.Rows.Count == 1 && pnDayTotal == 235000m;
            }

            // D1 tổng hợp xuất khác theo ngày: 54k + 24k -> 1 dòng 78.000.
            bool pxSumDayOk;
            AutoReportContext ctxPxSum = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.StockOtherOutSummaryByDayPrefix));
            using (AutoReportResult rPx = svc.Execute(ctxPxSum, ctxPxSum.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxPxSum, fx.Day10, fx.Day10), "d60b4698", session))
            {
                pxSumDayOk = rPx.HasGroupBy && rPx.Table != null && rPx.Table.Rows.Count == 1
                    && DbHelper.Dec(rPx.Table.Rows[0]["TONGCONG"]) == 78000m;
            }

            // D1 danh sách phiếu chuyển kho theo ngày (658e1891): 2 phiếu cùng ngày 10:00 và 15:00 chung 1 nhóm trên lưới, ô vẫn giữ giờ.
            bool ckListGroupDayOk;
            int g1Count = 0;
            bool keptTime = false;
            AutoReportContext ctxCkList = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.StockTransferListByDayPrefix));
            using (AutoReportResult rCk = svc.Execute(ctxCkList, ctxCkList.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxCkList, fx.Day10, fx.Day10), "658e1891", session))
            {
                bool has10h = false;
                bool has15h = false;
                if (rCk.Table != null && rCk.Table.Columns.Contains("NGAY"))
                {
                    foreach (DataRow row in rCk.Table.Rows)
                    {
                        DateTime dt = Convert.ToDateTime(row["NGAY"]);
                        if (dt.Hour == 10 && dt.Minute == 0) has10h = true;
                        if (dt.Hour == 15 && dt.Minute == 0) has15h = true;
                    }
                }
                keptTime = has10h && has15h;
                int dataRows = 0;
                for (int i = 0; i < rCk.DisplayRows.Count; i++)
                {
                    if (rCk.DisplayRows[i].Kind == AutoReportRowKind.Group1Header) g1Count++;
                    else if (rCk.DisplayRows[i].Kind == AutoReportRowKind.Data) dataRows++;
                }
                ckListGroupDayOk = !rCk.HasGroupBy && rCk.Table != null && rCk.Table.Rows.Count == 2
                    && dataRows == 2 && g1Count == 1 && keptTime;
            }

            // D3: lọc đến ngày 25/05 (Day25..Day25) có đủ phiếu 15:00 của cả 5 nhóm.
            string[] d3Prefixes =
            {
                AutoReportRegistry.StockPurchaseSummaryByDayPrefix,
                AutoReportRegistry.StockOtherOutSummaryByDayPrefix,
                AutoReportRegistry.StockTransferListByDayPrefix,
                AutoReportRegistry.StockTakeItemSummaryByDayPrefix,
                AutoReportRegistry.StockSalesOutByDayPrefix
            };
            int d3Hits = 0;
            for (int i = 0; i < d3Prefixes.Length; i++)
            {
                AutoReportContext ctx = svc.LoadContext(svc.FindReportIdByPrefix(d3Prefixes[i]));
                using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate, BuildDateOnlyFilters(ctx, fx.Day25, fx.Day25), d3Prefixes[i], session))
                {
                    if (res.Table != null && res.Table.Rows.Count >= 1)
                        d3Hits++;
                }
            }

            Check("B6-4 D1 & D3: tổng hợp theo ngày gom 2 phiếu cùng ngày thành 1 dòng; danh sách 658e1891 nhóm lưới theo ngày & giữ giờ; D3 có phiếu 15:00 ngày cuối",
                pnSumDayOk && pxSumDayOk && ckListGroupDayOk && d3Hits == d3Prefixes.Length,
                SingleLine("pnSum=" + pnSumDayOk + "(" + pnDayTotal + "), pxSum=" + pxSumDayOk
                    + ", ckListGrp=" + ckListGroupDayOk + "(g1=" + g1Count + ",time=" + keptTime + "), d3=" + d3Hits + "/" + d3Prefixes.Length));
        }

        private static bool VerifyOnlyExpectedDocType(
            AutoReportService svc, UserSession session, string prefix, DateTime day,
            string mustContain, params string[] mustExclude)
        {
            AutoReportContext ctx = svc.LoadContext(svc.FindReportIdByPrefix(prefix));
            Dictionary<string, AutoReportFilterValue> vals = FindDateFilter(ctx) != null
                ? BuildDateOnlyFilters(ctx, day, day)
                : new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase);

            using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate, vals, prefix, session))
            {
                if (res.Table == null || res.Table.Rows.Count == 0)
                    return false;
                bool foundExpected = FindRowBySubstring(res.Table, mustContain) != null;
                if (!foundExpected)
                    return false;
                for (int i = 0; i < mustExclude.Length; i++)
                {
                    if (FindRowBySubstring(res.Table, mustExclude[i]) != null)
                        return false;
                }
                return true;
            }
        }
    }
}
