using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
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

        /// <summary>
        /// In phiếu hủy cho trạm giấy sau khi đã hủy cả hóa đơn. Hóa đơn không còn nên không ghi TINCHEBIEN và không gửi lại được:
        /// in lỗi thì trả câu báo kèm tên món để nhân viên báo bếp. Trả null khi xong hoặc không có gì để báo.
        /// </summary>
        public string PrintCancelledBill(
            Control hostControl,
            TableService service,
            UserSession session,
            CancelledBillKitchenSnapshot snapshot,
            IKitchenPrinterStore printerStoreOverride,
            string defaultWindowsPrinterOverride,
            IPrintOutputHandler outputOverride,
            Func<PrintTemplateRecord> templateOverride)
        {
            if (service == null || session == null || snapshot == null)
                return null;

            var errors = new List<string>();
            var unreported = new List<string>();
            Cursor oldCursor = hostControl != null ? hostControl.Cursor : Cursors.Default;
            try
            {
                if (hostControl != null)
                    hostControl.Cursor = Cursors.WaitCursor;
                IList<string> installed = printerStoreOverride != null
                    ? printerStoreOverride.GetInstalledPrinters()
                    : LoadInstalledPrinters();
                string defPrinter = defaultWindowsPrinterOverride
                    ?? (printerStoreOverride != null ? "" : GetDefaultWindowsPrinter());

                KitchenPrintPlan plan = service.BuildCancelledBillKitchenPlan(snapshot, installed, defPrinter);
                if (!plan.Ok)
                    return plan.NoItemsToPrint ? null : CancelledBillPrintError(plan.ErrorMessage, unreported);

                string databasePath = session.DatabasePath;
                KitchenPrintSettings settings = TableService.ReadKitchenSettings();
                PrintTemplateRecord template = ResolveKitchenTemplate(databasePath, settings.IncludeUnitPrice, templateOverride);
                Dictionary<string, bool> flags = new PrintTemplateRepository(databasePath).LoadConfigVisibilityForTemplate(template);
                CompanyPrintInfo company = FormPrintCoordinator.LoadCompanyInfoSafe(databasePath);
                string printedBy = DocumentPrintCoordinator.ResolvePrintedBy(session);
                string counterPrinter = ServiceInvoicePrintCoordinator.GetDefaultWindowsPrinter();
                IPrintOutputHandler output = outputOverride ?? new AutoPrintSilentOutputWrapper(new WinFormsPrintOutputHandler());
                IWin32Window owner = hostControl == null ? null : hostControl.FindForm();
                DateTime now = ServerClock.Now;

                for (int i = 0; i < plan.Batches.Count; i++)
                {
                    KitchenPrintBatch batch = plan.Batches[i];
                    string error = null;
                    try
                    {
                        if (batch.PrinterMissing)
                            error = batch.ErrorMessage ?? ("Trạm \"" + batch.Caption + "\": thiếu máy in.");
                        else if (!PrintSingleBatch(owner, plan, batch, plan.NextPrintSeq + i, template, flags, company,
                            printedBy, now, settings, counterPrinter, output))
                            error = "In trạm \"" + batch.Caption + "\" không thành công.";
                    }
                    catch (Exception ex)
                    {
                        error = "Trạm \"" + batch.Caption + "\": " + UserError.Text(ex);
                    }
                    if (error == null)
                        continue;
                    errors.Add(error);
                    foreach (KitchenPendingItem item in batch.Items)
                    {
                        unreported.Add((-item.Quantity).ToString("#,0.##", AppCulture.Vi) + " " + item.ItemName
                            + (string.IsNullOrEmpty(item.Note) ? "" : " (" + item.Note + ")"));
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add(UserError.Text(ex));
            }
            finally
            {
                if (hostControl != null)
                    hostControl.Cursor = oldCursor;
            }
            return errors.Count == 0
                ? null
                : CancelledBillPrintError(string.Join(Environment.NewLine, errors.ToArray()), unreported);
        }

        private static string CancelledBillPrintError(string detail, List<string> unreported)
        {
            return "Đã hủy hóa đơn nhưng chưa in được phiếu hủy cho bếp: " + (detail ?? "") + Environment.NewLine
                + (unreported.Count > 0
                    ? "Mời bạn báo bếp ngừng làm: " + string.Join(", ", unreported.ToArray()) + "."
                    : "Mời bạn báo bếp ngừng làm món của bàn này.");
        }
    }
}
