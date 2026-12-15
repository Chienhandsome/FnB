using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest phần lõi SQL/D1/D2 đợt B5 (docs/specs/bao-cao/b5-ban-hang-tu-sinh.md):
    /// - B5-2: so kết quả SQL dựng của e618e79e &amp; fe3d424e với SQL chuẩn trong spec từng dòng;
    ///   chạy đủ 24 câu (lọc rỗng &amp; lọc có giá trị); kiểm hàm dựng SQL thuần không cần DB.
    /// - B5-3: D1 (HD 10:00 100k + HD 15:00 50k cùng ngày -> 1 dòng 150k ở e618e79e; danh sách d6cb9177 giữ 2 dòng có giờ).
    /// - B5-4: D2 (HD STATUS = 0 = 7.000 không xuất hiện ở cả 24 báo cáo).
    /// Các ca B5-5..B5-7 đặt ở <c>SelfTest.ReportAutoB5.Rules.cs</c>; UI/In/Kiến trúc ở <c>SelfTest.ReportAutoB5.Ui.cs</c> và <c>.Print.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private const string RefSqlE618 =
            "SELECT CAST(TDONHANG.NGAY AS DATE) AS NGAY, SUM(TDONHANG.TONGCONG) AS TONGCONG, SUM(TDONHANG.TIENTHUE) AS TIENTHUE, " +
            "SUM(TIENHANGCHUAGIAM) AS TIENHANG, SUM(TDONHANG.TIENGIO) AS TIENGIO, SUM(TDONHANG.PHIDICHVU) AS PHIDICHVU, " +
            "SUM(TIENGIAMGIATONG + GIAMGIAMATHANG) AS TIENGIAMGIATONG " +
            "FROM TDONHANG " +
            "WHERE TDONHANG.LOAI=0 AND TDONHANG.DATHANHTOAN=30 AND TDONHANG.STATUS = 30 " +
            "AND TDONHANG.NGAY >= @F0 AND TDONHANG.NGAY <= @T0 " +
            "GROUP BY CAST(TDONHANG.NGAY AS DATE) " +
            "ORDER BY CAST(TDONHANG.NGAY AS DATE) ASC";

        private const string RefSqlFe3d =
            "SELECT TDONHANG.LOAI AS TDONHANG_LOAI, DNHOMMATHANG.NAME AS DNHOMMATHANG_NAME, TDONHANGCHITIET.TILEGIAMGIA AS TILEGIAMGIA, " +
            "SUM(TDONHANGCHITIET.THANHTIEN) AS THANHTIEN, TDONHANGCHITIET.DONGIA AS DONGIA, DDONVITINH.NAME AS DDONVITINH_NAME, " +
            "SUM(COALESCE(SLXUATCHUAQUYDOI, 0)) AS SLXUATCHUAQUYDOI, TDONHANGCHITIET.TENHANG AS TENHANG " +
            "FROM TDONHANGCHITIET " +
            "INNER JOIN TDONHANG TDONHANG ON TDONHANG.ID = TDONHANGCHITIET.TDONHANGID " +
            "LEFT OUTER JOIN DMATHANG DMATHANG ON DMATHANG.ID = TDONHANGCHITIET.DMATHANGID " +
            "LEFT OUTER JOIN DNHOMMATHANG DNHOMMATHANG ON DNHOMMATHANG.ID = DMATHANG.DNHOMMATHANGID " +
            "LEFT OUTER JOIN DDONVITINH DDONVITINH ON DDONVITINH.ID = TDONHANGCHITIET.DDONVITINHID " +
            "WHERE TDONHANG.LOAI=0 AND TDONHANG.DATHANHTOAN=30 " +
            "AND (COALESCE(XUATVATTU, 0) = 0 AND COALESCE(COMBOPARENTID, '') = '') AND TDONHANG.STATUS = 30 " +
            "AND TDONHANG.NGAY >= @F0 AND TDONHANG.NGAY <= @T0 " +
            "GROUP BY TDONHANG.LOAI, DNHOMMATHANG.NAME, TDONHANGCHITIET.TILEGIAMGIA, TDONHANGCHITIET.DONGIA, DDONVITINH.NAME, TDONHANGCHITIET.TENHANG " +
            "ORDER BY TDONHANGCHITIET.TENHANG ASC";

        private static void ReportAutoB5Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            ReportAutoB5Fixture fx = null;
            Dictionary<string, string> srepBefore = SnapshotSreport(db);
            Dictionary<string, string> stplBefore = SnapshotSreportTemplate(db);
            try
            {
                UserSession adminSession = CreateReportB0AdminSession(db);
                AppSession.Current = adminSession;
                var svc = new AutoReportService(db);
                var repo = new AutoReportRepository(db);

                // be2fae41 không có ô lọc nên cộng cả hóa đơn chưa thanh toán có sẵn trong DB nguồn: đo trước để trừ ra.
                decimal unpaidBaseline = MeasureUnpaidRevenueTotal(svc, adminSession);
                fx = SeedReportAutoB5Fixture(db);
                fx.UnpaidBaseline = unpaidBaseline;

                ReportAutoB5_TestMenuAndRouting_B5_1(db);
                ReportAutoB5_TestSqlBuilderAndAll24_B5_2(repo, svc, adminSession, fx);
                ReportAutoB5_TestD1DateGrouping_B5_3(svc, adminSession, fx);
                ReportAutoB5_TestD2Status30All24_B5_4(svc, adminSession, fx);
                ReportAutoB5_TestD3AndDatePresets_B5_5(db, svc, adminSession, fx);
                ReportAutoB5_TestJoinedTableFilters_B5_6(svc, adminSession, fx);
                ReportAutoB5_TestSpecialConditions_B5_7(svc, adminSession, fx);
                ReportAutoB5_TestGridTemplateAndGroups_B5_8(db, adminSession, fx);
                ReportAutoB5_TestPrintPreviewF5ExcelAll24_B5_9(db, adminSession, fx);
                ReportAutoB5_TestArchitectureAndReadOnly_B5_10(db, svc, adminSession, fx, srepBefore, stplBefore);
            }
            finally
            {
                if (fx != null)
                    CleanupReportAutoB5Fixture(db, fx);
                AppSession.Current = savedSession;
            }
        }

        private static void ReportAutoB5_TestSqlBuilderAndAll24_B5_2(
            AutoReportRepository repo, AutoReportService svc, UserSession session, ReportAutoB5Fixture fx)
        {
            bool pureOk = VerifyPureSqlBuilderWithoutDb();

            string e618Detail;
            bool e618Match = CompareGeneratedVsReferenceSql(
                repo, svc, session, AutoReportRegistry.SalesSummaryByDayPrefix, RefSqlE618, fx.PeriodFrom, fx.PeriodTo, out e618Detail);

            string fe3dDetail;
            bool fe3dMatch = CompareGeneratedVsReferenceSql(
                repo, svc, session, AutoReportRegistry.ItemSummaryByDayPrefix, RefSqlFe3d, fx.PeriodFrom, fx.PeriodTo, out fe3dDetail);

            IList<AutoReportEntry> b5Entries = AutoReportRegistry.GetByBatch(5);
            int emptyRunOk = 0;
            int filledRunOk = 0;
            string runErrs = "";

            for (int i = 0; i < b5Entries.Count; i++)
            {
                string prefix = b5Entries[i].ReportIdPrefix;
                string rid = svc.FindReportIdByPrefix(prefix);
                if (string.IsNullOrEmpty(rid))
                {
                    runErrs += prefix + ":noId; ";
                    continue;
                }

                AutoReportContext ctx = svc.LoadContext(rid);
                try
                {
                    var emptyVals = new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase);
                    using (AutoReportResult rEmpty = svc.Execute(ctx, ctx.Definition.DefaultTemplate, emptyVals, b5Entries[i].DefaultTitle, session))
                    {
                        if (string.IsNullOrEmpty(rEmpty.ErrorMessage) && rEmpty.Table != null)
                            emptyRunOk++;
                        else
                            runErrs += prefix + "(empty):" + SanitizeDetailToken(rEmpty.ErrorMessage) + "; ";
                    }
                }
                catch (Exception ex)
                {
                    runErrs += prefix + "(empty):" + SanitizeDetailToken(ex.Message) + "; ";
                }

                try
                {
                    Dictionary<string, AutoReportFilterValue> filledVals = BuildPopulatedFiltersForB5(ctx, fx);
                    using (AutoReportResult rFilled = svc.Execute(ctx, ctx.Definition.DefaultTemplate, filledVals, b5Entries[i].DefaultTitle, session))
                    {
                        if (string.IsNullOrEmpty(rFilled.ErrorMessage) && rFilled.Table != null)
                            filledRunOk++;
                        else
                            runErrs += prefix + "(fill):" + SanitizeDetailToken(rFilled.ErrorMessage) + "; ";
                    }
                }
                catch (Exception ex)
                {
                    runErrs += prefix + "(fill):" + SanitizeDetailToken(ex.Message) + "; ";
                }
            }

            Check("B5-2: hàm dựng SQL thuần khớp SQL chuẩn (e618e79e, fe3d424e) từng dòng và chạy được cả 24 câu với lọc rỗng & lọc có giá trị",
                pureOk && e618Match && fe3dMatch && emptyRunOk == 24 && filledRunOk == 24,
                SingleLine("pure=" + pureOk + ", e618=" + e618Match + "(" + e618Detail + "), fe3d=" + fe3dMatch + "(" + fe3dDetail
                    + "), empty=" + emptyRunOk + "/24, filled=" + filledRunOk + "/24" + (runErrs.Length > 0 ? ", err=" + runErrs : "")));
        }

        private static bool VerifyPureSqlBuilderWithoutDb()
        {
            var schema = new AutoReportSchemaCatalog();
            schema.TablesById["T1"] = new AutoReportTableMeta { Id = "T1", Name = "TDONHANG" };
            schema.ColumnsById["C_NGAY"] = new AutoReportColumnMeta { Id = "C_NGAY", Name = "NGAY", TableDescId = "T1" };
            schema.ColumnsById["C_TONG"] = new AutoReportColumnMeta { Id = "C_TONG", Name = "TONGCONG", TableDescId = "T1" };
            schema.ColumnsById["C_LOAI"] = new AutoReportColumnMeta { Id = "C_LOAI", Name = "LOAI", TableDescId = "T1" };

            var def = new AutoReportDefinition { ReportId = "pure-test", ReportName = "Pure" };
            def.MasterFields.Add(new AutoReportMasterField { Checked = true, ColId = "C_NGAY", TableId = "T1", Sort = "ASC" });
            def.MasterFields.Add(new AutoReportMasterField { Checked = true, ColId = "C_TONG", TableId = "T1", Total = "SUM" });
            def.MasterFields.Add(new AutoReportMasterField { Checked = false, ColId = "C_LOAI", TableId = "T1", Condition = "=0" });
            def.FilterConfigs.Add(new AutoReportFilterConfigItem { ColId = "C_NGAY", Name = "Ngày", DefaultValue = "Hôm nay" });

            var fVals = new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase);
            fVals["C_NGAY"] = new AutoReportFilterValue { ColId = "C_NGAY", DateFrom = new DateTime(1972, 11, 10), DateTo = new DateTime(1972, 11, 10) };

            AutoReportBuiltQuery q = AutoReportSqlBuilder.Build(def, null, schema, fVals);
            return q.HasGroupBy
                && q.Sql.IndexOf("CAST(TDONHANG.NGAY AS DATE)", StringComparison.OrdinalIgnoreCase) >= 0
                && q.Sql.IndexOf("TDONHANG.STATUS = 30", StringComparison.OrdinalIgnoreCase) >= 0
                && q.Sql.IndexOf("@F0", StringComparison.Ordinal) >= 0
                && q.Sql.IndexOf("@T0", StringComparison.Ordinal) >= 0
                && q.Parameters.Count == 2
                && (DateTime)q.Parameters[1].Value == new DateTime(1972, 11, 10, 23, 59, 59);
        }

        private static bool CompareGeneratedVsReferenceSql(
            AutoReportRepository repo, AutoReportService svc, UserSession session,
            string prefix, string refSql, DateTime from, DateTime to, out string detail)
        {
            detail = "";
            string rid = svc.FindReportIdByPrefix(prefix);
            if (string.IsNullOrEmpty(rid))
            {
                detail = "noId";
                return false;
            }

            AutoReportContext ctx = svc.LoadContext(rid);
            Dictionary<string, AutoReportFilterValue> vals = BuildDateOnlyFilters(ctx, from, to);

            using (AutoReportResult genRes = svc.Execute(ctx, ctx.Definition.DefaultTemplate, vals, prefix, session))
            using (DataTable refDt = repo.ExecuteRawSql(refSql, genRes.BuiltQuery.Parameters))
            {
                DataTable genDt = genRes.Table;
                if (genDt == null || refDt == null || genDt.Rows.Count != refDt.Rows.Count || genDt.Rows.Count == 0)
                {
                    detail = "rows=" + (genDt == null ? -1 : genDt.Rows.Count) + "/" + (refDt == null ? -1 : refDt.Rows.Count);
                    return false;
                }

                List<string> genLines = SerializeTableSorted(genDt, refDt);
                List<string> refLines = SerializeTableSorted(refDt, refDt);
                bool equal = genLines.Count == refLines.Count;
                for (int i = 0; equal && i < genLines.Count; i++)
                {
                    if (!string.Equals(genLines[i], refLines[i], StringComparison.Ordinal))
                    {
                        equal = false;
                        detail = "diff@" + i + ":" + genLines[i] + "!=" + refLines[i];
                    }
                }
                if (equal)
                    detail = "rows=" + genDt.Rows.Count;
                return equal;
            }
        }

        private static List<string> SerializeTableSorted(DataTable dt, DataTable schemaRef)
        {
            var lines = new List<string>(dt.Rows.Count);
            for (int r = 0; r < dt.Rows.Count; r++)
            {
                var parts = new List<string>(schemaRef.Columns.Count);
                for (int c = 0; c < schemaRef.Columns.Count; c++)
                {
                    string colName = schemaRef.Columns[c].ColumnName;
                    object v = dt.Columns.Contains(colName) ? dt.Rows[r][colName] : null;
                    if (v == null || v is DBNull)
                        parts.Add("");
                    else if (v is decimal)
                        parts.Add(((decimal)v).ToString("0.####", CultureInfo.InvariantCulture));
                    else if (v is DateTime)
                        parts.Add(((DateTime)v).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                    else
                        parts.Add(Convert.ToString(v, CultureInfo.InvariantCulture).Trim());
                }
                lines.Add(string.Join("|", parts.ToArray()));
            }
            lines.Sort(StringComparer.Ordinal);
            return lines;
        }

        private static void ReportAutoB5_TestD1DateGrouping_B5_3(
            AutoReportService svc, UserSession session, ReportAutoB5Fixture fx)
        {
            string idSummary = svc.FindReportIdByPrefix(AutoReportRegistry.SalesSummaryByDayPrefix);
            AutoReportContext ctxSum = svc.LoadContext(idSummary);
            bool summaryOk;
            string sumDetail;
            using (AutoReportResult rSum = svc.Execute(ctxSum, ctxSum.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxSum, fx.Day10, fx.Day10), "e618", session))
            {
                bool oneRow = rSum.Table != null && rSum.Table.Rows.Count == 1;
                decimal tc = oneRow && rSum.Table.Columns.Contains("TONGCONG") ? DbHelper.Dec(rSum.Table.Rows[0]["TONGCONG"]) : -1m;
                DateTime? dVal = oneRow && rSum.Table.Columns.Contains("NGAY") && !(rSum.Table.Rows[0]["NGAY"] is DBNull)
                    ? (DateTime?)Convert.ToDateTime(rSum.Table.Rows[0]["NGAY"])
                    : null;
                summaryOk = oneRow && tc == 150000m && dVal.HasValue && dVal.Value.Date == fx.Day10;
                sumDetail = "sumRows=" + (rSum.Table == null ? -1 : rSum.Table.Rows.Count) + ",tc=" + tc;
            }

            string idList = svc.FindReportIdByPrefix(AutoReportRegistry.SalesReportByDayPrefix);
            AutoReportContext ctxList = svc.LoadContext(idList);
            bool listOk;
            string listDetail;
            using (AutoReportResult rList = svc.Execute(ctxList, ctxList.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxList, fx.Day10, fx.Day10), "d6cb", session))
            {
                bool twoRows = !rList.HasGroupBy && rList.Table != null && rList.Table.Rows.Count == 2;
                bool has10h = false;
                bool has15h = false;
                if (twoRows && rList.Table.Columns.Contains("NGAY"))
                {
                    foreach (DataRow row in rList.Table.Rows)
                    {
                        DateTime dt = Convert.ToDateTime(row["NGAY"]);
                        if (dt.Hour == 10 && dt.Minute == 0) has10h = true;
                        if (dt.Hour == 15 && dt.Minute == 0) has15h = true;
                    }
                }
                listOk = twoRows && has10h && has15h;
                listDetail = "listRows=" + (rList.Table == null ? -1 : rList.Table.Rows.Count) + ",10h=" + has10h + ",15h=" + has15h;
            }

            Check("B5-3 D1: HD 10:00 (100.000) + HD 15:00 (50.000) cùng ngày ra 1 dòng 150.000 ở e618e79e; danh sách d6cb9177 giữ đủ 2 dòng có giờ",
                summaryOk && listOk,
                SingleLine(sumDetail + "; " + listDetail));
        }

        private static void ReportAutoB5_TestD2Status30All24_B5_4(
            AutoReportService svc, UserSession session, ReportAutoB5Fixture fx)
        {
            IList<AutoReportEntry> b5Entries = AutoReportRegistry.GetByBatch(5);
            int cleanCount = 0;
            string leaked = "";

            for (int i = 0; i < b5Entries.Count; i++)
            {
                string prefix = b5Entries[i].ReportIdPrefix;
                string rid = svc.FindReportIdByPrefix(prefix);
                if (string.IsNullOrEmpty(rid))
                {
                    leaked += prefix + ":noId; ";
                    continue;
                }
                AutoReportContext ctx = svc.LoadContext(rid);
                Dictionary<string, AutoReportFilterValue> vals = BuildDateOnlyFilters(ctx, fx.Day20, fx.Day20);
                using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate, vals, prefix, session))
                {
                    bool hasStatus30Clause = res.BuiltQuery != null
                        && res.BuiltQuery.Sql.IndexOf(".STATUS = 30", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool hasLeakedRow = false;
                    if (res.Table != null)
                    {
                        if (string.Equals(prefix, AutoReportRegistry.UnpaidRevenueSummaryPrefix, StringComparison.OrdinalIgnoreCase))
                        {
                            foreach (DataRow row in res.Table.Rows)
                            {
                                if (RowContainsValue(row, "B5-HD005-ST0") || RowContainsValue(row, "B5-UNP-ST0") || RowHasDecimal(row, 7000m))
                                    hasLeakedRow = true;
                            }
                        }
                        else
                        {
                            hasLeakedRow = res.Table.Rows.Count > 0;
                        }
                    }

                    if (hasStatus30Clause && !hasLeakedRow)
                        cleanCount++;
                    else
                        leaked += prefix + "(st30=" + hasStatus30Clause + ",rows=" + (res.Table == null ? -1 : res.Table.Rows.Count) + "); ";
                }
            }

            Check("B5-4 D2: hóa đơn STATUS = 0 (ngày 20/11, 7.000) bị loại khỏi cả 24 báo cáo tự sinh",
                cleanCount == 24,
                SingleLine("clean=" + cleanCount + "/24" + (leaked.Length > 0 ? ", leaked=" + leaked : "")));
        }
    }
}
