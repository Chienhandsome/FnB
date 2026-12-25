using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Phần báo hủy dùng chung (máy bàn, cảm ứng, order từ xa) của <see cref="KitchenPrintCoordinator"/>
    /// (docs/specs/tra-mon-bao-bep.md):
    /// - Chỉ lập kế hoạch và gửi khi hóa đơn thật sự có phần hủy cần báo bếp (<see cref="TableService.HasKitchenCancelPending"/>).
    /// - Gọi <see cref="ExecuteBatches"/> với autoPrint = true; không tự bật hộp thoại.
    /// - plan.NoItemsToPrint / NoStationItems / KitchenFeatureDisabled coi như xong; lỗi khác hoặc in lỗi trả false kèm thông báo.
    /// </summary>
    internal sealed partial class KitchenPrintCoordinator
    {
        public bool SendCancelOnly(
            Control hostControl,
            Control triggerButton,
            TableService service,
            UserSession session,
            string billId,
            IKitchenPrinterStore printerStoreOverride,
            string defaultWindowsPrinterOverride,
            IPrintOutputHandler outputOverride,
            Func<PrintTemplateRecord> templateOverride,
            Action<string> onRecordMessage,
            out string errorMessage)
        {
            errorMessage = null;
            if (service == null || session == null || string.IsNullOrEmpty(billId))
                return true;

            if (!service.HasKitchenCancelPending(billId))
                return true;

            IList<string> installed = printerStoreOverride != null
                ? printerStoreOverride.GetInstalledPrinters()
                : LoadInstalledPrinters();
            string defPrinter = defaultWindowsPrinterOverride != null
                ? defaultWindowsPrinterOverride
                : (printerStoreOverride != null ? "" : GetDefaultWindowsPrinter());

            KitchenPrintPlan plan = service.BuildKitchenPrintPlan(billId, installed, defPrinter, true);
            if (!plan.Ok)
            {
                if (plan.NoItemsToPrint
                    || plan.NoStationItems
                    || string.Equals(plan.ErrorMessage, ServicePrintConstants.KitchenFeatureDisabled, StringComparison.Ordinal))
                {
                    return true;
                }
                errorMessage = !string.IsNullOrEmpty(plan.ErrorMessage)
                    ? plan.ErrorMessage
                    : "Không thể báo hủy cho bếp.";
                if (onRecordMessage != null)
                    onRecordMessage(errorMessage);
                return false;
            }

            bool allOk = ExecuteBatches(
                hostControl,
                triggerButton,
                service,
                session.DatabasePath,
                session,
                plan,
                true,
                outputOverride,
                templateOverride,
                onRecordMessage);

            if (allOk && _lastErrors.Count == 0)
                return true;

            errorMessage = _lastErrors.Count > 0
                ? string.Join(Environment.NewLine, _lastErrors.ToArray())
                : "Không thể báo hủy cho bếp.";
            return false;
        }
    }
}
