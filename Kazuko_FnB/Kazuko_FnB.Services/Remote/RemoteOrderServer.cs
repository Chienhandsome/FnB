using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>Kết quả thực thi lệnh Gửi bếp từ điện thoại (chạy trên luồng UI máy quầy qua callback).</summary>
    public sealed class RemoteKitchenResult
    {
        public bool Ok { get; set; }
        public string Message { get; set; }
        public int PrintedBatchCount { get; set; }
        public int SkippedItemCount { get; set; }
    }

    /// <summary>Callback in chế biến do lớp UI cung cấp (chạy đồng bộ trên MainForm, không tham chiếu UI từ Services).</summary>
    public delegate RemoteKitchenResult RemoteKitchenPrintHandler(
        UserSession phoneUser,
        string billId,
        string tableId,
        string activityDevice);

    /// <summary>Kết quả in hóa đơn sau thanh toán từ điện thoại (chạy trên luồng UI máy quầy qua callback).</summary>
    public sealed class RemoteInvoicePrintResult
    {
        public bool Ok { get; set; }
        public string ErrorMessage { get; set; }
    }

    /// <summary>Callback in hóa đơn sau thanh toán do lớp UI cung cấp (chạy đồng bộ trên MainForm).</summary>
    public delegate RemoteInvoicePrintResult RemoteInvoicePrintHandler(
        UserSession phoneUser,
        IList<string> billIds,
        string activityDevice);

    /// <summary>
    /// Server HTTP nhúng cho Order từ xa (System.Net.HttpListener, nghe http://+:<cổng>/).
    /// Chạy hoàn toàn trên luồng nền (accept loop + ThreadPool), không chạm control WinForms.
    /// </summary>
    public sealed partial class RemoteOrderServer : IDisposable
    {
        public const string AccessDeniedMessage = "Chưa cài đặt mạng cho order từ xa. Bấm 'Cài đặt mạng'.";

        private readonly object _sync = new object();
        private readonly RemoteSessionStore _sessions = new RemoteSessionStore();
        private readonly RemoteIpLockout _lockout = new RemoteIpLockout();

        private HttpListener _listener;
        private Thread _acceptThread;
        private RemoteOrderRouter _router;
        private volatile bool _running;
        private volatile bool _stopping;
        private string _accessKey = "";
        private int _port = RemoteOrderSettings.DefaultPort;
        private string _lastError = "";
        private bool _portBusy;

        public event EventHandler DevicesChanged;
        public event EventHandler StateChanged;
        public event Action<string> TableChanged;

        public RemoteOrderServer()
        {
            _sessions.DevicesChanged += delegate { RaiseEvent(DevicesChanged); };
            _sessions.SessionRemoved += OnSessionRemoved;
            InitKds();
            InitCustomerDisplay();
            InitTv();
        }

        public bool IsRunning
        {
            get { return _running; }
        }

        public int Port
        {
            get { return _port; }
        }

        public string LastError
        {
            get { return _lastError; }
        }

        /// <summary>Lần Start gần nhất hỏng vì cổng đang bị phần mềm khác giữ.</summary>
        public bool PortBusy
        {
            get { return _portBusy; }
        }

        public bool Start(
            string databasePath,
            string storeName,
            int port,
            string accessKey,
            Func<string> themeCssProvider,
            out string errorMessage,
            out bool isAccessDenied)
        {
            return Start(databasePath, storeName, port, accessKey, themeCssProvider, null, out errorMessage, out isAccessDenied);
        }

        public bool Start(
            string databasePath,
            string storeName,
            int port,
            string accessKey,
            Func<string> themeCssProvider,
            RemoteKitchenPrintHandler kitchenPrintHandler,
            out string errorMessage,
            out bool isAccessDenied)
        {
            return Start(databasePath, storeName, port, accessKey, themeCssProvider, kitchenPrintHandler, null, out errorMessage, out isAccessDenied);
        }

        public bool Start(
            string databasePath,
            string storeName,
            int port,
            string accessKey,
            Func<string> themeCssProvider,
            RemoteKitchenPrintHandler kitchenPrintHandler,
            RemoteInvoicePrintHandler invoicePrintHandler,
            out string errorMessage,
            out bool isAccessDenied)
        {
            return Start(databasePath, storeName, port, accessKey, themeCssProvider, kitchenPrintHandler, invoicePrintHandler, null, out errorMessage, out isAccessDenied);
        }

        public bool Start(
            string databasePath,
            string storeName,
            int port,
            string accessKey,
            Func<string> themeCssProvider,
            RemoteKitchenPrintHandler kitchenPrintHandler,
            RemoteInvoicePrintHandler invoicePrintHandler,
            RemoteKitchenPrintHandler kitchenCancelHandler,
            out string errorMessage,
            out bool isAccessDenied)
        {
            return StartCore(
                databasePath, storeName, port, accessKey, themeCssProvider,
                kitchenPrintHandler, invoicePrintHandler, kitchenCancelHandler,
                "+", out errorMessage, out isAccessDenied);
        }

        /// <summary>Chạy máy chủ chỉ trên 127.0.0.1 phục vụ selftest (không cần URLACL quản trị).</summary>
        public bool StartLoopbackForTest(
            string databasePath,
            string storeName,
            int port,
            string accessKey,
            RemoteKitchenPrintHandler kitchenPrintHandler,
            RemoteInvoicePrintHandler invoicePrintHandler,
            RemoteKitchenPrintHandler kitchenCancelHandler,
            out string errorMessage)
        {
            bool denied;
            return StartCore(
                databasePath, storeName, port, accessKey, null,
                kitchenPrintHandler, invoicePrintHandler, kitchenCancelHandler,
                "127.0.0.1", out errorMessage, out denied);
        }

        private bool StartCore(
            string databasePath,
            string storeName,
            int port,
            string accessKey,
            Func<string> themeCssProvider,
            RemoteKitchenPrintHandler kitchenPrintHandler,
            RemoteInvoicePrintHandler invoicePrintHandler,
            RemoteKitchenPrintHandler kitchenCancelHandler,
            string prefixHost,
            out string errorMessage,
            out bool isAccessDenied)
        {
            errorMessage = "";
            isAccessDenied = false;
            _portBusy = false;

            if (string.IsNullOrWhiteSpace(databasePath))
            {
                errorMessage = "Chưa có đường dẫn cơ sở dữ liệu.";
                _lastError = errorMessage;
                RaiseEvent(StateChanged);
                return false;
            }

            if (SharedShop.ServerOnly(databasePath) != null)
            {
                errorMessage = SharedShop.ServerOnlyMessage;
                _lastError = errorMessage;
                RaiseEvent(StateChanged);
                return false;
            }

            int normalizedPort = RemoteOrderSettings.NormalizePort(port);
            Stop();

            lock (_sync)
            {
                _accessKey = (accessKey ?? "").Trim();
                _port = normalizedPort;
                _stopping = false;

                var listener = new HttpListener();
                listener.Prefixes.Add("http://" + prefixHost + ":" + normalizedPort + "/");

                try
                {
                    listener.Start();
                }
                catch (HttpListenerException ex)
                {
                    try { listener.Close(); } catch { }
                    if (ex.ErrorCode == 5)
                    {
                        isAccessDenied = true;
                        errorMessage = AccessDeniedMessage;
                    }
                    else if (ex.ErrorCode == 183 || ex.ErrorCode == 32)
                    {
                        _portBusy = true;
                        errorMessage = "Cổng " + normalizedPort + " đang được phần mềm khác sử dụng. Hãy chọn cổng khác.";
                    }
                    else
                    {
                        errorMessage = "Máy quầy chưa nhận được kết nối từ điện thoại: " + UserError.Text(ex);
                    }
                    _lastError = errorMessage;
                    _running = false;
                    RaiseEvent(StateChanged);
                    return false;
                }
                catch (Exception ex)
                {
                    try { listener.Close(); } catch { }
                    errorMessage = "Máy quầy chưa nhận được kết nối từ điện thoại: " + UserError.Text(ex);
                    _lastError = errorMessage;
                    _running = false;
                    RaiseEvent(StateChanged);
                    return false;
                }

                _kdsRouter = CreateKdsRouter(databasePath, storeName);
                _cdRouter = CreateCustomerDisplayRouter(databasePath, storeName);
                _tvRouter = CreateTvRouter(databasePath, storeName);
                _router = new RemoteOrderRouter(
                    databasePath,
                    storeName,
                    () => _accessKey,
                    themeCssProvider,
                    _sessions,
                    _lockout,
                    kitchenPrintHandler,
                    RaiseTableChanged,
                    invoicePrintHandler,
                    _kdsRouter,
                    _cdRouter,
                    _tvRouter,
                    kitchenCancelHandler);
                _listener = listener;
                _lastError = "";
                _running = true;

                _acceptThread = new Thread(AcceptLoop)
                {
                    Name = "KazukoRemoteOrderListener",
                    IsBackground = true
                };
                _acceptThread.Start(listener);
            }

            RaiseEvent(StateChanged);
            return true;
        }

        public void Stop()
        {
            HttpListener toClose;
            bool wasRunning;

            lock (_sync)
            {
                wasRunning = _running;
                _stopping = true;
                _running = false;
                toClose = _listener;
                _listener = null;
                _router = null;
                _kdsRouter = null;
                _cdRouter = null;
                CleanupTvOnStop();
            }

            if (toClose != null)
            {
                try { toClose.Stop(); } catch { }
                try { toClose.Close(); } catch { }
            }

            _sessions.ClearAll();

            if (wasRunning)
                RaiseEvent(StateChanged);
        }

        /// <summary>Đổi mã kết nối: mọi phiên đang kết nối bị xóa ngay lập tức.</summary>
        public void UpdateAccessKey(string newAccessKey)
        {
            lock (_sync)
            {
                _accessKey = (newAccessKey ?? "").Trim();
            }
            _sessions.ClearAll(true);
            _lockout.Clear();
        }

        public List<RemoteDeviceInfo> ListDevices()
        {
            return _sessions.ListDevices();
        }

        public bool DisconnectDevice(string sessionId)
        {
            return _sessions.RevokeById(sessionId) != null;
        }

        private void AcceptLoop(object state)
        {
            var listener = (HttpListener)state;
            while (!_stopping)
            {
                HttpListenerContext ctx;
                try
                {
                    ctx = listener.GetContext();
                }
                catch (HttpListenerException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (InvalidOperationException)
                {
                    break;
                }

                RemoteOrderRouter router = _router;
                if (router == null || _stopping)
                {
                    try { ctx.Response.Abort(); } catch { }
                    continue;
                }

                ThreadPool.QueueUserWorkItem(DispatchContext, new DispatchItem(router, ctx));
            }
        }

        private sealed class DispatchItem
        {
            public readonly RemoteOrderRouter Router;
            public readonly HttpListenerContext Context;
            public DispatchItem(RemoteOrderRouter router, HttpListenerContext context)
            {
                Router = router;
                Context = context;
            }
        }

        private static void DispatchContext(object state)
        {
            var item = (DispatchItem)state;
            try
            {
                item.Router.Handle(item.Context);
            }
            catch
            {
                try { item.Context.Response.Abort(); } catch { }
            }
        }

        private void OnSessionRemoved(RemoteSession session)
        {
            if (session == null || session.User == null)
                return;
            string heldTableId = session.HeldTableId;
            if (string.IsNullOrEmpty(heldTableId))
                return;
            try
            {
                var svc = new TableService(session.User) { HolderMachine = RemoteOrderRouter.HolderMachineOf(session) };
                svc.UnlockTable(heldTableId);
            }
            catch
            {
            }
            RaiseTableChanged(heldTableId);
        }

        private void RaiseTableChanged(string tableId)
        {
            Action<string> h = TableChanged;
            if (h != null && !string.IsNullOrEmpty(tableId))
            {
                try { h(tableId); }
                catch { }
            }
        }

        private void RaiseEvent(EventHandler handler)
        {
            if (handler != null)
            {
                try { handler(this, EventArgs.Empty); }
                catch { }
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
