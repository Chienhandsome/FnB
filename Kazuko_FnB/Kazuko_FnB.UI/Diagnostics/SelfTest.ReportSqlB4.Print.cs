using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// Selftest xem trước/in đủ 7 mẫu LASTTEMPLATEID đợt B4, gỡ Total trùng tham số, F5, Xuất Excel (B4-8)
    /// và kiểm kiến trúc không SQL trong View / kiểu decimal cho toàn bộ cột tiền &amp; số lượng (B4-9).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportSqlB4_TestPreviewPrintTotalsAndExcel_B4_8(string db, ReportSqlB4Fixture fx)
        {
            UserSession session = CreateReportB0AdminSession(db);
            int preparedCount = 0;
            int printedCount = 0;
            int totalsTested = 0;
            int totalsRemovedOkCount = 0;
            bool f5ReloadOk = false;
            bool excelExportOk = false;
            string errSummary = "";
            string tempXls = Path.Combine(Path.GetTempPath(), "kazuko_b4_" + DbHelper.NewId().Substring(0, 8) + ".xls");

            try
            {
                List<SqlReportDefinition> b4Defs = SqlReportRegistry.GetByBatch(4);
                for (int d = 0; d < b4Defs.Count; d++)
                {
                    SqlReportDefinition def = b4Defs[d];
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
                            ApplyB4FilterControls(view, fx, def.Code);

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

                            if (def.Code == SqlReportCode.InventoryStock)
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
                                    && view.GridForTest.Rows.Count >= 1;
                            }
                        }
                        finally
                        {
                            host.Close();
                        }
                    }

                    string tErr;
                    bool hadTotal;
                    bool removedOk = VerifyB4ConflictingTotalRemoved(db, session, fx, def, reportId, out hadTotal, out tErr);
                    if (hadTotal)
                    {
                        totalsTested++;
                        if (removedOk)
                            totalsRemovedOkCount++;
                        else
                            errSummary += "total-" + def.ShortCode + ":" + tErr + "; ";
                    }
                }

                Check("B4-8: 7/7 mẫu LASTTEMPLATEID kho xem trước & in được (>= 1 trang), gỡ Total trùng tham số, F5 & Xuất Excel",
                    preparedCount == 7 && printedCount == 7 && totalsRemovedOkCount == totalsTested
                        && f5ReloadOk && excelExportOk,
                    SingleLine("prep=" + preparedCount + "/7, print=" + printedCount + "/7, rmTotal=" + totalsRemovedOkCount + "/" + totalsTested
                        + ", f5=" + f5ReloadOk + ", xls=" + excelExportOk
                        + (errSummary.Length > 0 ? ", err=" + errSummary : "")));
            }
            finally
            {
                SafeDeleteFile(tempXls);
            }
        }

        private static void ReportSqlB4_TestArchitectureAndDecimalTypes_B4_9(
            SqlReportService svc, UserSession adminSession, ReportSqlB4Fixture fx)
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

            var reqXnt = new SqlReportRequest { Code = SqlReportCode.StockInOutSummary };
            reqXnt.ParamValues["@FromDate"] = fx.PeriodFrom;
            reqXnt.ParamValues["@ToDate"] = fx.PeriodTo;
            reqXnt.ParamValues["@DKHOHANGID"] = fx.WhAId;
            reqXnt.ParamValues["@DNHOMHANGID"] = fx.Group1Id;

            var reqXntCt = new SqlReportRequest { Code = SqlReportCode.StockInOutDetail };
            reqXntCt.ParamValues["@DKHOHANGID"] = fx.WhAId;

            var reqTheKho = new SqlReportRequest { Code = SqlReportCode.StockCard };
            reqTheKho.ParamValues["@FromDate"] = fx.PeriodFrom;
            reqTheKho.ParamValues["@ToDate"] = fx.PeriodTo;
            reqTheKho.ParamValues["@DMATHANGID"] = fx.ProdTheKhoId;
            reqTheKho.ParamValues["@DKHOHANGID"] = fx.WhAId;

            var reqHsdTheo = new SqlReportRequest { Code = SqlReportCode.StockByExpiry };
            reqHsdTheo.ParamValues["@FromDate"] = fx.PeriodFrom;
            reqHsdTheo.ParamValues["@ToDate"] = fx.PeriodTo;
            reqHsdTheo.ParamValues["@DKHOHANGID"] = fx.WhAId;
            reqHsdTheo.ParamValues["@DNHOMMATHANGID"] = fx.Group2Id;

            var checks = new[]
            {
                ExecB4ToDate(svc, adminSession, SqlReportCode.InventoryStock, fx.PeriodTo, fx.WhAId, fx.Group1Id),
                svc.Execute(reqXnt, adminSession),
                svc.Execute(reqXntCt, adminSession),
                svc.Execute(reqTheKho, adminSession),
                ExecB4ToDate(svc, adminSession, SqlReportCode.ExpiryInventoryStock, fx.PeriodTo, fx.WhAId, fx.Group2Id),
                ExecB4ToDate(svc, adminSession, SqlReportCode.ExpiredStock, fx.PeriodTo, fx.WhAId, fx.Group2Id),
                svc.Execute(reqHsdTheo, adminSession)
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

            Check("B4-9: không SQL/Repository trong View; mọi cột tiền và số lượng của cả 7 báo cáo B4 dùng decimal (không double/float)",
                noDataFieldInView && allMoneyDecimal,
                SingleLine("noSqlInView=" + noDataFieldInView + ", decimalOk=" + allMoneyDecimal + (badCols.Length > 0 ? ", " + badCols : "")));
        }

        private static void ApplyB4FilterControls(ReportSqlView view, ReportSqlB4Fixture fx, SqlReportCode code)
        {
            switch (code)
            {
                case SqlReportCode.InventoryStock:
                    SetDateControl(view, "@ToDate", fx.PeriodTo);
                    view.SelectLookupByIdForTest("@DKHOHANGID", fx.WhAId);
                    view.SelectLookupByIdForTest("@DNHOMMATHANGID", fx.Group1Id);
                    break;
                case SqlReportCode.StockInOutSummary:
                    SetDateControl(view, "@FromDate", fx.PeriodFrom);
                    SetDateControl(view, "@ToDate", fx.PeriodTo);
                    view.SelectLookupByIdForTest("@DKHOHANGID", fx.WhAId);
                    view.SelectLookupByIdForTest("@DNHOMHANGID", fx.Group1Id);
                    break;
                case SqlReportCode.StockInOutDetail:
                    view.SelectLookupByIdForTest("@DKHOHANGID", fx.WhAId);
                    break;
                case SqlReportCode.StockCard:
                    SetDateControl(view, "@FromDate", fx.PeriodFrom);
                    SetDateControl(view, "@ToDate", fx.PeriodTo);
                    view.SelectLookupByIdForTest("@DMATHANGID", fx.ProdTheKhoId);
                    view.SelectLookupByIdForTest("@DKHOHANGID", fx.WhAId);
                    break;
                case SqlReportCode.ExpiryInventoryStock:
                case SqlReportCode.ExpiredStock:
                    SetDateControl(view, "@ToDate", fx.PeriodTo);
                    view.SelectLookupByIdForTest("@DKHOHANGID", fx.WhAId);
                    view.SelectLookupByIdForTest("@DNHOMMATHANGID", fx.Group2Id);
                    break;
                case SqlReportCode.StockByExpiry:
                    SetDateControl(view, "@FromDate", fx.PeriodFrom);
                    SetDateControl(view, "@ToDate", fx.PeriodTo);
                    view.SelectLookupByIdForTest("@DKHOHANGID", fx.WhAId);
                    view.SelectLookupByIdForTest("@DNHOMMATHANGID", fx.Group2Id);
                    break;
            }
        }

        private static bool VerifyB4ConflictingTotalRemoved(
            string db,
            UserSession session,
            ReportSqlB4Fixture fx,
            SqlReportDefinition def,
            string reportId,
            out bool hadTotal,
            out string detail)
        {
            hadTotal = false;
            detail = "";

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
            PopulateB4ParamDictionaries(svc, meta, fx, def.Code, paramValues, paramDisplays);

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

        private static void PopulateB4ParamDictionaries(
            SqlReportService svc,
            SqlReportMetadata meta,
            ReportSqlB4Fixture fx,
            SqlReportCode code,
            Dictionary<string, object> values,
            Dictionary<string, string> displays)
        {
            for (int i = 0; i < meta.Parameters.Count; i++)
            {
                SqlReportParamDefinition p = meta.Parameters[i];
                if (p.ControlType == SqlReportParamControl.Date)
                {
                    DateTime d = (p.Name ?? "").IndexOf("From", StringComparison.OrdinalIgnoreCase) >= 0 ? fx.PeriodFrom : fx.PeriodTo;
                    values[p.Name] = d;
                    displays[p.Name] = d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                }
                else if (p.ControlType == SqlReportParamControl.Lookup)
                {
                    string val = "";
                    if (string.Equals(p.Name, "@DKHOHANGID", StringComparison.OrdinalIgnoreCase))
                        val = fx.WhAId;
                    else if (string.Equals(p.Name, "@DMATHANGID", StringComparison.OrdinalIgnoreCase))
                        val = fx.ProdTheKhoId;
                    else if (string.Equals(p.Name, "@DNHOMMATHANGID", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(p.Name, "@DNHOMHANGID", StringComparison.OrdinalIgnoreCase))
                    {
                        val = (code == SqlReportCode.ExpiryInventoryStock
                            || code == SqlReportCode.ExpiredStock
                            || code == SqlReportCode.StockByExpiry)
                            ? fx.Group2Id
                            : fx.Group1Id;
                    }
                    values[p.Name] = val;
                    displays[p.Name] = val.Length == 0
                        ? SqlReportRegistry.AllLookupLabel
                        : ResolveLookupDisplay(svc, p.LookupTable, val);
                }
            }
        }
    }
}
