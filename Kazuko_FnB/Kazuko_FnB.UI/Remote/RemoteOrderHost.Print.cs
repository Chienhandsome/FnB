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
