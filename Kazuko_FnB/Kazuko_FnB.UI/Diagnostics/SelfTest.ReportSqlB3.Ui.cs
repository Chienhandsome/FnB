using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using FastReport;
using FastReport.Data;
using FastReport.Table;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest giao diện menu B3-1, LOAIDO trống ngày trên UI (B3-4 UI) và kiểm tra số liệu +
    /// chữ trên trang in đã dựng sau sửa Total của THANG-GT, THANG-SL (B3-5).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportSqlB3_TestUiAndMenu_B3_1(string db)
        {
            int openedSqlCount = 0;
            bool allLabelsMatchParams = true;
            bool b1StillOpens = false;
            bool b2StillOpens = false;
            bool otherStillNotImpl = false;
            bool ctHdNoEmptyTplInUi = false;
            string detail = "";

            List<SqlReportDefinition> b3Defs = SqlReportRegistry.GetByBatch(3);
            using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
            {
                try
                {
                    ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");
                    var repo = new SqlReportRepository(db);

                    for (int d = 0; d < b3Defs.Count; d++)
                    {
                        SqlReportDefinition def = b3Defs[d];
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

                        if (def.Code == SqlReportCode.SalesDetailByInvoice)
                        {
                            bool itemsClean = view.TemplateComboForTest != null && view.TemplateComboForTest.Items.Count >= 1;
                            if (itemsClean)
                            {
                                for (int ti = 0; ti < view.TemplateComboForTest.Items.Count; ti++)
                                {
                                    var rec = view.TemplateComboForTest.Items[ti] as PrintTemplateRecord;
                                    if (rec == null || string.IsNullOrWhiteSpace(rec.TemplateXml)
                                        || (rec.Name ?? "").IndexOf("80mm", StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        itemsClean = false;
                                        break;
                                    }
                                }
                            }
                            ctHdNoEmptyTplInUi = itemsClean
                                && view.TemplateSelectorVisibleForTest == (view.TemplateComboForTest.Items.Count > 1);
                        }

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

                    ToolStripMenuItem b1Item = FindMenuStripItemByReportPrefix(reportRoot, SqlReportRegistry.CustomerDebtPeriodPrefix);
                    if (b1Item != null)
                    {
                        b1Item.PerformClick();
                        Application.DoEvents();
                        b1StillOpens = FindActiveTabView(form) is ReportSqlView;
                    }

                    ToolStripMenuItem b2Item = FindMenuStripItemByReportPrefix(reportRoot, SqlReportRegistry.Top20BestSellingItemsPrefix);
                    if (b2Item != null)
                    {
                        b2Item.PerformClick();
                        Application.DoEvents();
                        b2StillOpens = FindActiveTabView(form) is ReportSqlView;
                    }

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

            Check("B3-1: đủ 9 mục lá mở ReportSqlView khớp SREPORT.PARAMS, CT-HD bỏ mẫu rỗng, B1/B2 giữ nguyên, mục chưa làm mở ReportNotImplementedView",
                openedSqlCount == 9 && allLabelsMatchParams && ctHdNoEmptyTplInUi && b1StillOpens && b2StillOpens && otherStillNotImpl,
                SingleLine("opened=" + openedSqlCount + "/9, paramsOk=" + allLabelsMatchParams
                    + ", ctHdNoEmpty=" + ctHdNoEmptyTplInUi + ", b1=" + b1StillOpens
                    + ", b2=" + b2StillOpens + ", otherNotImpl=" + otherStillNotImpl
                    + (detail.Length > 0 ? ", " + detail : "")));
        }

        private static bool VerifyLoaiDoEmptyDateOnUi(string db, UserSession session)
        {
            string reportId = FindReportIdByPrefix(db, SqlReportB3Definitions.RevenueByItemTypePrefix);
            if (string.IsNullOrEmpty(reportId))
                return false;

            using (var host = MakeOffscreenHost())
            {
                var view = new ReportSqlView(session, reportId, "LOAIDO")
                {
                    Dock = DockStyle.Fill,
                    SuppressErrorPopup = true
                };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    var fromBox = view.FindFilterControlForTest("@FromDate") as DateBox;
                    var toBox = view.FindFilterControlForTest("@ToDate") as DateBox;
                    // Ngày mặc định như app gốc (đầu tháng, hôm nay); người dùng xóa trống thì ra rỗng, không văng.
                    bool defaultFilled = fromBox != null && toBox != null
                        && fromBox.NullableValue.HasValue && toBox.NullableValue.HasValue
                        && fromBox.NullableValue.Value.Day == 1;
                    if (fromBox != null) fromBox.NullableValue = null;
                    if (toBox != null) toBox.NullableValue = null;
                    bool defaultEmpty = defaultFilled
                        && !fromBox.NullableValue.HasValue && !toBox.NullableValue.HasValue;

                    view.LoadButtonForTest.PerformClick();
                    Application.DoEvents();

                    return defaultEmpty
                        && string.IsNullOrEmpty(view.LastErrorMessageForTest)
                        && view.GridForTest.Rows.Count == 0;
                }
                finally
                {
                    host.Close();
                }
            }
        }

        private static void ReportSqlB3_TestMonthlySalesAndTemplateFix_B3_5(
            string db, SqlReportService svc, UserSession adminSession, ReportSqlB3Fixture fx)
        {
            // 1) Kiểm số liệu SQL của THANG-GT (chia 1000) và THANG-SL (SLXUAT - SLNHAP).
            bool gtDataOk;
            bool slDataOk;
            using (SqlReportResult rGt = ExecB3MonthYear(svc, adminSession, SqlReportCode.MonthlySalesValue, ReportSqlB3Fixture.MonthlyMonth, ReportSqlB3Fixture.MonthlyYear))
            using (SqlReportResult rSl = ExecB3MonthYear(svc, adminSession, SqlReportCode.MonthlySalesQuantity, ReportSqlB3Fixture.MonthlyMonth, ReportSqlB3Fixture.MonthlyYear))
            {
                gtDataOk = VerifyMonthlyRowValues(rGt.Table, fx.ProdMonthlyCode);
                slDataOk = VerifyMonthlyRowValues(rSl.Table, fx.ProdMonthlyCode);
            }

            // 2) Kiểm chữ trên trang in đã dựng thật của mẫu LASTTEMPLATEID cho cả THANG-GT và THANG-SL (100, 200, 50, 720).
            string gtPrintDetail;
            bool gtPrintOk = VerifyMonthlyPreparedTotals(db, svc, adminSession,
                SqlReportCode.MonthlySalesValue, SqlReportB3Definitions.MonthlySalesValuePrefix, out gtPrintDetail);
            string slPrintDetail;
            bool slPrintOk = VerifyMonthlyPreparedTotals(db, svc, adminSession,
                SqlReportCode.MonthlySalesQuantity, SqlReportB3Definitions.MonthlySalesQuantityPrefix, out slPrintDetail);

            // 3) Kiểm hàm sửa không đổi gì khi mẫu không chứa chuỗi lỗi và không áp dụng cho mẫu ngoài 2 báo cáo này.
            bool cleanNoOpOk = VerifyMonthlyFixNoOpWhenCleanOrNonTarget();

            Check("B3-5 THANG-GT & THANG-SL: số từng ngày đúng (GT/1000, SL=SLXUAT-SLNHAP), trang in sau sửa đúng 100/200/50/720, mẫu sạch không đổi",
                gtDataOk && slDataOk && gtPrintOk && slPrintOk && cleanNoOpOk,
                SingleLine("gtData=" + gtDataOk + ", slData=" + slDataOk + ", gtPrint=" + gtPrintOk + "(" + gtPrintDetail
                    + "), slPrint=" + slPrintOk + "(" + slPrintDetail + "), noOp=" + cleanNoOpOk));
        }

        private static bool VerifyMonthlyRowValues(DataTable dt, string prodCode)
        {
            if (dt == null || dt.Rows.Count != 1)
                return false;
            DataRow r = FindRowByString(dt, "CODE", prodCode);
            if (r == null)
                return false;
            return DbHelper.Dec(r["D18"]) == 100m
                && DbHelper.Dec(r["D19"]) == 200m
                && DbHelper.Dec(r["D20"]) == 300m
                && DbHelper.Dec(r["D24"]) == 50m
                && DbHelper.Dec(r["D25"]) == 70m
                && DbHelper.Dec(r["D01"]) == 0m;
        }

        private static bool VerifyMonthlyPreparedTotals(
            string db,
            SqlReportService svc,
            UserSession session,
            SqlReportCode code,
            string reportPrefix,
            out string detail)
        {
            detail = "";
            string reportId = FindReportIdByPrefix(db, reportPrefix);
            if (string.IsNullOrEmpty(reportId))
            {
                detail = "noId";
                return false;
            }

            string tplErr;
            PrintTemplateRecord tpl = new PrintTemplateRepository(db).LoadReportTemplate(reportId, code.ToString(), out tplErr);
            if (tpl == null)
            {
                detail = SanitizeDetailToken(tplErr ?? "tplNull");
                return false;
            }

            string t18ObjName, t19ObjName, t24ObjName, grandObjName;
            LocateMonthlyTotalObjectNames(tpl, out t18ObjName, out t19ObjName, out t24ObjName, out grandObjName);

            SqlReportMetadata meta = svc.LoadMetadata(reportId);
            var paramValues = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            var paramDisplays = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            paramValues["@MONTH"] = ReportSqlB3Fixture.MonthlyMonth;
            paramValues["@YEAR"] = ReportSqlB3Fixture.MonthlyYear;
            paramDisplays["@MONTH"] = ReportSqlB3Fixture.MonthlyMonth.ToString(CultureInfo.InvariantCulture);
            paramDisplays["@YEAR"] = ReportSqlB3Fixture.MonthlyYear.ToString(CultureInfo.InvariantCulture);

            CompanyPrintInfo company = FormPrintCoordinator.LoadCompanyInfoSafe(db);
            using (SqlReportResult res = ExecB3MonthYear(svc, session, code, ReportSqlB3Fixture.MonthlyMonth, ReportSqlB3Fixture.MonthlyYear))
            using (PrintJobData job = SqlReportPrintDataBuilder.Build(res, meta.Parameters, paramValues, paramDisplays, company, "selftest"))
            {
                Report prepared;
                string prepErr;
                if (!FastReportEngine.TryPrepare(tpl, job, out prepared, out prepErr) || prepared == null)
                {
                    detail = SanitizeDetailToken(prepErr ?? "prepareFail");
                    return false;
                }

                using (prepared)
                {
                    bool dictFixed = prepared.Dictionary != null && prepared.Dictionary.Totals != null
                        && TotalExprEquals(prepared, "T18", "[Table0.D18]")
                        && TotalExprEquals(prepared, "T19", "[Table0.D19]")
                        && TotalExprEquals(prepared, "T24", "[Table0.D24]");

                    List<KeyValuePair<string, string>> texts = FastReportEngine.ExtractPreparedPageTexts(prepared);
                    string raw18 = FindRenderedTextByObjectName(texts, t18ObjName);
                    string raw19 = FindRenderedTextByObjectName(texts, t19ObjName);
                    string raw24 = FindRenderedTextByObjectName(texts, t24ObjName);
                    string rawGrand = FindRenderedTextByObjectName(texts, grandObjName);

                    decimal v18, v19, v24, vGrand;
                    bool p18 = TryParseRenderedNumber(raw18, out v18) && v18 == 100m;
                    bool p19 = TryParseRenderedNumber(raw19, out v19) && v19 == 200m;
                    bool p24 = TryParseRenderedNumber(raw24, out v24) && v24 == 50m;
                    bool pGrand = TryParseRenderedNumber(rawGrand, out vGrand) && vGrand == 720m;

                    detail = "dict=" + dictFixed + ",18=" + SanitizeDetailToken(raw18)
                        + ",19=" + SanitizeDetailToken(raw19)
                        + ",24=" + SanitizeDetailToken(raw24)
                        + ",sum=" + SanitizeDetailToken(rawGrand);
                    return dictFixed && p18 && p19 && p24 && pGrand;
                }
            }
        }

        private static bool VerifyMonthlyFixNoOpWhenCleanOrNonTarget()
        {
            const string cleanXml =
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
                "<Report>" +
                "  <Dictionary>" +
                "    <Total Name=\"T18\" Expression=\"[Table0.D18]\"/>" +
                "    <Total Name=\"T19\" Expression=\"[Table0.D19]\"/>" +
                "    <Total Name=\"T24\" Expression=\"[Table0.D24]\"/>" +
                "  </Dictionary>" +
                "  <ReportPage Name=\"Page1\">" +
                "    <DataBand Name=\"Data1\">" +
                "      <TextObject Name=\"SumCell\" Text=\"[[T18]+[T19]+[T20]]\"/>" +
                "    </DataBand>" +
                "  </ReportPage>" +
                "</Report>";

            const string buggyXml =
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
                "<Report>" +
                "  <Dictionary>" +
                "    <Total Name=\"T18\" Expression=\"[Table0.D19]\"/>" +
                "  </Dictionary>" +
                "  <ReportPage Name=\"Page1\">" +
                "    <DataBand Name=\"Data1\">" +
                "      <TextObject Name=\"SumCell\" Text=\"[[T18]+[T19]+[T19]+[T20]]\"/>" +
                "    </DataBand>" +
                "  </ReportPage>" +
                "</Report>";

            bool cleanUntouched;
            using (var cleanReport = new Report())
            {
                cleanReport.LoadFromString(cleanXml);
                bool cleanChanged = MonthlySalesTemplateFix.Apply(cleanReport);
                var txt = cleanReport.FindObject("SumCell") as TextObject;
                cleanUntouched = !cleanChanged
                    && TotalExprEquals(cleanReport, "T18", "[Table0.D18]")
                    && TotalExprEquals(cleanReport, "T19", "[Table0.D19]")
                    && TotalExprEquals(cleanReport, "T24", "[Table0.D24]")
                    && txt != null && txt.Text == "[[T18]+[T19]+[T20]]";
            }

            // Mẫu không thuộc 2 báo cáo tháng: dù có chuỗi lỗi cũng không được sửa.
            bool nonTargetUntouched;
            using (var otherReport = new Report())
            {
                otherReport.LoadFromString(buggyXml);
                var otherTpl = new PrintTemplateRecord
                {
                    Id = "00000000-0000-0000-0000-000000000000",
                    FormId = "11111111-0000-0000-0000-000000000000"
                };
                bool nonTargetChanged = MonthlySalesTemplateFix.ApplyIfTarget(otherReport, otherTpl);
                var txt = otherReport.FindObject("SumCell") as TextObject;
                nonTargetUntouched = !nonTargetChanged
                    && TotalExprEquals(otherReport, "T18", "[Table0.D19]")
                    && txt != null && txt.Text == "[[T18]+[T19]+[T19]+[T20]]";
            }

            return cleanUntouched && nonTargetUntouched;
        }

        private static void LocateMonthlyTotalObjectNames(
            PrintTemplateRecord tpl,
            out string t18Name,
            out string t19Name,
            out string t24Name,
            out string grandName)
        {
            t18Name = "";
            t19Name = "";
            t24Name = "";
            grandName = "";
            using (var probe = new Report())
            {
                if (tpl.TemplateBytes != null && tpl.TemplateBytes.Length > 0)
                    using (var ms = new MemoryStream(tpl.TemplateBytes)) probe.Load(ms);
                else
                    probe.LoadFromString(tpl.TemplateXml ?? "");

                foreach (Base obj in probe.AllObjects)
                {
                    var table = obj as TableObject;
                    if (table != null)
                    {
                        for (int r = 0; r < table.RowCount; r++)
                        {
                            for (int c = 0; c < table.ColumnCount; c++)
                            {
                                TableCell cell = table[c, r];
                                if (cell != null)
                                    InspectTotalCell(cell.Name, cell.Text, ref t18Name, ref t19Name, ref t24Name, ref grandName);
                            }
                        }
                        continue;
                    }
                    var textObj = obj as TextObject;
                    if (textObj != null)
                        InspectTotalCell(textObj.Name, textObj.Text, ref t18Name, ref t19Name, ref t24Name, ref grandName);
                }
            }
        }

        private static void InspectTotalCell(
            string name, string text,
            ref string t18Name, ref string t19Name, ref string t24Name, ref string grandName)
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(text))
                return;
            string s = text.Trim();
            if (t18Name.Length == 0 && s.IndexOf("[T18]", StringComparison.Ordinal) >= 0 && s.IndexOf("+", StringComparison.Ordinal) < 0)
                t18Name = name;
            else if (t19Name.Length == 0 && s.IndexOf("[T19]", StringComparison.Ordinal) >= 0 && s.IndexOf("+", StringComparison.Ordinal) < 0)
                t19Name = name;
            else if (t24Name.Length == 0 && s.IndexOf("[T24]", StringComparison.Ordinal) >= 0 && s.IndexOf("+", StringComparison.Ordinal) < 0)
                t24Name = name;
            else if (grandName.Length == 0 && s.IndexOf("+[T19]+[T19]+", StringComparison.Ordinal) >= 0)
                grandName = name;
        }

        private static bool TotalExprEquals(Report report, string name, string expected)
        {
            if (report == null || report.Dictionary == null || report.Dictionary.Totals == null)
                return false;
            Total t = report.Dictionary.Totals.FindByName(name);
            return t != null && string.Equals((t.Expression ?? "").Trim(), expected, StringComparison.OrdinalIgnoreCase);
        }

        private static string FindRenderedTextByObjectName(List<KeyValuePair<string, string>> texts, string objName)
        {
            if (texts == null || string.IsNullOrEmpty(objName))
                return "";
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                if (string.Equals(texts[i].Key, objName, StringComparison.OrdinalIgnoreCase))
                    return texts[i].Value ?? "";
            }
            return "";
        }

        private static bool TryParseRenderedNumber(string raw, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(raw))
                return false;
            string s = raw.Trim();
            int lastDot = s.LastIndexOf('.');
            int lastComma = s.LastIndexOf(',');
            if (lastDot >= 0 && lastComma < 0)
            {
                int afterDot = s.Length - lastDot - 1;
                if (afterDot != 3)
                    return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
            }
            if (lastComma >= 0 && lastDot < 0)
            {
                int afterComma = s.Length - lastComma - 1;
                if (afterComma != 3)
                    return decimal.TryParse(s, NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out value);
            }
            if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out value))
                return true;
            return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }
    }
}
