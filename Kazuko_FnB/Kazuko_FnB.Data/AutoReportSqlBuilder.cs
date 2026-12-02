using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Hàm dựng SQL thuần cho máy báo cáo tự sinh (spec docs/specs/bao-cao/b5-ban-hang-tu-sinh.md, Quy tắc 1–8).
    /// Nhận model cấu hình + metadata (SCOLUMN/STABLEDESC) + giá trị lọc, trả câu SQL và danh sách tham số;
    /// không mở kết nối DB để selftest có thể gọi trực tiếp.
    /// Phần bộ lọc (FILTERCONFIG), CONDITION và tiện ích đặt ở <c>AutoReportSqlBuilder.Filters.cs</c>.
    /// </summary>
    public static partial class AutoReportSqlBuilder
    {
        private sealed class ResolvedField
        {
            public AutoReportMasterField Source;
            public string TableName;
            public string ColumnName;
            public string TableAlias;
            public string RawExpr;
            public string EffectiveExpr;
            public string ResultAlias;
            public string AggregateFunc;
            public bool IsJoinNode;
            public bool IsSelectable;
        }

        private sealed class BuilderState
        {
            public string BaseTableName;
            public bool HasLegacyParentInference;
            public int[] InferredParentRowByIndex;
            public bool[] NeededRowFlags;
            public readonly Dictionary<string, int> TableUsageCount = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, string> FirstAliasByTableName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, string> JoinedAliasByParentColId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<int, string> JoinedAliasByMasterRowIndex = new Dictionary<int, string>();
            public readonly Dictionary<string, AutoReportMasterField> MasterByColId = new Dictionary<string, AutoReportMasterField>(StringComparer.OrdinalIgnoreCase);
            public readonly HashSet<string> ParentColIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            public readonly HashSet<int> InferredParentRowSet = new HashSet<int>();
            public readonly HashSet<string> Visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            public readonly HashSet<int> VisitingRows = new HashSet<int>();
            public readonly List<string> JoinClauses = new List<string>();
            public readonly List<string> Status30Aliases = new List<string>();
        }

        /// <summary>Phân giải danh sách ô lọc từ FILTERCONFIG + MASTERVIEW (không cần giá trị lọc).</summary>
        public static List<AutoReportFilterField> ResolveFilters(
            AutoReportDefinition definition,
            AutoReportSchemaCatalog schema)
        {
            AutoReportBuiltQuery built = Build(definition, definition != null ? definition.DefaultTemplate : null, schema, null);
            return built.ResolvedFilters;
        }

        /// <summary>Dựng câu SQL đầy đủ và danh sách tham số hóa theo Quy tắc 1–8 + D1/D2/D3.</summary>
        public static AutoReportBuiltQuery Build(
            AutoReportDefinition definition,
            AutoReportTemplateInfo template,
            AutoReportSchemaCatalog schema,
            IDictionary<string, AutoReportFilterValue> filterValues)
        {
            var result = new AutoReportBuiltQuery();
            if (definition == null || schema == null || definition.MasterFields.Count == 0)
            {
                result.Sql = "";
                return result;
            }

            BuilderState state = InitializeState(definition, schema);
            if (string.IsNullOrEmpty(state.BaseTableName))
            {
                result.Sql = "";
                return result;
            }

            result.BaseTableName = state.BaseTableName;

            for (int i = 0; i < definition.MasterFields.Count; i++)
            {
                string parentId = definition.MasterFields[i].ParentId;
                if (!string.IsNullOrEmpty(parentId))
                    EnsureJoin(parentId, definition, schema, state);
            }

            EnsureInferredJoins(definition, schema, state);
            EnsureFilterFallbackJoins(definition, schema, state);

            List<ResolvedField> fields = ResolveMasterFields(definition, schema, state);

            bool hasGroupBy = false;
            for (int i = 0; i < fields.Count; i++)
            {
                if (fields[i].IsSelectable && !string.IsNullOrEmpty(fields[i].AggregateFunc))
                {
                    hasGroupBy = true;
                    break;
                }
            }
            result.HasGroupBy = hasGroupBy;

            HashSet<string> templateDateFields = CollectTemplateDateFields(template);
            var selectClauses = new List<string>();
            var groupByClauses = new List<string>();
            var groupBySeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var usedAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < fields.Count; i++)
            {
                ResolvedField f = fields[i];
                bool isDateForD1 = hasGroupBy
                    && f.IsSelectable
                    && string.IsNullOrEmpty(f.AggregateFunc)
                    && IsDateColumnForD1(f, templateDateFields);

                f.EffectiveExpr = isDateForD1 ? WrapCastAsDate(f.RawExpr) : f.RawExpr;

                if (!f.IsSelectable)
                    continue;

                string originalAlias = f.ResultAlias;
                string alias = MakeUniqueAlias(originalAlias, usedAliases);
                f.ResultAlias = alias;
                result.SelectedColumnNames.Add(alias);
                result.SelectedOriginalColumnNames.Add(originalAlias);

                if (hasGroupBy && !string.IsNullOrEmpty(f.AggregateFunc))
                {
                    selectClauses.Add(WrapAggregate(f.AggregateFunc, f.RawExpr) + " AS " + alias);
                }
                else
                {
                    selectClauses.Add(f.EffectiveExpr + " AS " + alias);
                    if (hasGroupBy && groupBySeen.Add(f.EffectiveExpr))
                        groupByClauses.Add(f.EffectiveExpr);
                }
            }

            if (selectClauses.Count == 0)
            {
                result.Sql = "";
                return result;
            }

            var whereClauses = new List<string>();
            for (int i = 0; i < fields.Count; i++)
            {
                string condSql = BuildConditionClause(fields[i]);
                if (!string.IsNullOrEmpty(condSql))
                    whereClauses.Add(condSql);
            }

            for (int i = 0; i < state.Status30Aliases.Count; i++)
                whereClauses.Add(state.Status30Aliases[i] + ".STATUS = 30");

            AppendFilterClauses(definition, schema, state, filterValues, whereClauses, result);

            var orderByClauses = new List<string>();
            for (int i = 0; i < fields.Count; i++)
            {
                ResolvedField f = fields[i];
                string dir = ParseSortDirection(f.Source.Sort);
                if (dir.Length == 0)
                    continue;

                if (hasGroupBy)
                {
                    if (!f.IsSelectable)
                        continue;
                    string orderExpr = !string.IsNullOrEmpty(f.AggregateFunc)
                        ? WrapAggregate(f.AggregateFunc, f.RawExpr)
                        : f.EffectiveExpr;
                    orderByClauses.Add(orderExpr + " " + dir);
                }
                else if (!string.IsNullOrEmpty(f.RawExpr))
                {
                    orderByClauses.Add(f.RawExpr + " " + dir);
                }
            }

            foreach (KeyValuePair<string, string> kv in state.FirstAliasByTableName)
                result.TableAliasesByName[kv.Key] = kv.Value;

            var sb = new StringBuilder();
            sb.Append("SELECT ").Append(string.Join(", ", selectClauses.ToArray()));
            sb.Append(" FROM ").Append(state.BaseTableName);
            for (int i = 0; i < state.JoinClauses.Count; i++)
                sb.Append(" ").Append(state.JoinClauses[i]);
            if (whereClauses.Count > 0)
                sb.Append(" WHERE ").Append(string.Join(" AND ", whereClauses.ToArray()));
            if (groupByClauses.Count > 0)
                sb.Append(" GROUP BY ").Append(string.Join(", ", groupByClauses.ToArray()));
            if (orderByClauses.Count > 0)
                sb.Append(" ORDER BY ").Append(string.Join(", ", orderByClauses.ToArray()));

            result.Sql = sb.ToString();
            return result;
        }

        private static BuilderState InitializeState(AutoReportDefinition definition, AutoReportSchemaCatalog schema)
        {
            var state = new BuilderState();
            state.BaseTableName = FindRootMarkerBaseTable(definition, schema);

            for (int i = 0; i < definition.MasterFields.Count; i++)
            {
                AutoReportMasterField f = definition.MasterFields[i];
                if (!string.IsNullOrEmpty(f.ParentId))
                    state.ParentColIds.Add(f.ParentId);
                if (!string.IsNullOrEmpty(f.ColId) && !state.MasterByColId.ContainsKey(f.ColId))
                    state.MasterByColId[f.ColId] = f;

                if (string.IsNullOrEmpty(state.BaseTableName) && string.IsNullOrEmpty(f.ParentId) && !IsCustomFieldRow(f))
                {
                    string tbl = ResolveFieldTableName(f, schema);
                    if (!string.IsNullOrEmpty(tbl))
                        state.BaseTableName = tbl;
                }
            }

            if (!string.IsNullOrEmpty(state.BaseTableName))
            {
                state.TableUsageCount[state.BaseTableName] = 1;
                state.FirstAliasByTableName[state.BaseTableName] = state.BaseTableName;
                TrackBaseTableStatus30(state);
            }

            InferLegacyParentsAndNeeds(definition, schema, state);
            return state;
        }

        private static string EnsureJoin(
            string parentColId,
            AutoReportDefinition definition,
            AutoReportSchemaCatalog schema,
            BuilderState state)
        {
            if (string.IsNullOrWhiteSpace(parentColId))
                return state.BaseTableName;

            string key = parentColId.Trim();
            string existing;
            if (state.JoinedAliasByParentColId.TryGetValue(key, out existing))
                return existing;

            if (!state.Visiting.Add(key))
                return null;

            try
            {
                AutoReportColumnMeta fkCol = schema.GetColumn(key);
                if (fkCol == null)
                    return null;

                string fkColName = (fkCol.Name ?? "").Trim().ToUpperInvariant();
                string ownerTable = schema.GetTableName(fkCol.TableDescId);
                string refTable = schema.GetTableName(fkCol.RefTableId);
                if (fkColName.Length == 0 || ownerTable.Length == 0 || refTable.Length == 0)
                    return null;

                string ownerAlias = ResolveOwnerAlias(key, ownerTable, definition, schema, state);
                if (string.IsNullOrEmpty(ownerAlias))
                    return null;

                int count;
                state.TableUsageCount.TryGetValue(refTable, out count);
                count++;
                state.TableUsageCount[refTable] = count;
                string alias = count == 1 ? refTable : (refTable + count.ToString(CultureInfo.InvariantCulture));

                bool isInner = string.Equals(state.BaseTableName, refTable + "CHITIET", StringComparison.OrdinalIgnoreCase);
                string joinKind = isInner ? "INNER JOIN" : "LEFT OUTER JOIN";
                state.JoinClauses.Add(joinKind + " " + refTable + " " + alias + " ON " + alias + ".ID = " + ownerAlias + "." + fkColName);

                state.JoinedAliasByParentColId[key] = alias;
                if (!state.FirstAliasByTableName.ContainsKey(refTable))
                    state.FirstAliasByTableName[refTable] = alias;
                TrackJoinedTableStatus30(state, refTable, alias, isInner);

                return alias;
            }
            finally
            {
                state.Visiting.Remove(key);
            }
        }

        private static string ResolveOwnerAlias(
            string parentColId,
            string ownerTable,
            AutoReportDefinition definition,
            AutoReportSchemaCatalog schema,
            BuilderState state)
        {
            AutoReportMasterField parentRow;
            if (state.MasterByColId.TryGetValue(parentColId, out parentRow) && !string.IsNullOrEmpty(parentRow.ParentId))
                return EnsureJoin(parentRow.ParentId, definition, schema, state);

            if (string.Equals(ownerTable, state.BaseTableName, StringComparison.OrdinalIgnoreCase))
                return state.BaseTableName;

            string already;
            if (state.FirstAliasByTableName.TryGetValue(ownerTable, out already))
                return already;

            for (int i = 0; i < definition.MasterFields.Count; i++)
            {
                string pid = definition.MasterFields[i].ParentId;
                if (string.IsNullOrEmpty(pid) || string.Equals(pid, parentColId, StringComparison.OrdinalIgnoreCase))
                    continue;
                AutoReportColumnMeta c = schema.GetColumn(pid);
                if (c != null && string.Equals(schema.GetTableName(c.RefTableId), ownerTable, StringComparison.OrdinalIgnoreCase))
                {
                    string joined = EnsureJoin(pid, definition, schema, state);
                    if (!string.IsNullOrEmpty(joined))
                        return joined;
                }
            }

            for (int i = 0; i < definition.MasterFields.Count; i++)
            {
                string cid = definition.MasterFields[i].ColId;
                if (string.IsNullOrEmpty(cid) || string.Equals(cid, parentColId, StringComparison.OrdinalIgnoreCase))
                    continue;
                AutoReportColumnMeta c = schema.GetColumn(cid);
                if (c != null && string.Equals(schema.GetTableName(c.RefTableId), ownerTable, StringComparison.OrdinalIgnoreCase))
                {
                    string joined = EnsureJoin(cid, definition, schema, state);
                    if (!string.IsNullOrEmpty(joined))
                        return joined;
                }
            }

            return null;
        }

        private static void EnsureFilterFallbackJoins(
            AutoReportDefinition definition,
            AutoReportSchemaCatalog schema,
            BuilderState state)
        {
            for (int i = 0; i < definition.FilterConfigs.Count; i++)
            {
                AutoReportColumnMeta col = schema.GetColumn(definition.FilterConfigs[i].ColId);
                if (col == null)
                    continue;
                string filterTable = schema.GetTableName(col.TableDescId);
                if (filterTable.Length == 0 || state.FirstAliasByTableName.ContainsKey(filterTable))
                    continue;

                for (int m = 0; m < definition.MasterFields.Count; m++)
                {
                    string cid = definition.MasterFields[m].ColId;
                    AutoReportColumnMeta mc = schema.GetColumn(cid);
                    if (mc != null && string.Equals(schema.GetTableName(mc.RefTableId), filterTable, StringComparison.OrdinalIgnoreCase))
                    {
                        if (state.HasLegacyParentInference && string.IsNullOrEmpty(definition.MasterFields[m].ParentId))
                            EnsureJoinByMasterRow(m, definition, schema, state);
                        else
                            EnsureJoin(cid, definition, schema, state);
                        break;
                    }
                }
            }
        }

        private static List<ResolvedField> ResolveMasterFields(
            AutoReportDefinition definition,
            AutoReportSchemaCatalog schema,
            BuilderState state)
        {
            var list = new List<ResolvedField>(definition.MasterFields.Count);
            for (int i = 0; i < definition.MasterFields.Count; i++)
            {
                AutoReportMasterField src = definition.MasterFields[i];
                AutoReportColumnMeta colMeta = schema.GetColumn(src.ColId);
                string colName = colMeta != null ? (colMeta.Name ?? "").Trim().ToUpperInvariant() : "";
                string tableName = ResolveFieldTableName(src, schema);

                bool hasExplicitParent = !string.IsNullOrEmpty(src.ParentId);
                int inferredParentIdx = state.InferredParentRowByIndex != null && i < state.InferredParentRowByIndex.Length
                    ? state.InferredParentRowByIndex[i]
                    : -1;
                bool isJoined = hasExplicitParent || inferredParentIdx >= 0;
                bool isCustomField = IsCustomFieldRow(src);
                bool isRootMarker = !isCustomField && string.IsNullOrEmpty(src.ColId) && string.IsNullOrWhiteSpace(src.Replace);

                string alias = isCustomField ? "" : state.BaseTableName;
                if (hasExplicitParent)
                {
                    string joinedAlias;
                    alias = state.JoinedAliasByParentColId.TryGetValue(src.ParentId, out joinedAlias) ? joinedAlias : "";
                }
                else if (inferredParentIdx >= 0)
                {
                    string joinedAlias;
                    alias = state.JoinedAliasByMasterRowIndex.TryGetValue(inferredParentIdx, out joinedAlias) ? joinedAlias : "";
                }

                string rawExpr;
                string resultAlias;
                if (isCustomField)
                {
                    rawExpr = FormatCustomFieldExpr(src.Replace);
                    resultAlias = src.Alias.Trim().ToUpperInvariant();
                }
                else
                {
                    rawExpr = isRootMarker
                        ? ""
                        : (!string.IsNullOrWhiteSpace(src.Replace)
                            ? src.Replace.Trim()
                            : (alias.Length > 0 && colName.Length > 0 ? (alias + "." + colName) : ""));

                    resultAlias = colName;
                    if (isJoined && colName.Length > 0)
                    {
                        string prefix = tableName.Length > 0 ? tableName : alias;
                        resultAlias = prefix.Length > 0 ? (prefix + "_" + colName) : colName;
                    }
                }

                bool isJoinNode = !isCustomField
                    && ((!string.IsNullOrEmpty(src.ColId) && state.ParentColIds.Contains(src.ColId))
                        || state.InferredParentRowSet.Contains(i));
                bool isSelectable = !isRootMarker && src.Checked && !isJoinNode && rawExpr.Length > 0 && resultAlias.Length > 0;

                list.Add(new ResolvedField
                {
                    Source = src,
                    TableName = tableName,
                    ColumnName = colName,
                    TableAlias = alias,
                    RawExpr = rawExpr,
                    EffectiveExpr = rawExpr,
                    ResultAlias = resultAlias,
                    AggregateFunc = ParseAggregateFunction(src.Total),
                    IsJoinNode = isJoinNode,
                    IsSelectable = isSelectable
                });
            }
            return list;
        }
    }
}
