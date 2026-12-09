using System;
using System.Drawing;
using System.Globalization;
using System.Xml;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>Kiểu của một hàng bảng (tiêu đề cột hoặc dữ liệu) đọc từ STEMPLATE.STYLE.</summary>
    internal sealed class ListPrintRowStyle
    {
        public string FontName { get; set; }
        public float FontSizePt { get; set; }
        public bool Bold { get; set; }
        public bool Italic { get; set; }
        public bool Underline { get; set; }
        /// <summary>Màu dạng số ARGB như lưu trong STYLE (màu bản in, không phải màu giao diện).</summary>
        public int BackColor { get; set; }
        public int ForeColor { get; set; }
        /// <summary>Màu viền ngoài bảng (BORDERCOLOR), số ARGB.</summary>
        public int BorderColor { get; set; }
        public bool BorderTop { get; set; }
        public bool BorderBottom { get; set; }
        public bool BorderLeft { get; set; }
        public bool BorderRight { get; set; }
        /// <summary>Màu viền từng ô (CELLBORDERCOLOR), số ARGB.</summary>
        public int CellBorderColor { get; set; }
        public bool CellBorderTop { get; set; }
        public bool CellBorderBottom { get; set; }
        public bool CellBorderLeft { get; set; }
        public bool CellBorderRight { get; set; }
        public float HeightCm { get; set; }

        public FontStyle FontStyle
        {
            get
            {
                FontStyle fs = FontStyle.Regular;
                if (Bold) fs |= FontStyle.Bold;
                if (Italic) fs |= FontStyle.Italic;
                if (Underline) fs |= FontStyle.Underline;
                return fs;
            }
        }
    }

    /// <summary>
    /// Kiểu bảng "In danh sách" theo STEMPLATE.STYLE của mẫu, như app gốc (No1Lib.Sys.ReportProcessor):
    /// tiền tố COLUMN cho hàng tiêu đề cột, DATA cho hàng dữ liệu; cờ 30 = có. STYLE trống hoặc hỏng thì dùng mặc định của gốc
    /// (Tahoma 9, tiêu đề đậm, nền trắng, chữ đen, viền xám đủ bốn phía cả bảng lẫn ô, cao 0,5 cm).
    /// </summary>
    internal sealed class ListPrintStyle
    {
        public const string DefaultFontName = "Tahoma";
        public const float DefaultFontSizePt = 9f;
        public const float DefaultHeightCm = 0.5f;
        public const float PxPerCm = 37.8f;
        private const int FlagOn = 30;
        // Mặc định của app gốc khi STYLE trống: nền trắng, chữ đen, viền xám (128, 128, 128).
        public const int ArgbWhite = unchecked((int)0xFFFFFFFF);
        public const int ArgbBlack = unchecked((int)0xFF000000);
        public const int ArgbGray = unchecked((int)0xFF808080);

        public ListPrintRowStyle Column { get; private set; }
        public ListPrintRowStyle Data { get; private set; }

        public static ListPrintStyle CreateDefault()
        {
            return new ListPrintStyle
            {
                Column = CreateDefaultRow(true),
                Data = CreateDefaultRow(false)
            };
        }

        public static ListPrintStyle FromTemplate(PrintTemplateRecord template)
        {
            return Parse(template == null ? null : template.StyleXml);
        }

        /// <summary>Đọc XML STYLE (&lt;DocumentElement&gt;&lt;Data&gt;…). Thiếu trường nào thì trường đó lấy mặc định.</summary>
        public static ListPrintStyle Parse(string styleXml)
        {
            ListPrintStyle style = CreateDefault();
            if (string.IsNullOrWhiteSpace(styleXml))
                return style;

            XmlElement data;
            try
            {
                var doc = new XmlDocument();
                doc.LoadXml(styleXml.Trim().TrimStart('﻿'));
                XmlNodeList rows = doc.GetElementsByTagName("Data");
                data = rows.Count > 0 ? rows[0] as XmlElement : null;
            }
            catch (XmlException)
            {
                return style;
            }
            if (data == null)
                return style;

            ReadRow(data, "COLUMN", style.Column);
            ReadRow(data, "DATA", style.Data);
            return style;
        }

        /// <summary>Chuỗi phông theo cú pháp FastReport, ví dụ "Tahoma, 9pt, style=Bold".</summary>
        public static string FormatFont(ListPrintRowStyle row, float sizePt)
        {
            string s = row.FontName + ", " + sizePt.ToString("0.##", CultureInfo.InvariantCulture) + "pt";
            if (row.FontStyle != FontStyle.Regular)
                s += ", style=" + row.FontStyle.ToString();
            return s;
        }

        /// <summary>Màu số ARGB theo cú pháp FastReport ("R, G, B" hoặc "A, R, G, B").</summary>
        public static string FormatColor(int argb)
        {
            int a = (argb >> 24) & 0xFF;
            string rgb = ((argb >> 16) & 0xFF).ToString(CultureInfo.InvariantCulture) + ", "
                + ((argb >> 8) & 0xFF).ToString(CultureInfo.InvariantCulture) + ", "
                + (argb & 0xFF).ToString(CultureInfo.InvariantCulture);
            return a == 255 ? rgb : a.ToString(CultureInfo.InvariantCulture) + ", " + rgb;
        }

        public static int Alpha(int argb)
        {
            return (argb >> 24) & 0xFF;
        }

        /// <summary>Giá trị Border.Lines của FastReport ("None", "All" hoặc "Left, Top"…).</summary>
        public static string FormatLines(bool left, bool right, bool top, bool bottom)
        {
            if (left && right && top && bottom)
                return "All";
            string s = "";
            if (left) s = Append(s, "Left");
            if (right) s = Append(s, "Right");
            if (top) s = Append(s, "Top");
            if (bottom) s = Append(s, "Bottom");
            return s.Length == 0 ? "None" : s;
        }

        private static string Append(string s, string part)
        {
            return s.Length == 0 ? part : s + ", " + part;
        }

        private static ListPrintRowStyle CreateDefaultRow(bool isColumn)
        {
            return new ListPrintRowStyle
            {
                FontName = DefaultFontName,
                FontSizePt = DefaultFontSizePt,
                Bold = isColumn,
                BackColor = ArgbWhite,
                ForeColor = ArgbBlack,
                BorderColor = ArgbGray,
                BorderTop = true,
                BorderBottom = true,
                BorderLeft = true,
                BorderRight = true,
                CellBorderColor = ArgbGray,
                CellBorderTop = true,
                CellBorderBottom = true,
                CellBorderLeft = true,
                CellBorderRight = true,
                HeightCm = DefaultHeightCm
            };
        }

        private static void ReadRow(XmlElement data, string prefix, ListPrintRowStyle row)
        {
            string name = ReadText(data, prefix + "FONTNAME");
            if (!string.IsNullOrWhiteSpace(name))
                row.FontName = name.Trim();
            float size;
            if (TryReadFloat(data, prefix + "FONTSIZE", out size) && size > 0f)
                row.FontSizePt = size;
            row.Bold = ReadFlag(data, prefix + "FONTBOLD", row.Bold);
            row.Italic = ReadFlag(data, prefix + "FONTITALIC", row.Italic);
            row.Underline = ReadFlag(data, prefix + "FONTUNDERLINE", row.Underline);
            row.BackColor = ReadColor(data, prefix + "BACKCOLOR", row.BackColor);
            row.ForeColor = ReadColor(data, prefix + "FORECOLOR", row.ForeColor);
            row.BorderColor = ReadColor(data, prefix + "BORDERCOLOR", row.BorderColor);
            row.BorderTop = ReadFlag(data, prefix + "BORDERTOP", row.BorderTop);
            row.BorderBottom = ReadFlag(data, prefix + "BORDERBOTTOM", row.BorderBottom);
            row.BorderLeft = ReadFlag(data, prefix + "BORDERLEFT", row.BorderLeft);
            row.BorderRight = ReadFlag(data, prefix + "BORDERRIGHT", row.BorderRight);
            row.CellBorderColor = ReadColor(data, prefix + "CELLBORDERCOLOR", row.CellBorderColor);
            row.CellBorderTop = ReadFlag(data, prefix + "CELLBORDERTOP", row.CellBorderTop);
            row.CellBorderBottom = ReadFlag(data, prefix + "CELLBORDERBOTTOM", row.CellBorderBottom);
            row.CellBorderLeft = ReadFlag(data, prefix + "CELLBORDERLEFT", row.CellBorderLeft);
            row.CellBorderRight = ReadFlag(data, prefix + "CELLBORDERRIGHT", row.CellBorderRight);
            float h;
            if (TryReadFloat(data, prefix + "HEIGHT", out h) && h > 0f)
                row.HeightCm = h;
        }

        private static string ReadText(XmlElement data, string field)
        {
            foreach (XmlNode child in data.ChildNodes)
            {
                if (child.NodeType == XmlNodeType.Element
                    && string.Equals(child.Name, field, StringComparison.OrdinalIgnoreCase))
                    return child.InnerText;
            }
            return null;
        }

        private static bool TryReadFloat(XmlElement data, string field, out float value)
        {
            value = 0f;
            string s = ReadText(data, field);
            return !string.IsNullOrWhiteSpace(s)
                && float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static bool ReadFlag(XmlElement data, string field, bool fallback)
        {
            string s = ReadText(data, field);
            int v;
            if (string.IsNullOrWhiteSpace(s) || !int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
                return fallback;
            return v == FlagOn;
        }

        private static int ReadColor(XmlElement data, string field, int fallback)
        {
            string s = ReadText(data, field);
            int argb;
            if (string.IsNullOrWhiteSpace(s) || !int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out argb))
                return fallback;
            return argb;
        }
    }
}
