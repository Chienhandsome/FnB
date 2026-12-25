using System;
using System.Collections.Generic;
using System.Drawing.Printing;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Giao diện gửi tem ly ra máy in. Selftest thay bằng bản giả để tuyệt đối không in ra máy thật.
    /// </summary>
    internal interface ICupLabelPrinter
    {
        bool PrintLabels(string stationName, string printerName, IList<CupLabelData> labels, out string errorMessage);
    }

    /// <summary>
    /// In tem ly trực tiếp bằng GDI+ qua <see cref="PrintDocument"/> (không dùng FastReport):
    /// mỗi tem một trang, khổ đúng 50×30 mm hoặc 40×30 mm, lề 1.5 mm, đen trắng.
    /// Kiểm máy in có trong danh sách đã cài và IsValid trước khi in; lỗi trả rõ tên trạm và tên máy in.
    /// </summary>
    internal sealed class PrintDocumentCupLabelPrinter : ICupLabelPrinter
    {
        public bool PrintLabels(string stationName, string printerName, IList<CupLabelData> labels, out string errorMessage)
        {
            errorMessage = null;
            if (labels == null || labels.Count == 0)
                return true;

            string station = string.IsNullOrWhiteSpace(stationName) ? "Trạm" : stationName.Trim();
            string matchedPrinter;
            if (!ValidatePrinter(
                station,
                printerName,
                KitchenPrintCoordinator.LoadInstalledPrinters(),
                CheckWindowsPrinterValid,
                out matchedPrinter,
                out errorMessage))
            {
                return false;
            }

            try
            {
                int pageIndex = 0;
                using (var doc = new PrintDocument())
                {
                    doc.PrintController = new StandardPrintController();
                    doc.DocumentName = "Tem ly - " + station;
                    doc.PrinterSettings.PrinterName = matchedPrinter;
                    if (!doc.PrinterSettings.IsValid)
                    {
                        errorMessage = "Trạm \"" + station + "\": máy in tem \"" + matchedPrinter + "\" không sẵn sàng hoặc đã tắt.";
                        return false;
                    }

                    ApplyPageSettings(doc.DefaultPageSettings, labels[0].LabelSize);
                    doc.QueryPageSettings += delegate (object sender, QueryPageSettingsEventArgs e)
                    {
                        if (pageIndex >= 0 && pageIndex < labels.Count)
                            ApplyPageSettings(e.PageSettings, labels[pageIndex].LabelSize);
                    };
                    doc.PrintPage += delegate (object sender, PrintPageEventArgs e)
                    {
                        CupLabelData current = labels[pageIndex];
                        CupLabelRenderer.Render(e.Graphics, current, fillWhiteBackground: false);
                        pageIndex++;
                        e.HasMorePages = pageIndex < labels.Count;
                    };

                    doc.Print();
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = "Trạm \"" + station + "\": không in được tem ra máy in \"" + matchedPrinter + "\": " + UserError.Text(ex);
                return false;
            }
        }

        /// <summary>
        /// Hàm thuần kiểm tra tên máy in tem có trong danh sách cài đặt và hợp lệ (IsValid) hay không.
        /// Tách riêng để selftest kiểm mọi nhánh lỗi mà không gọi máy in Windows thật.
        /// </summary>
        internal static bool ValidatePrinter(
            string stationName,
            string printerName,
            IList<string> installedPrinters,
            Func<string, bool> isValidCheck,
            out string matchedPrinter,
            out string errorMessage)
        {
            matchedPrinter = "";
            errorMessage = null;
            string station = string.IsNullOrWhiteSpace(stationName) ? "Trạm" : stationName.Trim();
            string raw = (printerName ?? "").Trim();
            if (raw.Length == 0)
            {
                errorMessage = "Trạm \"" + station + "\" chưa chọn máy in tem.";
                return false;
            }

            if (installedPrinters != null)
            {
                for (int i = 0; i < installedPrinters.Count; i++)
                {
                    string candidate = (installedPrinters[i] ?? "").Trim();
                    if (string.Equals(candidate, raw, StringComparison.OrdinalIgnoreCase))
                    {
                        matchedPrinter = candidate;
                        break;
                    }
                }
            }

            if (matchedPrinter.Length == 0)
            {
                errorMessage = "Trạm \"" + station + "\": không tìm thấy máy in tem \"" + raw + "\" trên máy này.";
                return false;
            }

            if (isValidCheck != null && !isValidCheck(matchedPrinter))
            {
                errorMessage = "Trạm \"" + station + "\": máy in tem \"" + matchedPrinter + "\" không sẵn sàng hoặc đã tắt.";
                return false;
            }

            return true;
        }

        private static bool CheckWindowsPrinterValid(string printerName)
        {
            try
            {
                var settings = new PrinterSettings { PrinterName = printerName };
                return settings.IsValid;
            }
            catch
            {
                return false;
            }
        }

        private static void ApplyPageSettings(PageSettings pageSettings, CupLabelSize size)
        {
            float widthMm;
            float heightMm;
            CupLabelRenderer.GetPaperSizeMm(size, out widthMm, out heightMm);
            int paperW = (int)Math.Round(widthMm / 25.4f * 100f);
            int paperH = (int)Math.Round(heightMm / 25.4f * 100f);
            pageSettings.PaperSize = new PaperSize(
                size == CupLabelSize.Size40x30 ? "CupLabel40x30" : "CupLabel50x30",
                paperW,
                paperH);
            pageSettings.Landscape = false;
            pageSettings.Margins = new Margins(0, 0, 0, 0);
            pageSettings.Color = false;
        }
    }
}
