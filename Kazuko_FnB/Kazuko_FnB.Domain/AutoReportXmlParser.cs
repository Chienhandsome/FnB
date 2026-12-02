using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;

namespace Kazuko_FnB.Domain
{
    /// <summary>
    /// Phân tích XML cấu hình báo cáo tự sinh (DocumentElement/Data):
    /// - SREPORT.MASTERVIEW → danh sách cột/khóa ngoại/điều kiện/tổng/sắp xếp.
    /// - SREPORT.FILTERCONFIG → danh sách ô lọc theo SORTORDER.
    /// - SREPORTTEMPLATE.CONFIG → cấu hình cột hiển thị, nhóm 1/2, tổng nhóm/tổng cộng.
    /// Hàm thuần không chạm DB; lỗi XML hỏng trả danh sách rỗng, không văng ngoại lệ.
    /// </summary>
    public static class AutoReportXmlParser
    {
        public static List<AutoReportMasterField> ParseMasterView(string xmlRaw)
        {
            var result = new List<AutoReportMasterField>();
            XmlNode root = LoadRoot(xmlRaw);
            if (root == null)
                return result;

            int order = 0;
            foreach (XmlNode rowNode in root.ChildNodes)
            {
                if (rowNode.NodeType != XmlNodeType.Element)
                    continue;

                string colId = ReadChild(rowNode, "COLID").Trim();
                string tableId = ReadChild(rowNode, "TABLEID").Trim();
                string replace = ReadChild(rowNode, "REPLACE").Trim();
                string alias = ReadChild(rowNode, "ALIAS").Trim();
                bool customField = ParseBool(ReadChild(rowNode, "CUSTOMFIELD"));
                if (colId.Length == 0 && tableId.Length == 0 && replace.Length == 0 && alias.Length == 0)
                    continue;

                result.Add(new AutoReportMasterField
                {
                    Checked = ParseBool(ReadChild(rowNode, "CHECKED")),
                    ColId = colId,
                    TableId = tableId,
                    Total = ReadChild(rowNode, "TOTAL").Trim(),
                    Sort = ReadChild(rowNode, "SORT").Trim(),
                    Condition = ReadChild(rowNode, "CONDITION").Trim(),
                    Replace = replace,
                    Caption = ReadChild(rowNode, "CAPTION").Trim(),
                    ParentId = ReadChild(rowNode, "PARENTID").Trim(),
                    CustomField = customField,
                    Alias = alias,
                    OrderIndex = order++
                });
            }
            return result;
        }

        public static List<AutoReportFilterConfigItem> ParseFilterConfig(string xmlRaw)
        {
            var result = new List<AutoReportFilterConfigItem>();
            XmlNode root = LoadRoot(xmlRaw);
            if (root == null)
                return result;

            int order = 0;
            foreach (XmlNode rowNode in root.ChildNodes)
            {
                if (rowNode.NodeType != XmlNodeType.Element)
                    continue;

                string colId = ReadChild(rowNode, "ID").Trim();
                if (colId.Length == 0)
                    continue;

                result.Add(new AutoReportFilterConfigItem
                {
                    Name = ReadChild(rowNode, "NAME").Trim(),
                    ColId = colId,
                    SortOrder = ReadChild(rowNode, "SORTORDER").Trim(),
                    DefaultValue = ReadChild(rowNode, "VALUE").Trim(),
                    OrderIndex = order++
                });
            }

            result.Sort(CompareFilterOrder);
            return result;
        }

        public static List<AutoReportTemplateColumn> ParseTemplateConfig(string xmlRaw)
        {
            var result = new List<AutoReportTemplateColumn>();
            XmlNode root = LoadRoot(xmlRaw);
            if (root == null)
                return result;

            int order = 0;
            foreach (XmlNode rowNode in root.ChildNodes)
            {
                if (rowNode.NodeType != XmlNodeType.Element)
                    continue;

                string dataField = ReadChild(rowNode, "DATAFIELD").Trim();
                if (dataField.Length == 0)
                    continue;

                result.Add(new AutoReportTemplateColumn
                {
                    DataField = dataField,
                    Cot = ReadChild(rowNode, "COT").Trim(),
                    Caption = ReadChild(rowNode, "CAPTION").Trim(),
                    HienThi = ParseFlagInt(ReadChild(rowNode, "HIENTHI")),
                    Index = ParseInt(ReadChild(rowNode, "INDEX"), order),
                    Width = ParseInt(ReadChild(rowNode, "WIDTH"), 0),
                    Nhom1 = ParseFlagInt(ReadChild(rowNode, "NHOM1")),
                    Nhom2 = ParseFlagInt(ReadChild(rowNode, "NHOM2")),
                    TongNhom1 = ParseFlagInt(ReadChild(rowNode, "TONGNHOM1")),
                    TongNhom2 = ParseFlagInt(ReadChild(rowNode, "TONGNHOM2")),
                    TongCong = ParseFlagInt(ReadChild(rowNode, "TONGCONG")),
                    ControlType = ReadChild(rowNode, "CONTROLTYPE").Trim(),
                    Format = ReadChild(rowNode, "FORMAT").Trim(),
                    OrderIndex = order++
                });
            }
            return result;
        }

        private static XmlNode LoadRoot(string xmlRaw)
        {
            string xml = SqlReportParamsParser.DecodeBlobOrString(xmlRaw).Trim();
            if (xml.Length == 0)
                return null;
            try
            {
                var doc = new XmlDocument();
                doc.LoadXml(xml);
                return doc.DocumentElement;
            }
            catch (XmlException)
            {
                return null;
            }
        }

        private static string ReadChild(XmlNode parent, string childName)
        {
            if (parent == null)
                return "";
            foreach (XmlNode child in parent.ChildNodes)
            {
                if (child.NodeType == XmlNodeType.Element
                    && string.Equals(child.Name, childName, StringComparison.OrdinalIgnoreCase))
                {
                    return child.InnerText ?? "";
                }
            }
            return "";
        }

        private static bool ParseBool(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return false;
            string s = raw.Trim();
            return string.Equals(s, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(s, "1", StringComparison.Ordinal)
                || string.Equals(s, "30", StringComparison.Ordinal)
                || string.Equals(s, "yes", StringComparison.OrdinalIgnoreCase);
        }

        private static int ParseFlagInt(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return 0;
            string s = raw.Trim();
            if (string.Equals(s, "true", StringComparison.OrdinalIgnoreCase))
                return 30;
            if (string.Equals(s, "false", StringComparison.OrdinalIgnoreCase))
                return 0;
            int val;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out val) ? val : 0;
        }

        private static int ParseInt(string raw, int fallback)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return fallback;
            int val;
            if (int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out val))
                return val;
            decimal dec;
            if (decimal.TryParse(raw.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out dec))
                return (int)dec;
            return fallback;
        }

        private static int CompareFilterOrder(AutoReportFilterConfigItem a, AutoReportFilterConfigItem b)
        {
            string sa = (a.SortOrder ?? "").Trim();
            string sb = (b.SortOrder ?? "").Trim();
            if (sa.Length == 0 && sb.Length == 0)
                return a.OrderIndex.CompareTo(b.OrderIndex);
            if (sa.Length == 0)
                return 1;
            if (sb.Length == 0)
                return -1;

            decimal da, db;
            if (decimal.TryParse(sa, NumberStyles.Number, CultureInfo.InvariantCulture, out da)
                && decimal.TryParse(sb, NumberStyles.Number, CultureInfo.InvariantCulture, out db))
            {
                int numCmp = da.CompareTo(db);
                return numCmp != 0 ? numCmp : a.OrderIndex.CompareTo(b.OrderIndex);
            }

            int strCmp = StringComparer.OrdinalIgnoreCase.Compare(sa, sb);
            return strCmp != 0 ? strCmp : a.OrderIndex.CompareTo(b.OrderIndex);
        }
    }
}
