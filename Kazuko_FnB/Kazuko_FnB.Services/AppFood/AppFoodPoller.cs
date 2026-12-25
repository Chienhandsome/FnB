using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.Services
{
    public sealed class AppFoodPollerChangedEventArgs : EventArgs
    {
        public List<AppFoodOrder> NewOrders { get; set; }
        public List<AppFoodOrder> PlatformCancelledAfterAccept { get; set; }
        public List<AppFoodOrder> AutoAcceptedOrders { get; set; }
        public bool ConnectionStateChanged { get; set; }
        public bool OrdersChanged { get; set; }

        public AppFoodPollerChangedEventArgs()
        {
            NewOrders = new List<AppFoodOrder>();
            PlatformCancelledAfterAccept = new List<AppFoodOrder>();
            AutoAcceptedOrders = new List<AppFoodOrder>();
        }

        public bool HasAnyChange
        {
            get
            {
                return OrdersChanged
                    || ConnectionStateChanged
                    || NewOrders.Count > 0
                    || PlatformCancelledAfterAccept.Count > 0
                    || AutoAcceptedOrders.Count > 0;
            }
        }
    }

    /// <summary>
    /// Luồng nền hỏi đơn AppFood định kỳ (docs/specs/appfood-polling/nghiep-vu.md §3–§7).
    /// Chạy trên <see cref="Thread"/> nền, không đụng control WinForms, không tự tạo file _APPFOOD.FDB nếu chưa có.
    /// Mỗi nền tảng Bật + Tự động có nhịp riêng theo chu kỳ cấu hình và chạy tuần tự (không song song cùng nền tảng).
    /// </summary>
    public sealed partial class AppFoodPoller : IDisposable
    {
        private sealed class PlatformSchedule
        {
            public DateTime NextPollAt;
            public int CurrentBackoffSeconds;
            public int ConsecutiveErrors;
            public string LastLoggedErrorKey;
            public string LastConfigFingerprint;
            public AppFoodConnState? LastObservedState;
        }

        private const int LoopSliceMs = 2000;

        private readonly object _sync = new object();
        private readonly Dictionary<string, PlatformSchedule> _schedules = new Dictionary<string, PlatformSchedule>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DateTime> _autoAcceptCooldown = new Dictionary<string, DateTime>(StringComparer.Ordinal);

        private string _databasePath;
        private UserSession _session;
        private Thread _worker;
        private ManualResetEvent _stopEvent;
        private AutoResetEvent _wakeEvent;
        private volatile bool _running;
        private volatile bool _pollNowRequested;
        private bool _schemaChecked;

        public event EventHandler<AppFoodPollerChangedEventArgs> Changed;

        public bool IsRunning
        {
            get { return _running; }
        }

        public void Start(string databasePath, UserSession session)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || session == null || SharedShop.ServerOnly(databasePath) != null)
                return;
            lock (_sync)
            {
                StopLocked();
                _databasePath = databasePath;
                _session = session;
                _schemaChecked = false;
                _schedules.Clear();
                _autoAcceptCooldown.Clear();
                _stopEvent = new ManualResetEvent(false);
                _wakeEvent = new AutoResetEvent(false);
                _pollNowRequested = true;
                _running = true;
                AppFoodPollerSignal.RegisterPollNow(PollNow);
                _worker = new Thread(RunLoop)
                {
                    IsBackground = true,
                    Name = "AppFoodPoller"
                };
                _worker.Start();
            }
        }

        /// <summary>Đánh thức luồng nền để hỏi ngay mọi nền tảng Tự động (an toàn đa luồng).</summary>
        public void PollNow()
        {
            AutoResetEvent wake;
            lock (_sync)
            {
                if (!_running)
                    return;
                _pollNowRequested = true;
                wake = _wakeEvent;
            }
            if (wake != null)
            {
                try { wake.Set(); }
                catch (ObjectDisposedException) { }
            }
        }

        public void Stop()
        {
            lock (_sync)
                StopLocked();
        }

        public void Dispose()
        {
            Stop();
        }

        private void StopLocked()
        {
            _running = false;
            AppFoodPollerSignal.UnregisterPollNow(PollNow);
            ManualResetEvent stop = _stopEvent;
            AutoResetEvent wake = _wakeEvent;
            Thread worker = _worker;
            _stopEvent = null;
            _wakeEvent = null;
            _worker = null;
            if (stop != null)
            {
                try { stop.Set(); }
                catch (ObjectDisposedException) { }
            }
            if (worker != null && worker.IsAlive && Thread.CurrentThread != worker)
            {
                try { worker.Join(500); }
                catch { }
            }
            if (stop != null)
            {
                try { stop.Dispose(); }
                catch { }
            }
            if (wake != null)
            {
                try { wake.Dispose(); }
                catch { }
            }
        }

        private void RunLoop()
        {
            while (_running)
            {
                try
                {
                    bool pollNow = _pollNowRequested;
                    _pollNowRequested = false;
                    RunTick(DateTime.Now, pollNow);
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning("Lỗi vòng polling AppFood: " + ex.Message);
                }

                WaitHandle[] handles;
                lock (_sync)
                {
                    if (!_running || _stopEvent == null || _wakeEvent == null)
                        return;
                    handles = new WaitHandle[] { _stopEvent, _wakeEvent };
                }
                try
                {
                    int signaled = WaitHandle.WaitAny(handles, LoopSliceMs);
                    if (signaled == 0)
                        return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
            }
        }

        /// <summary>Chạy đồng bộ đúng 1 nhịp kiểm tra không mở luồng nền (dành cho selftest).</summary>
        public void RunSingleTickForTest(string databasePath, UserSession session, DateTime now, bool pollNow)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || session == null)
                return;
            lock (_sync)
            {
                StopLocked();
                _databasePath = databasePath;
                _session = session;
                _schemaChecked = false;
                _schedules.Clear();
                _autoAcceptCooldown.Clear();
                _running = true;
            }
            try
            {
                RunTick(now, pollNow);
            }
            finally
            {
                _running = false;
            }
        }

        /// <summary>Chạy một nhịp kiểm tra mọi nền tảng Bật + Tự động (cũng gọi được trực tiếp để kiểm tra).</summary>
        public void RunTick(DateTime now, bool pollNow)
        {
            // Đang khóa thì không nhận đơn, mở khóa là chạy tiếp (theo-kivaro/nghiep-vu.md §3).
            if (LicenseGate.IsBlocked || !FeatureGate.Has(FeaturePart.AppFood))
                return;
            string dbPath = _databasePath;
            UserSession session = _session;
            if (string.IsNullOrEmpty(dbPath) || session == null)
                return;

            string appFoodPath = AppFoodStore.PathFor(dbPath);
            if (!File.Exists(appFoodPath))
                return;

            if (!_schemaChecked)
            {
                AppFoodStore.EnsureCreated(dbPath);
                _schemaChecked = true;
            }

            var svc = new AppFoodService(session);
            var repo = new AppFoodRepository(appFoodPath);
            List<AppFoodConnection> allConns = svc.LoadAllSavedConnections();
            var evt = new AppFoodPollerChangedEventArgs();

            Dictionary<string, AppFoodProduct> productById = null;

            foreach (AppFoodConnection c in allConns)
            {
                if (!_running)
                    break;
                if (!c.Enabled || !c.Automatic)
                    continue;

                string key = ((int)c.Platform) + "|" + (c.StoreId ?? "");
                PlatformSchedule sched = GetOrCreateSchedule(key, c, now);
                IAppFoodProvider provider = AppFoodProviderRegistry.Get(c.Platform);

                if (!provider.Supported)
                {
                    if (c.ConnState != AppFoodConnState.Unsupported)
                    {
                        repo.SaveConnectionSyncState(c.Platform, c.StoreId, null, false,
                            AppFoodConnState.Unsupported, "Chưa hỗ trợ chế độ Tự động.", c.LastOkAt, null);
                        evt.ConnectionStateChanged = true;
                    }
                    continue;
                }

                if (c.ConnState == AppFoodConnState.AuthError)
                {
                    if (sched.LastObservedState != AppFoodConnState.AuthError)
                    {
                        sched.LastObservedState = AppFoodConnState.AuthError;
                        evt.ConnectionStateChanged = true;
                    }
                    continue;
                }

                List<AppFoodOrder> activeOrders = null;
                bool due = pollNow || now >= sched.NextPollAt;
                if (due)
                {
                    if (productById == null)
                        productById = LoadProductMap(svc);
                    activeOrders = PollOnePlatform(repo, c, provider, sched, productById, now, evt);
                }
                else if (c.DisconnectedSince.HasValue && c.ConnState != AppFoodConnState.Disconnected)
                {
                    AppFoodConnState checkState = AppFoodSyncRules.ComputeConnState(
                        c.Enabled, c.Automatic, true, AppFoodCallKind.Unknown, c.DisconnectedSince, now);
                    if (checkState == AppFoodConnState.Disconnected)
                    {
                        repo.SaveConnectionSyncState(c.Platform, c.StoreId, null, false,
                            AppFoodConnState.Disconnected, c.LastError, c.LastOkAt, c.DisconnectedSince);
                        sched.LastObservedState = AppFoodConnState.Disconnected;
                        evt.ConnectionStateChanged = true;
                    }
                }

                if (_running && c.AutoAccept && c.ConnState != AppFoodConnState.AuthError)
                {
                    if (activeOrders == null)
                        activeOrders = repo.LoadActiveOrdersWithLines(c.Platform);
                    ProcessAutoAccept(svc, c, activeOrders, now, evt);
                }
            }

            if (evt.HasAnyChange)
                RaiseChanged(evt);
        }

        private void RaiseChanged(AppFoodPollerChangedEventArgs args)
        {
            EventHandler<AppFoodPollerChangedEventArgs> h = Changed;
            if (h == null)
                return;
            try
            {
                h(this, args);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("Lỗi sự kiện Changed của AppFoodPoller: " + ex.Message);
            }
        }
    }
}
