using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest xem trước/in đủ 9 mẫu LASTTEMPLATEID (gồm 4 biểu đồ không lỗi script),
    /// gỡ Total trùng tham số, F5, Xuất Excel (B3-9) và kiểm kiến trúc / kiểu decimal (B3-10).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportSqlB3_TestPreviewPrintTotalsAndExcel_B3_9(string db, ReportSqlB3Fixture fx)
        {
            UserSession session = CreateReportB0AdminSession(db);
            int preparedCount = 0;
            int printedCount = 0;
            int totalsTested = 0;
            int totalsRemovedOkCount = 0;
            bool f5ReloadOk = false;
            bool excelExportOk = false;
            string errSummary = "";
            string tempXls = Path.Combine(Path.GetTempPath(), "kazuko_b3_" + DbHelper.NewId().Substring(0, 8) + ".xls");

            try
            {
                List<SqlReportDefinition> b3Defs = SqlReportRegistry.GetByBatch(3);
                for (int d = 0; d < b3Defs.Count; d++)
                {
                    SqlReportDefinition def = b3Defs[d];
                    string reportId = FindReportIdByPrefix(db, def.ReportIdPrefix);
                    if (string.IsNullOrEmpty(reportId))
                    {
                        errSummary += "noId:" + def.ShortCode + "; ";
                        continue;
                    }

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
                            ApplyB3FilterControls(view, fx, def.Code);

                            int beforePreview = view.LoadCountForTest;
                            view.PreviewButtonForTest.PerformClick();
                            Application.DoEvents();

                            Report rpt = view.CurrentReportForTest;
                            if (rpt != null && rpt.PreparedPages != null && rpt.PreparedPages.Count >= 1
                                && string.IsNullOrEmpty(view.LastErrorMessageForTest)
                                && view.LoadCountForTest > beforePreview)
                            {
                                preparedCount++;
                            }
                            else
                            {
                                errSummary += def.ShortCode + ":" + SanitizeDetailToken(view.LastErrorMessageForTest ?? "no-page") + "; ";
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

                            if (def.Code == SqlReportCode.SalesDetailByDay)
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

                    string tErr;
                    bool hadTotal;
                    bool removedOk = VerifyB3ConflictingTotalRemoved(db, session, fx, def, reportId, out hadTotal, out tErr);
                    if (hadTotal)
                    {
                        totalsTested++;
                        if (removedOk)
                            totalsRemovedOkCount++;
                        else
                            errSummary += "total-" + def.ShortCode + ":" + tErr + "; ";
                    }
                }

                Check("B3-9: 9/9 mẫu LASTTEMPLATEID (gồm 4 biểu đồ) xem trước & in được (>= 1 trang), gỡ Total trùng tham số, F5 & Xuất Excel",
                    preparedCount == 9 && printedCount == 9 && totalsTested >= 1 && totalsRemovedOkCount == totalsTested
                        && f5ReloadOk && excelExportOk,
                    SingleLine("prep=" + preparedCount + "/9, print=" + printedCount + "/9, rmTotal=" + totalsRemovedOkCount + "/" + totalsTested
                        + ", f5=" + f5ReloadOk + ", xls=" + excelExportOk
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

        private static void ReportSqlB3_TestArchitectureAndDecimalTypes_B3_10(
            SqlReportService svc, UserSession adminSession, ReportSqlB3Fixture fx)
        {
            bool noDataFieldInView = true;
            FieldInfo[] viewFields = typeof(ReportSqlView).GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            for (int i = 0; i < viewFields.Length; i++)
            {
                string typeName = viewFields[i].FieldType.FullName ?? "";
                if (typeName.IndexOf("Firebird", StringComparison.OrdinalIgnoreCase) >= 0
                    || typeName.IndexOf("Repository", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    noDataFieldInView = false;
                    break;
                }
            }

            bool allMoneyDecimal = true;
            string badCols = "";
            var reqDay = new SqlReportRequest { Code = SqlReportCode.ChartRevenueByDayInMonth };
            reqDay.ParamValues["@Year"] = ReportSqlB3Fixture.ChartDayYear;
            var reqMonth = new SqlReportRequest { Code = SqlReportCode.ChartRevenueByMonthInYear };
            reqMonth.ParamValues["@Year"] = ReportSqlB3Fixture.ChartMonthYear;

            var checks = new[]
            {
                ExecB3Date(svc, adminSession, SqlReportCode.SalesDetailByDay, fx.MayFrom, fx.MayTo),
                ExecB3Date(svc, adminSession, SqlReportCode.SalesDetailByInvoice, fx.MayFrom, fx.MayTo),
                ExecB3Date(svc, adminSession, SqlReportCode.RevenueByItemType, fx.MayFrom, fx.MayTo),
                ExecB3MonthYear(svc, adminSession, SqlReportCode.MonthlySalesValue, ReportSqlB3Fixture.MonthlyMonth, ReportSqlB3Fixture.MonthlyYear),
                ExecB3MonthYear(svc, adminSession, SqlReportCode.MonthlySalesQuantity, ReportSqlB3Fixture.MonthlyMonth, ReportSqlB3Fixture.MonthlyYear),
                ExecB3Date(svc, adminSession, SqlReportCode.ChartSalesByGroup, fx.MayFrom, fx.MayTo),
                svc.Execute(reqDay, adminSession),
                svc.Execute(reqMonth, adminSession),
                ExecB3Date(svc, adminSession, SqlReportCode.ChartSalesByEmployee, fx.MayFrom, fx.MayTo)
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

            Check("B3-10: không SQL/Repository trong View; mọi cột tiền/số lượng của cả 9 báo cáo B3 đều dùng decimal (không double/float)",
                noDataFieldInView && allMoneyDecimal,
                SingleLine("noSqlInView=" + noDataFieldInView + ", decimalOk=" + allMoneyDecimal + (badCols.Length > 0 ? ", " + badCols : "")));
        }

        private static void ApplyB3FilterControls(ReportSqlView view, ReportSqlB3Fixture fx, SqlReportCode code)
        {
            switch (code)
            {
                case SqlReportCode.MonthlySalesValue:
                case SqlReportCode.MonthlySalesQuantity:
                    SetIntControl(view, "@MONTH", ReportSqlB3Fixture.MonthlyMonth);
                    SetIntControl(view, "@YEAR", ReportSqlB3Fixture.MonthlyYear);
                    break;
                case SqlReportCode.ChartRevenueByDayInMonth:
                    SetIntControl(view, "@Year", ReportSqlB3Fixture.ChartDayYear);
                    break;
                case SqlReportCode.ChartRevenueByMonthInYear:
                    SetIntControl(view, "@Year", ReportSqlB3Fixture.ChartMonthYear);
                    break;
                default:
                    SetDateControl(view, "@FromDate", fx.MayFrom);
                    SetDateControl(view, "@ToDate", fx.MayTo);
                    break;
            }
        }

        private static void SetIntControl(ReportSqlView view, string paramName, int value)
        {
            var num = view.FindFilterControlForTest(paramName) as NumberBox;
            if (num != null)
                num.Value = value;
        }

        private static bool VerifyB3ConflictingTotalRemoved(
            string db,
            UserSession session,
            ReportSqlB3Fixture fx,
            SqlReportDefinition def,
            string reportId,
            out bool hadTotal,
            out string detail)
        {
            hadTotal = false;
            detail = "";
            if (def.Code == SqlReportCode.MonthlySalesValue || def.Code == SqlReportCode.MonthlySalesQuantity)
                return true;

            string tplErr;
            PrintTemplateRecord tpl = new PrintTemplateRepository(db).LoadReportTemplate(reportId, def.ShortCode, out tplErr);
            if (tpl == null)
            {
                detail = SanitizeDetailToken(tplErr ?? "tpl-null");
                return false;
            }

            string totalName = ReadTemplateTotalName(tpl, "Total");
            if (string.IsNullOrEmpty(totalName))
                return true;

            hadTotal = true;
            var svc = new SqlReportService(db);
            SqlReportMetadata meta = svc.LoadMetadata(reportId);
            var paramValues = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            var paramDisplays = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            PopulateB3ParamDictionaries(meta, fx, def.Code, paramValues, paramDisplays);

            CompanyPrintInfo company = FormPrintCoordinator.LoadCompanyInfoSafe(db);
            var req = new SqlReportRequest { Code = def.Code, ReportId = reportId };
            foreach (KeyValuePair<string, object> kv in paramValues)
                req.ParamValues[kv.Key] = kv.Value;

            using (SqlReportResult res = svc.Execute(req, session))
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

        private static void PopulateB3ParamDictionaries(
            SqlReportMetadata meta,
            ReportSqlB3Fixture fx,
            SqlReportCode code,
            Dictionary<string, object> values,
            Dictionary<string, string> displays)
        {
            for (int i = 0; i < meta.Parameters.Count; i++)
            {
                SqlReportParamDefinition p = meta.Parameters[i];
                if (p.ControlType == SqlReportParamControl.Date)
                {
                    DateTime d = (p.Name ?? "").IndexOf("From", StringComparison.OrdinalIgnoreCase) >= 0 ? fx.MayFrom : fx.MayTo;
                    values[p.Name] = d;
                    displays[p.Name] = d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                }
                else if (p.ControlType == SqlReportParamControl.Int)
                {
                    int val = string.Equals(p.Name, "@MONTH", StringComparison.OrdinalIgnoreCase)
                        ? ReportSqlB3Fixture.MonthlyMonth
                        : (code == SqlReportCode.ChartRevenueByDayInMonth ? ReportSqlB3Fixture.ChartDayYear
                            : (code == SqlReportCode.ChartRevenueByMonthInYear ? ReportSqlB3Fixture.ChartMonthYear
                                : ReportSqlB3Fixture.MonthlyYear));
                    values[p.Name] = val;
                    displays[p.Name] = val.ToString(CultureInfo.InvariantCulture);
                }
            }
        }
    }
}
