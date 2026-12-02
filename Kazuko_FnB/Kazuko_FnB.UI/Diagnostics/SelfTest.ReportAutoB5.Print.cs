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
    /// Selftest xem trước/in 24 báo cáo tự sinh (tổng bản in = tổng lưới), F5, Xuất Excel (B5-9)
    /// và kiểm kiến trúc/decimal/tham số hóa/không ghi DB (B5-10).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportAutoB5_TestPrintPreviewF5ExcelAll24_B5_9(
            string db, UserSession session, ReportAutoB5Fixture fx)
        {
            List<AutoReportEntry> b5Entries = AutoReportRegistry.GetByBatch(5);
            int preparedCount = 0;
            int printedCount = 0;
            int totalMatchCount = 0;
            int totalCheckedCount = 0;
            bool f5Ok = false;
            bool excelOk = false;
            string errSummary = "";
            string tempXls = Path.Combine(Path.GetTempPath(), "kazuko_b5_" + DbHelper.NewId().Substring(0, 8) + ".xls");

            try
            {
                for (int i = 0; i < b5Entries.Count; i++)
                {
                    AutoReportEntry entry = b5Entries[i];
                    string rid = FindReportIdByPrefix(db, entry.ReportIdPrefix);
                    if (string.IsNullOrEmpty(rid))
                    {
                        errSummary += entry.ReportIdPrefix + ":noId; ";
                        continue;
                    }

                    using (var host = MakeOffscreenHost())
                    {
                        var view = new AutoReportView(session, rid, entry.DefaultTitle)
                        {
                            Dock = DockStyle.Fill,
                            SuppressErrorPopup = true
                        };
                        host.Controls.Add(view);
                        host.Show();
                        Application.DoEvents();
                        try
                        {
                            view.SetDateRangeForTest(fx.PeriodFrom, fx.PeriodTo);
                            int beforeLoad = view.LoadCountForTest;
                            view.PreviewButtonForTest.PerformClick();
                            Application.DoEvents();

                            Report rpt = view.CurrentReportForTest;
                            if (rpt != null && rpt.PreparedPages != null && rpt.PreparedPages.Count >= 1
                                && string.IsNullOrEmpty(view.LastErrorMessageForTest)
                                && view.LoadCountForTest > beforeLoad)
                            {
                                preparedCount++;

                                AutoReportResult loaded = view.LoadedResultForTest;
                                if (loaded != null && loaded.GrandTotals.Count > 0)
                                {
                                    totalCheckedCount++;
                                    if (VerifyPrintedTotalsMatchGrid(rpt, loaded))
                                        totalMatchCount++;
                                    else
                                        errSummary += entry.ReportIdPrefix + ":totMismatch; ";
                                }
                            }
                            else
                            {
                                errSummary += entry.ReportIdPrefix + ":" + SanitizeDetailToken(view.LastErrorMessageForTest ?? "noPage") + "; ";
                            }

                            int hits = 0;
                            view.PrintActionForTest = delegate (Report prepared)
                            {
                                if (prepared != null && prepared.PreparedPages != null && prepared.PreparedPages.Count >= 1)
                                    hits++;
                            };
                            view.PrintButtonForTest.PerformClick();
                            Application.DoEvents();
                            if (hits == 1)
                                printedCount++;

                            if (string.Equals(entry.ReportIdPrefix, AutoReportRegistry.SalesSummaryByDayPrefix, StringComparison.OrdinalIgnoreCase))
                            {
                                int beforeF5 = view.LoadCountForTest;
                                bool handled = view.DispatchCmdKeyForTest(Keys.F5);
                                Application.DoEvents();
                                f5Ok = handled && view.LoadCountForTest == beforeF5 + 1;

                                var fakeExport = new FakeB1GridExportOutput { TargetPath = tempXls };
                                view.GridExportOutputForTest = fakeExport;
                                view.ExportExcelButtonForTest.PerformClick();
                                Application.DoEvents();
                                excelOk = string.IsNullOrEmpty(fakeExport.ErrorMessage)
                                    && File.Exists(tempXls)
                                    && new FileInfo(tempXls).Length > 0
                                    && view.GridForTest.Rows.Count >= 1;
                            }
                        }
                        finally
                        {
                            host.Close();
                        }
                    }
                }

                Check("B5-9: 24/24 báo cáo tự sinh xem trước & in được (>= 1 trang), tổng trên bản in = tổng lưới, F5 & Xuất Excel hoạt động",
                    preparedCount == 24 && printedCount == 24 && totalCheckedCount > 0 && totalMatchCount == totalCheckedCount
                        && f5Ok && excelOk,
                    SingleLine("prep=" + preparedCount + "/24, print=" + printedCount + "/24, totMatch=" + totalMatchCount + "/" + totalCheckedCount
                        + ", f5=" + f5Ok + ", xls=" + excelOk + (errSummary.Length > 0 ? ", err=" + errSummary : "")));
            }
            finally
            {
                SafeDeleteFile(tempXls);
            }
        }

        private static bool VerifyPrintedTotalsMatchGrid(Report prepared, AutoReportResult result)
        {
            List<KeyValuePair<string, string>> texts = FastReportEngine.ExtractPreparedPageTexts(prepared);
            foreach (KeyValuePair<string, decimal> kv in result.GrandTotals)
            {
                string expectedPrefix = "GrandTotal_" + kv.Key;
                string rendered = "";
                for (int i = 0; i < texts.Count; i++)
                {
                    if (string.Equals(texts[i].Key, expectedPrefix, StringComparison.OrdinalIgnoreCase)
                        || texts[i].Key.StartsWith(expectedPrefix + "_", StringComparison.OrdinalIgnoreCase))
                    {
                        rendered = texts[i].Value ?? "";
                        break;
                    }
                }
                decimal printedVal;
                if (!TryParseRenderedNumber(rendered, out printedVal) || printedVal != kv.Value)
                    return false;
            }
            return true;
        }

        private static void ReportAutoB5_TestArchitectureAndReadOnly_B5_10(
            string db, AutoReportService svc, UserSession session, ReportAutoB5Fixture fx,
            Dictionary<string, string> srepBefore, Dictionary<string, string> stplBefore)
        {
            bool noDataInView = true;
            FieldInfo[] fields = typeof(AutoReportView).GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            for (int i = 0; i < fields.Length; i++)
            {
                string typeName = fields[i].FieldType.FullName ?? "";
                if (typeName.IndexOf("Firebird", StringComparison.OrdinalIgnoreCase) >= 0
                    || typeName.IndexOf("Repository", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    noDataInView = false;
                    break;
                }
            }

            bool allDecimalOk = true;
            bool allParamsSafe = true;
            string badInfo = "";
            List<AutoReportEntry> b5Entries = AutoReportRegistry.GetByBatch(5);
            for (int i = 0; i < b5Entries.Count; i++)
            {
                string rid = svc.FindReportIdByPrefix(b5Entries[i].ReportIdPrefix);
                if (string.IsNullOrEmpty(rid))
                    continue;
                AutoReportContext ctx = svc.LoadContext(rid);
                Dictionary<string, AutoReportFilterValue> vals = BuildDateOnlyFilters(ctx, fx.PeriodFrom, fx.PeriodTo);
                using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate, vals, b5Entries[i].ReportIdPrefix, session))
                {
                    if (res.Table != null)
                    {
                        foreach (DataColumn dc in res.Table.Columns)
                        {
                            if (dc.DataType == typeof(double) || dc.DataType == typeof(float))
                            {
                                allDecimalOk = false;
                                badInfo += b5Entries[i].ReportIdPrefix + "." + dc.ColumnName + ":" + dc.DataType.Name + "; ";
                            }
                        }
                    }
                    if (res.BuiltQuery != null && res.BuiltQuery.Sql.IndexOf("1972", StringComparison.Ordinal) >= 0)
                    {
                        allParamsSafe = false;
                        badInfo += b5Entries[i].ReportIdPrefix + ":literalDate; ";
                    }
                }
            }

            Dictionary<string, string> srepAfter = SnapshotSreport(db);
            Dictionary<string, string> stplAfter = SnapshotSreportTemplate(db);
            bool dbUntouched = SnapshotsEqual(srepBefore, srepAfter) && SnapshotsEqual(stplBefore, stplAfter);

            Check("B5-10: không SQL/Repository trong AutoReportView; mọi cột số/tiền của 24 báo cáo dùng decimal; lọc tham số hóa; SREPORT/SREPORTTEMPLATE không đổi",
                noDataInView && allDecimalOk && allParamsSafe && dbUntouched,
                SingleLine("noSqlInView=" + noDataInView + ", decOk=" + allDecimalOk + ", paramOk=" + allParamsSafe
                    + ", dbUntouched=" + dbUntouched + (badInfo.Length > 0 ? ", " + badInfo : "")));
        }
    }
}
