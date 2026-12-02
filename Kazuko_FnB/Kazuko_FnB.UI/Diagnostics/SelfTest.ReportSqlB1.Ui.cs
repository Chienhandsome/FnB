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
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest giao diện, menu, xem trước/in mẫu LASTTEMPLATEID, gỡ Total trùng tham số,
    /// xuất Excel (GridExcelExporter) và kiểm tra kiến trúc (B1-1, B1-5, B1-6, B1-7).
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class FakeB1GridExportOutput : IGridExportOutput
        {
            public string TargetPath;
            public string ErrorMessage;

            public string PromptSaveFile(IWin32Window owner, string defaultFileName)
            {
                return TargetPath;
            }

            public bool ConfirmOpenFile(IWin32Window owner, string filePath)
            {
                return false;
            }

            public void OpenFile(string filePath)
            {
            }

            public void ShowError(IWin32Window owner, string message)
            {
                ErrorMessage = message;
            }
        }

        private static void ReportSqlB1_TestUiAndMenu_B1_1(string db)
        {
            int openedSqlCount = 0;
            bool allLabelsMatchParams = true;
            bool otherStillNotImpl = false;
            string detail = "";

            using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
            {
                try
                {
                    ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");
                    var repo = new SqlReportRepository(db);

                    foreach (SqlReportDefinition def in SqlReportRegistry.GetByBatch(1))
                    {
                        ToolStripMenuItem item = FindMenuStripItemByReportPrefix(reportRoot, def.ReportIdPrefix);
                        if (item == null)
                        {
                            allLabelsMatchParams = false;
                            detail += "missing:" + def.ShortCode + "; ";
                            continue;
                        }

                        item.PerformClick();
                        Application.DoEvents();

                        Control active = FindActiveTabView(form);
                        var view = active as ReportSqlView;
                        if (view == null)
                        {
                            allLabelsMatchParams = false;
                            detail += def.ShortCode + "->" + (active == null ? "null" : active.GetType().Name) + "; ";
                            continue;
                        }
                        view.SuppressErrorPopup = true;
                        openedSqlCount++;

                        SqlReportMetadata expectedMeta = repo.LoadMetadata(view.ReportIdForTest);
                        List<string> actualParams = view.GetFilterParamNamesForTest();
                        List<string> actualLabels = view.GetFilterLabelsForTest();
                        if (actualParams.Count != expectedMeta.Parameters.Count)
                        {
                            allLabelsMatchParams = false;
                            detail += def.ShortCode + ":paramCount=" + actualParams.Count + "/" + expectedMeta.Parameters.Count + "; ";
                            continue;
                        }
                        for (int i = 0; i < expectedMeta.Parameters.Count; i++)
                        {
                            SqlReportParamDefinition ep = expectedMeta.Parameters[i];
                            string expectedLabel = ep.MustInput ? (ep.Label + " *") : ep.Label;
                            if (!string.Equals(actualParams[i], ep.Name, StringComparison.OrdinalIgnoreCase)
                                || !string.Equals(actualLabels[i], expectedLabel, StringComparison.Ordinal))
                            {
                                allLabelsMatchParams = false;
                                detail += def.ShortCode + ":" + actualParams[i] + "!=" + ep.Name + "; ";
                            }
                        }
                    }

                    // Mục lá khác (chưa triển khai) vẫn phải mở ReportNotImplementedView như B0.
                    var leaves = new List<ToolStripMenuItem>();
                    var folders = new List<ToolStripMenuItem>();
                    CollectReportMenuStripItems(reportRoot, leaves, folders);
                    foreach (ToolStripMenuItem mi in leaves)
                    {
                        var node = mi.Tag as MenuNode;
                        if (node != null && !string.IsNullOrEmpty(node.ReportId)
                            && !ReportMenuConstants.IsBusinessResultReport(node.ReportId)
                            && !ReportMenuConstants.IsDailyActivityReport(node.ReportId)
                            && !SqlReportRegistry.IsImplemented(node.ReportId)
                            && !AutoReportRegistry.IsImplemented(node.ReportId))
                        {
                            mi.PerformClick();
                            Application.DoEvents();
                            otherStillNotImpl = FindActiveTabView(form) is ReportNotImplementedView;
                            break;
                        }
                    }
                }
                finally
                {
                    if (!form.IsDisposed)
                        form.Close();
                }
            }

            Check("Báo cáo B1 (B1-1): đủ 7 mục lá mở ReportSqlView với dải lọc khớp SREPORT.PARAMS; mục khác vẫn ReportNotImplementedView",
                openedSqlCount == 7 && allLabelsMatchParams && otherStillNotImpl,
                SingleLine("opened=" + openedSqlCount + "/7, paramsOk=" + allLabelsMatchParams + ", otherNotImpl=" + otherStillNotImpl + ", " + detail));
        }

        private static void ReportSqlB1_TestPreviewPrintAndTotals_B1_5(string db, ReportSqlB1Fixture fx)
        {
            UserSession session = CreateReportB0AdminSession(db);
            int preparedCount = 0;
            int printedCount = 0;
            bool mustInputBlockedOk = false;
            bool f5ReloadOk = false;
            bool excelExportOk = false;
            string errSummary = "";
            string tempXls = Path.Combine(Path.GetTempPath(), "kazuko_b1_" + DbHelper.NewId().Substring(0, 8) + ".xls");

            try
            {
                foreach (SqlReportDefinition def in SqlReportRegistry.GetByBatch(1))
                {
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
                            // Với DC-KH kiểm chặn MUSTINPUT khi chưa chọn khách hàng.
                            if (def.Code == SqlReportCode.CustomerDebtReconcile)
                            {
                                int beforeLoad = view.LoadCountForTest;
                                view.LoadButtonForTest.PerformClick();
                                Application.DoEvents();
                                mustInputBlockedOk = view.LoadCountForTest == beforeLoad
                                    && !string.IsNullOrWhiteSpace(view.LastWarningMessageForTest);
                            }

                            SetDateControl(view, "@FromDate", fx.From);
                            SetDateControl(view, "@ToDate", fx.To);
                            if (def.Code == SqlReportCode.CustomerDebtPeriod || def.Code == SqlReportCode.CustomerDebtSummary)
                                view.SelectLookupByIdForTest("@DNHOMKHACHID", fx.CustGroupId);
                            else if (def.Code == SqlReportCode.SupplierDebtPeriod)
                                view.SelectLookupByIdForTest("@DNHOMKHACHID", fx.SupGroupId);
                            else if (def.Code == SqlReportCode.SupplierDebtSummary)
                                view.SelectLookupByIdForTest("@DNHOMNHACUNGCAPID", fx.SupQ2GroupId);
                            else if (def.Code == SqlReportCode.CustomerDebtReconcile)
                                view.SelectLookupByIdForTest("@DKHACHHANGID", fx.CustId);
                            else if (def.Code == SqlReportCode.SupplierDebtReconcile)
                                view.SelectLookupByIdForTest("@DNHACUNGCAPID", fx.SupId);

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

                            // Kiểm F5 và Xuất Excel qua GridExcelExporter trên CN-KH-KY.
                            if (def.Code == SqlReportCode.CustomerDebtPeriod)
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
                                    && view.GridForTest.Rows.Count == 1;
                            }
                        }
                        finally
                        {
                            host.Close();
                        }
                    }
                }

                // Kiểm riêng gỡ Total trùng tên tham số trên mẫu LASTTEMPLATEID thật của TH-NCC (có Total tên TONGNO).
                string totalDetail;
                bool totalRemovedOk = VerifyConflictingTotalRemovedOnRealTemplate(db, fx, out totalDetail);

                Check("Báo cáo B1 (B1-5): 7/7 mẫu LASTTEMPLATEID xem trước & in được (>= 1 trang), gỡ Total trùng tham số, chặn MUSTINPUT, F5 & Xuất Excel",
                    preparedCount == 7 && printedCount == 7 && totalRemovedOk && mustInputBlockedOk && f5ReloadOk && excelExportOk,
                    SingleLine("prep=" + preparedCount + "/7, print=" + printedCount + "/7, rmTotal=" + totalRemovedOk
                        + ", mustInput=" + mustInputBlockedOk + ", f5=" + f5ReloadOk + ", xls=" + excelExportOk
                        + ", " + totalDetail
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

        private static bool VerifyConflictingTotalRemovedOnRealTemplate(string db, ReportSqlB1Fixture fx, out string detail)
        {
            const string targetTotalName = "TONGNO";
            string reportId = FindReportIdByPrefix(db, SqlReportRegistry.SupplierDebtSummaryPrefix);
            if (string.IsNullOrEmpty(reportId))
            {
                detail = FormatTotalCheckDetail(true, "", false, "no-report-id", -1, 0, "");
                return false;
            }

            string tplErr;
            PrintTemplateRecord tpl = new PrintTemplateRepository(db).LoadReportTemplate(reportId, "TH-NCC", out tplErr);
            if (tpl == null)
            {
                detail = FormatTotalCheckDetail(true, "", false, tplErr, -1, 0, "");
                return false;
            }

            string conflictName = ReadTemplateTotalName(tpl, targetTotalName);
            var svc = new SqlReportService(db);
            SqlReportMetadata meta = svc.LoadMetadata(reportId);
            string groupDisplay = ResolveLookupDisplay(svc, "DNHOMNHACUNGCAP", fx.SupQ2GroupId);
            var paramValues = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            var paramDisplays = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < meta.Parameters.Count; i++)
            {
                SqlReportParamDefinition p = meta.Parameters[i];
                if (string.Equals(p.Name, "@DNHOMNHACUNGCAPID", StringComparison.OrdinalIgnoreCase))
                {
                    paramValues[p.Name] = fx.SupQ2GroupId;
                    paramDisplays[p.Name] = groupDisplay;
                }
                else if (p.ControlType == SqlReportParamControl.Date)
                {
                    DateTime d = (p.Name ?? "").IndexOf("From", StringComparison.OrdinalIgnoreCase) >= 0 ? fx.From : fx.To;
                    paramValues[p.Name] = d;
                    paramDisplays[p.Name] = d.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
                }
                else if (p.ControlType == SqlReportParamControl.Lookup)
                {
                    paramValues[p.Name] = "";
                    paramDisplays[p.Name] = SqlReportRegistry.AllLookupLabel;
                }
            }

            CompanyPrintInfo company = FormPrintCoordinator.LoadCompanyInfoSafe(db);
            using (SqlReportResult res = ExecB1(svc, SqlReportCode.SupplierDebtSummary, fx.From, fx.To, "@DNHOMNHACUNGCAPID", fx.SupQ2GroupId))
            using (PrintJobData job = SqlReportPrintDataBuilder.Build(res, meta.Parameters, paramValues, paramDisplays, company, "selftest"))
            {
                job.Parameters[targetTotalName] = 6000000m;
                Report prepared;
                string prepErr;
                bool tryOk = FastReportEngine.TryPrepare(tpl, job, out prepared, out prepErr);
                if (!tryOk || prepared == null)
                {
                    detail = FormatTotalCheckDetail(false, conflictName, tryOk, prepErr, -1, 0, "");
                    return false;
                }

                using (prepared)
                {
                    int pageCount = prepared.PreparedPages == null ? 0 : prepared.PreparedPages.Count;
                    int totalsLeft = prepared.Dictionary != null && prepared.Dictionary.Totals != null ? prepared.Dictionary.Totals.Count : -1;
                    bool removedOk = prepared.Dictionary != null && prepared.Dictionary.Totals != null
                        && prepared.Dictionary.Totals.FindByName(targetTotalName) == null;
                    string matchedText = FindExpectedAmountInPages(FastReportEngine.ExtractPreparedPageTexts(prepared));
                    bool conflictMatched = string.Equals(conflictName, targetTotalName, StringComparison.OrdinalIgnoreCase);

                    detail = FormatTotalCheckDetail(false, conflictName, tryOk, prepErr, totalsLeft, pageCount, matchedText);
                    return conflictMatched && tryOk && pageCount >= 1 && removedOk && matchedText.Length > 0;
                }
            }
        }

        private static string ReadTemplateTotalName(PrintTemplateRecord tpl, string preferredName)
        {
            using (var probe = new Report())
            {
                if (tpl.TemplateBytes != null && tpl.TemplateBytes.Length > 0)
                    using (var ms = new MemoryStream(tpl.TemplateBytes)) probe.Load(ms);
                else
                    probe.LoadFromString(tpl.TemplateXml ?? "");
                if (probe.Dictionary == null || probe.Dictionary.Totals == null)
                    return "";
                FastReport.Data.Total found = probe.Dictionary.Totals.FindByName(preferredName);
                if (found != null)
                    return found.Name ?? "";
                return probe.Dictionary.Totals.Count > 0 ? (probe.Dictionary.Totals[0].Name ?? "") : "";
            }
        }

        private static string ResolveLookupDisplay(SqlReportService svc, string tableName, string id)
        {
            List<SqlReportLookupItem> items = svc.LoadLookupItems(tableName);
            for (int i = 0; i < items.Count; i++)
                if (string.Equals(items[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return items[i].Name ?? SqlReportRegistry.AllLookupLabel;
            return SqlReportRegistry.AllLookupLabel;
        }

        private static string FindExpectedAmountInPages(List<KeyValuePair<string, string>> pageTexts)
        {
            if (pageTexts == null)
                return "";
            for (int i = 0; i < pageTexts.Count; i++)
            {
                string val = pageTexts[i].Value ?? "";
                if (val.IndexOf("6.000.000", StringComparison.Ordinal) >= 0
                    || val.IndexOf("6,000,000", StringComparison.Ordinal) >= 0
                    || val.IndexOf("6000000", StringComparison.Ordinal) >= 0)
                    return SanitizeDetailToken(val);
            }
            return "";
        }

        private static string FormatTotalCheckDetail(bool tplNull, string conflictName, bool tryOk, string errorMsg, int totalsLeft, int pageCount, string foundText)
        {
            string errPart = string.IsNullOrWhiteSpace(errorMsg) ? "ok" : SanitizeDetailToken(errorMsg);
            return "tplNull=" + tplNull + ", conflictName=" + SanitizeDetailToken(conflictName)
                + ", tryPrepare=" + tryOk + "(" + errPart + ")"
                + ", totalsLeft=" + totalsLeft + ", pageCount=" + pageCount + ", text=" + SanitizeDetailToken(foundText);
        }

        private static string SanitizeDetailToken(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return "";
            string s = raw.Replace("\r", " ").Replace("\n", " ").Replace("\"", "'").Trim();
            while (s.IndexOf("  ", StringComparison.Ordinal) >= 0)
                s = s.Replace("  ", " ");
            return s.Length > 80 ? s.Substring(0, 77) + "..." : s;
        }

        private static void ReportSqlB1_TestArchitectureAndTypes_B1_6_7(SqlReportService svc, ReportSqlB1Fixture fx)
        {
            // B1-6: ReportSqlView không giữ trường FirebirdSql / DbHelper / SqlReportRepository trực tiếp (tách lớp UI -> Services).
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
            Check("Báo cáo B1 (B1-6): ReportSqlView không giữ tham chiếu trực tiếp Firebird/Repository (không SQL trong View)",
                noDataFieldInView);

            // B1-7: mọi cột số/tiền trong Table0 của cả 7 báo cáo là decimal, không có cột nào kiểu double/float.
            bool allMoneyDecimal = true;
            string badCols = "";
            var checks = new[]
            {
                ExecB1(svc, SqlReportCode.CustomerDebtPeriod, fx.From, fx.To, "@DNHOMKHACHID", fx.CustGroupId),
                ExecB1(svc, SqlReportCode.SupplierDebtPeriod, fx.From, fx.To, "@DNHOMKHACHID", fx.SupGroupId),
                ExecB1(svc, SqlReportCode.CustomerDebtReconcile, fx.From, fx.To, "@DKHACHHANGID", fx.CustId),
                ExecB1(svc, SqlReportCode.SupplierDebtReconcile, fx.From, fx.To, "@DNHACUNGCAPID", fx.SupId),
                ExecB1(svc, SqlReportCode.CustomerDebtSummary, fx.From, fx.To, "@DNHOMKHACHID", fx.CustGroupId),
                ExecB1(svc, SqlReportCode.SupplierDebtSummary, fx.From, fx.To, "@DNHOMNHACUNGCAPID", fx.SupQ2GroupId),
                ExecCashFund(svc, fx.From, fx.To, "", "")
            };
            try
            {
                for (int i = 0; i < checks.Length; i++)
                {
                    DataTable dt = checks[i].Table;
                    foreach (DataColumn col in dt.Columns)
                    {
                        if (col.DataType == typeof(double) || col.DataType == typeof(float))
                        {
                            allMoneyDecimal = false;
                            badCols += checks[i].Code + "." + col.ColumnName + ":" + col.DataType.Name + "; ";
                        }
                    }
                }
            }
            finally
            {
                for (int i = 0; i < checks.Length; i++)
                    checks[i].Dispose();
            }
            Check("Báo cáo B1 (B1-7): mọi cột tiền trong Table0 của 7 báo cáo đều dùng decimal, không dùng double",
                allMoneyDecimal,
                SingleLine(badCols));
        }

        private static string FindReportIdByPrefix(string db, string prefix)
        {
            return DbHelper.Read(db, conn =>
                (DbHelper.Str(DbHelper.Scalar(conn, null,
                    "SELECT FIRST 1 ID FROM SREPORT WHERE STATUS = 30 AND LOWER(ID) STARTING WITH CAST(@P AS VARCHAR(36))",
                    "@P", (prefix ?? "").ToLowerInvariant())) ?? "").Trim());
        }

        private static void SetDateControl(ReportSqlView view, string paramName, DateTime date)
        {
            var dtBox = view.FindFilterControlForTest(paramName) as DateBox;
            if (dtBox != null)
            {
                dtBox.Inner.Text = date.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
                dtBox.Commit();
            }
        }
    }
}
