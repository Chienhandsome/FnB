using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Bộ dựng dùng chung cho chức năng "In danh sách" từ một <see cref="DataGridView"/> bất kỳ:
    /// thu thập cột đang hiện (bỏ cột ảnh/nút và cột bị chặn quyền), trích đúng dòng &amp; thứ tự đang hiện
    /// với FormattedValue (cột bool in "x"/rỗng), chia tỉ lệ bề rộng vừa khít ReportTitleBand
    /// và dựng bản in qua <see cref="ListPrintTemplateInjector"/> + <see cref="FastReportEngine.TryPrepare"/>.
    /// </summary>
    internal static class ListPrintBuilder
    {
        /// <summary>
        /// Lấy danh sách cột đang hiện (Visible = true) theo DisplayIndex, bỏ cột ảnh/nút và cột bị loại trừ theo quyền.
        /// </summary>
        public static List<ListPrintColumnSpec> CollectColumns(
            DataGridView grid,
            ICollection<string> excludedColumnNames = null)
        {
            var result = new List<ListPrintColumnSpec>();
            if (grid == null)
                return result;

            HashSet<string> excluded = null;
            if (excludedColumnNames != null && excludedColumnNames.Count > 0)
            {
                excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string name in excludedColumnNames)
                {
                    if (!string.IsNullOrWhiteSpace(name))
                        excluded.Add(name.Trim());
                }
            }

            var visibleCols = new List<DataGridViewColumn>();
            for (int i = 0; i < grid.Columns.Count; i++)
            {
                DataGridViewColumn col = grid.Columns[i];
                if (col == null || !col.Visible)
                    continue;
                if (col is DataGridViewImageColumn || col is DataGridViewButtonColumn)
                    continue;
                if (excluded != null && !string.IsNullOrEmpty(col.Name) && excluded.Contains(col.Name))
                    continue;
                visibleCols.Add(col);
            }

            visibleCols.Sort(delegate (DataGridViewColumn a, DataGridViewColumn b)
            {
                int d = a.DisplayIndex.CompareTo(b.DisplayIndex);
                return d != 0 ? d : a.Index.CompareTo(b.Index);
            });

            for (int i = 0; i < visibleCols.Count; i++)
            {
                DataGridViewColumn col = visibleCols[i];
                result.Add(new ListPrintColumnSpec
                {
                    GridColumnIndex = col.Index,
                    ColumnName = col.Name ?? "",
                    HeaderText = col.HeaderText ?? "",
                    GridWidth = Math.Max(1, col.Width),
                    IsBoolean = IsBooleanColumn(col),
                    HorzAlign = ResolveColumnAlignment(col),
                    Selected = true
                });
            }
            return result;
        }

        /// <summary>
        /// Đọc giá trị hiển thị của một ô trên lưới: cột bool in "x" hoặc rỗng; các cột khác lấy FormattedValue.
        /// </summary>
        public static string FormatGridCell(DataGridViewCell cell, DataGridViewColumn col, bool isBoolean)
        {
            if (cell == null)
                return "";

            object raw = cell.Value;
            if (isBoolean || raw is bool || raw is CheckState)
                return IsTrueBoolean(raw) ? ListPrintConstants.BooleanCheckedText : "";

            object formatted;
            try
            {
                formatted = cell.FormattedValue;
            }
            catch
            {
                formatted = raw;
            }

            if (formatted == null || formatted is DBNull)
                return "";
            var str = formatted as string;
            if (str != null)
                return str == "✓" ? ListPrintConstants.BooleanCheckedText : str; // C1: cột đúng/sai in "x"
            return Convert.ToString(formatted, CultureInfo.CurrentCulture) ?? "";
        }

        /// <summary>
        /// Dựng DataTable("Table0") chứa đúng các dòng đang hiện và đúng thứ tự hiện tại của lưới.
        /// Chỉ chứa các cột đã chọn (cột ẩn / bị chặn quyền không bao giờ vào bảng dữ liệu).
        /// </summary>
        public static DataTable BuildDataTable(
            DataGridView grid,
            IList<ListPrintColumnSpec> selectedColumns,
            bool includeRowNumber)
        {
            var dt = new DataTable("Table0");
            int colCount = (includeRowNumber ? 1 : 0) + (selectedColumns == null ? 0 : selectedColumns.Count);
            for (int i = 0; i < colCount; i++)
                dt.Columns.Add("C" + i.ToString(CultureInfo.InvariantCulture), typeof(string));

            if (grid == null || selectedColumns == null || selectedColumns.Count == 0)
                return dt;

            int rowNumber = 0;
            for (int r = 0; r < grid.Rows.Count; r++)
            {
                DataGridViewRow row = grid.Rows[r];
                if (row == null || row.IsNewRow || !row.Visible)
                    continue;

                rowNumber++;
                DataRow dr = dt.NewRow();
                int targetCol = 0;
                if (includeRowNumber)
                    dr[targetCol++] = rowNumber.ToString(CultureInfo.InvariantCulture);

                for (int c = 0; c < selectedColumns.Count; c++)
                {
                    ListPrintColumnSpec spec = selectedColumns[c];
                    string text = "";
                    if (spec != null
                        && spec.GridColumnIndex >= 0
                        && spec.GridColumnIndex < grid.Columns.Count
                        && spec.GridColumnIndex < row.Cells.Count)
                    {
                        DataGridViewColumn gridCol = grid.Columns[spec.GridColumnIndex];
                        text = FormatGridCell(row.Cells[spec.GridColumnIndex], gridCol, spec.IsBoolean);
                    }
                    dr[targetCol++] = text;
                }
                dt.Rows.Add(dr);
            }
            return dt;
        }

        /// <summary>
        /// Chia bề rộng cột theo tỉ lệ bề rộng trên lưới sao cho tổng bằng đúng <paramref name="targetTotalWidth"/>.
        /// </summary>
        public static float[] ComputeProportionalWidths(float[] rawWidths, float targetTotalWidth)
        {
            if (rawWidths == null || rawWidths.Length == 0)
                return new float[0];

            var widths = new float[rawWidths.Length];
            if (targetTotalWidth <= 0f)
                return widths;

            double rawSum = 0d;
            for (int i = 0; i < rawWidths.Length; i++)
                rawSum += rawWidths[i] > 0f ? rawWidths[i] : 1d;

            double minCol = Math.Min(1d, (double)targetTotalWidth / rawWidths.Length);
            double used = 0d;
            for (int i = 0; i < rawWidths.Length; i++)
            {
                if (i == rawWidths.Length - 1)
                {
                    double rem = Math.Round(targetTotalWidth - used, 2);
                    widths[i] = (float)Math.Max(minCol, rem);
                }
                else
                {
                    double raw = rawWidths[i] > 0f ? rawWidths[i] : 1d;
                    double w = Math.Round(targetTotalWidth * (raw / rawSum), 2);
                    if (w < minCol)
                        w = minCol;
                    widths[i] = (float)w;
                    used += w;
                }
            }
            return widths;
        }

        /// <summary>Chia bề rộng ưu tiên đủ chỗ cho cột số (hàm thuần chuyển tiếp sang <see cref="ListPrintWidthLayout"/>).</summary>
        public static float[] ComputeNumericSafeWidths(
            float[] rawWidths,
            bool[] isNumeric,
            float[] minNumericWidths,
            float textFloor,
            float targetTotalWidth,
            out bool overflow)
        {
            return ListPrintWidthLayout.ComputeNumericSafeWidths(
                rawWidths, isNumeric, minNumericWidths, textFloor, targetTotalWidth, out overflow);
        }

        /// <summary>Kiểm tra tổ hợp cột và khổ giấy hiện chọn có bị quá nhiều cột số (vượt bề rộng ngay cả ở 6pt) hay không.</summary>
        public static bool CheckNumericOverflow(DataGridView grid, ListPrintConfig config, float tableWidth)
        {
            return CheckNumericOverflow(grid, config, tableWidth, null);
        }

        /// <summary>Như trên, đo chữ theo kiểu STYLE của mẫu đang chọn (null = mặc định Tahoma 9 của app gốc).</summary>
        public static bool CheckNumericOverflow(DataGridView grid, ListPrintConfig config, float tableWidth, ListPrintStyle style)
        {
            if (grid == null || config == null || config.SelectedColumns == null || config.SelectedColumns.Count == 0)
                return false;
            DataTable table0 = BuildDataTable(grid, config.SelectedColumns, config.IncludeRowNumber);
            return ListPrintWidthLayout.ComputeLayout(config, table0, tableWidth, style).HasOverflow;
        }

        /// <summary>
        /// Dựng mẫu FastReport trong bộ nhớ từ mẫu gốc STEMPLATE và dữ liệu lưới rồi chạy FastReportEngine.TryPrepare.
        /// </summary>
        public static bool TryBuildAndPrepare(
            DataGridView grid,
            ListPrintConfig config,
            PrintTemplateRecord baseTemplate,
            CompanyPrintInfo companyInfo,
            out Report preparedReport,
            out PrintJobData printJob,
            out string errorMessage)
        {
            bool hasOverflow;
            return TryBuildAndPrepare(
                grid, config, baseTemplate, companyInfo,
                out preparedReport, out printJob, out hasOverflow, out errorMessage);
        }

        public static bool TryBuildAndPrepare(
            DataGridView grid,
            ListPrintConfig config,
            PrintTemplateRecord baseTemplate,
            CompanyPrintInfo companyInfo,
            out Report preparedReport,
            out PrintJobData printJob,
            out bool hasNumericOverflow,
            out string errorMessage)
        {
            preparedReport = null;
            printJob = null;
            hasNumericOverflow = false;
            errorMessage = null;

            if (grid == null)
            {
                errorMessage = "Không có lưới dữ liệu để in danh sách.";
                return false;
            }
            if (config == null || config.SelectedColumns == null || config.SelectedColumns.Count == 0)
            {
                errorMessage = ListPrintConstants.NoColumnSelectedMessage;
                return false;
            }
            string tplName = baseTemplate != null && !string.IsNullOrWhiteSpace(baseTemplate.Name)
                ? baseTemplate.Name.Trim()
                : (config.TemplateName ?? "(không tên)");
            if (baseTemplate == null
                || ((baseTemplate.TemplateBytes == null || baseTemplate.TemplateBytes.Length == 0)
                    && string.IsNullOrWhiteSpace(baseTemplate.TemplateXml)))
            {
                errorMessage = "Không tìm thấy nội dung mẫu in '" + tplName + "' trong cơ sở dữ liệu.";
                return false;
            }

            DataTable table0 = BuildDataTable(grid, config.SelectedColumns, config.IncludeRowNumber);

            bool usedParamPlaceholders;
            float tableWidth;
            PrintTemplateRecord injectedTemplate = ListPrintTemplateInjector.InjectTableIntoTemplate(
                baseTemplate, config, table0, out usedParamPlaceholders, out tableWidth, out hasNumericOverflow, out errorMessage);
            if (injectedTemplate == null)
                return false;

            var ds = new DataSet("Data");
            ds.Tables.Add(table0);

            CompanyPrintInfo company = companyInfo ?? new CompanyPrintInfo();
            var job = new PrintJobData
            {
                DataSet = ds,
                DefaultFileName = BuildDefaultFileName(config.Title),
                PreviewTitle = ListPrintConstants.PreviewTitle,
                ConfigVisibilityById = baseTemplate.ConfigVisibilityById,
                RaiseStartReportWithData = false
            };

            job.Parameters[PrintConstants.ConfigCompanyName] = company.CompanyName ?? "";
            job.Parameters[PrintConstants.ConfigCompanyAddress] = company.CompanyAddress ?? "";
            job.Parameters[PrintConstants.ConfigCompanyPhone] = company.CompanyPhone ?? "";
            job.Parameters[PrintConstants.ConfigCompanyEmail] = company.CompanyEmail ?? "";
            job.Parameters[PrintConstants.ConfigCompanyFax] = company.CompanyFax ?? "";
            if (usedParamPlaceholders)
            {
                job.Parameters[ListPrintConstants.TitleParamName] = config.Title ?? "";
                job.Parameters[ListPrintConstants.NoteParamName] = config.Note ?? "";
            }

            Report prepared;
            string prepErr;
            if (!FastReportEngine.TryPrepare(injectedTemplate, job, out prepared, out prepErr))
            {
                job.Dispose();
                errorMessage = prepErr;
                return false;
            }

            preparedReport = prepared;
            printJob = job;
            return true;
        }

        private static bool IsBooleanColumn(DataGridViewColumn col)
        {
            if (col == null)
                return false;
            if (col is DataGridViewCheckBoxColumn)
                return true;
            Type t = col.ValueType;
            return t == typeof(bool) || t == typeof(bool?);
        }

        private static bool IsTrueBoolean(object raw)
        {
            if (raw == null || raw is DBNull)
                return false;
            if (raw is bool)
                return (bool)raw;
            if (raw is CheckState)
                return ((CheckState)raw) == CheckState.Checked;
            return false;
        }

        private static string ResolveColumnAlignment(DataGridViewColumn col)
        {
            if (col == null)
                return "Left";

            DataGridViewContentAlignment align = DataGridViewContentAlignment.NotSet;
            if (col.DefaultCellStyle != null && col.DefaultCellStyle.Alignment != DataGridViewContentAlignment.NotSet)
                align = col.DefaultCellStyle.Alignment;
            else if (col.DataGridView != null && col.InheritedStyle != null)
                align = col.InheritedStyle.Alignment;

            if (align == DataGridViewContentAlignment.TopRight
                || align == DataGridViewContentAlignment.MiddleRight
                || align == DataGridViewContentAlignment.BottomRight)
            {
                return "Right";
            }
            if (align == DataGridViewContentAlignment.TopCenter
                || align == DataGridViewContentAlignment.MiddleCenter
                || align == DataGridViewContentAlignment.BottomCenter)
            {
                return "Center";
            }
            if (align == DataGridViewContentAlignment.TopLeft
                || align == DataGridViewContentAlignment.MiddleLeft
                || align == DataGridViewContentAlignment.BottomLeft)
            {
                return "Left";
            }

            if (IsBooleanColumn(col))
                return "Center";
            if (IsNumericType(col.ValueType))
                return "Right";
            return "Left";
        }

        private static bool IsNumericType(Type type)
        {
            if (type == null)
                return false;
            Type t = Nullable.GetUnderlyingType(type) ?? type;
            return t == typeof(decimal) || t == typeof(int) || t == typeof(long)
                || t == typeof(short) || t == typeof(byte) || t == typeof(sbyte)
                || t == typeof(uint) || t == typeof(ulong) || t == typeof(ushort)
                || t == typeof(double) || t == typeof(float);
        }

        private static string BuildDefaultFileName(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                return "InDanhSach";
            string s = title.Trim();
            foreach (char invalid in Path.GetInvalidFileNameChars())
                s = s.Replace(invalid, '_');
            return s.Length > 60 ? s.Substring(0, 60) : s;
        }
    }
}
