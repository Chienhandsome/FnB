using System;
using System.Collections.Generic;
using Aspose.Cells;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>Ghi các trang của <see cref="ShopDataExport"/> ra một tệp .xlsx.</summary>
    internal static class ExportExcelWriter
    {
        private const int MaxRows = 1048575; // trừ dòng tiêu đề

        public static void Write(string path, IList<ExportSheet> sheets)
        {
            var wb = new Workbook();
            int used = 0;
            foreach (ExportSheet s in sheets)
            {
                // Quá số dòng Excel cho phép thì chia tiếp sang trang sau, không bỏ dòng nào.
                for (int start = 0, part = 1; start == 0 || start < s.Rows.Count; start += MaxRows, part++)
                {
                    string name = part == 1 ? s.Name : s.Name + " " + part;
                    Worksheet sheet = used++ == 0 ? wb.Worksheets[0] : wb.Worksheets[wb.Worksheets.Add()];
                    sheet.Name = name;
                    Fill(sheet, s, start, Math.Min(MaxRows, s.Rows.Count - start));
                }
            }
            wb.Save(path, FileFormatType.Excel2007Xlsx);
        }

        private static void Fill(Worksheet sheet, ExportSheet data, int start, int count)
        {
            Cells cells = sheet.Cells;
            for (int c = 0; c < data.Headers.Length; c++)
            {
                Cell cell = cells[0, c];
                cell.PutValue(data.Headers[c]);
                Style bold = cell.GetStyle();
                bold.Font.IsBold = true;
                cell.SetStyle(bold);
            }
            Style date = null;
            for (int r = 0; r < count; r++)
            {
                object[] row = data.Rows[start + r];
                for (int c = 0; c < row.Length; c++)
                {
                    object v = row[c];
                    if (v == null)
                        continue;
                    Cell cell = cells[r + 1, c];
                    if (v is DateTime)
                    {
                        cell.PutValue((DateTime)v);
                        if (date == null)
                        {
                            date = cell.GetStyle();
                            date.Custom = "dd/MM/yyyy HH:mm";
                        }
                        cell.SetStyle(date);
                    }
                    else if (v is decimal || v is int)
                        cell.PutValue(Convert.ToDouble(v));
                    else
                        cell.PutValue(v.ToString());
                }
            }
            sheet.AutoFitColumns();
        }
    }
}
