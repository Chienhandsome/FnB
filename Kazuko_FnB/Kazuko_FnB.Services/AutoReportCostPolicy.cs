using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Quy tắc D4 (spec docs/specs/bao-cao/b6-kho-tu-sinh.md): quyền "Xem giá nhập" cho báo cáo kho tự sinh.
    /// Với nhóm Nhập hàng, Xuất khác, Chuyển kho, Xuất bán hàng, người không phải quản trị và không có quyền
    /// thì tầng Services gán 0 cho toàn bộ cột tiền trong DataTable và đánh dấu ẩn khỏi lưới, bản in, Excel, sao chép;
    /// cột số lượng vẫn hiện. Kiểm kê và 24 báo cáo B5 không áp.
    /// </summary>
    public static class AutoReportCostPolicy
    {
        private static readonly HashSet<string> RestrictedMoneyColumnNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "TONGCONG",
            "TIENHANG",
            "TIENHANGCHUAGIAM",
            "TIENGIAMGIA",
            "TIENGIAMGIATONG",
            "GIAMGIAMATHANG",
            "TIENTHUE",
            "PHIVANCHUYEN",
            "THANHTIEN",
            "DONGIA",
            "GIAVON",
            "GIANHAP",
            "TIENTHANHTOAN",
            "CONGNO"
        };

        /// <summary>Trả về true nếu báo cáo áp D4 và phiên hiện tại không có quyền "Xem giá nhập".</summary>
        public static bool ShouldHideMoneyColumns(string reportId, UserSession session)
        {
            if (!AutoReportRegistry.AppliesCostVisibility(reportId))
                return false;
            return !SqlReportService.CanViewCost(session);
        }

        /// <summary>Kiểm tra một tên cột (tên gốc, có tiền tố bảng nối, hoặc có hậu tố trùng) có thuộc nhóm cột tiền bị ẩn theo D4 không.</summary>
        public static bool IsRestrictedMoneyColumn(string columnName)
        {
            if (string.IsNullOrWhiteSpace(columnName))
                return false;

            string upper = columnName.Trim().ToUpperInvariant();
            if (MatchesMoneyBaseName(upper))
                return true;

            int lastUnderscore = upper.LastIndexOf('_');
            if (lastUnderscore >= 0 && lastUnderscore + 1 < upper.Length)
            {
                string suffix = upper.Substring(lastUnderscore + 1);
                if (MatchesMoneyBaseName(suffix))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Gán 0 cho toàn bộ cột tiền bị chặn trong <paramref name="table"/> và trả về tập tên cột cần ẩn
        /// khỏi lưới, DataSet in, Excel và chuỗi sao chép.
        /// </summary>
        public static HashSet<string> ApplyCostRestriction(DataTable table, AutoReportBuiltQuery builtQuery)
        {
            var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var origByActual = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (builtQuery != null
                && builtQuery.SelectedColumnNames != null
                && builtQuery.SelectedOriginalColumnNames != null
                && builtQuery.SelectedColumnNames.Count == builtQuery.SelectedOriginalColumnNames.Count)
            {
                for (int i = 0; i < builtQuery.SelectedColumnNames.Count; i++)
                {
                    string actual = builtQuery.SelectedColumnNames[i];
                    string orig = builtQuery.SelectedOriginalColumnNames[i];
                    if (!string.IsNullOrEmpty(actual))
                        origByActual[actual] = orig ?? actual;

                    if (IsRestrictedMoneyColumn(actual) || IsRestrictedMoneyColumn(orig))
                    {
                        if (!string.IsNullOrEmpty(actual))
                            excluded.Add(actual);
                        if (!string.IsNullOrEmpty(orig))
                            excluded.Add(orig);
                    }
                }
            }

            if (table == null)
                return excluded;

            var colsToZero = new List<DataColumn>();
            for (int c = 0; c < table.Columns.Count; c++)
            {
                DataColumn dc = table.Columns[c];
                string origName;
                origByActual.TryGetValue(dc.ColumnName, out origName);

                if (IsRestrictedMoneyColumn(dc.ColumnName) || IsRestrictedMoneyColumn(origName))
                {
                    excluded.Add(dc.ColumnName);
                    if (!string.IsNullOrEmpty(origName))
                        excluded.Add(origName);
                    colsToZero.Add(dc);
                }
            }

            if (colsToZero.Count > 0 && table.Rows.Count > 0)
            {
                for (int r = 0; r < table.Rows.Count; r++)
                {
                    DataRow row = table.Rows[r];
                    for (int c = 0; c < colsToZero.Count; c++)
                    {
                        DataColumn dc = colsToZero[c];
                        row[dc] = ZeroValueForType(dc.DataType);
                    }
                }
            }

            return excluded;
        }

        private static bool MatchesMoneyBaseName(string token)
        {
            if (string.IsNullOrEmpty(token))
                return false;
            if (RestrictedMoneyColumnNames.Contains(token))
                return true;

            int end = token.Length;
            while (end > 0 && token[end - 1] >= '0' && token[end - 1] <= '9')
                end--;

            if (end > 0 && end < token.Length)
                return RestrictedMoneyColumnNames.Contains(token.Substring(0, end));

            return false;
        }

        private static object ZeroValueForType(Type dataType)
        {
            if (dataType == typeof(decimal))
                return 0m;
            if (dataType == typeof(int))
                return 0;
            if (dataType == typeof(long))
                return 0L;
            if (dataType == typeof(short))
                return (short)0;
            if (dataType == typeof(string))
                return "";
            return DBNull.Value;
        }
    }
}
