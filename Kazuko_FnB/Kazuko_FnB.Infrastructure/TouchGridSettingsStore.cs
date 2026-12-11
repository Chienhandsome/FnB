using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace Kazuko_FnB.Infrastructure
{
    /// <summary>
    /// Đọc/ghi thiết lập lưới POS cảm ứng theo từng máy vào một file XML cạnh settings.txt.
    /// Đường dẫn gốc mặc định lấy từ AppSettings.SettingsDirectory và có thể thay qua DirectoryOverride khi test/preview.
    /// File thiếu hoặc hỏng trả về null (dùng mặc định), không văng lỗi.
    /// </summary>
    public static class TouchGridSettingsStore
    {
        public const string DefaultFileName = "touch-grids.xml";

        /// <summary>Thư mục thay thế khi test hoặc chụp preview; null/rỗng dùng AppSettings.SettingsDirectory.</summary>
        public static string DirectoryOverride { get; set; }

        public static string SettingsDirectory
        {
            get
            {
                return !string.IsNullOrWhiteSpace(DirectoryOverride)
                    ? DirectoryOverride.Trim()
                    : AppSettings.SettingsDirectory;
            }
        }

        public static string FilePath
        {
            get { return Path.Combine(SettingsDirectory, DefaultFileName); }
        }

        /// <summary>
        /// Đọc thiết lập đã lưu của một lưới và chuẩn hóa theo mẫu cột mặc định.
        /// Trả về null nếu chưa có thiết lập hoặc file thiếu/hỏng (giữ nguyên hiển thị mặc định).
        /// </summary>
        public static TouchGridConfig Load(string gridKey, TouchGridConfig defaultTemplate)
        {
            if (string.IsNullOrWhiteSpace(gridKey))
                return null;
            Dictionary<string, TouchGridConfig> all = LoadAll();
            TouchGridConfig saved;
            if (!all.TryGetValue(gridKey.Trim(), out saved) || saved == null)
                return null;
            return Reconcile(saved, defaultTemplate);
        }

        /// <summary>Lưu thiết lập của một lưới (giữ nguyên thiết lập các lưới khác trong cùng file).</summary>
        public static void Save(TouchGridConfig config)
        {
            if (config == null || string.IsNullOrWhiteSpace(config.GridKey))
                return;

            Dictionary<string, TouchGridConfig> all = LoadAll();
            TouchGridConfig normalized = config.Clone();
            normalized.GridKey = normalized.GridKey.Trim();
            normalized.RowCount = TouchGridConfig.ClampDimension(normalized.RowCount);
            normalized.ColumnCount = TouchGridConfig.ClampDimension(normalized.ColumnCount);
            all[normalized.GridKey] = normalized;

            Directory.CreateDirectory(SettingsDirectory);
            string target = FilePath;
            string temp = target + ".tmp";

            var xmlSettings = new XmlWriterSettings
            {
                Indent = true,
                Encoding = new UTF8Encoding(false)
            };

            using (XmlWriter writer = XmlWriter.Create(temp, xmlSettings))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement("TouchGrids");
                writer.WriteAttributeString("version", "1");

                foreach (KeyValuePair<string, TouchGridConfig> kv in all)
                {
                    WriteGrid(writer, kv.Value);
                }

                writer.WriteEndElement();
                writer.WriteEndDocument();
            }

            if (File.Exists(target))
                File.Delete(target);
            File.Move(temp, target);
        }

        /// <summary>Đọc toàn bộ lưới đã lưu; file thiếu hoặc hỏng trả từ điển rỗng, không ném lỗi.</summary>
        public static Dictionary<string, TouchGridConfig> LoadAll()
        {
            var result = new Dictionary<string, TouchGridConfig>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string path = FilePath;
                if (!File.Exists(path))
                    return result;

                var doc = new XmlDocument();
                doc.XmlResolver = null;
                using (var reader = new StreamReader(path, Encoding.UTF8))
                    doc.Load(reader);

                if (doc.DocumentElement == null || !string.Equals(doc.DocumentElement.Name, "TouchGrids", StringComparison.Ordinal))
                    return result;

                XmlNodeList gridNodes = doc.DocumentElement.SelectNodes("Grid");
                if (gridNodes == null)
                    return result;

                for (int i = 0; i < gridNodes.Count; i++)
                {
                    TouchGridConfig cfg = ReadGrid(gridNodes[i]);
                    if (cfg != null && !string.IsNullOrWhiteSpace(cfg.GridKey))
                        result[cfg.GridKey] = cfg;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (XmlException) { }
            catch (FormatException) { }
            catch (ArgumentException) { }
            return result;
        }

        private static void WriteGrid(XmlWriter w, TouchGridConfig cfg)
        {
            if (cfg == null || string.IsNullOrWhiteSpace(cfg.GridKey))
                return;

            w.WriteStartElement("Grid");
            w.WriteAttributeString("key", cfg.GridKey);
            w.WriteAttributeString("rows", TouchGridConfig.ClampDimension(cfg.RowCount).ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("cols", TouchGridConfig.ClampDimension(cfg.ColumnCount).ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("cellColor", cfg.CellBackColorArgb.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("showHeader", cfg.ShowHeader ? "1" : "0");

            if (cfg.Columns != null)
            {
                for (int i = 0; i < cfg.Columns.Count; i++)
                {
                    TouchGridColumnConfig col = cfg.Columns[i];
                    if (col == null || string.IsNullOrWhiteSpace(col.FieldName))
                        continue;

                    w.WriteStartElement("Column");
                    w.WriteAttributeString("field", col.FieldName);
                    w.WriteAttributeString("align", col.Align == TouchGridColumnAlign.Right ? "1" : "0");
                    w.WriteAttributeString("visible", col.Visible ? "1" : "0");
                    w.WriteAttributeString("order", col.Order.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("foreColor", col.ForeColorArgb.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("bold", col.Bold ? "1" : "0");
                    w.WriteAttributeString("italic", col.Italic ? "1" : "0");
                    w.WriteAttributeString("fontSize", TouchGridConfig.ClampFontSize(col.FontSize, TouchGridConfig.DefaultFontSize)
                        .ToString("0.##", CultureInfo.InvariantCulture));
                    w.WriteAttributeString("shortCaption", col.ShortCaption ?? "");
                    w.WriteEndElement();
                }
            }

            w.WriteEndElement();
        }

        private static TouchGridConfig ReadGrid(XmlNode node)
        {
            if (node == null || node.Attributes == null)
                return null;
            string key = AttrStr(node, "key", "").Trim();
            if (key.Length == 0)
                return null;

            var cfg = new TouchGridConfig
            {
                GridKey = key,
                RowCount = AttrInt(node, "rows", 0),
                ColumnCount = AttrInt(node, "cols", 0),
                CellBackColorArgb = AttrInt(node, "cellColor", 0),
                ShowHeader = AttrStr(node, "showHeader", "0") == "1"
            };

            XmlNodeList colNodes = node.SelectNodes("Column");
            if (colNodes != null)
            {
                for (int i = 0; i < colNodes.Count; i++)
                {
                    XmlNode cn = colNodes[i];
                    string field = AttrStr(cn, "field", "").Trim();
                    if (field.Length == 0)
                        continue;

                    cfg.Columns.Add(new TouchGridColumnConfig
                    {
                        FieldName = field,
                        Align = AttrStr(cn, "align", "0") == "1" ? TouchGridColumnAlign.Right : TouchGridColumnAlign.Left,
                        Visible = AttrStr(cn, "visible", "1") == "1",
                        Order = AttrInt(cn, "order", i),
                        ForeColorArgb = AttrInt(cn, "foreColor", 0),
                        Bold = AttrStr(cn, "bold", "0") == "1",
                        Italic = AttrStr(cn, "italic", "0") == "1",
                        FontSize = AttrFloat(cn, "fontSize", TouchGridConfig.DefaultFontSize),
                        ShortCaption = AttrStr(cn, "shortCaption", "")
                    });
                }
            }

            return cfg;
        }

        private static TouchGridConfig Reconcile(TouchGridConfig saved, TouchGridConfig template)
        {
            if (template == null)
            {
                TouchGridConfig copy = saved.Clone();
                copy.RowCount = TouchGridConfig.ClampDimension(copy.RowCount);
                copy.ColumnCount = TouchGridConfig.ClampDimension(copy.ColumnCount);
                return copy;
            }

            var merged = new TouchGridConfig
            {
                GridKey = template.GridKey,
                RowCount = saved.RowCount >= TouchGridConfig.MinDimension && saved.RowCount <= TouchGridConfig.MaxDimension
                    ? saved.RowCount
                    : template.RowCount,
                ColumnCount = saved.ColumnCount >= TouchGridConfig.MinDimension && saved.ColumnCount <= TouchGridConfig.MaxDimension
                    ? saved.ColumnCount
                    : template.ColumnCount,
                CellBackColorArgb = saved.CellBackColorArgb,
                ShowHeader = saved.ShowHeader
            };

            var savedMap = new Dictionary<string, TouchGridColumnConfig>(StringComparer.OrdinalIgnoreCase);
            if (saved.Columns != null)
            {
                for (int i = 0; i < saved.Columns.Count; i++)
                {
                    TouchGridColumnConfig sc = saved.Columns[i];
                    if (sc != null && !string.IsNullOrWhiteSpace(sc.FieldName) && !savedMap.ContainsKey(sc.FieldName))
                        savedMap[sc.FieldName] = sc;
                }
            }

            bool hasAnySavedCol = savedMap.Count > 0;
            int nextOrder = savedMap.Count + 10;
            for (int i = 0; i < template.Columns.Count; i++)
            {
                TouchGridColumnConfig defCol = template.Columns[i];
                TouchGridColumnConfig savedCol;
                if (savedMap.TryGetValue(defCol.FieldName, out savedCol))
                {
                    TouchGridColumnConfig col = defCol.Clone();
                    col.Align = savedCol.Align;
                    col.Visible = savedCol.Visible;
                    col.Order = savedCol.Order;
                    col.ForeColorArgb = savedCol.ForeColorArgb;
                    col.Bold = savedCol.Bold;
                    col.Italic = savedCol.Italic;
                    col.FontSize = TouchGridConfig.ClampFontSize(savedCol.FontSize, defCol.FontSize);
                    col.ShortCaption = savedCol.ShortCaption ?? "";
                    merged.Columns.Add(col);
                }
                else
                {
                    TouchGridColumnConfig col = defCol.Clone();
                    if (hasAnySavedCol)
                        col.Visible = false;
                    col.Order = nextOrder++;
                    merged.Columns.Add(col);
                }
            }

            merged.Columns.Sort((a, b) => a.Order.CompareTo(b.Order));
            bool anyVisible = false;
            for (int i = 0; i < merged.Columns.Count; i++)
            {
                merged.Columns[i].Order = i;
                if (merged.Columns[i].Visible)
                    anyVisible = true;
            }
            if (!anyVisible && merged.Columns.Count > 0)
            {
                for (int i = 0; i < merged.Columns.Count; i++)
                    merged.Columns[i].Visible = true;
            }

            return merged;
        }

        private static string AttrStr(XmlNode node, string name, string fallback)
        {
            XmlAttribute a = node.Attributes != null ? node.Attributes[name] : null;
            return a != null ? (a.Value ?? fallback) : fallback;
        }

        private static int AttrInt(XmlNode node, string name, int fallback)
        {
            string s = AttrStr(node, name, null);
            int v;
            return s != null && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        private static float AttrFloat(XmlNode node, string name, float fallback)
        {
            string s = AttrStr(node, name, null);
            float v;
            return s != null && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }
    }
}
