using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Biến đổi XML mẫu FastReport cơ bản trong bộ nhớ (không ghi DB) cho chức năng "In danh sách":
    /// thay [TIÊU ĐỀ BÁO CÁO] và [Tham số báo cáo] an toàn với ký tự [ ] / XML, cập nhật cột Table0 trong Dictionary,
    /// và chèn DataBand + DataHeaderBand (RepeatOnEveryPage) rộng bằng ReportTitleBand ngay trước ReportSummaryBand
    /// (phần dựng băng ở ListPrintTemplateInjector.Bands.cs, kiểu bảng theo STEMPLATE.STYLE).
    /// </summary>
    internal static partial class ListPrintTemplateInjector
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);
        private const float RowNumberRawWidth = 40f;
        private const float DefaultTableWidthPx = 718.2f;
        private const float MmToPx = 3.78f;

        private sealed class TableColumnLayout
        {
            public string FieldName;
            public string HeaderText;
            public float RawWidth;
            public string HorzAlign;
        }

        internal static float ResolveTableWidth(PrintTemplateRecord baseTemplate, string templateName)
        {
            string xml = ResolveTemplateXml(baseTemplate);
            if (!string.IsNullOrWhiteSpace(xml))
            {
                try
                {
                    var doc = new XmlDocument();
                    doc.LoadXml(xml);
                    XmlElement pageEl = FindFirstElement(doc, "ReportPage");
                    if (pageEl != null)
                    {
                        float dummyBottom;
                        return ResolveTableWidthAndTitleBottom(pageEl, out dummyBottom);
                    }
                }
                catch (XmlException) { }
            }
            if (string.Equals(templateName, ListPrintConstants.Template80, StringComparison.OrdinalIgnoreCase))
                return 264.6f;
            if (string.Equals(templateName, ListPrintConstants.TemplateA4Landscape, StringComparison.OrdinalIgnoreCase))
                return 1047.06f;
            return DefaultTableWidthPx;
        }

        internal static PrintTemplateRecord InjectTableIntoTemplate(
            PrintTemplateRecord baseTemplate,
            ListPrintConfig config,
            DataTable table0,
            out bool usedParamPlaceholders,
            out float tableWidth,
            out bool hasNumericOverflow,
            out string errorMessage)
        {
            usedParamPlaceholders = false;
            tableWidth = DefaultTableWidthPx;
            hasNumericOverflow = false;
            errorMessage = null;

            string xml = ResolveTemplateXml(baseTemplate);
            if (string.IsNullOrWhiteSpace(xml))
            {
                errorMessage = "Mẫu in '" + FastReportEngine.DisplayTemplateName(baseTemplate) + "' không có nội dung XML.";
                return null;
            }

            var doc = new XmlDocument();
            try
            {
                doc.LoadXml(xml);
            }
            catch (XmlException ex)
            {
                errorMessage = FastReportEngine.FormatError(FastReportEngine.DisplayTemplateName(baseTemplate), "đọc mẫu in", ex);
                return null;
            }

            XmlElement reportEl = doc.DocumentElement;
            XmlElement pageEl = FindFirstElement(doc, "ReportPage");
            if (reportEl == null || pageEl == null)
            {
                errorMessage = "Mẫu in '" + FastReportEngine.DisplayTemplateName(baseTemplate) + "' thiếu thẻ ReportPage.";
                return null;
            }

            HashSet<string> usedNames = CollectUsedNames(doc);
            ReplacePlaceholders(doc, config.Title ?? "", config.Note ?? "", out usedParamPlaceholders);

            float titleBottom;
            tableWidth = ResolveTableWidthAndTitleBottom(pageEl, out titleBottom);

            List<TableColumnLayout> tableCols = BuildColumnLayouts(config);
            ListPrintStyle style = ListPrintStyle.FromTemplate(baseTemplate);
            ListPrintWidthLayoutResult layout = ListPrintWidthLayout.ComputeLayout(config, table0, tableWidth, style);
            hasNumericOverflow = layout.HasOverflow;

            EnsureTable0SchemaInDictionary(doc, reportEl, tableCols);
            InsertTableBands(doc, pageEl, usedNames, tableCols, layout.Widths, layout.DataFontSizePt, tableWidth, titleBottom, style);

            byte[] bytes = SerializeUtf8NoBom(doc);
            return new PrintTemplateRecord
            {
                Id = baseTemplate.Id,
                Name = baseTemplate.Name,
                FormId = baseTemplate.FormId,
                TableDescId = baseTemplate.TableDescId,
                TemplateBytes = bytes,
                TemplateXml = Utf8NoBom.GetString(bytes),
                ConfigVisibilityById = baseTemplate.ConfigVisibilityById
            };
        }

        private static List<TableColumnLayout> BuildColumnLayouts(ListPrintConfig config)
        {
            var cols = new List<TableColumnLayout>();
            int idx = 0;
            if (config.IncludeRowNumber)
            {
                cols.Add(new TableColumnLayout
                {
                    FieldName = "C" + idx.ToString(CultureInfo.InvariantCulture),
                    HeaderText = ListPrintConstants.RowNumberColumnHeader,
                    RawWidth = RowNumberRawWidth,
                    HorzAlign = "Center"
                });
                idx++;
            }

            for (int i = 0; i < config.SelectedColumns.Count; i++)
            {
                ListPrintColumnSpec spec = config.SelectedColumns[i];
                cols.Add(new TableColumnLayout
                {
                    FieldName = "C" + idx.ToString(CultureInfo.InvariantCulture),
                    HeaderText = spec.HeaderText ?? "",
                    RawWidth = Math.Max(1f, spec.GridWidth),
                    HorzAlign = string.IsNullOrWhiteSpace(spec.HorzAlign) ? "Left" : spec.HorzAlign
                });
                idx++;
            }
            return cols;
        }

        private static void ReplacePlaceholders(XmlDocument doc, string title, string note, out bool usedParamPlaceholders)
        {
            usedParamPlaceholders = false;
            ReplaceInElements(doc.GetElementsByTagName("TextObject"), title, note, ref usedParamPlaceholders);
            ReplaceInElements(doc.GetElementsByTagName("TableCell"), title, note, ref usedParamPlaceholders);
        }

        private static void ReplaceInElements(XmlNodeList nodes, string title, string note, ref bool usedParamPlaceholders)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                var el = nodes[i] as XmlElement;
                if (el == null || !el.HasAttribute("Text"))
                    continue;

                string raw = el.GetAttribute("Text") ?? "";
                bool hasTitle = ContainsIgnoreCase(raw, ListPrintConstants.PlaceholderTitle);
                bool hasNote = ContainsIgnoreCase(raw, ListPrintConstants.PlaceholderNote);
                if (!hasTitle && !hasNote)
                    continue;

                string stripped = ReplaceIgnoreCase(raw, ListPrintConstants.PlaceholderTitle, "");
                stripped = ReplaceIgnoreCase(stripped, ListPrintConstants.PlaceholderNote, "");

                if (!HasBracketExpression(stripped))
                {
                    string updated = ReplaceIgnoreCase(raw, ListPrintConstants.PlaceholderTitle, title);
                    updated = ReplaceIgnoreCase(updated, ListPrintConstants.PlaceholderNote, note);
                    el.SetAttribute("Text", updated);
                    // Tắt phân tích biểu thức để dấu [ ] trong tiêu đề/ghi chú không gây lỗi biên dịch và hiện nguyên văn.
                    el.SetAttribute("AllowExpressions", "false");
                }
                else
                {
                    string updated = ReplaceIgnoreCase(raw, ListPrintConstants.PlaceholderTitle, "[" + ListPrintConstants.TitleParamName + "]");
                    updated = ReplaceIgnoreCase(updated, ListPrintConstants.PlaceholderNote, "[" + ListPrintConstants.NoteParamName + "]");
                    el.SetAttribute("Text", updated);
                    usedParamPlaceholders = true;
                }
            }
        }

        private static void EnsureTable0SchemaInDictionary(
            XmlDocument doc,
            XmlElement reportEl,
            List<TableColumnLayout> tableCols)
        {
            XmlElement dict = FindDirectChild(reportEl, "Dictionary");
            if (dict == null)
            {
                dict = doc.CreateElement("Dictionary");
                reportEl.PrependChild(dict);
            }

            XmlElement tableDs = null;
            foreach (XmlNode child in dict.ChildNodes)
            {
                var el = child as XmlElement;
                if (el == null || !string.Equals(el.Name, "TableDataSource", StringComparison.Ordinal))
                    continue;
                string name = el.GetAttribute("Name");
                string refName = el.GetAttribute("ReferenceName");
                if (string.Equals(name, "Table0", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(refName, "Data.Table0", StringComparison.OrdinalIgnoreCase))
                {
                    tableDs = el;
                    break;
                }
            }

            if (tableDs == null)
            {
                tableDs = doc.CreateElement("TableDataSource");
                tableDs.SetAttribute("DataType", "System.Int32");
                dict.AppendChild(tableDs);
            }

            tableDs.SetAttribute("Name", "Table0");
            tableDs.SetAttribute("ReferenceName", "Data.Table0");
            tableDs.SetAttribute("Enabled", "true");

            var toRemove = new List<XmlNode>();
            foreach (XmlNode child in tableDs.ChildNodes)
            {
                if (child.NodeType == XmlNodeType.Element
                    && string.Equals(child.Name, "Column", StringComparison.Ordinal))
                {
                    toRemove.Add(child);
                }
            }
            for (int i = 0; i < toRemove.Count; i++)
                tableDs.RemoveChild(toRemove[i]);

            for (int i = 0; i < tableCols.Count; i++)
            {
                XmlElement colEl = doc.CreateElement("Column");
                colEl.SetAttribute("Name", tableCols[i].FieldName);
                colEl.SetAttribute("DataType", "System.String");
                tableDs.AppendChild(colEl);
            }
        }

        private static float ResolveTableWidthAndTitleBottom(XmlElement pageEl, out float titleBottom)
        {
            titleBottom = 100f;
            XmlElement titleBand = FindDirectChild(pageEl, "ReportTitleBand");
            if (titleBand != null)
            {
                float top = ParseFloatAttr(titleBand, "Top", 0f);
                float height = ParseFloatAttr(titleBand, "Height", 100f);
                titleBottom = Math.Max(0f, top + height);

                float w = ParseFloatAttr(titleBand, "Width", 0f);
                if (w > 10f)
                    return w;
            }

            float paperW = ParseFloatAttr(pageEl, "PaperWidth", 210f);
            float leftM = ParseFloatAttr(pageEl, "LeftMargin", 10f);
            float rightM = ParseFloatAttr(pageEl, "RightMargin", 10f);
            float fallback = (paperW - leftM - rightM) * MmToPx;
            return fallback > 10f ? fallback : DefaultTableWidthPx;
        }

        private static string ResolveTemplateXml(PrintTemplateRecord tpl)
        {
            string xml = tpl == null ? null : tpl.TemplateXml;
            if (string.IsNullOrWhiteSpace(xml) && tpl != null && tpl.TemplateBytes != null && tpl.TemplateBytes.Length > 0)
            {
                int offset = tpl.TemplateBytes.Length >= 3
                    && tpl.TemplateBytes[0] == 0xEF
                    && tpl.TemplateBytes[1] == 0xBB
                    && tpl.TemplateBytes[2] == 0xBF ? 3 : 0;
                xml = Encoding.UTF8.GetString(tpl.TemplateBytes, offset, tpl.TemplateBytes.Length - offset);
            }
            if (!string.IsNullOrEmpty(xml) && xml[0] == '\uFEFF')
                xml = xml.Substring(1);
            return xml ?? "";
        }

        private static byte[] SerializeUtf8NoBom(XmlDocument doc)
        {
            using (var ms = new MemoryStream())
            using (var xw = XmlWriter.Create(ms, new XmlWriterSettings { Encoding = Utf8NoBom, Indent = false }))
            {
                doc.Save(xw);
                xw.Flush();
                return ms.ToArray();
            }
        }

        private static HashSet<string> CollectUsedNames(XmlDocument doc)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            XmlNodeList all = doc.GetElementsByTagName("*");
            for (int i = 0; i < all.Count; i++)
            {
                var el = all[i] as XmlElement;
                if (el != null && el.HasAttribute("Name"))
                    names.Add(el.GetAttribute("Name"));
            }
            return names;
        }

        private static string NextUniqueName(HashSet<string> usedNames, string baseName)
        {
            if (usedNames.Add(baseName))
                return baseName;
            for (int suffix = 1; suffix < 10000; suffix++)
            {
                string candidate = baseName + "_" + suffix.ToString(CultureInfo.InvariantCulture);
                if (usedNames.Add(candidate))
                    return candidate;
            }
            return baseName + "_" + Guid.NewGuid().ToString("N").Substring(0, 6);
        }

        private static XmlElement FindFirstElement(XmlDocument doc, string tagName)
        {
            XmlNodeList list = doc.GetElementsByTagName(tagName);
            return list.Count > 0 ? list[0] as XmlElement : null;
        }

        private static XmlElement FindDirectChild(XmlElement parent, string tagName)
        {
            if (parent == null)
                return null;
            foreach (XmlNode child in parent.ChildNodes)
            {
                var el = child as XmlElement;
                if (el != null && string.Equals(el.Name, tagName, StringComparison.Ordinal))
                    return el;
            }
            return null;
        }

        private static float ParseFloatAttr(XmlElement el, string attrName, float fallback)
        {
            if (el == null || !el.HasAttribute(attrName))
                return fallback;
            float parsed;
            return float.TryParse(el.GetAttribute(attrName), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed)
                ? parsed
                : fallback;
        }

        private static bool ContainsIgnoreCase(string source, string needle)
        {
            return !string.IsNullOrEmpty(source)
                && !string.IsNullOrEmpty(needle)
                && source.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string ReplaceIgnoreCase(string source, string needle, string replacement)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(needle))
                return source ?? "";
            string rep = replacement ?? "";
            int idx = source.IndexOf(needle, StringComparison.OrdinalIgnoreCase);
            if (idx < 0)
                return source;

            var sb = new StringBuilder(source.Length);
            int start = 0;
            while (idx >= 0)
            {
                sb.Append(source, start, idx - start);
                sb.Append(rep);
                start = idx + needle.Length;
                idx = source.IndexOf(needle, start, StringComparison.OrdinalIgnoreCase);
            }
            sb.Append(source, start, source.Length - start);
            return sb.ToString();
        }

        private static bool HasBracketExpression(string text)
        {
            if (string.IsNullOrEmpty(text))
                return false;
            int open = text.IndexOf('[');
            if (open < 0)
                return false;
            return text.IndexOf(']', open + 1) > open;
        }

        private static string Fmt(float v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
