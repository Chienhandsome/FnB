using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Luật bộ lọc danh mục (spec docs/specs/bo-loc-danh-muc/nghiep-vu.md).</summary>
    public sealed class CatalogFilterService
    {
        private readonly string _databasePath;
        private readonly CatalogFilterRepository _repository;

        public CatalogFilterService(string databasePath)
        {
            _databasePath = databasePath;
            _repository = new CatalogFilterRepository(databasePath);
        }

        public CatalogFilterSetup Load(string tableName)
        {
            return Load(tableName, null);
        }

        /// <summary>
        /// Đọc định nghĩa cột và cấu hình FILTERCONFIG của bảng; chỉ nạp danh sách mục chọn cho các ô lọc
        /// đang bật mà màn hình chưa tự cấp control (boundColumnNames).
        /// </summary>
        public CatalogFilterSetup Load(string tableName, ICollection<string> boundColumnNames, string formName = null,
            IList<CatalogFilterColumn> builtIns = null, bool showBuiltInsWhenUnset = true)
        {
            CatalogFilterSetup setup = _repository.LoadSetup(tableName, formName);
            // Màn chưa ai thiết lập (XML trống) thì hiện đủ tiêu chí riêng của màn như trước,
            // trừ màn đặt showBuiltInsWhenUnset = false (ẩn hết, chỉ hiện khi thêm trong hộp thiết lập).
            if (builtIns != null)
            {
                setup.Columns.InsertRange(0, builtIns);
                if (showBuiltInsWhenUnset && string.IsNullOrWhiteSpace(setup.Xml))
                    setup.Items.AddRange(builtIns.Select(c => new CatalogFilterItem { ColId = c.ColId, Key = c.Key, DefaultValue = "" }));
            }
            var bound = boundColumnNames == null
                ? null
                : new HashSet<string>(boundColumnNames, StringComparer.OrdinalIgnoreCase);
            var activeRefTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (AutoReportFilterConfigItem cfg in AutoReportXmlParser.ParseFilterConfig(setup.Xml))
            {
                CatalogFilterColumn column = setup.Find(cfg.ColId);
                if (column == null)
                    continue;
                setup.Items.Add(new CatalogFilterItem { ColId = column.ColId, Key = column.Key, DefaultValue = cfg.DefaultValue });
                if (column.Kind == CatalogFilterKind.Choice && !string.IsNullOrEmpty(column.RefTable)
                    && (bound == null || column.IsChild || !bound.Contains(column.ColumnName)))
                {
                    activeRefTables.Add(column.RefTable);
                }
            }
            if (activeRefTables.Count > 0)
                _repository.LoadChoices(setup, activeRefTables);
            return setup;
        }

        public CatalogFilterData LoadData(CatalogFilterSetup setup)
        {
            return _repository.LoadData(setup);
        }

        /// <summary>Chỉ đọc giá trị cột lọc cho đúng các chứng từ đang nạp trên lưới (chia lô theo ID).</summary>
        public CatalogFilterData LoadDataByIds(CatalogFilterSetup setup, ICollection<string> ids)
        {
            return _repository.LoadDataByIds(setup, ids);
        }

        /// <summary>Lưu danh sách ô lọc; dòng cột chưa hỗ trợ trong cấu hình cũ được giữ nguyên.</summary>
        public void Save(CatalogFilterSetup setup, IList<CatalogFilterItem> items, UserSession session, string functionName)
        {
            // Đọc lại XML ngay trước khi ghi: máy khác có thể vừa đổi phần mình không hỗ trợ.
            CatalogFilterSetup current = _repository.LoadSetup(setup.TableName, setup.FormName);
            current.Columns.InsertRange(0, setup.Columns.Where(c => c.IsBuiltIn));
            string xml = CatalogFilterXml.Write(current.Xml, current.Columns.Select(c => c.ColId).ToList(), items);
            List<ActivityLogEntry> entries = AuditText.PrepareEntries(_databasePath, session, new ActivityLogRequest
            {
                FunctionName = functionName ?? "",
                Kind = ActivityKind.Khac,
                BillId = "",
                TableName = "",
                Note = "Thiết lập bộ lọc: " + (current.FormName ?? current.TableCaption)
            });
            _repository.Save(current, xml, entries);
        }

        // ------------------------------------------------------------------ Khớp điều kiện

        /// <summary>Id được chọn cùng mọi mục con của nó.</summary>
        public static HashSet<string> WithDescendants(IList<CatalogFilterChoice> choices, string id)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { id };
            bool added = true;
            while (added)
            {
                added = false;
                foreach (CatalogFilterChoice c in choices)
                    if (c.ParentId != null && set.Contains(c.ParentId) && set.Add(c.Id))
                        added = true;
            }
            return set;
        }

        /// <summary>Mọi ô VÀ với nhau; các ô định lượng phải cùng khớp trên một dòng định lượng.</summary>
        public static bool Matches(CatalogFilterData data, string recordId, IList<CatalogFilterCriterion> criteria)
        {
            Dictionary<string, object> row;
            data.Rows.TryGetValue(recordId ?? "", out row);
            List<CatalogFilterCriterion> child = criteria.Where(c => c.Column.IsChild).ToList();
            foreach (CatalogFilterCriterion c in criteria)
                if (!c.Column.IsChild && !MatchOne(row, c))
                    return false;
            if (child.Count == 0)
                return true;

            List<Dictionary<string, object>> lines;
            return data.ChildRows.TryGetValue(recordId ?? "", out lines)
                && lines.Any(line => child.All(c => MatchOne(line, c)));
        }

        private static bool MatchOne(Dictionary<string, object> row, CatalogFilterCriterion c)
        {
            object value = null;
            if (row != null)
                row.TryGetValue(c.Column.ColId, out value);

            switch (c.Column.Kind)
            {
                case CatalogFilterKind.Text:
                    return CatalogRepository.Fold(Convert.ToString(value)).Contains(c.Term ?? "");
                case CatalogFilterKind.Choice:
                    return value != null && c.Ids != null && c.Ids.Contains(Convert.ToString(value));
                case CatalogFilterKind.Flag:
                    return !c.Flag.HasValue || Truth(value) == c.Flag.Value;
                default:
                    if (!(value is DateTime))
                        return false;
                    DateTime day = ((DateTime)value).Date;
                    return (!c.From.HasValue || day >= c.From.Value.Date) && (!c.To.HasValue || day <= c.To.Value.Date);
            }
        }

        private static bool Truth(object value)
        {
            if (value is bool)
                return (bool)value;
            decimal d;
            return value != null && decimal.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture),
                NumberStyles.Any, CultureInfo.InvariantCulture, out d) && d != 0m;
        }
    }
}
