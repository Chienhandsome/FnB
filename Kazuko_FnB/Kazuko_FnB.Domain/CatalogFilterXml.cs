using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Xml;

namespace Kazuko_FnB.Domain
{
    /// <summary>
    /// Ghi XML FILTERCONFIG đúng dạng app gốc đọc được. Dòng trỏ tới cột bản này chưa hỗ trợ
    /// được giữ nguyên ở vị trí cũ. Đọc dùng <see cref="AutoReportXmlParser.ParseFilterConfig"/>.
    /// </summary>
    public static class CatalogFilterXml
    {
        private const string Xsi = "http://www.w3.org/2001/XMLSchema-instance";
        private const string Xs = "http://www.w3.org/2001/XMLSchema";

        public static string Write(string originalXml, ICollection<string> supportedColIds, IList<CatalogFilterItem> items)
        {
            if (supportedColIds == null) throw new ArgumentNullException("supportedColIds");
            if (items == null) throw new ArgumentNullException("items");

            var supported = new HashSet<string>(supportedColIds, StringComparer.OrdinalIgnoreCase);
            var oldById = new Dictionary<string, XmlElement>(StringComparer.OrdinalIgnoreCase);
            var unsupported = new List<KeyValuePair<int, XmlElement>>();

            var source = new XmlDocument();
            if (!string.IsNullOrWhiteSpace(originalXml))
                source.LoadXml(originalXml.Trim('﻿', ' ', '\r', '\n', '\t')); // XML hỏng thì dừng, không ghi đè
            if (source.DocumentElement != null)
            {
                int index = 0;
                foreach (XmlNode node in source.DocumentElement.ChildNodes)
                {
                    var el = node as XmlElement;
                    if (el == null)
                        continue;
                    string id = ChildText(el, "ID");
                    if (supported.Contains(id))
                        oldById[id] = el;
                    else
                        unsupported.Add(new KeyValuePair<int, XmlElement>(index, el));
                    index++;
                }
            }

            var doc = new XmlDocument();
            XmlElement root = doc.CreateElement("DocumentElement");
            doc.AppendChild(root);

            var result = new List<XmlElement>();
            foreach (CatalogFilterItem item in items)
            {
                XmlElement old, el;
                if (oldById.TryGetValue(item.ColId, out old))
                {
                    el = (XmlElement)doc.ImportNode(old, true);
                }
                else
                {
                    el = doc.CreateElement("Data");
                    Append(el, "NAME", item.Key);
                    Append(el, "ID", item.ColId);
                    Append(el, "SORTORDER", "0");
                }
                SetValue(el, item.DefaultValue);
                result.Add(el);
            }
            foreach (KeyValuePair<int, XmlElement> pair in unsupported)
                result.Insert(Math.Min(pair.Key, result.Count), (XmlElement)doc.ImportNode(pair.Value, true));

            for (int i = 0; i < result.Count; i++)
            {
                XmlElement order = Child(result[i], "SORTORDER") ?? Append(result[i], "SORTORDER", "0");
                order.InnerText = i.ToString(CultureInfo.InvariantCulture);
                root.AppendChild(result[i]);
            }

            var text = new StringBuilder();
            var settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = true, IndentChars = "  ", NewLineChars = "\r\n" };
            using (XmlWriter writer = XmlWriter.Create(text, settings))
                doc.Save(writer);
            return text.ToString();
        }

        private static void SetValue(XmlElement row, string value)
        {
            XmlElement old = Child(row, "VALUE");
            if (old != null && string.Equals(old.InnerText, value ?? "", StringComparison.Ordinal))
                return;
            if (old != null)
                row.RemoveChild(old);
            if (string.IsNullOrEmpty(value))
                return;

            XmlDocument doc = row.OwnerDocument;
            XmlElement el = doc.CreateElement("VALUE");
            XmlAttribute type = doc.CreateAttribute("xsi", "type", Xsi);
            type.Value = "xs:string";
            el.Attributes.Append(type);
            el.SetAttribute("xmlns:xs", Xs);
            el.SetAttribute("xmlns:xsi", Xsi);
            el.InnerText = value;
            row.AppendChild(el);
        }

        private static XmlElement Append(XmlElement parent, string name, string text)
        {
            XmlElement el = parent.OwnerDocument.CreateElement(name);
            el.InnerText = text ?? "";
            parent.AppendChild(el);
            return el;
        }

        private static XmlElement Child(XmlElement parent, string name)
        {
            foreach (XmlNode node in parent.ChildNodes)
                if (node is XmlElement && string.Equals(node.Name, name, StringComparison.OrdinalIgnoreCase))
                    return (XmlElement)node;
            return null;
        }

        private static string ChildText(XmlElement parent, string name)
        {
            XmlElement el = Child(parent, name);
            return el == null ? "" : el.InnerText.Trim();
        }
    }
}
