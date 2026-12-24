using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Phần điều phối in 6 loại phiếu (Phiếu thu, Phiếu chi, Nhập kho, Xuất kho, Chuyển kho, Kiểm kê)
    /// dùng mẫu STEMPLATE theo SFORMID (STATUS = 30, có TEMPLATE) qua <see cref="FormPrintCoordinator"/>.
    /// Luôn đọc lại phiếu đã lưu từ CSDL; không tính lại tiền; không ghi CSDL.
    /// </summary>
    internal sealed partial class DocumentPrintCoordinator
    {
        public bool PrintVoucher(
            Control hostControl,
            Control triggerButton,
            string databasePath,
            UserSession session,
            VoucherKind kind,
            string voucherId,
            bool directDefault,
            IPrintOutputHandler outputOverride,
            Func<IWin32Window, IList<PrintTemplateRecord>, PrintSelectionResult> templatePickerOverride,
            Func<string, List<PrintTemplateRecord>> templateLoaderOverride,
            Action<string> recordMessage)
        {
            if (_core.IsBusy)
                return false;

            IPrintOutputHandler output = outputOverride ?? new WinFormsPrintOutputHandler();
            IWin32Window owner = hostControl == null ? null : hostControl.FindForm();

            VoucherPrintDocument doc;
            try
            {
                doc = new DocumentPrintRepository(databasePath).LoadVoucherForPrint(voucherId, kind);
            }
            catch (DataAccessException ex)
            {
                string label = kind == VoucherKind.Expense ? "phiếu chi" : "phiếu thu";
                string msg = "Không đọc được dữ liệu " + label + " để in: " + UserError.Text(ex);
                if (recordMessage != null)
                    recordMessage(msg);
                output.ShowError(owner, msg);
                return false;
            }

            if (doc == null)
            {
                if (recordMessage != null)
                    recordMessage(VoucherConstants.VoucherNotFound);
                output.ShowError(owner, VoucherConstants.VoucherNotFound);
                return false;
            }

            string formPrefix = kind == VoucherKind.Expense
                ? PrintConstants.ExpenseVoucherFormIdPrefix
                : PrintConstants.IncomeVoucherFormIdPrefix;
            string printedBy = ResolvePrintedBy(session);
            PrintDialogOptions options = PrintDialogOptions.ForVoucherReportDialog(kind);
            Func<CompanyPrintInfo, PrintJobData> buildJob = delegate (CompanyPrintInfo company)
            {
                return VoucherPrintDataBuilder.Build(doc, company, printedBy);
            };

            if (directDefault)
            {
                return _core.PrintDirectForFormPrefix(
                    hostControl, triggerButton, databasePath, formPrefix, options,
                    buildJob, outputOverride, templateLoaderOverride, recordMessage);
            }

            return _core.PrintForFormPrefix(
                hostControl, triggerButton, databasePath, formPrefix, options,
                buildJob, outputOverride, templatePickerOverride, templateLoaderOverride, recordMessage);
        }

        public bool PrintPurchase(
            Control hostControl,
            Control triggerButton,
            string databasePath,
            UserSession session,
            string purchaseId,
            bool directDefault,
            IPrintOutputHandler outputOverride,
            Func<IWin32Window, IList<PrintTemplateRecord>, PrintSelectionResult> templatePickerOverride,
            Func<string, List<PrintTemplateRecord>> templateLoaderOverride,
            Action<string> recordMessage)
        {
            return PrintStockDocumentCore(
                hostControl, triggerButton, databasePath, session,
                PurchaseConstants.OrderType, PrintConstants.PurchaseFormIdPrefix, PurchaseConstants.NotFound,
                purchaseId, directDefault, outputOverride, templatePickerOverride, templateLoaderOverride, recordMessage);
        }

        public bool PrintStockDocument(
            Control hostControl,
            Control triggerButton,
            string databasePath,
            UserSession session,
            StockDocumentKind kind,
            string documentId,
            bool directDefault,
            IPrintOutputHandler outputOverride,
            Func<IWin32Window, IList<PrintTemplateRecord>, PrintSelectionResult> templatePickerOverride,
            Func<string, List<PrintTemplateRecord>> templateLoaderOverride,
            Action<string> recordMessage)
        {
            int loai = StockDocumentConstants.OrderTypeOf(kind);
            string prefix = kind == StockDocumentKind.Transfer
                ? PrintConstants.StockTransferFormIdPrefix
                : PrintConstants.StockExportFormIdPrefix;
            string notFound = StockDocumentConstants.NotFoundOf(kind);

            return PrintStockDocumentCore(
                hostControl, triggerButton, databasePath, session,
                loai, prefix, notFound,
                documentId, directDefault, outputOverride, templatePickerOverride, templateLoaderOverride, recordMessage);
        }

        public bool PrintStockTake(
            Control hostControl,
            Control triggerButton,
            string databasePath,
            UserSession session,
            string stockTakeId,
            bool directDefault,
            IPrintOutputHandler outputOverride,
            Func<IWin32Window, IList<PrintTemplateRecord>, PrintSelectionResult> templatePickerOverride,
            Func<string, List<PrintTemplateRecord>> templateLoaderOverride,
            Action<string> recordMessage)
        {
            return PrintStockDocumentCore(
                hostControl, triggerButton, databasePath, session,
                StockTakeConstants.OrderType, PrintConstants.StockTakeFormIdPrefix, StockTakeConstants.NotFound,
                stockTakeId, directDefault, outputOverride, templatePickerOverride, templateLoaderOverride, recordMessage);
        }

        private bool PrintStockDocumentCore(
            Control hostControl,
            Control triggerButton,
            string databasePath,
            UserSession session,
            int loai,
            string formPrefix,
            string notFoundMessage,
            string documentId,
            bool directDefault,
            IPrintOutputHandler outputOverride,
            Func<IWin32Window, IList<PrintTemplateRecord>, PrintSelectionResult> templatePickerOverride,
            Func<string, List<PrintTemplateRecord>> templateLoaderOverride,
            Action<string> recordMessage)
        {
            if (_core.IsBusy)
                return false;

            IPrintOutputHandler output = outputOverride ?? new WinFormsPrintOutputHandler();
            IWin32Window owner = hostControl == null ? null : hostControl.FindForm();

            StockPrintDocument doc;
            try
            {
                doc = new DocumentPrintRepository(databasePath).LoadStockDocumentForPrint(documentId, loai);
            }
            catch (DataAccessException ex)
            {
                string msg = "Không đọc được dữ liệu phiếu kho để in: " + UserError.Text(ex);
                if (recordMessage != null)
                    recordMessage(msg);
                output.ShowError(owner, msg);
                return false;
            }

            if (doc == null)
            {
                if (recordMessage != null)
                    recordMessage(notFoundMessage);
                output.ShowError(owner, notFoundMessage);
                return false;
            }

            UserSession effectiveSession = session ?? AppSession.Current;
            bool canViewBuyPrice = PurchaseRules.CanViewBuyPrice(effectiveSession);
            string printedBy = ResolvePrintedBy(effectiveSession);
            PrintDialogOptions options = PrintDialogOptions.ForStockReportDialog(loai);
            Func<CompanyPrintInfo, PrintJobData> buildJob = delegate (CompanyPrintInfo company)
            {
                return StockPrintDataBuilder.Build(doc, company, printedBy, canViewBuyPrice);
            };

            if (directDefault)
            {
                return _core.PrintDirectForFormPrefix(
                    hostControl, triggerButton, databasePath, formPrefix, options,
                    buildJob, outputOverride, templateLoaderOverride, recordMessage);
            }

            return _core.PrintForFormPrefix(
                hostControl, triggerButton, databasePath, formPrefix, options,
                buildJob, outputOverride, templatePickerOverride, templateLoaderOverride, recordMessage);
        }
    }
}
