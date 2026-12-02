using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace Kazuko_FnB.Domain
{
    /// <summary>Đọc XML SREPORT.PARAMS (&lt;DocumentElement&gt;&lt;Table&gt;...) sang danh sách tham số lọc.</summary>
    public static class SqlReportParamsParser
    {
        public static List<SqlReportParamDefinition> Parse(string paramsXml, SqlReportDefinition fallbackDef)
        {
            var result = new List<SqlReportParamDefinition>();
            string xml = StripBom(paramsXml).Trim();
            if (xml.Length > 0)
            {
                try
                {
                    var doc = new XmlDocument();
                    doc.LoadXml(xml);
                    XmlNode root = doc.DocumentElement;
                    if (root != null)
                    {
                        foreach (XmlNode rowNode in root.ChildNodes)
                        {
                            if (rowNode.NodeType != XmlNodeType.Element)
                                continue;
                            string name = ReadChildText(rowNode, "NAME").Trim();
                            if (name.Length == 0)
                                continue;

                            string note = ReadChildText(rowNode, "NOTE").Trim();
                            string ctrlRaw = ReadChildText(rowNode, "CONTROL").Trim();
                            string table = ReadChildText(rowNode, "TABLE").Trim();
                            string mustRaw = ReadChildText(rowNode, "MUSTINPUT").Trim();

                            var p = new SqlReportParamDefinition
                            {
                                Name = name,
                                Label = note.Length > 0 ? note : name.TrimStart('@'),
                                ControlType = ParseControlType(ctrlRaw, table),
                                LookupTable = table,
                                MustInput = ParseBoolFlag(mustRaw)
                            };
                            NormalizeKnownParam(p, fallbackDef);
                            result.Add(p);
                        }
                    }
                }
                catch (XmlException)
                {
                    result.Clear();
                }
            }

            if (result.Count == 0 && fallbackDef != null)
            {
                for (int i = 0; i < fallbackDef.FallbackParams.Count; i++)
                    result.Add(fallbackDef.FallbackParams[i].Clone());
            }

            return result;
        }

        private static void NormalizeKnownParam(SqlReportParamDefinition p, SqlReportDefinition def)
        {
            if (p == null)
                return;
            // CN-NCC-KY: tham số DB bị đặt nhầm tên @DNHOMKHACHID nhưng lọc DNHOMNHACUNGCAP (spec b1-cong-no-quy.md §3).
            if (def != null && def.Code == SqlReportCode.SupplierDebtPeriod
                && string.Equals(p.Name, "@DNHOMKHACHID", StringComparison.OrdinalIgnoreCase))
            {
                p.LookupTable = "DNHOMNHACUNGCAP";
                if (string.IsNullOrWhiteSpace(p.Label)
                    || p.Label.IndexOf("khách", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    p.Label = "Nhóm nhà cung cấp";
                }
            }
            // TONQUY: DB POS TAP không có bảng DNGANHANG, lookup thật là DTAIKHOANNGANHANG.
            if (string.Equals(p.LookupTable, "DNGANHANG", StringComparison.OrdinalIgnoreCase))
                p.LookupTable = "DTAIKHOANNGANHANG";
            // B2/B4: tên tham số @DNHOMHANGHOAID / @DNHOMMATHANGID / @DNHOMHANGID ánh xạ sang DNHOMMATHANG.
            if (string.Equals(p.LookupTable, "DNHOMHANGHOA", StringComparison.OrdinalIgnoreCase)
                || string.Equals(p.LookupTable, "DNHOMHANG", StringComparison.OrdinalIgnoreCase)
                || ((string.Equals(p.Name, "@DNHOMHANGHOAID", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(p.Name, "@DNHOMMATHANGID", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(p.Name, "@DNHOMHANGID", StringComparison.OrdinalIgnoreCase))
                    && string.IsNullOrWhiteSpace(p.LookupTable)))
            {
                p.LookupTable = "DNHOMMATHANG";
            }
            if (string.Equals(p.Name, "@DKHOHANGID", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(p.LookupTable))
            {
                p.LookupTable = "DKHOHANG";
            }
            if (string.Equals(p.Name, "@DMATHANGID", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(p.LookupTable))
            {
                p.LookupTable = "DMATHANG";
            }
            if (string.Equals(p.Name, "@SGROUPUSERID", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(p.LookupTable))
                    p.LookupTable = "SGROUPUSER";
                p.ControlType = SqlReportParamControl.Lookup;
            }
            if (string.Equals(p.Name, "@USERID", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(p.LookupTable))
                    p.LookupTable = "SUSER";
                p.ControlType = SqlReportParamControl.Lookup;
            }
            if (string.Equals(p.Name, "@HienThiCaBaoCao", StringComparison.OrdinalIgnoreCase))
            {
                p.ControlType = SqlReportParamControl.Checkbox;
                if (string.IsNullOrWhiteSpace(p.Label)
                    || string.Equals(p.Label, "HienThiCaBaoCao", StringComparison.OrdinalIgnoreCase))
                {
                    p.Label = "Hiển thị cả báo cáo";
                }
            }
        }

        private static SqlReportParamControl ParseControlType(string raw, string lookupTable)
        {
            string upper = (raw ?? "").Trim().ToUpperInvariant();
            if (upper == "DATE" || upper == "DATETIME")
                return SqlReportParamControl.Date;
            if (upper == "LOOKUP" || upper == "COMBO" || upper == "COMBOBOX")
                return SqlReportParamControl.Lookup;
            if (upper == "INT" || upper == "INTEGER" || upper == "NUMBER" || upper == "NUMERIC")
                return SqlReportParamControl.Int;
            if (upper == "CHECKBOX" || upper == "CHECK" || upper == "BOOL" || upper == "BOOLEAN")
                return SqlReportParamControl.Checkbox;
            if (!string.IsNullOrWhiteSpace(lookupTable))
                return SqlReportParamControl.Lookup;
            return SqlReportParamControl.Text;
        }

        private static bool ParseBoolFlag(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return false;
            string v = raw.Trim();
            return string.Equals(v, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(v, "1", StringComparison.Ordinal)
                || string.Equals(v, "30", StringComparison.Ordinal)
                || string.Equals(v, "yes", StringComparison.OrdinalIgnoreCase);
        }

        private static string ReadChildText(XmlNode parent, string childName)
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

        public static string DecodeBlobOrString(object raw)
        {
            if (raw == null || raw is DBNull)
                return "";
            var bytes = raw as byte[];
            if (bytes != null)
            {
                if (bytes.Length == 0)
                    return "";
                int offset = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
                return StripBom(Encoding.UTF8.GetString(bytes, offset, bytes.Length - offset));
            }
            return StripBom(Convert.ToString(raw) ?? "");
        }

        private static string StripBom(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            return text[0] == '\uFEFF' ? text.Substring(1) : text;
        }
    }
}
