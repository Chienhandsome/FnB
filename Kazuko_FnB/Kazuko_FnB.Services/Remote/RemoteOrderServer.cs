using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Server HTTP nhúng cho Order từ xa (System.Net.HttpListener, nghe http://+:<cổng>/).
    /// Chạy hoàn toàn trên luồng nền (accept loop + ThreadPool), không chạm control WinForms.
    /// </summary>
    public sealed class RemoteOrderServer : IDisposable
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

        public event EventHandler DevicesChanged;
        public event EventHandler StateChanged;

        public RemoteOrderServer()
        {
            _sessions.DevicesChanged += delegate { RaiseEvent(DevicesChanged); };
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

        public bool Start(
            string databasePath,
            string storeName,
            int port,
            string accessKey,
            Func<string> themeCssProvider,
            out string errorMessage,
            out bool isAccessDenied)
        {
            errorMessage = "";
            isAccessDenied = false;

            if (string.IsNullOrWhiteSpace(databasePath))
            {
                errorMessage = "Chưa có đường dẫn cơ sở dữ liệu.";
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
                listener.Prefixes.Add("http://+:" + normalizedPort + "/");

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
                        errorMessage = "Cổng " + normalizedPort + " đang được ứng dụng khác sử dụng. Hãy chọn cổng khác.";
                    }
                    else
                    {
                        errorMessage = "Không khởi động được server (mã " + ex.ErrorCode + "): " + ex.Message;
                    }
                    _lastError = errorMessage;
                    _running = false;
                    RaiseEvent(StateChanged);
                    return false;
                }
                catch (Exception ex)
                {
                    try { listener.Close(); } catch { }
                    errorMessage = "Không khởi động được server: " + ex.Message;
                    _lastError = errorMessage;
                    _running = false;
                    RaiseEvent(StateChanged);
                    return false;
                }

                _router = new RemoteOrderRouter(
                    databasePath,
                    storeName,
                    () => _accessKey,
                    themeCssProvider,
                    _sessions,
                    _lockout);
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
