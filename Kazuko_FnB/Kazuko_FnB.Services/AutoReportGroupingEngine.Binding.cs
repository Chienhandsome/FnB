using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Phần mở rộng của <see cref="AutoReportGroupingEngine"/> cho đợt B6:
    /// - Ánh xạ cột CONFIG trùng DATAFIELD theo thứ tự xuất hiện với cột kết quả trong AutoReportBuiltQuery (mục 3).
    /// - Loại các cột tiền bị ẩn theo quyền "Xem giá nhập" (D4) khỏi lưới/in/nhóm.
    /// - Nhóm theo phần ngày (dd/MM/yyyy) khi cột nhóm NHOM1/NHOM2 là kiểu Ngày/TIMESTAMP (mục 4, D1).
    /// </summary>
    public static partial class AutoReportGroupingEngine
    {
        private static List<AutoReportTemplateColumn> BindTemplateColumns(
            DataTable table,
            AutoReportTemplateInfo template,
            AutoReportBuiltQuery builtQuery)
        {
            var bound = new List<AutoReportTemplateColumn>();
            if (template == null || template.Columns.Count == 0)
                return bound;

            bool hasQueryMapping = builtQuery != null
                && builtQuery.SelectedColumnNames != null
                && builtQuery.SelectedOriginalColumnNames != null
                && builtQuery.SelectedColumnNames.Count > 0
                && builtQuery.SelectedColumnNames.Count == builtQuery.SelectedOriginalColumnNames.Count;

            if (!hasQueryMapping)
            {
                for (int i = 0; i < template.Columns.Count; i++)
                {
                    AutoReportTemplateColumn c = template.Columns[i];
                    if (c != null)
                        bound.Add(c.CloneWithDataField(c.DataField));
                }
                return bound;
            }

            var actualsByOriginal = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < builtQuery.SelectedColumnNames.Count; i++)
            {
                string orig = (builtQuery.SelectedOriginalColumnNames[i] ?? "").Trim();
                string actual = (builtQuery.SelectedColumnNames[i] ?? "").Trim();
                if (orig.Length == 0 || actual.Length == 0)
                    continue;
                List<string> list;
                if (!actualsByOriginal.TryGetValue(orig, out list))
                {
                    list = new List<string>();
                    actualsByOriginal[orig] = list;
                }
                list.Add(actual);
            }

            var inXmlOrder = new List<AutoReportTemplateColumn>(template.Columns.Count);
            for (int i = 0; i < template.Columns.Count; i++)
            {
                if (template.Columns[i] != null)
                    inXmlOrder.Add(template.Columns[i]);
            }
            inXmlOrder.Sort(delegate (AutoReportTemplateColumn a, AutoReportTemplateColumn b)
            {
                return a.OrderIndex.CompareTo(b.OrderIndex);
            });

            var occurrenceByField = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < inXmlOrder.Count; i++)
            {
                AutoReportTemplateColumn src = inXmlOrder[i];
                string origField = (src.DataField ?? "").Trim();
                if (origField.Length == 0)
                    continue;

                int occ;
                occurrenceByField.TryGetValue(origField, out occ);
                occurrenceByField[origField] = occ + 1;

                List<string> actualList;
                if (actualsByOriginal.TryGetValue(origField, out actualList))
                {
                    if (occ < actualList.Count)
                        bound.Add(src.CloneWithDataField(actualList[occ]));
                }
                else
                {
                    bound.Add(src.CloneWithDataField(origField));
                }
            }

            return bound;
        }

        private static bool IsExcludedColumn(AutoReportTemplateColumn col, HashSet<string> excludedColumns)
        {
            if (col == null || excludedColumns == null || excludedColumns.Count == 0)
                return false;
            if (!string.IsNullOrWhiteSpace(col.DataField) && excludedColumns.Contains(col.DataField.Trim()))
                return true;
            if (!string.IsNullOrWhiteSpace(col.OriginalDataField) && excludedColumns.Contains(col.OriginalDataField.Trim()))
                return true;
            return false;
        }

        private static string FormatGroupKey(
            object value,
            AutoReportTemplateColumn groupCol,
            bool hasGroupBy,
            bool groupByDatePart)
        {
            if (value == null || value is DBNull)
                return "";

            if (groupByDatePart)
            {
                if (value is DateTime)
                    return ((DateTime)value).Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

                DateTime parsed;
                if (DateTime.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out parsed))
                    return parsed.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            }

            return FormatCellValue(value, groupCol, hasGroupBy);
        }
    }
}
