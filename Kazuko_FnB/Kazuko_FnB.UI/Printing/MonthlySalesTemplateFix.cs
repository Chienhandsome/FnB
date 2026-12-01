using System;
using FastReport;
using FastReport.Data;
using FastReport.Table;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Sửa lỗi Total và biểu thức tổng trong bộ nhớ (sau khi nạp mẫu, trước Prepare; không ghi DB)
    /// cho hai mẫu báo cáo tháng gốc THANG-GT (414aa9d0...) và THANG-SL (551bdd16...) theo Quy tắc 5
    /// (docs/specs/bao-cao/b3-ban-hang-bieu-do.md):
    /// - Total T18/T19/T24 (và tổng nhóm TN18/TN19/TN24 nếu trùng chuỗi lỗi) cộng nhầm D19/D20/D25 -> sửa về D18/D19/D24.
    /// - Biểu thức ô chữ lặp +[T19]+[T19]+ -> +[T19]+ và +[TN19]+[TN19]+ -> +[TN19]+.
    /// Mẫu không chứa đúng các chuỗi lỗi trên thì không thay đổi gì.
    /// </summary>
    internal static class MonthlySalesTemplateFix
    {
        private const string DupTotalT19 = "+[T19]+[T19]+";
        private const string FixedTotalT19 = "+[T19]+";
        private const string DupGroupTotalT19 = "+[TN19]+[TN19]+";
        private const string FixedGroupTotalT19 = "+[TN19]+";

        public static bool IsTargetTemplate(PrintTemplateRecord template)
        {
            if (template == null)
                return false;

            string tplId = (template.Id ?? "").Trim();
            if (tplId.StartsWith(SqlReportB3Definitions.MonthlySalesValueTemplatePrefix, StringComparison.OrdinalIgnoreCase)
                || tplId.StartsWith(SqlReportB3Definitions.MonthlySalesQuantityTemplatePrefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string reportId = (template.FormId ?? "").Trim();
            if (reportId.StartsWith(SqlReportB3Definitions.MonthlySalesValuePrefix, StringComparison.OrdinalIgnoreCase)
                || reportId.StartsWith(SqlReportB3Definitions.MonthlySalesQuantityPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        public static bool ApplyIfTarget(Report report, PrintTemplateRecord template)
        {
            if (report == null || !IsTargetTemplate(template))
                return false;
            return Apply(report);
        }

        public static bool Apply(Report report)
        {
            if (report == null)
                return false;

            bool modified = false;

            if (report.Dictionary != null && report.Dictionary.Totals != null)
            {
                modified |= FixTotalExpression(report, "T18", "[Table0.D19]", "[Table0.D18]");
                modified |= FixTotalExpression(report, "T19", "[Table0.D20]", "[Table0.D19]");
                modified |= FixTotalExpression(report, "T24", "[Table0.D25]", "[Table0.D24]");
                modified |= FixTotalExpression(report, "TN18", "[Table0.D19]", "[Table0.D18]");
                modified |= FixTotalExpression(report, "TN19", "[Table0.D20]", "[Table0.D19]");
                modified |= FixTotalExpression(report, "TN24", "[Table0.D25]", "[Table0.D24]");
            }

            foreach (Base obj in report.AllObjects)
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
                                modified |= FixDuplicateTotalInText(cell);
                        }
                    }
                    continue;
                }

                var textObj = obj as TextObject;
                if (textObj != null)
                    modified |= FixDuplicateTotalInText(textObj);
            }

            return modified;
        }

        private static bool FixTotalExpression(
            Report report,
            string totalName,
            string buggyExpression,
            string fixedExpression)
        {
            Total total = report.Dictionary.Totals.FindByName(totalName);
            if (total == null)
                return false;
            string current = (total.Expression ?? "").Trim();
            if (!string.Equals(current, buggyExpression, StringComparison.OrdinalIgnoreCase))
                return false;
            total.Expression = fixedExpression;
            return true;
        }

        private static bool FixDuplicateTotalInText(TextObject textObj)
        {
            string text = textObj.Text;
            if (string.IsNullOrEmpty(text))
                return false;

            string updated = text;
            if (updated.IndexOf(DupTotalT19, StringComparison.Ordinal) >= 0)
                updated = updated.Replace(DupTotalT19, FixedTotalT19);
            if (updated.IndexOf(DupGroupTotalT19, StringComparison.Ordinal) >= 0)
                updated = updated.Replace(DupGroupTotalT19, FixedGroupTotalT19);

            if (string.Equals(updated, text, StringComparison.Ordinal))
                return false;

            textObj.Text = updated;
            return true;
        }
    }
}
