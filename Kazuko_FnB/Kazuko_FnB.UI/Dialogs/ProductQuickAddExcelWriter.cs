using System;
using System.Collections.Generic;
using Aspose.Cells;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Xuất file Excel mẫu (.xls/.xlsx) cho chức năng Thêm nhanh mặt hàng bằng Aspose.Cells.</summary>
    internal static class ProductQuickAddExcelWriter
    {
        public static void WriteTemplate(string filePath, IList<string> headers)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Chưa có đường dẫn file mẫu.", "filePath");

            var wb = new Workbook();
            Worksheet sheet = wb.Worksheets[0];
            sheet.Name = "MatHang";
            Cells cells = sheet.Cells;

            if (headers != null)
            {
                for (int c = 0; c < headers.Count; c++)
                {
                    Cell cell = cells[0, c];
                    cell.PutValue(headers[c] ?? "");
                    Style style = cell.GetStyle();
                    if (style != null)
                    {
                        style.Font.IsBold = true;
                        cell.SetStyle(style);
                    }
                }
            }

            sheet.AutoFitColumns();
            FileFormatType fmt = filePath.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
                ? FileFormatType.Excel2007Xlsx
                : FileFormatType.Excel97To2003;
            wb.Save(filePath, fmt);
        }
    }
}
