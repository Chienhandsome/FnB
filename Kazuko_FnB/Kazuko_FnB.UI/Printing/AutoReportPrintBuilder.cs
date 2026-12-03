using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using FastReport;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Dựng mẫu FastReport tự sinh hoàn toàn bằng code (không nạp .frx ngoài, không script)
    /// cho máy báo cáo tự sinh: tiêu đề, thông tin công ty, dòng kỳ lọc, bảng cột như lưới,
    /// các dòng nhóm/tổng nhóm và dòng tổng cộng khớp 100% với số trên lưới.
    /// </summary>
    internal static class AutoReportPrintBuilder
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public static bool TryBuildAndPrepare(
            AutoReportResult result,
            CompanyPrintInfo companyInfo,
            string printedBy,
            out Report preparedReport,
            out PrintJobData printJob,
            out string errorMessage)
        {
            preparedReport = null;
            printJob = null;
            errorMessage = null;

            if (result == null)
            {
                errorMessage = "Không có dữ liệu báo cáo để xem trước.";
                return false;
            }

            List<AutoReportTemplateColumn> cols = result.VisibleColumns;
            bool hasPlaceholderCol = cols == null || cols.Count == 0;
            var effectiveCols = new List<AutoReportTemplateColumn>();
            if (!hasPlaceholderCol)
            {
                effectiveCols.AddRange(cols);
            }
            else
            {
                effectiveCols.Add(new AutoReportTemplateColumn
                {
                    DataField = "INFO",
                    Caption = "Nội dung",
                    Width = 400
                });
            }

            AutoReportDisplayRow grandTotalRow = FindGrandTotalRow(result.DisplayRows);
            DataTable printTable = BuildPrintDataTable(result, effectiveCols, hasPlaceholderCol);
            var ds = new DataSet("Data");
            ds.Tables.Add(printTable);

            var job = new PrintJobData
            {
                DataSet = ds,
                DefaultFileName = BuildDefaultFileName(result.ReportTitle),
                PreviewTitle = string.IsNullOrWhiteSpace(result.ReportTitle) ? PrintConstants.DefaultPreviewTitle : result.ReportTitle.Trim(),
                RaiseStartReportWithData = false
            };

            byte[] frxBytes = GenerateFrxBytes(result, effectiveCols, grandTotalRow, companyInfo, printedBy);
            var template = new PrintTemplateRecord
            {
                Id = result.Template != null ? result.Template.Id : (result.ReportId ?? "autogen"),
                Name = result.Template != null && !string.IsNullOrWhiteSpace(result.Template.Name)
                    ? result.Template.Name
                    : (result.ReportTitle ?? "Mẫu tự sinh"),
                TemplateBytes = frxBytes,
                TemplateXml = Utf8NoBom.GetString(frxBytes)
            };

            Report prepared;
            string prepErr;
            if (!FastReportEngine.TryPrepare(template, job, out prepared, out prepErr))
            {
                job.Dispose();
                errorMessage = prepErr;
                return false;
            }

            preparedReport = prepared;
            printJob = job;
            return true;
        }

        private static DataTable BuildPrintDataTable(
            AutoReportResult result,
            List<AutoReportTemplateColumn> cols,
            bool hasPlaceholderCol)
        {
            var dt = new DataTable("Table0");
            for (int c = 0; c < cols.Count; c++)
                dt.Columns.Add("C" + c.ToString(CultureInfo.InvariantCulture), typeof(string));

            if (hasPlaceholderCol || result.DisplayRows == null)
                return dt;

            for (int r = 0; r < result.DisplayRows.Count; r++)
            {
                AutoReportDisplayRow src = result.DisplayRows[r];
                if (src == null || src.Kind == AutoReportRowKind.GrandTotal)
                    continue;

                DataRow dr = dt.NewRow();
                for (int c = 0; c < cols.Count; c++)
                {
                    object val = c < src.Values.Length ? src.Values[c] : null;
                    dr[c] = AutoReportGroupingEngine.FormatCellValue(val, cols[c], result.HasGroupBy);
                }
                dt.Rows.Add(dr);
            }
            return dt;
        }

        private static byte[] GenerateFrxBytes(
            AutoReportResult result,
            List<AutoReportTemplateColumn> cols,
            AutoReportDisplayRow grandTotalRow,
            CompanyPrintInfo companyInfo,
            string printedBy)
        {
            float rawWidthSum = 0f;
            var rawWidths = new float[cols.Count];
            for (int c = 0; c < cols.Count; c++)
            {
                float w = cols[c].Width > 0 ? Math.Min(Math.Max(cols[c].Width, 55), 320) : 120f;
                rawWidths[c] = w;
                rawWidthSum += w;
            }

            bool landscape = cols.Count > 6 || rawWidthSum > 720f;
            float pageWidthPx = landscape ? 1046f : 718f;
            var colWidths = ComputeScaledWidths(rawWidths, rawWidthSum, pageWidthPx);

            string companyName = companyInfo != null ? (companyInfo.CompanyName ?? "").Trim() : "";
            string companyAddr = companyInfo != null ? (companyInfo.CompanyAddress ?? "").Trim() : "";
            string title = !string.IsNullOrWhiteSpace(result.ReportTitle) ? result.ReportTitle.Trim().ToUpperInvariant() : "BÁO CÁO";
            string periodLine = (result.FilterSummaryText ?? "").Trim();

            using (var ms = new MemoryStream())
            using (var xw = XmlWriter.Create(ms, new XmlWriterSettings { Encoding = Utf8NoBom, Indent = false }))
            {
                xw.WriteStartDocument();
                xw.WriteStartElement("Report");
                xw.WriteAttributeString("ScriptLanguage", "CSharp");
                xw.WriteAttributeString("ReportInfo.CreatorVersion", "1.2.47.0");

                // Dictionary -> Table0
                xw.WriteStartElement("Dictionary");
                xw.WriteStartElement("TableDataSource");
                xw.WriteAttributeString("Name", "Table0");
                xw.WriteAttributeString("ReferenceName", "Data.Table0");
                xw.WriteAttributeString("DataType", "System.Int32");
                xw.WriteAttributeString("Enabled", "true");
                for (int c = 0; c < cols.Count; c++)
                {
                    xw.WriteStartElement("Column");
                    xw.WriteAttributeString("Name", "C" + c.ToString(CultureInfo.InvariantCulture));
                    xw.WriteAttributeString("DataType", "System.String");
                    xw.WriteEndElement();
                }
                xw.WriteEndElement();
                xw.WriteEndElement();

                // ReportPage
                xw.WriteStartElement("ReportPage");
                xw.WriteAttributeString("Name", "Page1");
                // Landscape phải đứng trước khổ giấy: FastReport đổi chỗ rộng/cao khi đặt thuộc tính này.
                xw.WriteAttributeString("Landscape", landscape ? "true" : "false");
                xw.WriteAttributeString("PaperWidth", landscape ? "297" : "210");
                xw.WriteAttributeString("PaperHeight", landscape ? "210" : "297");
                xw.WriteAttributeString("LeftMargin", "10");
                xw.WriteAttributeString("TopMargin", "10");
                xw.WriteAttributeString("RightMargin", "10");
                xw.WriteAttributeString("BottomMargin", "10");

                // ReportTitleBand
                float titleBandH = 74f;
                if (companyName.Length > 0 || companyAddr.Length > 0)
                    titleBandH += 22f;
                xw.WriteStartElement("ReportTitleBand");
                xw.WriteAttributeString("Name", "ReportTitle1");
                xw.WriteAttributeString("Width", Fmt(pageWidthPx));
                xw.WriteAttributeString("Height", Fmt(titleBandH));

                float y = 0f;
                if (companyName.Length > 0 || companyAddr.Length > 0)
                {
                    string compLine = companyName.Length > 0 && companyAddr.Length > 0
                        ? (companyName + " - " + companyAddr)
                        : (companyName.Length > 0 ? companyName : companyAddr);
                    WriteStaticText(xw, "TxtCompany", 0f, y, pageWidthPx, 18f, compLine, "Left", "Arial, 8.5pt, style=Bold", false, false);
                    y += 22f;
                }
                WriteStaticText(xw, "TxtTitle", 0f, y, pageWidthPx, 28f, title, "Center", "Arial, 13pt, style=Bold", false, false);
                y += 30f;
                if (periodLine.Length > 0)
                    WriteStaticText(xw, "TxtPeriod", 0f, y, pageWidthPx, 20f, periodLine, "Center", "Arial, 9pt, style=Italic", false, false);
                xw.WriteEndElement();

                // PageHeaderBand
                float topPos = titleBandH + 4f;
                xw.WriteStartElement("PageHeaderBand");
                xw.WriteAttributeString("Name", "PageHeader1");
                xw.WriteAttributeString("Top", Fmt(topPos));
                xw.WriteAttributeString("Width", Fmt(pageWidthPx));
                xw.WriteAttributeString("Height", "26");
                float x = 0f;
                for (int c = 0; c < cols.Count; c++)
                {
                    WriteStaticText(xw, "Hdr" + c.ToString(CultureInfo.InvariantCulture), x, 0f, colWidths[c], 26f,
                        cols[c].DisplayCaption, "Center", "Arial, 8.5pt, style=Bold", true, true);
                    x += colWidths[c];
                }
                xw.WriteEndElement();

                // DataBand
                topPos += 30f;
                xw.WriteStartElement("DataBand");
                xw.WriteAttributeString("Name", "Data1");
                xw.WriteAttributeString("Top", Fmt(topPos));
                xw.WriteAttributeString("Width", Fmt(pageWidthPx));
                xw.WriteAttributeString("Height", "22");
                xw.WriteAttributeString("CanGrow", "true");
                xw.WriteAttributeString("DataSource", "Table0");
                x = 0f;
                for (int c = 0; c < cols.Count; c++)
                {
                    string align = ResolveHorzAlign(cols[c], result.Table);
                    WriteBoundCell(xw, "Cell" + c.ToString(CultureInfo.InvariantCulture), x, 0f, colWidths[c], 22f,
                        "[Table0.C" + c.ToString(CultureInfo.InvariantCulture) + "]", align);
                    x += colWidths[c];
                }
                xw.WriteEndElement();

                // ReportSummaryBand (GrandTotal)
                topPos += 26f;
                if (grandTotalRow != null)
                {
                    xw.WriteStartElement("ReportSummaryBand");
                    xw.WriteAttributeString("Name", "ReportSummary1");
                    xw.WriteAttributeString("Top", Fmt(topPos));
                    xw.WriteAttributeString("Width", Fmt(pageWidthPx));
                    xw.WriteAttributeString("Height", "26");
                    x = 0f;
                    var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (int c = 0; c < cols.Count; c++)
                    {
                        string objName = "GrandTotal_" + SanitizeObjName(cols[c].DataField, c);
                        if (!usedNames.Add(objName))
                            objName += "_" + c.ToString(CultureInfo.InvariantCulture);

                        object val = c < grandTotalRow.Values.Length ? grandTotalRow.Values[c] : null;
                        string cellText = AutoReportGroupingEngine.FormatCellValue(val, cols[c], result.HasGroupBy);
                        string align = ResolveHorzAlign(cols[c], result.Table);
                        WriteStaticText(xw, objName, x, 0f, colWidths[c], 26f, cellText, align, "Arial, 8.5pt, style=Bold", true, true);
                        x += colWidths[c];
                    }
                    xw.WriteEndElement();
                    topPos += 30f;
                }

                // PageFooterBand
                xw.WriteStartElement("PageFooterBand");
                xw.WriteAttributeString("Name", "PageFooter1");
                xw.WriteAttributeString("Top", Fmt(topPos));
                xw.WriteAttributeString("Width", Fmt(pageWidthPx));
                xw.WriteAttributeString("Height", "20");
                string footerLeft = string.IsNullOrWhiteSpace(printedBy) ? "" : ("Người in: " + printedBy.Trim());
                if (footerLeft.Length > 0)
                    WriteStaticText(xw, "TxtPrintedBy", 0f, 0f, pageWidthPx * 0.6f, 20f, footerLeft, "Left", "Arial, 8pt, style=Italic", false, false);
                xw.WriteStartElement("TextObject");
                xw.WriteAttributeString("Name", "TxtPageNo");
                xw.WriteAttributeString("Left", Fmt(pageWidthPx * 0.6f));
                xw.WriteAttributeString("Top", "0");
                xw.WriteAttributeString("Width", Fmt(pageWidthPx * 0.4f));
                xw.WriteAttributeString("Height", "20");
                xw.WriteAttributeString("Text", "Trang [Page]");
                xw.WriteAttributeString("HorzAlign", "Right");
                xw.WriteAttributeString("VertAlign", "Center");
                xw.WriteAttributeString("Font", "Arial, 8pt");
                xw.WriteEndElement();
                xw.WriteEndElement();

                xw.WriteEndElement(); // ReportPage
                xw.WriteEndElement(); // Report
                xw.WriteEndDocument();
                xw.Flush();
                return ms.ToArray();
            }
        }

        private static void WriteStaticText(
            XmlWriter xw, string name, float left, float top, float width, float height,
            string text, string horzAlign, string font, bool borderAll, bool shaded)
        {
            xw.WriteStartElement("TextObject");
            xw.WriteAttributeString("Name", name);
            xw.WriteAttributeString("Left", Fmt(left));
            xw.WriteAttributeString("Top", Fmt(top));
            xw.WriteAttributeString("Width", Fmt(width));
            xw.WriteAttributeString("Height", Fmt(height));
            xw.WriteAttributeString("AllowExpressions", "false");
            if (borderAll)
                xw.WriteAttributeString("Border.Lines", "All");
            if (shaded)
                xw.WriteAttributeString("Fill.Color", "WhiteSmoke");
            xw.WriteAttributeString("Text", text ?? "");
            xw.WriteAttributeString("HorzAlign", horzAlign);
            xw.WriteAttributeString("VertAlign", "Center");
            xw.WriteAttributeString("Font", font);
            xw.WriteEndElement();
        }

        private static void WriteBoundCell(
            XmlWriter xw, string name, float left, float top, float width, float height,
            string expression, string horzAlign)
        {
            xw.WriteStartElement("TextObject");
            xw.WriteAttributeString("Name", name);
            xw.WriteAttributeString("Left", Fmt(left));
            xw.WriteAttributeString("Top", Fmt(top));
            xw.WriteAttributeString("Width", Fmt(width));
            xw.WriteAttributeString("Height", Fmt(height));
            xw.WriteAttributeString("Border.Lines", "All");
            xw.WriteAttributeString("CanGrow", "true");
            xw.WriteAttributeString("GrowToBottom", "true");
            xw.WriteAttributeString("Text", expression);
            xw.WriteAttributeString("HorzAlign", horzAlign);
            xw.WriteAttributeString("VertAlign", "Center");
            xw.WriteAttributeString("Font", "Arial, 8.5pt");
            xw.WriteEndElement();
        }

        private static float[] ComputeScaledWidths(float[] rawWidths, float rawSum, float pageWidthPx)
        {
            var widths = new float[rawWidths.Length];
            if (rawWidths.Length == 0)
                return widths;
            if (rawSum <= 0f)
                rawSum = rawWidths.Length * 100f;

            float used = 0f;
            for (int i = 0; i < rawWidths.Length; i++)
            {
                if (i == rawWidths.Length - 1)
                {
                    widths[i] = Math.Max(30f, (float)Math.Round(pageWidthPx - used, 1));
                }
                else
                {
                    float w = Math.Max(30f, (float)Math.Round(rawWidths[i] * pageWidthPx / rawSum, 1));
                    widths[i] = w;
                    used += w;
                }
            }
            return widths;
        }

        private static string ResolveHorzAlign(AutoReportTemplateColumn col, DataTable table)
        {
            if (AutoReportGroupingEngine.IsNumericColumn(col, table))
                return "Right";
            if (AutoReportGroupingEngine.IsDateColumn(col, table))
                return "Center";
            return "Left";
        }

        private static AutoReportDisplayRow FindGrandTotalRow(List<AutoReportDisplayRow> rows)
        {
            if (rows == null)
                return null;
            for (int i = rows.Count - 1; i >= 0; i--)
            {
                if (rows[i] != null && rows[i].Kind == AutoReportRowKind.GrandTotal)
                    return rows[i];
            }
            return null;
        }

        private static string SanitizeObjName(string raw, int fallbackIdx)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "Col" + fallbackIdx.ToString(CultureInfo.InvariantCulture);
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char ch = raw[i];
                if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_')
                    sb.Append(ch);
                else
                    sb.Append('_');
            }
            string s = sb.ToString();
            if (s.Length == 0 || char.IsDigit(s[0]))
                s = "C_" + s;
            return s;
        }

        private static string BuildDefaultFileName(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                return "BaoCaoTuSinh";
            string s = title.Trim();
            foreach (char invalid in Path.GetInvalidFileNameChars())
                s = s.Replace(invalid, '_');
            return s.Length > 60 ? s.Substring(0, 60) : s;
        }

        private static string Fmt(float v)
        {
            return v.ToString("0.#", CultureInfo.InvariantCulture);
        }
    }
}
