using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần callback in hóa đơn sau thanh toán từ điện thoại của <see cref="RemoteOrderHost"/> (đợt 3).
    /// Chạy đồng bộ trên luồng UI MainForm (kể cả khi đang ẩn dưới khay hệ thống), dùng đúng luồng in desktop
    /// (TableService.LoadInvoiceForPrint + ServiceInvoicePrintCoordinator.PrintAfterPayment) và gom mọi lỗi về điện thoại
    /// qua SilentRemotePrintOutputHandler, không bao giờ bật hộp thoại modal ở máy quầy.
    /// </summary>
    internal sealed partial class RemoteOrderHost
    {
        private RemoteKitchenResult HandleKitchenPrintOnUi(
            UserSession phoneUser,
            string billId,
            string tableId,
            string activityDevice)
        {
            return ExecuteKitchenPrintOnUi(phoneUser, billId, activityDevice, false);
        }

        private RemoteKitchenResult HandleKitchenCancelOnUi(
            UserSession phoneUser,
            string billId,
            string tableId,
            string activityDevice)
        {
            return ExecuteKitchenPrintOnUi(phoneUser, billId, activityDevice, true);
        }

        private RemoteKitchenResult ExecuteKitchenPrintOnUi(
            UserSession phoneUser,
            string billId,
            string activityDevice,
            bool cancelOnly)
        {
            Control host;
            string dbPath;
            lock (_sync)
            {
                host = _uiHost;
                dbPath = _databasePath;
            }

            if (host == null || host.IsDisposed || host.Disposing || !host.IsHandleCreated
                || phoneUser == null || string.IsNullOrEmpty(dbPath))
            {
                return new RemoteKitchenResult { Ok = false, Message = "Máy quầy chưa sẵn sàng in." };
            }

            Func<RemoteKitchenResult> work = delegate
            {
                if (host.IsDisposed || host.Disposing)
                    return new RemoteKitchenResult { Ok = false, Message = "Máy quầy chưa sẵn sàng in." };

                var svc = new TableService(phoneUser);
                svc.ActivityDevice = activityDevice;
                svc.HolderMachine = TableHolder.PhoneMachine(activityDevice);

                var messages = new List<string>();
                Action<string> capture = delegate (string msg)
                {
                    if (!string.IsNullOrWhiteSpace(msg) && !messages.Contains(msg))
                        messages.Add(msg);
                };
                var output = new SilentRemotePrintOutputHandler(capture);
                var coordinator = new KitchenPrintCoordinator();

                if (cancelOnly)
                {
                    string cancelErr;
                    bool cancelOk = coordinator.SendCancelOnly(
                        host,
                        null,
                        svc,
                        phoneUser,
                        billId,
                        null,
                        null,
                        output,
                        null,
                        capture,
                        out cancelErr);
                    string cancelMsg = cancelOk
                        ? ""
                        : (!string.IsNullOrWhiteSpace(cancelErr)
                            ? cancelErr
                            : (messages.Count > 0 ? string.Join("\n", messages.ToArray()) : "Chưa báo hủy được cho bếp."));
                    return new RemoteKitchenResult
                    {
                        Ok = cancelOk,
                        Message = cancelMsg,
                        PrintedBatchCount = coordinator.LastPrintedBatchCount
                    };
                }

                KitchenPrintPlan plan = svc.BuildKitchenPrintPlan(
                    billId,
                    KitchenPrintCoordinator.LoadInstalledPrinters(),
                    KitchenPrintCoordinator.GetDefaultWindowsPrinter());
                if (!plan.Ok)
                {
                    string errMsg = !string.IsNullOrEmpty(plan.ErrorMessage)
                        ? plan.ErrorMessage
                        : ServicePrintConstants.KitchenNoItemToPrint;
                    return new RemoteKitchenResult { Ok = false, Message = errMsg };
                }

                bool ok = coordinator.ExecuteBatches(
                    host,
                    null,
                    svc,
                    dbPath,
                    phoneUser,
                    plan,
                    true,
                    output,
                    null,
                    capture);

                string finalMsg;
                if (messages.Count > 0)
                {
                    finalMsg = string.Join("\n", messages.ToArray());
                }
                else if (ok)
                {
                    finalMsg = plan.SkippedItemCount > 0
                        ? ("Đã gửi bếp (" + plan.SkippedItemCount + " món không thuộc trạm chế biến nên không in).")
                        : "Đã gửi bếp.";
                }
                else
                {
                    finalMsg = "Không thể in chế biến.";
                }

                return new RemoteKitchenResult
                {
                    Ok = ok,
                    Message = finalMsg,
                    PrintedBatchCount = coordinator.LastPrintedBatchCount,
                    SkippedItemCount = plan.SkippedItemCount
                };
            };

            try
            {
                if (host.InvokeRequired)
                    return (RemoteKitchenResult)host.Invoke(work);
                return work();
            }
            catch (ObjectDisposedException)
            {
                return new RemoteKitchenResult { Ok = false, Message = "Máy quầy chưa sẵn sàng in." };
            }
            catch (InvalidOperationException)
            {
                return new RemoteKitchenResult { Ok = false, Message = "Máy quầy chưa sẵn sàng in." };
            }
            catch (Exception ex)
            {
                return new RemoteKitchenResult
                {
                    Ok = false,
                    Message = (cancelOnly ? "Không thể báo hủy cho bếp: " : "Không thể in chế biến: ") + UserError.Text(ex)
                };
            }
        }

        private RemoteInvoicePrintResult HandleInvoicePrintOnUi(
            UserSession phoneUser,
            IList<string> billIds,
            string activityDevice)
        {
            Control host;
            string dbPath;
            lock (_sync)
            {
                host = _uiHost;
                dbPath = _databasePath;
            }

            if (host == null || host.IsDisposed || host.Disposing || !host.IsHandleCreated
                || phoneUser == null || string.IsNullOrEmpty(dbPath))
            {
                return new RemoteInvoicePrintResult { Ok = false, ErrorMessage = "Máy quầy chưa sẵn sàng in." };
            }

            if (billIds == null || billIds.Count == 0)
                return new RemoteInvoicePrintResult { Ok = false, ErrorMessage = ServicePrintConstants.BillNotFoundForPrint };

            Func<RemoteInvoicePrintResult> work = delegate
            {
                if (host.IsDisposed || host.Disposing)
                    return new RemoteInvoicePrintResult { Ok = false, ErrorMessage = "Máy quầy chưa sẵn sàng in." };

                var svc = new TableService(phoneUser);
                svc.ActivityDevice = activityDevice;
                svc.HolderMachine = TableHolder.PhoneMachine(activityDevice);

                var messages = new List<string>();
                Action<string> capture = delegate (string msg)
                {
                    if (!string.IsNullOrWhiteSpace(msg) && !messages.Contains(msg))
                        messages.Add(msg);
                };

                var output = new SilentRemotePrintOutputHandler(capture);
                IKitchenPrinterStore store = KitchenPrintCoordinator.CreateDefaultPrinterStore();
                var coordinator = new ServiceInvoicePrintCoordinator();

                bool allOk = true;
                for (int i = 0; i < billIds.Count; i++)
                {
                    string id = billIds[i];
                    if (string.IsNullOrEmpty(id))
                        continue;

                    ServiceInvoicePrintDocument doc = svc.LoadInvoiceForPrint(id);
                    bool ok = coordinator.PrintAfterPayment(
                        host,
                        null,
                        dbPath,
                        phoneUser,
                        doc,
                        store,
                        output,
                        null,
                        capture);
                    if (!ok)
                        allOk = false;
                }

                if (allOk)
                    return new RemoteInvoicePrintResult { Ok = true, ErrorMessage = "" };

                string err = messages.Count > 0
                    ? string.Join("; ", messages.ToArray())
                    : "Không thể in hóa đơn.";
                return new RemoteInvoicePrintResult { Ok = false, ErrorMessage = err };
            };

            try
            {
                if (host.InvokeRequired)
                    return (RemoteInvoicePrintResult)host.Invoke(work);
                return work();
            }
            catch (ObjectDisposedException)
            {
                return new RemoteInvoicePrintResult { Ok = false, ErrorMessage = "Máy quầy chưa sẵn sàng in." };
            }
            catch (InvalidOperationException)
            {
                return new RemoteInvoicePrintResult { Ok = false, ErrorMessage = "Máy quầy chưa sẵn sàng in." };
            }
            catch (Exception ex)
            {
                return new RemoteInvoicePrintResult { Ok = false, ErrorMessage = "Không thể in hóa đơn: " + UserError.Text(ex) };
            }
        }
    }
}
