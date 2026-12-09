using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Dựng băng tiêu đề cột và băng dữ liệu của "In danh sách" theo kiểu STEMPLATE.STYLE như app gốc:
    /// viền ngoài bảng (BORDER*) vẽ bằng một khung phủ cả hàng, viền từng ô (CELLBORDER*) vẽ trên từng ô.
    /// Ô tiêu đề dùng màu CELLBORDERCOLOR của hàng tiêu đề; ô dữ liệu dùng DATABORDERCOLOR (app gốc không dùng DATACELLBORDERCOLOR).
    /// Hàng dữ liệu cao 0,5 cm cố định như gốc; hàng tiêu đề cao COLUMNHEIGHT.
    /// </summary>
    internal static partial class ListPrintTemplateInjector
    {
        private const float BandGapPx = 4f;

        private static void InsertTableBands(
            XmlDocument doc,
            XmlElement pageEl,
            HashSet<string> usedNames,
            List<TableColumnLayout> tableCols,
            float[] widths,
            float dataFontSizePt,
            float tableWidth,
            float titleBottom,
            ListPrintStyle style)
        {
            ListPrintStyle st = style ?? ListPrintStyle.CreateDefault();
            ListPrintRowStyle col = st.Column;
            ListPrintRowStyle data = st.Data;
            string headerFont = ListPrintStyle.FormatFont(col, col.FontSizePt);
            string cellFont = ListPrintStyle.FormatFont(data, dataFontSizePt);

            float headerHeight = Math.Max(1f, col.HeightCm * ListPrintStyle.PxPerCm);
            float rowHeight = ListPrintStyle.DefaultHeightCm * ListPrintStyle.PxPerCm;
            float headerTop = titleBottom + BandGapPx;
            float dataTop = headerTop + headerHeight + BandGapPx;
            float frameWidth = 0f;
            for (int i = 0; i < widths.Length; i++)
                frameWidth += widths[i];

            XmlElement dataBand = doc.CreateElement("DataBand");
            dataBand.SetAttribute("Name", NextUniqueName(usedNames, "ListDataBand"));
            dataBand.SetAttribute("Top", Fmt(dataTop));
            dataBand.SetAttribute("Width", Fmt(tableWidth));
            dataBand.SetAttribute("Height", Fmt(rowHeight));
            dataBand.SetAttribute("CanGrow", "true");
            dataBand.SetAttribute("DataSource", "Table0");

            dataBand.AppendChild(CreateFrame(doc, usedNames, "ListDataFrame", frameWidth, rowHeight, data, false));
            string dataCellLines = ListPrintStyle.FormatLines(
                data.CellBorderLeft, data.CellBorderRight, data.CellBorderTop, data.CellBorderBottom);

            float x = 0f;
            for (int i = 0; i < tableCols.Count; i++)
            {
                XmlElement cellEl = doc.CreateElement("TextObject");
                cellEl.SetAttribute("Name", NextUniqueName(usedNames, "ListCell_" + i.ToString(CultureInfo.InvariantCulture)));
                cellEl.SetAttribute("Left", Fmt(x));
                cellEl.SetAttribute("Top", "0");
                cellEl.SetAttribute("Width", Fmt(widths[i]));
                cellEl.SetAttribute("Height", Fmt(rowHeight));
                SetBorder(cellEl, dataCellLines, data.BorderColor);
                cellEl.SetAttribute("CanGrow", "true");
                cellEl.SetAttribute("GrowToBottom", "true");
                cellEl.SetAttribute("Text", "[Table0." + tableCols[i].FieldName + "]");
                cellEl.SetAttribute("HorzAlign", tableCols[i].HorzAlign);
                cellEl.SetAttribute("VertAlign", "Center");
                cellEl.SetAttribute("Font", cellFont);
                SetTextColor(cellEl, data.ForeColor);
                dataBand.AppendChild(cellEl);
                x += widths[i];
            }

            XmlElement headerBand = doc.CreateElement("DataHeaderBand");
            headerBand.SetAttribute("Name", NextUniqueName(usedNames, "ListDataHeaderBand"));
            headerBand.SetAttribute("Top", Fmt(headerTop));
            headerBand.SetAttribute("Width", Fmt(tableWidth));
            headerBand.SetAttribute("Height", Fmt(headerHeight));
            headerBand.SetAttribute("CanGrow", "true");
            headerBand.SetAttribute("RepeatOnEveryPage", "true");

            headerBand.AppendChild(CreateFrame(doc, usedNames, "ListHeaderFrame", frameWidth, headerHeight, col, true));
            string headerCellLines = ListPrintStyle.FormatLines(
                col.CellBorderLeft, col.CellBorderRight, col.CellBorderTop, col.CellBorderBottom);

            x = 0f;
            for (int i = 0; i < tableCols.Count; i++)
            {
                XmlElement hdrEl = doc.CreateElement("TextObject");
                hdrEl.SetAttribute("Name", NextUniqueName(usedNames, "ListHdr_" + i.ToString(CultureInfo.InvariantCulture)));
                hdrEl.SetAttribute("Left", Fmt(x));
                hdrEl.SetAttribute("Top", "0");
                hdrEl.SetAttribute("Width", Fmt(widths[i]));
                hdrEl.SetAttribute("Height", Fmt(headerHeight));
                hdrEl.SetAttribute("AllowExpressions", "false");
                SetBorder(hdrEl, headerCellLines, col.CellBorderColor);
                hdrEl.SetAttribute("CanGrow", "true");
                hdrEl.SetAttribute("GrowToBottom", "true");
                hdrEl.SetAttribute("Text", tableCols[i].HeaderText);
                hdrEl.SetAttribute("HorzAlign", "Center");
                hdrEl.SetAttribute("VertAlign", "Center");
                hdrEl.SetAttribute("Font", headerFont);
                SetTextColor(hdrEl, col.ForeColor);
                headerBand.AppendChild(hdrEl);
                x += widths[i];
            }
            dataBand.AppendChild(headerBand);

            XmlElement summaryBand = FindDirectChild(pageEl, "ReportSummaryBand");
            if (summaryBand != null)
            {
                float summaryTop = ParseFloatAttr(summaryBand, "Top", 0f);
                if (summaryTop < dataTop + rowHeight + BandGapPx)
                    summaryBand.SetAttribute("Top", Fmt(dataTop + rowHeight + BandGapPx));
                pageEl.InsertBefore(dataBand, summaryBand);
            }
            else
            {
                XmlElement footerBand = FindDirectChild(pageEl, "PageFooterBand");
                if (footerBand != null)
                    pageEl.InsertBefore(dataBand, footerBand);
                else
                    pageEl.AppendChild(dataBand);
            }
        }

        /// <summary>Khung không chữ phủ cả hàng, vẽ viền ngoài bảng (và nền hàng tiêu đề); đặt trước các ô để nằm dưới chúng.</summary>
        private static XmlElement CreateFrame(
            XmlDocument doc,
            HashSet<string> usedNames,
            string baseName,
            float width,
            float height,
            ListPrintRowStyle row,
            bool fillBackground)
        {
            XmlElement frame = doc.CreateElement("TextObject");
            frame.SetAttribute("Name", NextUniqueName(usedNames, baseName));
            frame.SetAttribute("Left", "0");
            frame.SetAttribute("Top", "0");
            frame.SetAttribute("Width", Fmt(width));
            frame.SetAttribute("Height", Fmt(height));
            frame.SetAttribute("AllowExpressions", "false");
            frame.SetAttribute("GrowToBottom", "true");
            SetBorder(frame, ListPrintStyle.FormatLines(row.BorderLeft, row.BorderRight, row.BorderTop, row.BorderBottom), row.BorderColor);
            if (fillBackground && ListPrintStyle.Alpha(row.BackColor) > 0 && row.BackColor != ListPrintStyle.ArgbWhite)
                frame.SetAttribute("Fill.Color", ListPrintStyle.FormatColor(row.BackColor));
            return frame;
        }

        private static void SetBorder(XmlElement el, string lines, int color)
        {
            el.SetAttribute("Border.Lines", lines);
            if (lines != "None")
                el.SetAttribute("Border.Color", ListPrintStyle.FormatColor(color));
        }

        private static void SetTextColor(XmlElement el, int color)
        {
            if (color != ListPrintStyle.ArgbBlack)
                el.SetAttribute("TextColor", ListPrintStyle.FormatColor(color));
        }
    }
}
