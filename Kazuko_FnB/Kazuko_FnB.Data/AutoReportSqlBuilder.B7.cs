using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Phần mở rộng của <see cref="AutoReportSqlBuilder"/> cho đợt B7 (spec docs/specs/bao-cao/b7-danh-muc-dat-hang-quy.md):
    /// - Cột tự tính (CUSTOMFIELD = True, COLID rỗng, ALIAS + REPLACE -> (&lt;REPLACE&gt;) AS &lt;ALIAS&gt;).
    /// - D2': lọc &lt;alias&gt;.STATUS = 30 cho các bảng gốc/chứng từ (TTHUCHI, TDATHANG, TDONHANG, DKHACHHANG,
    ///   DNHACUNGCAP, DMATHANG, DDOTKHUYENMAI, DTHETRATRUOC) khi là bảng gốc hoặc bảng chứng từ được nối;
    ///   KHÔNG lọc TLUUVET và không lọc bảng tra cứu chỉ lấy tên; chống thêm trùng cho TDONHANG.
    /// - Bảo vệ CONDITION dạng toán tử (vd IN (5, 6, 16)) trên cột có REPLACE là CASE/câu con.
    /// </summary>
    public static partial class AutoReportSqlBuilder
    {
        private static readonly HashSet<string> D2BaseTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "TTHUCHI",
            "TDATHANG",
            "TDONHANG",
            "DKHACHHANG",
            "DNHACUNGCAP",
            "DMATHANG",
            "DDOTKHUYENMAI",
            "DTHETRATRUOC"
        };

        private static bool IsCustomFieldRow(AutoReportMasterField src)
        {
            if (src == null)
                return false;
            return string.IsNullOrEmpty(src.ColId)
                && !string.IsNullOrWhiteSpace(src.Replace)
                && !string.IsNullOrWhiteSpace(src.Alias);
        }

        private static string FormatCustomFieldExpr(string replaceExpr)
        {
            string trimmed = (replaceExpr ?? "").Trim();
            if (trimmed.Length == 0)
                return "";
            return "(" + trimmed + ")";
        }

        private static void TrackBaseTableStatus30(BuilderState state)
        {
            if (state == null || string.IsNullOrEmpty(state.BaseTableName))
                return;
            if (D2BaseTables.Contains(state.BaseTableName))
                AddStatus30Alias(state, state.BaseTableName);
        }

        private static void TrackJoinedTableStatus30(
            BuilderState state,
            string refTable,
            string alias,
            bool isInnerDetailToHeader)
        {
            if (state == null || string.IsNullOrEmpty(refTable) || string.IsNullOrEmpty(alias))
                return;

            // Giữ nguyên hành vi B5/B6 cho TDONHANG (trừ trường hợp TTHUCHI LEFT JOIN TDONHANG tùy chọn).
            if (string.Equals(refTable, "TDONHANG", StringComparison.OrdinalIgnoreCase))
            {
                if (isInnerDetailToHeader || !string.Equals(state.BaseTableName, "TTHUCHI", StringComparison.OrdinalIgnoreCase))
                    AddStatus30Alias(state, alias);
                return;
            }

            // Bảng chứng từ được nối từ bảng chi tiết (TDATHANGCHITIET -> TDATHANG).
            // Không thêm STATUS = 30 cho bảng danh mục tra cứu (DKHACHHANG, DMATHANG, DNHACUNGCAP...) khi LEFT JOIN.
            if (isInnerDetailToHeader
                && (string.Equals(refTable, "TDATHANG", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(refTable, "TTHUCHI", StringComparison.OrdinalIgnoreCase)))
            {
                AddStatus30Alias(state, alias);
            }
        }

        private static void AddStatus30Alias(BuilderState state, string alias)
        {
            for (int i = 0; i < state.Status30Aliases.Count; i++)
            {
                if (string.Equals(state.Status30Aliases[i], alias, StringComparison.OrdinalIgnoreCase))
                    return;
            }
            state.Status30Aliases.Add(alias);
        }

        private static string ResolveConditionLhs(ResolvedField f)
        {
            if (f == null)
                return "";
            if (!string.IsNullOrEmpty(f.TableAlias)
                && !string.IsNullOrEmpty(f.ColumnName)
                && f.Source != null
                && !string.IsNullOrWhiteSpace(f.Source.Replace)
                && IsComplexReplaceExpression(f.Source.Replace))
            {
                return f.TableAlias + "." + f.ColumnName;
            }
            return f.RawExpr;
        }

        private static bool IsComplexReplaceExpression(string replaceExpr)
        {
            string s = (replaceExpr ?? "").Trim();
            return s.StartsWith("CASE", StringComparison.OrdinalIgnoreCase)
                || s.StartsWith("(CASE", StringComparison.OrdinalIgnoreCase)
                || s.IndexOf("SELECT ", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
