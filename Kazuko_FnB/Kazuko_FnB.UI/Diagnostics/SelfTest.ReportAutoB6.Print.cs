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
    /// Selftest xem trước/in/Xuất Excel cả 28 báo cáo kho tự sinh (B6-8, tổng bản in = tổng lưới)
    /// và kiểm kiến trúc/decimal/tham số hóa/không ghi DB (B6-9).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportAutoB6_TestPrintPreviewExcelAll28_B6_8(
            string db, UserSession session, ReportAutoB6Fixture fx)
        {
            List<AutoReportEntry> b6Entries = AutoReportRegistry.GetByBatch(6);
            int preparedCount = 0;
            int printedCount = 0;
            int totalMatchCount = 0;
            int totalCheckedCount = 0;
            int excelOkCount = 0;
            string errSummary = "";
            string tempDir = Path.GetTempPath();
            var tempFiles = new List<string>();

            try
            {
                for (int i = 0; i < b6Entries.Count; i++)
                {
                    AutoReportEntry entry = b6Entries[i];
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

                            string xlsPath = Path.Combine(tempDir, "kazuko_b6_" + entry.ReportIdPrefix + "_" + DbHelper.NewId().Substring(0, 6) + ".xls");
                            tempFiles.Add(xlsPath);
                            var fakeExport = new FakeB1GridExportOutput { TargetPath = xlsPath };
                            view.GridExportOutputForTest = fakeExport;
                            view.ExportExcelButtonForTest.PerformClick();
                            Application.DoEvents();
                            if (string.IsNullOrEmpty(fakeExport.ErrorMessage)
                                && File.Exists(xlsPath)
                                && new FileInfo(xlsPath).Length > 0)
                            {
                                excelOkCount++;
                            }
                            else
                            {
                                errSummary += entry.ReportIdPrefix + ":xlsFail; ";
                            }
                        }
                        finally
                        {
                            host.Close();
                        }
                    }
                }

                Check("B6-8: 28/28 báo cáo kho tự sinh xem trước & in được (>= 1 trang), tổng in = tổng lưới, Xuất Excel cả 28 hoạt động",
                    preparedCount == 28 && printedCount == 28 && totalCheckedCount > 0
                        && totalMatchCount == totalCheckedCount && excelOkCount == 28,
                    SingleLine("prep=" + preparedCount + "/28, print=" + printedCount + "/28, totMatch=" + totalMatchCount + "/" + totalCheckedCount
                        + ", xls=" + excelOkCount + "/28" + (errSummary.Length > 0 ? ", err=" + errSummary : "")));
            }
            finally
            {
                for (int i = 0; i < tempFiles.Count; i++)
                    SafeDeleteFile(tempFiles[i]);
            }
        }

        private static void ReportAutoB6_TestArchitectureAndReadOnly_B6_9(
            AutoReportService svc, UserSession session, ReportAutoB6Fixture fx,
            string db, Dictionary<string, string> srepBefore, Dictionary<string, string> stplBefore)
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
            List<AutoReportEntry> b6Entries = AutoReportRegistry.GetByBatch(6);
            for (int i = 0; i < b6Entries.Count; i++)
            {
                string rid = svc.FindReportIdByPrefix(b6Entries[i].ReportIdPrefix);
                if (string.IsNullOrEmpty(rid))
                    continue;
                AutoReportContext ctx = svc.LoadContext(rid);
                Dictionary<string, AutoReportFilterValue> vals = BuildPopulatedFiltersForB6(ctx, fx);
                using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate, vals, b6Entries[i].ReportIdPrefix, session))
                {
                    if (res.Table != null)
                    {
                        foreach (DataColumn dc in res.Table.Columns)
                        {
                            if (dc.DataType == typeof(double) || dc.DataType == typeof(float))
                            {
                                allDecimalOk = false;
                                badInfo += b6Entries[i].ReportIdPrefix + "." + dc.ColumnName + ":" + dc.DataType.Name + "; ";
                            }
                        }
                    }
                    if (res.BuiltQuery != null
                        && (res.BuiltQuery.Sql.IndexOf("1962", StringComparison.Ordinal) >= 0
                            || res.BuiltQuery.Sql.IndexOf(fx.Pn10ANumber, StringComparison.Ordinal) >= 0
                            || res.BuiltQuery.Sql.IndexOf(fx.WhDstName, StringComparison.Ordinal) >= 0))
                    {
                        allParamsSafe = false;
                        badInfo += b6Entries[i].ReportIdPrefix + ":literalFilter; ";
                    }
                }
            }

            Dictionary<string, string> srepAfter = SnapshotSreport(db);
            Dictionary<string, string> stplAfter = SnapshotSreportTemplate(db);
            bool dbUntouched = SnapshotsEqual(srepBefore, srepAfter) && SnapshotsEqual(stplBefore, stplAfter);

            Check("B6-9: không SQL/Repository trong AutoReportView; mọi cột số/tiền của 28 báo cáo dùng decimal; lọc tham số hóa; SREPORT/SREPORTTEMPLATE không đổi",
                noDataInView && allDecimalOk && allParamsSafe && dbUntouched,
                SingleLine("noSqlInView=" + noDataInView + ", decOk=" + allDecimalOk + ", paramOk=" + allParamsSafe
                    + ", dbUntouched=" + dbUntouched + (badInfo.Length > 0 ? ", " + badInfo : "")));
        }
    }
}
