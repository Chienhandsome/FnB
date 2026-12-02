using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Ngữ cảnh đã nạp của một màn báo cáo tự sinh (cấu hình SREPORT/SREPORTTEMPLATE, schema và danh sách ô lọc).</summary>
    public sealed class AutoReportContext
    {
        public AutoReportContext()
        {
            Filters = new List<AutoReportFilterField>();
        }

        public AutoReportDefinition Definition { get; set; }
        public AutoReportSchemaCatalog Schema { get; set; }
        public DateTime ServerDate { get; set; }
        public List<AutoReportFilterField> Filters { get; private set; }
    }

    /// <summary>
    /// Dịch vụ điều phối máy báo cáo tự sinh: kiểm quyền SREPORTROLE, nạp cấu hình + schema,
    /// nạp danh mục cho ô lọc, dựng và thực thi SQL qua AutoReportRepository, nhóm/tính tổng theo CONFIG mẫu.
    /// Không chứa SQL trực tiếp; toàn bộ phép tính tiền/số lượng dùng decimal.
    /// </summary>
    public sealed class AutoReportService
    {
        private readonly AutoReportRepository _repository;

        public AutoReportService(string databasePath)
        {
            _repository = new AutoReportRepository(databasePath);
        }

        /// <summary>Kiểm quyền xem báo cáo theo SREPORTROLE (như đợt B0): quản trị luôn xem được.</summary>
        public static bool CanViewReport(UserSession session, string reportId)
        {
            if (session == null)
                return false;
            if (session.IsAdmin)
                return true;
            if (session.Permissions == null)
                return false;
            return session.Permissions.AllowsReport(reportId);
        }

        public DateTime GetServerDate()
        {
            return _repository.GetServerDate();
        }

        public string FindReportIdByPrefix(string prefix)
        {
            return _repository.FindReportIdByPrefix(prefix);
        }

        public AutoReportContext LoadContext(string reportId)
        {
            AutoReportDefinition def = _repository.LoadDefinition(reportId);
            AutoReportSchemaCatalog schema = _repository.LoadSchemaCatalog();
            DateTime serverDate = _repository.GetServerDate();

            var ctx = new AutoReportContext
            {
                Definition = def,
                Schema = schema,
                ServerDate = serverDate
            };

            if (def != null && schema != null)
                ctx.Filters.AddRange(AutoReportSqlBuilder.ResolveFilters(def, schema));

            return ctx;
        }

        public List<SqlReportLookupItem> LoadFilterItems(AutoReportFilterField filter)
        {
            return _repository.LoadFilterLookupItems(filter);
        }

        /// <summary>Thực thi báo cáo tự sinh theo mẫu đang chọn và giá trị lọc.</summary>
        public AutoReportResult Execute(
            AutoReportContext context,
            AutoReportTemplateInfo selectedTemplate,
            IDictionary<string, AutoReportFilterValue> filterValues,
            string reportTitle,
            UserSession session)
        {
            if (context == null || context.Definition == null)
            {
                return new AutoReportResult
                {
                    ReportTitle = (reportTitle ?? "").Trim(),
                    Table = new DataTable("Table0"),
                    ErrorMessage = "Không tìm thấy cấu hình báo cáo trong SREPORT."
                };
            }

            string effectiveTitle = !string.IsNullOrWhiteSpace(reportTitle)
                ? reportTitle.Trim()
                : context.Definition.ReportName;

            if (session != null && !CanViewReport(session, context.Definition.ReportId))
            {
                return new AutoReportResult
                {
                    ReportId = context.Definition.ReportId,
                    ReportTitle = effectiveTitle,
                    Table = new DataTable("Table0"),
                    AccessDenied = true,
                    ErrorMessage = "Bạn không có quyền xem báo cáo này."
                };
            }

            AutoReportTemplateInfo activeTemplate = selectedTemplate ?? context.Definition.DefaultTemplate;
            AutoReportBuiltQuery built = AutoReportSqlBuilder.Build(
                context.Definition,
                activeTemplate,
                context.Schema,
                filterValues);

            DataTable rawTable = _repository.ExecuteQuery(built);

            HashSet<string> excludedCols = null;
            if (AutoReportCostPolicy.ShouldHideMoneyColumns(context.Definition.ReportId, session))
                excludedCols = AutoReportCostPolicy.ApplyCostRestriction(rawTable, built);

            List<AutoReportTemplateColumn> visibleCols;
            Dictionary<string, decimal> grandTotals;
            List<AutoReportDisplayRow> displayRows = AutoReportGroupingEngine.BuildDisplayRows(
                rawTable,
                activeTemplate,
                built,
                built.HasGroupBy,
                excludedCols,
                out visibleCols,
                out grandTotals);

            var result = new AutoReportResult
            {
                ReportId = context.Definition.ReportId,
                ReportTitle = effectiveTitle,
                Template = activeTemplate,
                Table = rawTable,
                HasGroupBy = built.HasGroupBy,
                BuiltQuery = built,
                FilterSummaryText = BuildFilterSummary(built.ResolvedFilters, filterValues)
            };
            result.VisibleColumns.AddRange(visibleCols);
            result.DisplayRows.AddRange(displayRows);
            foreach (KeyValuePair<string, decimal> kv in grandTotals)
                result.GrandTotals[kv.Key] = kv.Value;
            if (excludedCols != null)
            {
                foreach (string colName in excludedCols)
                    result.HiddenMoneyColumns.Add(colName);
            }

            return result;
        }

        /// <summary>Dựng dòng tóm tắt kỳ lọc/bộ lọc đang áp dụng để hiển thị trên bản in tự sinh.</summary>
        public static string BuildFilterSummary(
            IList<AutoReportFilterField> filters,
            IDictionary<string, AutoReportFilterValue> values)
        {
            if (filters == null || filters.Count == 0 || values == null)
                return "";

            var parts = new List<string>();
            for (int i = 0; i < filters.Count; i++)
            {
                AutoReportFilterField f = filters[i];
                if (f == null || !f.IsResolved)
                    continue;
                AutoReportFilterValue v;
                if (!values.TryGetValue(f.ColId, out v) || v == null)
                    continue;

                if (f.Kind == AutoReportFilterKind.DateRange)
                {
                    string fromTxt = v.DateFrom.HasValue ? v.DateFrom.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "...";
                    string toTxt = v.DateTo.HasValue ? v.DateTo.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "...";
                    if (v.DateFrom.HasValue || v.DateTo.HasValue)
                        parts.Add("Từ ngày " + fromTxt + " đến ngày " + toTxt);
                }
                else if (!string.IsNullOrWhiteSpace(v.SelectedValue))
                {
                    string disp = !string.IsNullOrWhiteSpace(v.DisplayText) ? v.DisplayText.Trim() : v.SelectedValue.Trim();
                    parts.Add(f.Label + ": " + disp);
                }
            }
            return string.Join(" | ", parts.ToArray());
        }
    }
}
