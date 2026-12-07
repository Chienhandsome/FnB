using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest mốc ngày báo cáo (spec docs/specs/bao-cao/moc-ngay.md):
    /// MN-1 tính khoảng ngày bảng §3 (T = 07/12/2026, 15/01/2026, 01/03/2026)
    /// và MN-2 giá trị mặc định FILTERCONFIG.VALUE (§4).
    /// Ca giao diện MN-3, MN-4, MN-5 đặt ở <c>SelfTest.ReportDateMenu.Ui.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportDateMenuTests(string db)
        {
            ReportDateMenu_TestComputeRanges_MN1();
            ReportDateMenu_TestDefaults_MN2();
            ReportDateMenu_TestAutoReportView_MN3_MN5(db);
            ReportDateMenu_TestReportSqlView_MN4(db);
        }

        private static void ReportDateMenu_TestComputeRanges_MN1()
        {
            var fails = new List<string>();
            var t1 = new DateTime(2026, 12, 7); // Thứ Hai
            VerifyNullableRange(fails, "T1.BeforeToday", AutoReportDatePreset.BeforeToday, t1, 0, null, t1);
            VerifyNullableRange(fails, "T1.Today", AutoReportDatePreset.Today, t1, 0, t1, t1);
            VerifyNullableRange(fails, "T1.Yesterday", AutoReportDatePreset.Yesterday, t1, 0, new DateTime(2026, 12, 6), new DateTime(2026, 12, 6));
            VerifyNullableRange(fails, "T1.ThisWeek", AutoReportDatePreset.ThisWeek, t1, 0, new DateTime(2026, 12, 6), new DateTime(2026, 12, 12));
            VerifyNullableRange(fails, "T1.LastWeek", AutoReportDatePreset.LastWeek, t1, 0, new DateTime(2026, 11, 29), new DateTime(2026, 12, 5));
            VerifyNullableRange(fails, "T1.ThisMonth", AutoReportDatePreset.ThisMonth, t1, 0, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));
            VerifyNullableRange(fails, "T1.LastMonth", AutoReportDatePreset.LastMonth, t1, 0, new DateTime(2026, 11, 1), new DateTime(2026, 11, 30));
            VerifyNullableRange(fails, "T1.Month3", AutoReportDatePreset.SpecificMonth, t1, 3, new DateTime(2026, 3, 1), new DateTime(2026, 3, 31));
            VerifyNullableRange(fails, "T1.Month2", AutoReportDatePreset.SpecificMonth, t1, 2, new DateTime(2026, 2, 1), new DateTime(2026, 2, 28));
            VerifyNullableRange(fails, "T1.ThisQuarter", AutoReportDatePreset.ThisQuarter, t1, 0, new DateTime(2026, 10, 1), new DateTime(2026, 12, 31));
            VerifyNullableRange(fails, "T1.LastQuarter", AutoReportDatePreset.LastQuarter, t1, 0, new DateTime(2026, 7, 1), new DateTime(2026, 9, 30));
            VerifyNullableRange(fails, "T1.Q1", AutoReportDatePreset.SpecificQuarter, t1, 1, new DateTime(2026, 1, 1), new DateTime(2026, 3, 31));
            VerifyNullableRange(fails, "T1.Q2", AutoReportDatePreset.SpecificQuarter, t1, 2, new DateTime(2026, 4, 1), new DateTime(2026, 6, 30));
            VerifyNullableRange(fails, "T1.Q3", AutoReportDatePreset.SpecificQuarter, t1, 3, new DateTime(2026, 7, 1), new DateTime(2026, 9, 30));
            VerifyNullableRange(fails, "T1.Q4", AutoReportDatePreset.SpecificQuarter, t1, 4, new DateTime(2026, 10, 1), new DateTime(2026, 12, 31));
            VerifyNullableRange(fails, "T1.ThisYear", AutoReportDatePreset.ThisYear, t1, 0, new DateTime(2026, 1, 1), new DateTime(2026, 12, 31));
            VerifyNullableRange(fails, "T1.LastYear", AutoReportDatePreset.LastYear, t1, 0, new DateTime(2025, 1, 1), new DateTime(2025, 12, 31));
            VerifyNullableRange(fails, "T1.All", AutoReportDatePreset.All, t1, 0, null, null);

            int[] monthsT1 = AutoReportDatePresets.GetMenuMonths(t1);
            if (monthsT1.Length != 11 || monthsT1[0] != 1 || monthsT1[10] != 11)
                fails.Add("T1.MenuMonths=" + monthsT1.Length);

            var t2 = new DateTime(2026, 1, 15); // Tháng 1
            VerifyNullableRange(fails, "T2.LastMonth", AutoReportDatePreset.LastMonth, t2, 0, new DateTime(2025, 12, 1), new DateTime(2025, 12, 31));
            VerifyNullableRange(fails, "T2.LastQuarter", AutoReportDatePreset.LastQuarter, t2, 0, new DateTime(2025, 10, 1), new DateTime(2025, 12, 31));
            int[] monthsT2 = AutoReportDatePresets.GetMenuMonths(t2);
            if (monthsT2.Length != 0)
                fails.Add("T2.MenuMonths=" + monthsT2.Length);

            var t3 = new DateTime(2026, 3, 1); // Chủ nhật
            VerifyNullableRange(fails, "T3.ThisWeek", AutoReportDatePreset.ThisWeek, t3, 0, new DateTime(2026, 3, 1), new DateTime(2026, 3, 7));
            VerifyNullableRange(fails, "T3.LastWeek", AutoReportDatePreset.LastWeek, t3, 0, new DateTime(2026, 2, 22), new DateTime(2026, 2, 28));
            VerifyNullableRange(fails, "T3.LastMonth", AutoReportDatePreset.LastMonth, t3, 0, new DateTime(2026, 2, 1), new DateTime(2026, 2, 28));
            int[] monthsT3 = AutoReportDatePresets.GetMenuMonths(t3);
            if (monthsT3.Length != 2 || monthsT3[0] != 1 || monthsT3[1] != 2)
                fails.Add("T3.MenuMonths=" + monthsT3.Length);

            Check("MN-1 tính khoảng ngày: đúng mọi mốc bảng §3 với T=07/12/2026, 15/01/2026 (qua năm & menu Tháng rỗng), 01/03/2026 (Chủ nhật)",
                fails.Count == 0,
                SingleLine(fails.Count == 0 ? "ok" : string.Join("; ", fails.ToArray())));
        }

        private static void ReportDateMenu_TestDefaults_MN2()
        {
            var fails = new List<string>();
            var t = new DateTime(2026, 12, 7);

            VerifyDefaultValue(fails, "30 ngày gần nhất", AutoReportDatePreset.Last30Days, t, new DateTime(2026, 11, 7), t);
            VerifyDefaultValue(fails, "7 ngày gần nhất", AutoReportDatePreset.Last7Days, t, new DateTime(2026, 11, 30), t);
            VerifyDefaultValue(fails, "15 ngày gần nhất", AutoReportDatePreset.Last15Days, t, t.AddDays(-15), t);
            VerifyDefaultValue(fails, "45 ngày gần nhất", AutoReportDatePreset.Last45Days, t, t.AddDays(-45), t);
            VerifyDefaultValue(fails, "90 ngày gần nhất", AutoReportDatePreset.Last90Days, t, t.AddDays(-90), t);
            VerifyDefaultValue(fails, "Tất cả", AutoReportDatePreset.All, t, null, null);
            VerifyDefaultValue(fails, "", AutoReportDatePreset.ThisMonth, t, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));
            VerifyDefaultValue(fails, "không nhận ra", AutoReportDatePreset.ThisMonth, t, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));
            VerifyDefaultValue(fails, "Hôm nay", AutoReportDatePreset.Today, t, t, t);
            VerifyDefaultValue(fails, "Tuần này", AutoReportDatePreset.ThisWeek, t, new DateTime(2026, 12, 6), new DateTime(2026, 12, 12));
            VerifyDefaultValue(fails, "Năm nay", AutoReportDatePreset.ThisYear, t, new DateTime(2026, 1, 1), new DateTime(2026, 12, 31));

            Check("MN-2 mặc định FILTERCONFIG.VALUE: N ngày gần nhất = T-N (30 ngày 07/12→07/11–07/12), Tất cả rỗng hai biên, chuỗi rỗng về Tháng này",
                fails.Count == 0,
                SingleLine(fails.Count == 0 ? "ok" : string.Join("; ", fails.ToArray())));
        }

        // ------------------------------------------------------------------ Helpers

        private static void VerifyNullableRange(
            List<string> fails,
            string tag,
            AutoReportDatePreset preset,
            DateTime refDate,
            int periodNumber,
            DateTime? expectedFrom,
            DateTime? expectedTo)
        {
            DateTime? f, t;
            AutoReportDatePresets.ComputeRange(preset, refDate, periodNumber, out f, out t);
            if (f != expectedFrom || t != expectedTo)
                fails.Add(tag + ":" + FormatOptDate(f) + ".." + FormatOptDate(t));
        }

        private static void VerifyDefaultValue(
            List<string> fails,
            string rawValue,
            AutoReportDatePreset expectedPreset,
            DateTime refDate,
            DateTime? expectedFrom,
            DateTime? expectedTo)
        {
            AutoReportDatePreset parsed = AutoReportDatePresets.ParseOrDefault(rawValue);
            DateTime? f, t;
            AutoReportDatePresets.ComputeRange(parsed, refDate, out f, out t);
            if (parsed != expectedPreset || f != expectedFrom || t != expectedTo)
                fails.Add("[" + rawValue + "]->" + parsed + ":" + FormatOptDate(f) + ".." + FormatOptDate(t));
        }

        private static string FormatOptDate(DateTime? d)
        {
            return d.HasValue ? d.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "null";
        }

        private static string DescribeMenuTopLevel(ThemedContextMenu menu)
        {
            if (menu == null)
                return "";
            var parts = new List<string>(menu.Items.Count);
            for (int i = 0; i < menu.Items.Count; i++)
            {
                if (menu.Items[i] is ToolStripSeparator)
                    parts.Add("---");
                else
                    parts.Add(menu.Items[i].Text ?? "");
            }
            return string.Join("|", parts.ToArray());
        }

        private static string DescribeSubMenu(ThemedContextMenu menu, string parentText)
        {
            ToolStripMenuItem parent = FindTopMenuItem(menu, parentText);
            if (parent == null)
                return "";
            var parts = new List<string>(parent.DropDownItems.Count);
            for (int i = 0; i < parent.DropDownItems.Count; i++)
                parts.Add(parent.DropDownItems[i].Text ?? "");
            return string.Join("|", parts.ToArray());
        }

        private static ToolStripMenuItem FindTopMenuItem(ThemedContextMenu menu, string text)
        {
            if (menu == null)
                return null;
            for (int i = 0; i < menu.Items.Count; i++)
            {
                var mi = menu.Items[i] as ToolStripMenuItem;
                if (mi != null && string.Equals(mi.Text, text, StringComparison.Ordinal))
                    return mi;
            }
            return null;
        }

        private static ToolStripMenuItem FindSubMenuItem(ThemedContextMenu menu, string parentText, string childText)
        {
            ToolStripMenuItem parent = FindTopMenuItem(menu, parentText);
            if (parent == null)
                return null;
            for (int i = 0; i < parent.DropDownItems.Count; i++)
            {
                var mi = parent.DropDownItems[i] as ToolStripMenuItem;
                if (mi != null && string.Equals(mi.Text, childText, StringComparison.Ordinal))
                    return mi;
            }
            return null;
        }
    }
}
