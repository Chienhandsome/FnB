using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Dựng danh sách cột hiển thị, nhóm cấp 1/2 (NHOM1/NHOM2), dòng tổng nhóm (TONGNHOM1/2)
    /// và dòng tổng cộng (TONGCONG) dùng chung cho cả lưới DataGridView lẫn mẫu in FastReport
    /// để đảm bảo số trên bản in = số trên lưới. Toàn bộ phép cộng dùng kiểu decimal.
    /// </summary>
    public static partial class AutoReportGroupingEngine
    {
        private static readonly CultureInfo ViCulture = new CultureInfo("vi-VN");

        private sealed class GroupBucket
        {
            public string Key;
            public readonly List<DataRow> Rows = new List<DataRow>();
        }

        public static List<AutoReportDisplayRow> BuildDisplayRows(
            DataTable table,
            AutoReportTemplateInfo template,
            bool hasGroupBy,
            out List<AutoReportTemplateColumn> visibleColumns,
            out Dictionary<string, decimal> grandTotals)
        {
            return BuildDisplayRows(table, template, null, hasGroupBy, null, out visibleColumns, out grandTotals);
        }

        public static List<AutoReportDisplayRow> BuildDisplayRows(
            DataTable table,
            AutoReportTemplateInfo template,
            AutoReportBuiltQuery builtQuery,
            bool hasGroupBy,
            HashSet<string> excludedColumns,
            out List<AutoReportTemplateColumn> visibleColumns,
            out Dictionary<string, decimal> grandTotals)
        {
            List<AutoReportTemplateColumn> boundCols = BindTemplateColumns(table, template, builtQuery);
            visibleColumns = ResolveVisibleColumns(table, boundCols, excludedColumns);
            grandTotals = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            var displayRows = new List<AutoReportDisplayRow>();

            if (table == null || table.Rows.Count == 0 || visibleColumns.Count == 0)
                return displayRows;

            AutoReportTemplateColumn group1Col;
            AutoReportTemplateColumn group2Col;
            ResolveGroupColumns(table, boundCols, excludedColumns, out group1Col, out group2Col);

            int labelColIdx = ResolveLabelColumnIndex(visibleColumns);

            if (group1Col == null)
            {
                for (int r = 0; r < table.Rows.Count; r++)
                    displayRows.Add(CreateDataRow(table, table.Rows[r], visibleColumns));
            }
            else
            {
                List<GroupBucket> level1 = GroupRows(table, table.Rows, group1Col, hasGroupBy);
                bool hasGroup1Totals = AnyColumnMatches(visibleColumns, c => c.HasGroup1Total);
                bool hasGroup2Totals = AnyColumnMatches(visibleColumns, c => c.HasGroup2Total);

                for (int i = 0; i < level1.Count; i++)
                {
                    GroupBucket g1 = level1[i];
                    string g1Caption = group1Col.DisplayCaption + ": " + g1.Key;
                    displayRows.Add(CreateHeaderRow(AutoReportRowKind.Group1Header, g1Caption, visibleColumns.Count));

                    if (group2Col != null)
                    {
                        List<GroupBucket> level2 = GroupRows(table, g1.Rows, group2Col, hasGroupBy);
                        for (int j = 0; j < level2.Count; j++)
                        {
                            GroupBucket g2 = level2[j];
                            string g2Caption = "  " + group2Col.DisplayCaption + ": " + g2.Key;
                            displayRows.Add(CreateHeaderRow(AutoReportRowKind.Group2Header, g2Caption, visibleColumns.Count));

                            for (int r = 0; r < g2.Rows.Count; r++)
                                displayRows.Add(CreateDataRow(table, g2.Rows[r], visibleColumns));

                            if (hasGroup2Totals)
                            {
                                displayRows.Add(CreateTotalRow(
                                    AutoReportRowKind.Group2Total,
                                    "Cộng nhóm: " + g2.Key,
                                    table,
                                    g2.Rows,
                                    visibleColumns,
                                    labelColIdx,
                                    c => c.HasGroup2Total,
                                    null));
                            }
                        }
                    }
                    else
                    {
                        for (int r = 0; r < g1.Rows.Count; r++)
                            displayRows.Add(CreateDataRow(table, g1.Rows[r], visibleColumns));
                    }

                    if (hasGroup1Totals)
                    {
                        displayRows.Add(CreateTotalRow(
                            AutoReportRowKind.Group1Total,
                            "Tổng nhóm: " + g1.Key,
                            table,
                            g1.Rows,
                            visibleColumns,
                            labelColIdx,
                            c => c.HasGroup1Total,
                            null));
                    }
                }
            }

            bool hasGrandTotals = AnyColumnMatches(visibleColumns, c => c.HasGrandTotal);
            if (hasGrandTotals)
            {
                var allRows = new List<DataRow>(table.Rows.Count);
                for (int r = 0; r < table.Rows.Count; r++)
                    allRows.Add(table.Rows[r]);

                displayRows.Add(CreateTotalRow(
                    AutoReportRowKind.GrandTotal,
                    "TỔNG CỘNG",
                    table,
                    allRows,
                    visibleColumns,
                    labelColIdx,
                    c => c.HasGrandTotal,
                    grandTotals));
            }

            return displayRows;
        }

        public static List<AutoReportTemplateColumn> ResolveVisibleColumns(
            DataTable table,
            AutoReportTemplateInfo template)
        {
            List<AutoReportTemplateColumn> bound = BindTemplateColumns(table, template, null);
            return ResolveVisibleColumns(table, bound, null);
        }

        private static List<AutoReportTemplateColumn> ResolveVisibleColumns(
            DataTable table,
            List<AutoReportTemplateColumn> boundColumns,
            HashSet<string> excludedColumns)
        {
            var result = new List<AutoReportTemplateColumn>();
            bool hadTemplateCols = boundColumns != null && boundColumns.Count > 0;
            if (hadTemplateCols)
            {
                for (int i = 0; i < boundColumns.Count; i++)
                {
                    AutoReportTemplateColumn c = boundColumns[i];
                    if (c == null || !c.IsVisible || string.IsNullOrWhiteSpace(c.DataField))
                        continue;
                    if (IsExcludedColumn(c, excludedColumns))
                        continue;
                    if (table != null && table.Columns.Count > 0 && !table.Columns.Contains(c.DataField))
                        continue;
                    result.Add(c);
                }

                result.Sort(delegate (AutoReportTemplateColumn a, AutoReportTemplateColumn b)
                {
                    int cmp = a.Index.CompareTo(b.Index);
                    return cmp != 0 ? cmp : a.OrderIndex.CompareTo(b.OrderIndex);
                });
            }

            if (result.Count == 0 && table != null && !hadTemplateCols)
            {
                for (int i = 0; i < table.Columns.Count; i++)
                {
                    DataColumn dc = table.Columns[i];
                    if (excludedColumns != null && excludedColumns.Contains(dc.ColumnName))
                        continue;
                    string ctrlType = dc.DataType == typeof(decimal)
                        ? "Number"
                        : (dc.DataType == typeof(DateTime) ? "Date" : "");
                    result.Add(new AutoReportTemplateColumn
                    {
                        DataField = dc.ColumnName,
                        OriginalDataField = dc.ColumnName,
                        Cot = dc.ColumnName,
                        Caption = dc.ColumnName,
                        HienThi = 30,
                        Index = i,
                        Width = 120,
                        ControlType = ctrlType,
                        OrderIndex = i
                    });
                }
            }

            return result;
        }

        public static string FormatCellValue(object value, AutoReportTemplateColumn col, bool hasGroupBy)
        {
            if (value == null || value is DBNull)
                return "";

            if (value is DateTime)
            {
                DateTime dt = (DateTime)value;
                string fmt = ResolveDateFormat(col, hasGroupBy);
                return dt.ToString(fmt, CultureInfo.InvariantCulture);
            }

            if (value is decimal)
                return ((decimal)value).ToString("#,##0.##", ViCulture);

            if (col != null && col.IsNumber)
            {
                decimal num;
                if (TryToDecimal(value, out num))
                    return num.ToString("#,##0.##", ViCulture);
            }

            return Convert.ToString(value, ViCulture) ?? "";
        }

        public static string ResolveDateFormat(AutoReportTemplateColumn col, bool hasGroupBy)
        {
            if (hasGroupBy)
                return "dd/MM/yyyy";
            return "dd/MM/yyyy HH:mm";
        }

        public static bool IsNumericColumn(AutoReportTemplateColumn col, DataTable table)
        {
            if (col == null)
                return false;
            if (col.IsNumber || col.HasGrandTotal || col.HasGroup1Total || col.HasGroup2Total)
                return true;
            if (table != null && table.Columns.Contains(col.DataField))
                return table.Columns[col.DataField].DataType == typeof(decimal);
            return false;
        }

        public static bool IsDateColumn(AutoReportTemplateColumn col, DataTable table)
        {
            if (col == null)
                return false;
            if (col.IsDate)
                return true;
            if (table != null && table.Columns.Contains(col.DataField))
                return table.Columns[col.DataField].DataType == typeof(DateTime);
            return false;
        }

        private static void ResolveGroupColumns(
            DataTable table,
            List<AutoReportTemplateColumn> boundColumns,
            HashSet<string> excludedColumns,
            out AutoReportTemplateColumn group1,
            out AutoReportTemplateColumn group2)
        {
            group1 = null;
            group2 = null;
            if (boundColumns == null || table == null)
                return;

            for (int i = 0; i < boundColumns.Count; i++)
            {
                AutoReportTemplateColumn c = boundColumns[i];
                if (c == null || string.IsNullOrWhiteSpace(c.DataField) || !table.Columns.Contains(c.DataField))
                    continue;
                if (IsExcludedColumn(c, excludedColumns))
                    continue;
                if (group1 == null && c.IsGroup1)
                    group1 = c;
                else if (group2 == null && c.IsGroup2)
                    group2 = c;
            }

            if (group1 == null && group2 != null)
            {
                group1 = group2;
                group2 = null;
            }
            if (group1 != null && group2 != null
                && string.Equals(group1.DataField, group2.DataField, StringComparison.OrdinalIgnoreCase))
            {
                group2 = null;
            }
        }

        private static List<GroupBucket> GroupRows(
            DataTable table,
            System.Collections.IEnumerable rows,
            AutoReportTemplateColumn groupCol,
            bool hasGroupBy)
        {
            var buckets = new List<GroupBucket>();
            var byKey = new Dictionary<string, GroupBucket>(StringComparer.OrdinalIgnoreCase);
            bool groupByDatePart = IsDateColumn(groupCol, table);

            foreach (DataRow row in rows)
            {
                object raw = table.Columns.Contains(groupCol.DataField) ? row[groupCol.DataField] : null;
                string key = FormatGroupKey(raw, groupCol, hasGroupBy, groupByDatePart);
                if (key.Length == 0)
                    key = "(Trống)";

                GroupBucket bucket;
                if (!byKey.TryGetValue(key, out bucket))
                {
                    bucket = new GroupBucket { Key = key };
                    byKey[key] = bucket;
                    buckets.Add(bucket);
                }
                bucket.Rows.Add(row);
            }
            return buckets;
        }

        private static AutoReportDisplayRow CreateDataRow(
            DataTable table,
            DataRow src,
            List<AutoReportTemplateColumn> visibleColumns)
        {
            var row = new AutoReportDisplayRow(visibleColumns.Count) { Kind = AutoReportRowKind.Data };
            for (int c = 0; c < visibleColumns.Count; c++)
            {
                string field = visibleColumns[c].DataField;
                if (!table.Columns.Contains(field))
                    continue;
                object v = src[field];
                row.Values[c] = v is DBNull ? null : v;
            }
            return row;
        }

        private static AutoReportDisplayRow CreateHeaderRow(AutoReportRowKind kind, string label, int colCount)
        {
            var row = new AutoReportDisplayRow(colCount)
            {
                Kind = kind,
                GroupLabel = label
            };
            if (colCount > 0)
                row.Values[0] = label;
            return row;
        }

        private static AutoReportDisplayRow CreateTotalRow(
            AutoReportRowKind kind,
            string label,
            DataTable table,
            List<DataRow> sourceRows,
            List<AutoReportTemplateColumn> visibleColumns,
            int labelColIdx,
            Predicate<AutoReportTemplateColumn> shouldSum,
            Dictionary<string, decimal> recordTotals)
        {
            var row = new AutoReportDisplayRow(visibleColumns.Count)
            {
                Kind = kind,
                GroupLabel = label
            };

            for (int c = 0; c < visibleColumns.Count; c++)
            {
                AutoReportTemplateColumn col = visibleColumns[c];
                if (!shouldSum(col))
                    continue;

                decimal sum = 0m;
                if (table.Columns.Contains(col.DataField))
                {
                    for (int r = 0; r < sourceRows.Count; r++)
                    {
                        decimal v;
                        if (TryToDecimal(sourceRows[r][col.DataField], out v))
                            sum += v;
                    }
                }
                row.Values[c] = sum;
                if (recordTotals != null)
                    recordTotals[col.DataField] = sum;
            }

            if (labelColIdx >= 0 && labelColIdx < visibleColumns.Count && !shouldSum(visibleColumns[labelColIdx]))
                row.Values[labelColIdx] = label;

            return row;
        }

        private static int ResolveLabelColumnIndex(List<AutoReportTemplateColumn> visibleColumns)
        {
            for (int i = 0; i < visibleColumns.Count; i++)
            {
                AutoReportTemplateColumn c = visibleColumns[i];
                if (!c.HasGrandTotal && !c.HasGroup1Total && !c.HasGroup2Total)
                    return i;
            }
            return 0;
        }

        private static bool AnyColumnMatches(
            List<AutoReportTemplateColumn> cols,
            Predicate<AutoReportTemplateColumn> predicate)
        {
            for (int i = 0; i < cols.Count; i++)
            {
                if (predicate(cols[i]))
                    return true;
            }
            return false;
        }

        private static bool TryToDecimal(object value, out decimal result)
        {
            result = 0m;
            if (value == null || value is DBNull)
                return false;
            if (value is decimal)
            {
                result = (decimal)value;
                return true;
            }
            try
            {
                result = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
            catch (InvalidCastException)
            {
                return false;
            }
        }
    }
}
