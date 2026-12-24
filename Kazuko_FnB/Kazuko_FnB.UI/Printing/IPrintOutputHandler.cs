using System;
using System.Drawing.Printing;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Interface trừu tượng hóa mọi thao tác đưa ra ngoài khi in (xem trước, gửi máy in, hộp Lưu file, hỏi/mở file, báo lỗi).
    /// Selftest thay bằng bản giả để kiểm đủ luồng mà KHÔNG BAO GIỜ gửi lệnh ra máy in thật hay bật hộp thoại modal.
    /// </summary>
    internal interface IPrintOutputHandler
    {
        void ShowPreview(IWin32Window owner, Report preparedReport, PrintTemplateRecord template, string title);
        void PrintToPrinter(Report preparedReport, PrintTemplateRecord template, string printerName);
        string PromptSaveFile(IWin32Window owner, PrintActionKind exportKind, string defaultFileName);
        void ExportExcel(Report preparedReport, PrintTemplateRecord template, string filePath);
        void ExportPdf(Report preparedReport, PrintTemplateRecord template, string filePath);
        bool ConfirmOpenFile(IWin32Window owner, string filePath);
        void OpenFile(string filePath);
        void ShowError(IWin32Window owner, string message);
        void ShowInfo(IWin32Window owner, string message);
    }

    /// <summary>Lỗi xảy ra khi đã bắt đầu gửi lệnh in: có thể một phần giấy đã ra, nên không được coi là chưa in.</summary>
    internal sealed class PrintInterruptedException : Exception
    {
        public PrintInterruptedException(Exception inner) : base(inner.Message, inner) { }
    }

    /// <summary>Triển khai mặc định trên WinForms dùng cho app thật.</summary>
    internal sealed class WinFormsPrintOutputHandler : IPrintOutputHandler
    {
        public void ShowPreview(IWin32Window owner, Report preparedReport, PrintTemplateRecord template, string title)
        {
            using (var form = new ReportPreviewForm(preparedReport, title))
                form.ShowDialog(owner);
        }

        public void PrintToPrinter(Report preparedReport, PrintTemplateRecord template, string printerName)
        {
            if (PrinterSettings.InstalledPrinters.Count == 0)
                throw new InvalidOperationException("Không tìm thấy máy in nào được cài đặt trên máy.");
            var ps = new PrinterSettings();
            if (!string.IsNullOrWhiteSpace(printerName))
                ps.PrinterName = printerName;
            if (!ps.IsValid)
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(printerName)
                    ? "Máy in mặc định của Windows không hợp lệ hoặc chưa sẵn sàng."
                    : "Máy in '" + printerName + "' không hợp lệ hoặc chưa sẵn sàng.");
            try
            {
                FastReportEngine.PrintPrepared(preparedReport, printerName);
            }
            catch (InvalidPrinterException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new PrintInterruptedException(ex);
            }
        }

        public string PromptSaveFile(IWin32Window owner, PrintActionKind exportKind, string defaultFileName)
        {
            bool isExcel = exportKind == PrintActionKind.ExportExcel;
            using (var dlg = new SaveFileDialog())
            {
                dlg.Title = isExcel ? "Lưu file Excel" : "Lưu file PDF";
                dlg.Filter = isExcel
                    ? "Excel Workbook (*.xlsx)|*.xlsx"
                    : "PDF Document (*.pdf)|*.pdf";
                dlg.DefaultExt = isExcel ? "xlsx" : "pdf";
                dlg.AddExtension = true;
                dlg.OverwritePrompt = true;
                dlg.FileName = defaultFileName ?? "";
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.FileName : null;
            }
        }

        public void ExportExcel(Report preparedReport, PrintTemplateRecord template, string filePath)
        {
            FastReportEngine.ExportExcel(preparedReport, filePath);
        }

        public void ExportPdf(Report preparedReport, PrintTemplateRecord template, string filePath)
        {
            FastReportEngine.ExportPdf(preparedReport, filePath);
        }

        public bool ConfirmOpenFile(IWin32Window owner, string filePath)
        {
            return ExportedFileOpener.ConfirmOpen(owner, filePath);
        }

        public void OpenFile(string filePath)
        {
            ExportedFileOpener.StartShellOpen(filePath);
        }

        public void ShowError(IWin32Window owner, string message)
        {
            Msg.Error(owner, message);
        }

        public void ShowInfo(IWin32Window owner, string message)
        {
            Msg.Info(owner, message);
        }
    }
}
