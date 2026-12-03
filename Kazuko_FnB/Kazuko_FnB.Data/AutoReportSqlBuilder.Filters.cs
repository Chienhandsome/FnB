using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Phần phân giải FILTERCONFIG, điều kiện CONDITION, quy tắc D1 (CAST AS DATE) và tiện ích tên cột/sắp xếp
    /// của <see cref="AutoReportSqlBuilder"/>.
    /// </summary>
    public static partial class AutoReportSqlBuilder
    {
        private static readonly string[] KeywordOperators =
        {
            "IS", "IN", "LIKE", "STARTING", "CONTAINING", "NOT", "BETWEEN"
        };

        private static readonly string[] SymbolOperators =
        {
            "<>", "!=", "<=", ">=", "=", "<", ">"
        };

        private static void AppendFilterClauses(
            AutoReportDefinition definition,
            AutoReportSchemaCatalog schema,
            BuilderState state,
            IDictionary<string, AutoReportFilterValue> filterValues,
            List<string> whereClauses,
            AutoReportBuiltQuery result)
        {
            int dateIdx = 0;
            int paramIdx = 1;

            for (int i = 0; i < definition.FilterConfigs.Count; i++)
            {
                AutoReportFilterConfigItem cfg = definition.FilterConfigs[i];
                AutoReportColumnMeta col = schema.GetColumn(cfg.ColId);

                var ff = new AutoReportFilterField
                {
                    ColId = cfg.ColId,
                    Label = FilterLabel(cfg, col),
                    DefaultValue = cfg.DefaultValue ?? ""
                };

                if (col == null)
                {
                    ff.Kind = AutoReportFilterKind.Unsupported;
                    ff.IsResolved = false;
                    result.ResolvedFilters.Add(ff);
                    result.UnresolvedFilterNotes.Add("Không tìm thấy SCOLUMN cho bộ lọc " + ff.Label + " (" + cfg.ColId + ").");
                    continue;
                }

                ff.TableName = schema.GetTableName(col.TableDescId);
                ff.ColumnName = (col.Name ?? "").Trim().ToUpperInvariant();
                ff.RefTableName = schema.GetTableName(col.RefTableId);
                ff.Kind = DetermineFilterKind(col, ff.TableName, ff.RefTableName, cfg.DefaultValue);

                string alias;
                if (ff.TableName.Length > 0 && state.FirstAliasByTableName.TryGetValue(ff.TableName, out alias))
                {
                    ff.TableAlias = alias;
                    ff.IsResolved = true;
                }
                else
                {
                    ff.IsResolved = false;
                    result.UnresolvedFilterNotes.Add("Không tìm thấy bảng " + ff.TableName + " trong câu SQL cho bộ lọc " + ff.Label + ".");
                }

                result.ResolvedFilters.Add(ff);

                if (!ff.IsResolved || filterValues == null)
                    continue;

                AutoReportFilterValue fv;
                if (!filterValues.TryGetValue(ff.ColId, out fv) || fv == null)
                    continue;

                if (ff.Kind == AutoReportFilterKind.DateRange)
                {
                    int idx = dateIdx++;
                    if (fv.DateFrom.HasValue)
                    {
                        string pName = "@F" + idx.ToString(CultureInfo.InvariantCulture);
                        whereClauses.Add(ff.TableAlias + "." + ff.ColumnName + " >= " + pName);
                        result.Parameters.Add(new AutoReportSqlParam
                        {
                            Name = pName,
                            Value = fv.DateFrom.Value.Date,
                            ParamType = AutoReportParamType.Timestamp
                        });
                    }
                    if (fv.DateTo.HasValue)
                    {
                        DateTime toDay = fv.DateTo.Value.Date;
                        DateTime endOfDay = new DateTime(toDay.Year, toDay.Month, toDay.Day, 23, 59, 59);
                        string pName = "@T" + idx.ToString(CultureInfo.InvariantCulture);
                        whereClauses.Add(ff.TableAlias + "." + ff.ColumnName + " <= " + pName);
                        result.Parameters.Add(new AutoReportSqlParam
                        {
                            Name = pName,
                            Value = endOfDay,
                            ParamType = AutoReportParamType.Timestamp
                        });
                    }
                }
                else if (ff.Kind == AutoReportFilterKind.ForeignKey
                    || ff.Kind == AutoReportFilterKind.TextChoice
                    || ff.Kind == AutoReportFilterKind.TextInput)
                {
                    string selected = (fv.SelectedValue ?? "").Trim();
                    if (selected.Length > 0)
                    {
                        string pName = "@P" + (paramIdx++).ToString(CultureInfo.InvariantCulture);
                        whereClauses.Add(ff.TableAlias + "." + ff.ColumnName + " = " + pName);
                        result.Parameters.Add(new AutoReportSqlParam
                        {
                            Name = pName,
                            Value = selected,
                            ParamType = AutoReportParamType.VarChar
                        });
                    }
                }
            }
        }

        /// <summary>Nhãn ô lọc như app gốc: SCOLUMN.CAPTION; FILTERCONFIG.NAME chỉ là ghi chú dự phòng.</summary>
        private static string FilterLabel(AutoReportFilterConfigItem cfg, AutoReportColumnMeta col)
        {
            if (col != null && !string.IsNullOrWhiteSpace(col.Caption))
                return col.Caption.Trim();
            if (!string.IsNullOrWhiteSpace(cfg.Name))
                return cfg.Name.Trim();
            return col != null ? col.Name : cfg.ColId;
        }

        private static AutoReportFilterKind DetermineFilterKind(
            AutoReportColumnMeta col,
            string tableName,
            string refTableName,
            string defaultValue)
        {
            if (!string.IsNullOrEmpty(refTableName))
                return AutoReportFilterKind.ForeignKey;

            string colName = (col.Name ?? "").Trim().ToUpperInvariant();
            string fmt = (col.Format ?? "").Trim();
            string defVal = (defaultValue ?? "").Trim();
            if (colName == "NGAY"
                || colName.EndsWith("NGAY", StringComparison.Ordinal)
                || colName.StartsWith("NGAY", StringComparison.Ordinal)
                || fmt.IndexOf("dd", StringComparison.OrdinalIgnoreCase) >= 0
                || defVal.IndexOf("ngày", StringComparison.OrdinalIgnoreCase) >= 0
                || defVal.IndexOf("Hôm nay", StringComparison.OrdinalIgnoreCase) >= 0
                || defVal.IndexOf("Tuần này", StringComparison.OrdinalIgnoreCase) >= 0
                || defVal.IndexOf("Tháng này", StringComparison.OrdinalIgnoreCase) >= 0
                || defVal.IndexOf("Năm nay", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return AutoReportFilterKind.DateRange;
            }

            if (string.Equals(tableName, "TDONHANG", StringComparison.OrdinalIgnoreCase)
                && string.Equals(colName, "NAME", StringComparison.OrdinalIgnoreCase))
            {
                return AutoReportFilterKind.TextInput;
            }

            return AutoReportFilterKind.TextChoice;
        }

        private static string BuildConditionClause(ResolvedField f)
        {
            string cond = (f.Source.Condition ?? "").Trim();
            if (cond.Length == 0)
                return "";

            if (cond.StartsWith("(", StringComparison.Ordinal))
                return cond;

            bool needsSpace;
            if (StartsWithSqlOperator(cond, out needsSpace))
            {
                string lhs = ResolveConditionLhs(f);
                if (string.IsNullOrEmpty(lhs))
                    return "";
                string expr = lhs + (needsSpace ? " " : "") + cond;
                if (cond.IndexOf(" OR ", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "(" + expr + ")";
                return expr;
            }

            if (cond.IndexOf(" OR ", StringComparison.OrdinalIgnoreCase) >= 0)
                return "(" + cond + ")";

            return cond;
        }

        private static bool StartsWithSqlOperator(string cond, out bool needsSpace)
        {
            needsSpace = false;
            for (int i = 0; i < SymbolOperators.Length; i++)
            {
                if (cond.StartsWith(SymbolOperators[i], StringComparison.Ordinal))
                    return true;
            }

            for (int i = 0; i < KeywordOperators.Length; i++)
            {
                string kw = KeywordOperators[i];
                if (cond.StartsWith(kw, StringComparison.OrdinalIgnoreCase)
                    && (cond.Length == kw.Length || char.IsWhiteSpace(cond[kw.Length]) || cond[kw.Length] == '('))
                {
                    needsSpace = true;
                    return true;
                }
            }
            return false;
        }

        private static HashSet<string> CollectTemplateDateFields(AutoReportTemplateInfo template)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (template == null)
                return set;
            for (int i = 0; i < template.Columns.Count; i++)
            {
                if (template.Columns[i].IsDate && !string.IsNullOrWhiteSpace(template.Columns[i].DataField))
                    set.Add(template.Columns[i].DataField.Trim());
            }
            return set;
        }

        private static bool IsDateColumnForD1(ResolvedField f, HashSet<string> templateDateFields)
        {
            if (string.Equals(f.ColumnName, "NGAY", StringComparison.OrdinalIgnoreCase)
                && (string.Equals(f.TableName, "TDONHANG", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(f.TableName, "TTHUCHI", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(f.TableName, "TDATHANG", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
            return templateDateFields.Contains(f.ResultAlias);
        }

        private static string WrapCastAsDate(string expr)
        {
            string trimmed = (expr ?? "").Trim();
            if (trimmed.StartsWith("CAST(", StringComparison.OrdinalIgnoreCase)
                && trimmed.IndexOf("AS DATE", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return trimmed;
            }
            return "CAST(" + trimmed + " AS DATE)";
        }

        private static string ResolveFieldTableName(AutoReportMasterField f, AutoReportSchemaCatalog schema)
        {
            AutoReportColumnMeta col = schema.GetColumn(f.ColId);
            if (col != null)
            {
                string tbl = schema.GetTableName(col.TableDescId);
                if (tbl.Length > 0)
                    return tbl;
            }
            return schema.GetTableName(f.TableId);
        }

        private static string ParseAggregateFunction(string totalRaw)
        {
            string s = (totalRaw ?? "").Trim().ToUpperInvariant();
            if (s == "SUM" || s == "COUNT" || s == "MIN" || s == "MAX" || s == "AVG")
                return s;
            return "";
        }

        private static string ParseSortDirection(string sortRaw)
        {
            string s = (sortRaw ?? "").Trim().ToUpperInvariant();
            if (s == "ASC" || s == "ASCENDING")
                return "ASC";
            if (s == "DESC" || s == "DESCENDING")
                return "DESC";
            return "";
        }

        private static string MakeUniqueAlias(string baseAlias, HashSet<string> used)
        {
            if (used.Add(baseAlias))
                return baseAlias;
            int idx = 2;
            while (true)
            {
                string candidate = baseAlias + idx.ToString(CultureInfo.InvariantCulture);
                if (used.Add(candidate))
                    return candidate;
                idx++;
            }
        }
    }
}
