using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest xem trước/in mẫu LASTTEMPLATEID, gỡ Total trùng tham số, F5, Xuất Excel
    /// và kiểm kiến trúc / kiểu decimal cho 7 báo cáo quản trị đợt B2 (B2-8, B2-9).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportSqlB2_TestPreviewPrintTotalsAndExcel_B2_8(string db, ReportSqlB2Fixture fx)
        {
            UserSession session = CreateReportB0AdminSession(db);
            int preparedCount = 0;
            int printedCount = 0;
            int totalsTested = 0;
            int totalsRemovedOkCount = 0;
            bool phanTichParamsOk = false;
            bool f5ReloadOk = false;
            bool excelExportOk = false;
            string errSummary = "";
            string tempXls = Path.Combine(Path.GetTempPath(), "kazuko_b2_" + DbHelper.NewId().Substring(0, 8) + ".xls");

            try
            {
                List<SqlReportDefinition> b2Defs = SqlReportRegistry.GetByBatch(2);
                for (int d = 0; d < b2Defs.Count; d++)
                {
                    SqlReportDefinition def = b2Defs[d];
                    string reportId = FindReportIdByPrefix(db, def.ReportIdPrefix);
                    if (string.IsNullOrEmpty(reportId))
                    {
                        errSummary += "noId:" + def.ShortCode + "; ";
                        continue;
                    }

                    DateTime fromDate, toDate;
                    string lookupParamName, lookupParamId;
                    ResolveB2TestRange(fx, def.Code, out fromDate, out toDate, out lookupParamName, out lookupParamId);

                    using (var host = MakeOffscreenHost())
                    {
                        var view = new ReportSqlView(session, reportId, def.DefaultTitle)
                        {
                            Dock = DockStyle.Fill,
                            SuppressErrorPopup = true
                        };
                        host.Controls.Add(view);
                        host.Show();
                        Application.DoEvents();
                        try
                        {
                            SetDateControl(view, "@FromDate", fromDate);
                            SetDateControl(view, "@ToDate", toDate);
                            if (!string.IsNullOrEmpty(lookupParamName))
                                view.SelectLookupByIdForTest(lookupParamName, lookupParamId);

                            int beforePreview = view.LoadCountForTest;
                            view.PreviewButtonForTest.PerformClick();
                            Application.DoEvents();

                            Report rpt = view.CurrentReportForTest;
                            if (rpt != null && rpt.PreparedPages != null && rpt.PreparedPages.Count >= 1
                                && string.IsNullOrEmpty(view.LastErrorMessageForTest)
                                && view.LoadCountForTest > beforePreview)
                            {
                                preparedCount++;
                                if (def.Code == SqlReportCode.SalesSituationAnalysis && rpt.Parameters != null && rpt.Parameters.Count >= 4)
                                {
                                    phanTichParamsOk = SqlReportPostProcessor.ToDecimal(rpt.Parameters[1].Value) == 10m
                                        && SqlReportPostProcessor.ToDecimal(rpt.Parameters[2].Value) == 5m
                                        && SqlReportPostProcessor.ToDecimal(rpt.Parameters[3].Value) == 2m;
                                }
                            }
                            else
                            {
                                errSummary += def.ShortCode + ":" + (view.LastErrorMessageForTest ?? "no-page") + "; ";
                            }

                            int printHits = 0;
                            view.PrintActionForTest = delegate (Report prepared)
                            {
                                if (prepared != null && prepared.PreparedPages != null && prepared.PreparedPages.Count >= 1)
                                    printHits++;
                            };
                            view.PrintButtonForTest.PerformClick();
                            Application.DoEvents();
                            if (printHits == 1)
                                printedCount++;

                            if (def.Code == SqlReportCode.GrossProfitSummaryByCost)
                            {
                                int beforeF5 = view.LoadCountForTest;
                                bool handled = view.DispatchCmdKeyForTest(Keys.F5);
                                Application.DoEvents();
                                f5ReloadOk = handled && view.LoadCountForTest == beforeF5 + 1;

                                var fakeExport = new FakeB1GridExportOutput { TargetPath = tempXls };
                                view.GridExportOutputForTest = fakeExport;
                                view.ExportExcelButtonForTest.PerformClick();
                                Application.DoEvents();
                                excelExportOk = string.IsNullOrEmpty(fakeExport.ErrorMessage)
                                    && File.Exists(tempXls)
                                    && new FileInfo(tempXls).Length > 0
                                    && view.GridForTest.Rows.Count == 4;
                            }
                        }
                        finally
                        {
                            host.Close();
                        }
                    }

                    // Kiểm gỡ Total trùng tên tham số trên mẫu LASTTEMPLATEID thật (dựng PrintJobData đủ tham số như màn thật).
                    string tErr;
                    bool hadTotal;
                    bool removedOk = VerifyB2ConflictingTotalRemoved(db, session, def, reportId, fromDate, toDate, lookupParamName, lookupParamId, out hadTotal, out tErr);
                    if (hadTotal)
                    {
                        totalsTested++;
                        if (removedOk)
                            totalsRemovedOkCount++;
                        else
                            errSummary += "total-" + def.ShortCode + ":" + tErr + "; ";
                    }
                }

                Check("Báo cáo B2 (B2-8): 7/7 mẫu LASTTEMPLATEID xem trước & in được (>= 1 trang), Total trùng tham số đã gỡ, tham số PHANTICH, F5 & Xuất Excel",
                    preparedCount == 7 && printedCount == 7 && totalsTested >= 1 && totalsRemovedOkCount == totalsTested
                        && phanTichParamsOk && f5ReloadOk && excelExportOk,
                    SingleLine("prep=" + preparedCount + "/7, print=" + printedCount + "/7, rmTotal=" + totalsRemovedOkCount + "/" + totalsTested
                        + ", ptParams=" + phanTichParamsOk + ", f5=" + f5ReloadOk + ", xls=" + excelExportOk
                        + (errSummary.Length > 0 ? ", err=" + errSummary : "")));
            }
            finally
            {
                if (File.Exists(tempXls))
                {
                    try { File.Delete(tempXls); } catch { }
                }
            }
        }

        private static bool VerifyB2ConflictingTotalRemoved(
            string db,
            UserSession session,
            SqlReportDefinition def,
            string reportId,
            DateTime fromDate,
            DateTime toDate,
            string lookupParamName,
            string lookupParamId,
            out bool hadTotal,
            out string detail)
        {
            hadTotal = false;
            detail = "";
            string tplErr;
            PrintTemplateRecord tpl = new PrintTemplateRepository(db).LoadReportTemplate(reportId, def.ShortCode, out tplErr);
            if (tpl == null)
            {
                detail = tplErr ?? "tpl-null";
                return false;
            }

            string totalName = ReadTemplateTotalName(tpl, "SumGiamGiaTong");
            if (string.IsNullOrEmpty(totalName))
                return true;

            hadTotal = true;
            var svc = new SqlReportService(db);
            SqlReportMetadata meta = svc.LoadMetadata(reportId);
            var paramValues = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            var paramDisplays = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < meta.Parameters.Count; i++)
            {
                SqlReportParamDefinition p = meta.Parameters[i];
                if (p.ControlType == SqlReportParamControl.Date)
                {
                    DateTime d = (p.Name ?? "").IndexOf("From", StringComparison.OrdinalIgnoreCase) >= 0 ? fromDate : toDate;
                    paramValues[p.Name] = d;
                    paramDisplays[p.Name] = d.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
                }
                else if (p.ControlType == SqlReportParamControl.Lookup)
                {
                    string val = (!string.IsNullOrEmpty(lookupParamName)
                        && string.Equals(p.Name, lookupParamName, StringComparison.OrdinalIgnoreCase))
                        ? (lookupParamId ?? "")
                        : "";
                    paramValues[p.Name] = val;
                    paramDisplays[p.Name] = val.Length == 0
                        ? SqlReportRegistry.AllLookupLabel
                        : ResolveLookupDisplay(svc, p.LookupTable, val);
                }
            }

            CompanyPrintInfo company = FormPrintCoordinator.LoadCompanyInfoSafe(db);
            using (SqlReportResult res = ExecB2(svc, session, def.Code, fromDate, toDate, lookupParamName, lookupParamId))
            using (PrintJobData job = SqlReportPrintDataBuilder.Build(res, meta.Parameters, paramValues, paramDisplays, company, "selftest"))
            {
                job.Parameters[totalName] = 123456m;
                Report prepared;
                string prepErr;
                if (!FastReportEngine.TryPrepare(tpl, job, out prepared, out prepErr) || prepared == null)
                {
                    detail = SanitizeDetailToken(prepErr ?? "prepare-fail");
                    return false;
                }
                using (prepared)
                {
                    bool removed = prepared.Dictionary != null && prepared.Dictionary.Totals != null
                        && prepared.Dictionary.Totals.FindByName(totalName) == null;
                    bool hasPages = prepared.PreparedPages != null && prepared.PreparedPages.Count >= 1;
                    if (!removed || !hasPages)
                        detail = "total=" + totalName + ", removed=" + removed + ", pages=" + (prepared.PreparedPages == null ? 0 : prepared.PreparedPages.Count);
                    return removed && hasPages;
                }
            }
        }

        private static void ReportSqlB2_TestArchitectureAndDecimalTypes_B2_9(
            SqlReportService svc,
            UserSession adminSession,
            ReportSqlB2Fixture fx)
        {
            bool noDataFieldInView = true;
            FieldInfo[] viewFields = typeof(ReportSqlView).GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            for (int i = 0; i < viewFields.Length; i++)
            {
                string typeName = viewFields[i].FieldType.FullName ?? "";
                if (typeName.IndexOf("Firebird", StringComparison.OrdinalIgnoreCase) >= 0
                    || typeName.IndexOf("SqlReportRepository", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    noDataFieldInView = false;
                    break;
                }
            }

            bool allMoneyDecimal = true;
            string badCols = "";
            var checks = new[]
            {
                ExecB2(svc, adminSession, SqlReportCode.GrossProfitSummaryByCost, fx.GrossFrom, fx.GrossTo, "@DNHOMHANGHOAID", ""),
                ExecB2(svc, adminSession, SqlReportCode.GrossProfitSummaryByBuyPrice, fx.GrossFrom, fx.GrossTo, "@DNHOMHANGHOAID", ""),
                ExecB2(svc, adminSession, SqlReportCode.GrossProfitDetailByCost, fx.GrossFrom, fx.GrossTo, null, null),
                ExecB2(svc, adminSession, SqlReportCode.GrossProfitDetailByBuyPrice, fx.GrossFrom, fx.GrossTo, null, null),
                ExecB2(svc, adminSession, SqlReportCode.Top20BestSellingItems, fx.Top20From, fx.Top20To, "@DNHOMMATHANGID", fx.GroupTop20Id),
                ExecB2(svc, adminSession, SqlReportCode.SalesSituationAnalysis, fx.AnalysisFrom, fx.AnalysisTo, null, null),
                ExecB2(svc, adminSession, SqlReportCode.SalesByHour, fx.HourFrom, fx.HourTo, null, null)
            };
            try
            {
                for (int i = 0; i < checks.Length; i++)
                {
                    CheckNoDoubleColumns(checks[i].Code, checks[i].Table, ref allMoneyDecimal, ref badCols);
                    for (int t = 0; t < checks[i].ExtraTables.Count; t++)
                        CheckNoDoubleColumns(checks[i].Code, checks[i].ExtraTables[t], ref allMoneyDecimal, ref badCols);
                }
            }
            finally
            {
                for (int i = 0; i < checks.Length; i++)
                    checks[i].Dispose();
            }

            Check("Báo cáo B2 (B2-9): không SQL trong View; mọi cột tiền/số lượng trong cả 7 báo cáo B2 dùng decimal (không double/float)",
                noDataFieldInView && allMoneyDecimal,
                SingleLine("noSqlInView=" + noDataFieldInView + ", decimalOk=" + allMoneyDecimal + (badCols.Length > 0 ? ", " + badCols : "")));
        }

        private static void CheckNoDoubleColumns(SqlReportCode code, DataTable dt, ref bool ok, ref string badCols)
        {
            if (dt == null)
                return;
            foreach (DataColumn col in dt.Columns)
            {
                if (col.DataType == typeof(double) || col.DataType == typeof(float))
                {
                    ok = false;
                    badCols += code + "." + dt.TableName + "." + col.ColumnName + ":" + col.DataType.Name + "; ";
                }
            }
        }

        private static void ResolveB2TestRange(
            ReportSqlB2Fixture fx,
            SqlReportCode code,
            out DateTime fromDate,
            out DateTime toDate,
            out string lookupParamName,
            out string lookupParamId)
        {
            lookupParamName = null;
            lookupParamId = "";
            switch (code)
            {
                case SqlReportCode.GrossProfitSummaryByCost:
                case SqlReportCode.GrossProfitSummaryByBuyPrice:
                    fromDate = fx.GrossFrom;
                    toDate = fx.GrossTo;
                    lookupParamName = "@DNHOMHANGHOAID";
                    lookupParamId = "";
                    break;
                case SqlReportCode.Top20BestSellingItems:
                    fromDate = fx.Top20From;
                    toDate = fx.Top20To;
                    lookupParamName = "@DNHOMMATHANGID";
                    lookupParamId = fx.GroupTop20Id;
                    break;
                case SqlReportCode.SalesSituationAnalysis:
                    fromDate = fx.AnalysisFrom;
                    toDate = fx.AnalysisTo;
                    break;
                case SqlReportCode.SalesByHour:
                    fromDate = fx.HourFrom;
                    toDate = fx.HourTo;
                    break;
                default:
                    fromDate = fx.GrossFrom;
                    toDate = fx.GrossTo;
                    break;
            }
        }
    }
}
