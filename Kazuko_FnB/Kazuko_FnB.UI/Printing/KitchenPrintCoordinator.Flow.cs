using System;
using System.Collections.Generic;
using System.Windows.Forms;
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
            Func<KitchenPrintPlan, IList<string>, bool> showDialog)
        {
            if (string.IsNullOrEmpty(billId) || !hasTable)
            {
                if (!autoPrint && onWarning != null)
                    onWarning(ServiceOrderConstants.SelectTableFirst);
                return false;
            }
            if (_isBusy)
                return false;

            List<string> installedPrinters = printerStoreOverride != null
                ? printerStoreOverride.GetInstalledPrinters()
                : LoadInstalledPrinters();
            KitchenPrintPlan plan = service.BuildKitchenPrintPlan(billId, installedPrinters);

            if (!plan.Ok)
            {
                if (!autoPrint && !string.IsNullOrEmpty(plan.ErrorMessage) && onWarning != null)
                    onWarning(plan.ErrorMessage);
                return false;
            }

            if (autoPrint || suppressPopup || showDialog == null)
            {
                return ExecuteBatches(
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
            }

            return showDialog(plan, installedPrinters);
        }
    }
}
