using System;
using System.Collections.Generic;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Luồng điều phối in chế biến dùng chung giữa màn desktop (<see cref="ServiceOrderView"/>)
    /// và màn POS cảm ứng (<see cref="Touch.TouchOrderForm"/>): kiểm bill, nạp máy in, lập kế hoạch chưa in,
    /// tự in hoặc mở hộp xác nhận theo từng giao diện.
    /// </summary>
    internal sealed partial class KitchenPrintCoordinator
    {
        public bool RunKitchenPrint(
            Control hostControl,
            Control triggerButton,
            TableService service,
            UserSession session,
            string billId,
            bool hasTable,
            bool autoPrint,
            bool suppressPopup,
            IKitchenPrinterStore printerStoreOverride,
            IPrintOutputHandler outputOverride,
            Func<PrintTemplateRecord> templateOverride,
            Action<string> onWarning,
            Action<string> onRecordMessage,
            Func<KitchenPrintPlan, IList<string>, bool> showDialog,
            Action<IList<string>> onAutoPrintErrors = null,
            string defaultWindowsPrinterOverride = null)
        {
            if (string.IsNullOrEmpty(billId) || !hasTable)
            {
                if (!autoPrint && onWarning != null)
                    onWarning(ServiceOrderConstants.SelectTableFirst);
                return false;
            }
            if (_isBusy)
                return false;

            _lastErrors.Clear();
            LastPrintedBatchCount = 0;

            List<string> installedPrinters = printerStoreOverride != null
                ? printerStoreOverride.GetInstalledPrinters()
                : LoadInstalledPrinters();
            string defaultWindowsPrinter = defaultWindowsPrinterOverride != null
                ? defaultWindowsPrinterOverride
                : (printerStoreOverride != null ? "" : GetDefaultWindowsPrinter());
            KitchenPrintPlan plan = service.BuildKitchenPrintPlan(billId, installedPrinters, defaultWindowsPrinter);

            if (!plan.Ok)
            {
                if (!autoPrint)
                {
                    if (plan.NoStationItems)
                    {
                        string msg = !string.IsNullOrEmpty(plan.ErrorMessage)
                            ? plan.ErrorMessage
                            : ServicePrintConstants.KitchenNoStationItems;
                        if (onRecordMessage != null)
                            onRecordMessage(msg);
                        if (suppressPopup && onWarning != null)
                            onWarning(msg);
                        bool touchMode = hostControl is Touch.TouchOrderForm || Msg.CustomOpenHandler != null;
                        IWin32Window owner = hostControl == null ? null : hostControl.FindForm();
                        KitchenNoStationAlert.Show(owner, session, msg, touchMode, suppressPopup);
                    }
                    else if (!string.IsNullOrEmpty(plan.ErrorMessage) && onWarning != null)
                    {
                        onWarning(plan.ErrorMessage);
                    }
                }
                else if (IsAutoPrintPlanError(plan))
                {
                    _lastErrors.Add(plan.ErrorMessage);
                    if (onRecordMessage != null)
                        onRecordMessage(plan.ErrorMessage);
                    if (onAutoPrintErrors != null)
                        onAutoPrintErrors(LastErrors);
                }
                return false;
            }

            if (autoPrint || suppressPopup || showDialog == null)
            {
                bool ok = ExecuteBatches(
                    hostControl,
                    triggerButton,
                    service,
                    session.DatabasePath,
                    session,
                    plan,
                    autoPrint,
                    outputOverride,
                    templateOverride,
                    onRecordMessage);
                if (autoPrint && _lastErrors.Count > 0 && onAutoPrintErrors != null)
                    onAutoPrintErrors(LastErrors);
                return ok;
            }

            return showDialog(plan, installedPrinters);
        }

        /// <summary>Nhiều máy trạm: bàn đã sang máy khác hoặc máy khác vừa gửi bếp thì không in, tránh bếp nhận hai lần.</summary>
        private bool IsBlockedElsewhere(
            TableService service,
            KitchenPrintPlan plan,
            bool autoPrint,
            IPrintOutputHandler output,
            IWin32Window owner,
            Action<string> recordMessage)
        {
            string blocked;
            try
            {
                blocked = service == null ? null : service.CheckBeforeKitchenPrint(plan);
            }
            catch (DataAccessException ex)
            {
                blocked = "Không thể in chế biến: " + UserError.Text(ex);
            }
            if (blocked == null)
                return false;
            _lastErrors.Add(blocked);
            if (recordMessage != null)
                recordMessage(blocked);
            if (!autoPrint)
                output.ShowError(owner, blocked);
            return true;
        }

        private static bool IsAutoPrintPlanError(KitchenPrintPlan plan)
        {
            if (plan == null || plan.NoItemsToPrint || string.IsNullOrEmpty(plan.ErrorMessage))
                return false;
            if (string.Equals(plan.ErrorMessage, ServiceOrderConstants.SelectTableFirst, StringComparison.Ordinal)
                || string.Equals(plan.ErrorMessage, ServicePrintConstants.KitchenFeatureDisabled, StringComparison.Ordinal)
                || string.Equals(plan.ErrorMessage, ServicePrintConstants.BillNotFoundForPrint, StringComparison.Ordinal)
                || string.Equals(plan.ErrorMessage, ServicePrintConstants.KitchenBillAlreadyPaid, StringComparison.Ordinal))
            {
                return false;
            }
            return true;
        }

        /// <summary>
        /// Bọc <see cref="WinFormsPrintOutputHandler"/> khi tự in: vẫn in thật ra máy in nhưng không tự bật
        /// hộp thoại lỗi theo từng trạm để người gọi (desktop / cảm ứng) xử lý thống nhất một lần.
        /// </summary>
        private sealed class AutoPrintSilentOutputWrapper : IPrintOutputHandler
        {
            private readonly IPrintOutputHandler _inner;

            public AutoPrintSilentOutputWrapper(IPrintOutputHandler inner)
            {
                _inner = inner;
            }

            public void ShowPreview(IWin32Window owner, Report preparedReport, PrintTemplateRecord template, string title) { }

            public void PrintToPrinter(Report preparedReport, PrintTemplateRecord template, string printerName)
            {
                _inner.PrintToPrinter(preparedReport, template, printerName);
            }

            public string PromptSaveFile(IWin32Window owner, PrintActionKind exportKind, string defaultFileName) { return null; }
            public void ExportExcel(Report preparedReport, PrintTemplateRecord template, string filePath) { }
            public void ExportPdf(Report preparedReport, PrintTemplateRecord template, string filePath) { }
            public bool ConfirmOpenFile(IWin32Window owner, string filePath) { return false; }
            public void OpenFile(string filePath) { }
            public void ShowError(IWin32Window owner, string message) { }
            public void ShowInfo(IWin32Window owner, string message) { }
        }
    }
}
