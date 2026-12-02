using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Phần mở rộng của <see cref="AutoReportSqlBuilder"/> cho cấu hình kho dạng cũ (spec B6 mục 1–2):
    /// - Dòng COLID rỗng nhưng có TABLEID xác định bảng gốc (không vào SELECT).
    /// - Dòng thuộc bảng khác bảng gốc mà không có PARENTID: suy cha là dòng khóa ngoại gần nhất phía trên
    ///   trong MASTERVIEW có REFTABLEID trỏ tới bảng của dòng đó (hỗ trợ nối lặp cùng bảng như DKHOXUATID/DKHONHAPID).
    /// Không chạy trên cấu hình B5 đã có PARENTID đầy đủ.
    /// </summary>
    public static partial class AutoReportSqlBuilder
    {
        private static string FindRootMarkerBaseTable(AutoReportDefinition definition, AutoReportSchemaCatalog schema)
        {
            for (int i = 0; i < definition.MasterFields.Count; i++)
            {
                AutoReportMasterField f = definition.MasterFields[i];
                if (string.IsNullOrEmpty(f.ColId) && !string.IsNullOrEmpty(f.TableId))
                {
                    string tbl = schema.GetTableName(f.TableId);
                    if (!string.IsNullOrEmpty(tbl))
                        return tbl;
                }
            }
            return "";
        }

        private static void InferLegacyParentsAndNeeds(
            AutoReportDefinition definition,
            AutoReportSchemaCatalog schema,
            BuilderState state)
        {
            int count = definition.MasterFields.Count;
            state.InferredParentRowByIndex = new int[count];
            state.NeededRowFlags = new bool[count];

            for (int i = 0; i < count; i++)
                state.InferredParentRowByIndex[i] = -1;

            if (string.IsNullOrEmpty(state.BaseTableName))
                return;

            for (int i = 0; i < count; i++)
            {
                AutoReportMasterField f = definition.MasterFields[i];
                if (!string.IsNullOrEmpty(f.ParentId) || string.IsNullOrEmpty(f.ColId))
                    continue;

                string rowTable = ResolveFieldTableName(f, schema);
                if (string.IsNullOrEmpty(rowTable)
                    || string.Equals(rowTable, state.BaseTableName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                for (int j = i - 1; j >= 0; j--)
                {
                    AutoReportMasterField cand = definition.MasterFields[j];
                    if (string.IsNullOrEmpty(cand.ColId))
                        continue;

                    AutoReportColumnMeta candCol = schema.GetColumn(cand.ColId);
                    if (candCol == null || string.IsNullOrEmpty(candCol.RefTableId))
                        continue;

                    string refTable = schema.GetTableName(candCol.RefTableId);
                    if (string.Equals(refTable, rowTable, StringComparison.OrdinalIgnoreCase))
                    {
                        state.InferredParentRowByIndex[i] = j;
                        state.InferredParentRowSet.Add(j);
                        state.HasLegacyParentInference = true;
                        break;
                    }
                }
            }

            if (!state.HasLegacyParentInference)
                return;

            for (int i = 0; i < count; i++)
            {
                AutoReportMasterField f = definition.MasterFields[i];
                bool directlyNeeded = f.Checked
                    || !string.IsNullOrWhiteSpace(f.Condition)
                    || !string.IsNullOrWhiteSpace(f.Sort);
                if (!directlyNeeded)
                    continue;

                int cur = i;
                int guard = 0;
                while (cur >= 0 && cur < count && !state.NeededRowFlags[cur] && guard++ <= count)
                {
                    state.NeededRowFlags[cur] = true;
                    cur = state.InferredParentRowByIndex[cur];
                }
            }
        }

        private static void EnsureInferredJoins(
            AutoReportDefinition definition,
            AutoReportSchemaCatalog schema,
            BuilderState state)
        {
            if (!state.HasLegacyParentInference)
                return;

            for (int i = 0; i < definition.MasterFields.Count; i++)
            {
                if (!state.NeededRowFlags[i])
                    continue;
                int parentRowIdx = state.InferredParentRowByIndex[i];
                if (parentRowIdx >= 0)
                    EnsureJoinByMasterRow(parentRowIdx, definition, schema, state);
            }
        }

        private static string EnsureJoinByMasterRow(
            int fkRowIdx,
            AutoReportDefinition definition,
            AutoReportSchemaCatalog schema,
            BuilderState state)
        {
            if (fkRowIdx < 0 || fkRowIdx >= definition.MasterFields.Count)
                return null;

            string existing;
            if (state.JoinedAliasByMasterRowIndex.TryGetValue(fkRowIdx, out existing))
                return existing;

            if (!state.VisitingRows.Add(fkRowIdx))
                return null;

            try
            {
                AutoReportMasterField fkRow = definition.MasterFields[fkRowIdx];
                if (fkRow == null || string.IsNullOrEmpty(fkRow.ColId))
                    return null;

                AutoReportColumnMeta fkCol = schema.GetColumn(fkRow.ColId);
                if (fkCol == null)
                    return null;

                string fkColName = (fkCol.Name ?? "").Trim().ToUpperInvariant();
                string ownerTable = schema.GetTableName(fkCol.TableDescId);
                string refTable = schema.GetTableName(fkCol.RefTableId);
                if (fkColName.Length == 0 || ownerTable.Length == 0 || refTable.Length == 0)
                    return null;

                string ownerAlias;
                if (!string.IsNullOrEmpty(fkRow.ParentId))
                {
                    ownerAlias = EnsureJoin(fkRow.ParentId, definition, schema, state);
                }
                else if (state.InferredParentRowByIndex[fkRowIdx] >= 0)
                {
                    ownerAlias = EnsureJoinByMasterRow(state.InferredParentRowByIndex[fkRowIdx], definition, schema, state);
                }
                else if (string.Equals(ownerTable, state.BaseTableName, StringComparison.OrdinalIgnoreCase))
                {
                    ownerAlias = state.BaseTableName;
                }
                else
                {
                    ownerAlias = ResolveOwnerAlias(fkRow.ColId, ownerTable, definition, schema, state);
                }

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

                state.JoinedAliasByMasterRowIndex[fkRowIdx] = alias;
                if (!state.JoinedAliasByParentColId.ContainsKey(fkRow.ColId))
                    state.JoinedAliasByParentColId[fkRow.ColId] = alias;
                if (!state.FirstAliasByTableName.ContainsKey(refTable))
                    state.FirstAliasByTableName[refTable] = alias;
                if (string.Equals(refTable, "TDONHANG", StringComparison.OrdinalIgnoreCase))
                    state.TdonhangAliases.Add(alias);

                return alias;
            }
            finally
            {
                state.VisitingRows.Remove(fkRowIdx);
            }
        }

        private static string WrapAggregate(string aggregateFunc, string rawExpr)
        {
            string expr = (rawExpr ?? "").Trim();
            string prefix = aggregateFunc + "(";
            if (expr.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && expr.EndsWith(")", StringComparison.Ordinal))
                return expr;
            return aggregateFunc + "(" + expr + ")";
        }
    }
}
