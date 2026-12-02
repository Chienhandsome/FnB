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

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest giao diện &amp; kiến trúc đợt B7:
    /// - B7-1: 21 mục tự sinh mở AutoReportView, 2 mục SQL mở ReportSqlView, 5bdf118a giữ ReportNotImplementedView, B1–B6 như cũ.
    /// - B7-9: xem trước/in/Excel cả 21 báo cáo tự sinh (gồm mẫu AUTOGENREPORT=0 không .frx của e6ac0fcd) và 2 báo cáo SQL.
    /// - B7-10: không SQL trong View, tiền/số lượng decimal, lọc tham số hóa, không ghi SREPORT/SREPORTTEMPLATE.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportB7_TestMenuAndRouting_B7_1(string db)
        {
            int openedAutoCount = 0;
            int openedSqlCount = 0;
            bool d5ExcludedNotImpl = false;
            bool b1Ok = false;
            bool b4Ok = false;
            bool b5Ok = false;
            bool b6Ok = false;
            string detail = "";

            List<AutoReportEntry> b7Auto = AutoReportRegistry.GetByBatch(7);
            List<SqlReportDefinition> b7Sql = SqlReportRegistry.GetByBatch(7);

            using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
            {
                try
                {
                    ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");

                    for (int i = 0; i < b7Auto.Count; i++)
                    {
                        AutoReportEntry entry = b7Auto[i];
                        ToolStripMenuItem item = FindMenuStripItemByReportPrefix(reportRoot, entry.ReportIdPrefix);
                        if (item == null)
                        {
                            detail += "missingAuto:" + entry.ReportIdPrefix + "; ";
                            continue;
                        }
                        item.PerformClick();
                        Application.DoEvents();
                        Control active = FindActiveTabView(form);
                        var view = active as AutoReportView;
                        if (view != null)
                        {
                            view.SuppressErrorPopup = true;
                            openedAutoCount++;
                        }
                        else
                        {
                            detail += entry.ReportIdPrefix + "->" + (active == null ? "null" : active.GetType().Name) + "; ";
                        }
                    }

                    for (int i = 0; i < b7Sql.Count; i++)
                    {
                        SqlReportDefinition def = b7Sql[i];
                        ToolStripMenuItem item = FindMenuStripItemByReportPrefix(reportRoot, def.ReportIdPrefix);
                        if (item == null)
                        {
                            detail += "missingSql:" + def.ReportIdPrefix + "; ";
                            continue;
                        }
                        item.PerformClick();
                        Application.DoEvents();
                        Control active = FindActiveTabView(form);
                        var view = active as ReportSqlView;
                        if (view != null)
                        {
                            view.SuppressErrorPopup = true;
                            openedSqlCount++;
                        }
                        else
                        {
                            detail += def.ReportIdPrefix + "->" + (active == null ? "null" : active.GetType().Name) + "; ";
                        }
                    }

                    // D5: 5bdf118a (Báo cáo cấu hình bàn khu vực) vẫn giữ ReportNotImplementedView.
                    ToolStripMenuItem excludedItem = FindMenuStripItemByReportPrefix(reportRoot, SqlReportB7Definitions.ExcludedTableAreaConfigPrefix);
                    if (excludedItem != null)
                    {
                        excludedItem.PerformClick();
                        Application.DoEvents();
                        d5ExcludedNotImpl = FindActiveTabView(form) is ReportNotImplementedView;
                    }
                    else
                    {
                        detail += "missing5bdf118a; ";
                    }

                    b1Ok = ClickReportAndCheckViewType<ReportSqlView>(form, reportRoot, SqlReportRegistry.CustomerDebtPeriodPrefix);
                    b4Ok = ClickReportAndCheckViewType<ReportSqlView>(form, reportRoot, SqlReportB4Definitions.InventoryStockPrefix);
                    b5Ok = ClickReportAndCheckViewType<AutoReportView>(form, reportRoot, AutoReportRegistry.SalesSummaryByDayPrefix);
                    b6Ok = ClickReportAndCheckViewType<AutoReportView>(form, reportRoot, AutoReportRegistry.StockTransferListByDayPrefix);
                }
                finally
                {
                    if (!form.IsDisposed)
                        form.Close();
                }
            }

            Check("B7-1: đủ 21 mục tự sinh mở AutoReportView, 2 mục SQL mở ReportSqlView, 5bdf118a vẫn chưa làm (D5), B1–B6 như cũ",
                openedAutoCount == 21 && openedSqlCount == 2 && d5ExcludedNotImpl && b1Ok && b4Ok && b5Ok && b6Ok,
                SingleLine("auto=" + openedAutoCount + "/21, sql=" + openedSqlCount + "/2, d5NotImpl=" + d5ExcludedNotImpl
                    + ", b1=" + b1Ok + ", b4=" + b4Ok + ", b5=" + b5Ok + ", b6=" + b6Ok
                    + (detail.Length > 0 ? ", " + detail : "")));
        }

        private static void ReportB7_TestPreviewPrintExcelAll_B7_9(
            string db, UserSession session, ReportB7Fixture fx)
        {
            List<AutoReportEntry> b7Auto = AutoReportRegistry.GetByBatch(7);
            List<SqlReportDefinition> b7Sql = SqlReportRegistry.GetByBatch(7);
            int autoPrep = 0;
            int autoPrint = 0;
            int autoExcel = 0;
            int autoTotChecked = 0;
            int autoTotMatch = 0;
            bool e6acAutoGen0Ok = false;

            int sqlPrepOrNoTpl = 0;
            int sqlExcel = 0;
            string errSummary = "";
            string tempDir = Path.GetTempPath();
            var tempFiles = new List<string>();

            try
            {
                for (int i = 0; i < b7Auto.Count; i++)
                {
                    AutoReportEntry entry = b7Auto[i];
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
                            bool pageOk = rpt != null && rpt.PreparedPages != null && rpt.PreparedPages.Count >= 1
                                && string.IsNullOrEmpty(view.LastErrorMessageForTest)
                                && view.LoadCountForTest > beforeLoad;
                            if (pageOk)
                            {
                                autoPrep++;
                                AutoReportResult loaded = view.LoadedResultForTest;
                                if (loaded != null && loaded.GrandTotals.Count > 0)
                                {
                                    autoTotChecked++;
                                    if (VerifyPrintedTotalsMatchGrid(rpt, loaded))
                                        autoTotMatch++;
                                    else
                                        errSummary += entry.ReportIdPrefix + ":totMismatch; ";
                                }
                                if (string.Equals(entry.ReportIdPrefix, AutoReportRegistry.CustomerListByGroupPrefix, StringComparison.OrdinalIgnoreCase)
                                    && loaded != null && loaded.Template != null && loaded.Template.IsAutoGenerated)
                                {
                                    e6acAutoGen0Ok = true;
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
                                autoPrint++;

                            string xlsPath = Path.Combine(tempDir, "kazuko_b7_" + entry.ReportIdPrefix + "_" + DbHelper.NewId().Substring(0, 6) + ".xls");
                            tempFiles.Add(xlsPath);
                            var fakeExport = new FakeB1GridExportOutput { TargetPath = xlsPath };
                            view.GridExportOutputForTest = fakeExport;
                            view.ExportExcelButtonForTest.PerformClick();
                            Application.DoEvents();
                            if (string.IsNullOrEmpty(fakeExport.ErrorMessage) && File.Exists(xlsPath) && new FileInfo(xlsPath).Length > 0)
                                autoExcel++;
                            else
                                errSummary += entry.ReportIdPrefix + ":xlsFail; ";
                        }
                        finally
                        {
                            host.Close();
                        }
                    }
                }

                var tplRepo = new PrintTemplateRepository(db);
                for (int i = 0; i < b7Sql.Count; i++)
                {
                    SqlReportDefinition def = b7Sql[i];
                    string rid = FindReportIdByPrefix(db, def.ReportIdPrefix);
                    if (string.IsNullOrEmpty(rid))
                    {
                        errSummary += def.ShortCode + ":noId; ";
                        continue;
                    }

                    bool hasFrxInDb = tplRepo.LoadReportTemplates(rid).Count > 0;
                    using (var host = MakeOffscreenHost())
                    {
                        var view = new ReportSqlView(session, rid, def.DefaultTitle)
                        {
                            Dock = DockStyle.Fill,
                            SuppressErrorPopup = true
                        };
                        host.Controls.Add(view);
                        host.Show();
                        Application.DoEvents();
                        try
                        {
                            if (def.Code == SqlReportCode.ProductFormula)
                            {
                                view.SelectLookupByIdForTest("@DNHOMMATHANGID", fx.ProdGrp1Id);
                            }
                            else if (def.Code == SqlReportCode.SystemPermissionDetail)
                            {
                                view.SelectLookupByIdForTest("@SGROUPUSERID", fx.PermGroupId);
                                var chk = view.FindFilterControlForTest("@HienThiCaBaoCao") as CheckBox;
                                if (chk != null) chk.Checked = true;
                            }

                            int beforeLoad = view.LoadCountForTest;
                            view.PreviewButtonForTest.PerformClick();
                            Application.DoEvents();

                            if (hasFrxInDb)
                            {
                                Report rpt = view.CurrentReportForTest;
                                int printHits = 0;
                                view.PrintActionForTest = delegate (Report prepared)
                                {
                                    if (prepared != null && prepared.PreparedPages != null && prepared.PreparedPages.Count >= 1)
                                        printHits++;
                                };
                                view.PrintButtonForTest.PerformClick();
                                Application.DoEvents();

                                if (rpt != null && rpt.PreparedPages != null && rpt.PreparedPages.Count >= 1
                                    && string.IsNullOrEmpty(view.LastErrorMessageForTest)
                                    && view.LoadCountForTest > beforeLoad
                                    && printHits == 1)
                                {
                                    sqlPrepOrNoTpl++;
                                }
                                else
                                {
                                    errSummary += def.ShortCode + ":" + SanitizeDetailToken(view.LastErrorMessageForTest ?? "noPage") + "; ";
                                }
                            }
                            else if (view.LoadCountForTest > beforeLoad && view.GridForTest.Rows.Count >= 1)
                            {
                                sqlPrepOrNoTpl++;
                            }

                            string xlsPath = Path.Combine(tempDir, "kazuko_b7_" + def.ShortCode + "_" + DbHelper.NewId().Substring(0, 6) + ".xls");
                            tempFiles.Add(xlsPath);
                            var fakeExport = new FakeB1GridExportOutput { TargetPath = xlsPath };
                            view.GridExportOutputForTest = fakeExport;
                            view.ExportExcelButtonForTest.PerformClick();
                            Application.DoEvents();
                            if (string.IsNullOrEmpty(fakeExport.ErrorMessage) && File.Exists(xlsPath)
                                && new FileInfo(xlsPath).Length > 0 && view.GridForTest.Rows.Count >= 1)
                            {
                                sqlExcel++;
                            }
                            else
                            {
                                errSummary += def.ShortCode + ":xlsFail; ";
                            }
                        }
                        finally
                        {
                            host.Close();
                        }
                    }
                }

                Check("B7-9: xem trước/in/Excel đủ 21 tự sinh (gồm e6ac0fcd AUTOGENREPORT=0, tổng in=lưới) và 2 báo cáo SQL (>=1 trang nếu có .frx)",
                    autoPrep == 21 && autoPrint == 21 && autoExcel == 21 && autoTotMatch == autoTotChecked
                        && e6acAutoGen0Ok && sqlPrepOrNoTpl == 2 && sqlExcel == 2,
                    SingleLine("autoPrep=" + autoPrep + "/21, autoPrint=" + autoPrint + "/21, autoXls=" + autoExcel
                        + "/21, tot=" + autoTotMatch + "/" + autoTotChecked + ", e6ac0=" + e6acAutoGen0Ok
                        + ", sqlPrep=" + sqlPrepOrNoTpl + "/2, sqlXls=" + sqlExcel + "/2"
                        + (errSummary.Length > 0 ? ", err=" + errSummary : "")));
            }
            finally
            {
                for (int i = 0; i < tempFiles.Count; i++)
                    SafeDeleteFile(tempFiles[i]);
            }
        }

        private static void ReportB7_TestArchitectureAndReadOnly_B7_10(
            string db, AutoReportService autoSvc, SqlReportService sqlSvc, UserSession session,
            ReportB7Fixture fx, Dictionary<string, string> srepBefore, Dictionary<string, string> stplBefore)
        {
            bool noSqlInViews = ViewHasNoDataFields(typeof(AutoReportView)) && ViewHasNoDataFields(typeof(ReportSqlView));
            bool allDecimalOk = true;
            bool allParamsSafe = true;
            string badInfo = "";

            List<AutoReportEntry> b7Auto = AutoReportRegistry.GetByBatch(7);
            for (int i = 0; i < b7Auto.Count; i++)
            {
                string rid = autoSvc.FindReportIdByPrefix(b7Auto[i].ReportIdPrefix);
                if (string.IsNullOrEmpty(rid))
                    continue;
                AutoReportContext ctx = autoSvc.LoadContext(rid);
                Dictionary<string, AutoReportFilterValue> vals = BuildPopulatedFiltersForB7(ctx, fx);
                using (AutoReportResult res = autoSvc.Execute(ctx, ctx.Definition.DefaultTemplate, vals, b7Auto[i].ReportIdPrefix, session))
                {
                    if (res.Table != null)
                    {
                        foreach (DataColumn dc in res.Table.Columns)
                        {
                            if (dc.DataType == typeof(double) || dc.DataType == typeof(float))
                            {
                                allDecimalOk = false;
                                badInfo += b7Auto[i].ReportIdPrefix + "." + dc.ColumnName + ":" + dc.DataType.Name + "; ";
                            }
                        }
                    }
                    if (res.BuiltQuery != null
                        && (res.BuiltQuery.Sql.IndexOf("1952", StringComparison.Ordinal) >= 0
                            || res.BuiltQuery.Sql.IndexOf(fx.ReasonThu1Id, StringComparison.Ordinal) >= 0
                            || res.BuiltQuery.Sql.IndexOf(fx.Cust1Id, StringComparison.Ordinal) >= 0))
                    {
                        allParamsSafe = false;
                        badInfo += b7Auto[i].ReportIdPrefix + ":literalFilter; ";
                    }
                }
            }

            var reqF = new SqlReportRequest { Code = SqlReportCode.ProductFormula };
            reqF.ParamValues["@DNHOMMATHANGID"] = fx.ProdGrp1Id;
            using (SqlReportResult rF = sqlSvc.Execute(reqF, session))
                CheckNoDoubleColumns(rF.Code, rF.Table, ref allDecimalOk, ref badInfo);

            var reqP = new SqlReportRequest { Code = SqlReportCode.SystemPermissionDetail };
            reqP.ParamValues["@SGROUPUSERID"] = fx.PermGroupId;
            reqP.ParamValues["@HienThiCaBaoCao"] = 30;
            using (SqlReportResult rP = sqlSvc.Execute(reqP, session))
                CheckNoDoubleColumns(rP.Code, rP.Table, ref allDecimalOk, ref badInfo);

            Dictionary<string, string> srepAfter = SnapshotSreport(db);
            Dictionary<string, string> stplAfter = SnapshotSreportTemplate(db);
            bool dbUntouched = SnapshotsEqual(srepBefore, srepAfter) && SnapshotsEqual(stplBefore, stplAfter);

            bool registryCountsOk = AutoReportRegistry.GetByBatch(5).Count == 24
                && AutoReportRegistry.GetByBatch(6).Count == 28
                && AutoReportRegistry.GetByBatch(7).Count == 21
                && SqlReportRegistry.GetByBatch(7).Count == 2
                && !SqlReportRegistry.IsImplemented(SqlReportB7Definitions.ExcludedTableAreaConfigPrefix)
                && !AutoReportRegistry.IsImplemented(SqlReportB7Definitions.ExcludedTableAreaConfigPrefix);

            Check("B7-10: không SQL trong View, mọi cột số/tiền decimal, lọc tham số hóa, không ghi SREPORT/SREPORTTEMPLATE, bảng đăng ký đúng (B5=24/B6=28/B7=21+2, bỏ 5bdf118a)",
                noSqlInViews && allDecimalOk && allParamsSafe && dbUntouched && registryCountsOk,
                SingleLine("noSql=" + noSqlInViews + ", dec=" + allDecimalOk + ", param=" + allParamsSafe
                    + ", dbUntouched=" + dbUntouched + ", reg=" + registryCountsOk
                    + (badInfo.Length > 0 ? ", " + badInfo : "")));
        }

        private static bool ClickReportAndCheckViewType<TView>(
            MainForm form, ToolStripMenuItem reportRoot, string prefix) where TView : Control
        {
            ToolStripMenuItem item = FindMenuStripItemByReportPrefix(reportRoot, prefix);
            if (item == null)
                return false;
            item.PerformClick();
            Application.DoEvents();
            Control active = FindActiveTabView(form);
            var sqlView = active as ReportSqlView;
            if (sqlView != null) sqlView.SuppressErrorPopup = true;
            var autoView = active as AutoReportView;
            if (autoView != null) autoView.SuppressErrorPopup = true;
            return active is TView;
        }

        private static bool ViewHasNoDataFields(Type viewType)
        {
            FieldInfo[] fields = viewType.GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            for (int i = 0; i < fields.Length; i++)
            {
                string typeName = fields[i].FieldType.FullName ?? "";
                if (typeName.IndexOf("Firebird", StringComparison.OrdinalIgnoreCase) >= 0
                    || typeName.IndexOf("Repository", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
