using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.Services
{
    public sealed class EInvoiceAutoNeedsManualAlert
    {
        public string BillId { get; set; }
        public string BillNumber { get; set; }
        public string Reason { get; set; }
    }

    public sealed class EInvoiceAutoChangedEventArgs : EventArgs
    {
        public int NeedsManualCount { get; set; }
        public List<EInvoiceAutoNeedsManualAlert> NewNeedsManual { get; set; }
    }

    /// <summary>
    /// Luồng nền xử lý hàng đợi HĐĐT tự động (docs/specs/hddt-tu-dong/nghiep-vu.md §4, §6).
    /// Chạy tuần tự trên một luồng nền riêng, chỉ gọi các hàm sẵn có của <see cref="EInvoiceService"/>,
    /// không chạm control giao diện và không tạo file _HDDT.FDB nếu chưa có.
    /// </summary>
    public sealed partial class EInvoiceAutoQueue : IDisposable
    {
        private readonly object _sync = new object();
        private string _databasePath;
        private UserSession _session;
        private UserSession _autoActor;
        private Thread _worker;
        private ManualResetEvent _stopEvent;
        private AutoResetEvent _wakeEvent;
        private volatile bool _running;
        private int _lastNeedsManualCount = -1;

        public event EventHandler<EInvoiceAutoChangedEventArgs> Changed;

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
                _autoActor = EInvoiceAutoRules.AutoActor(session);
                _stopEvent = new ManualResetEvent(false);
                _wakeEvent = new AutoResetEvent(false);
                _lastNeedsManualCount = -1;
                _running = true;
                EInvoiceAutoSignal.Register(Wake);
                _worker = new Thread(RunLoop)
                {
                    IsBackground = true,
                    Name = "EInvoiceAutoQueue"
                };
                _worker.Start();
            }
        }

        public void Wake()
        {
            AutoResetEvent wake;
            lock (_sync)
                wake = _running ? _wakeEvent : null;
            if (wake == null)
                return;
            try
            {
                wake.Set();
            }
            catch (ObjectDisposedException)
            {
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
            EInvoiceAutoSignal.Unregister(Wake);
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
            int intervalMs = EInvoiceAutoRules.PollIntervalSeconds * 1000;
            while (_running)
            {
                try
                {
                    RunOnce(DbHelper.Now());
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning("Lỗi vòng hàng đợi HĐĐT tự động: " + ex.Message);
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
                    int signaled = WaitHandle.WaitAny(handles, intervalMs);
                    if (signaled == 0)
                        return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
            }
        }

        /// <summary>Chạy một vòng dò bill mới và xử lý tối đa 20 dòng đến hạn (nghiep-vu §4).</summary>
        public void RunOnce(DateTime now)
        {
            RunOnceCore(now, true);
        }

        /// <summary>Chạy đúng một vòng đồng bộ không cần mở luồng nền (dùng cho kiểm thử).</summary>
        public void RunOnceFor(string databasePath, UserSession session, DateTime now)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || session == null)
                return;
            lock (_sync)
            {
                _databasePath = databasePath;
                _session = session;
                _autoActor = EInvoiceAutoRules.AutoActor(session);
            }
            RunOnceCore(now, false);
        }

        private void RunOnceCore(DateTime now, bool respectRunning)
        {
            // Đang khóa thì bỏ lượt, mở khóa là chạy tiếp (theo-kivaro/nghiep-vu.md §3).
            // Gói không có HĐĐT cũng vậy: hàng chờ giữ nguyên, nâng gói là xuất tiếp.
            if (LicenseGate.IsBlocked || !FeatureGate.Has(FeaturePart.Hddt))
                return;
            string dbPath = _databasePath;
            if (string.IsNullOrEmpty(dbPath))
                return;
            string einvPath = EInvoiceStore.PathFor(dbPath);
            if (!File.Exists(einvPath))
                return;

            var svc = new EInvoiceService(dbPath);
            var einvRepo = new EInvoiceRepository(svc.EInvoiceFilePath);
            var autoRepo = new EInvoiceAutoRepository(svc.EInvoiceFilePath);
            var billRepo = new EInvoiceBillRepository(dbPath);
            bool anyChange = ReconcileManualCompletions(dbPath, autoRepo, now, respectRunning);

            List<EInvoiceConnection> conns = svc.LoadConnections();
            List<EInvoiceConnection> autoConns = conns.Where(EInvoiceAutoRules.IsConnectionAutoEnabled).ToList();
            List<EInvoiceConnection> publishingConns = conns.Where(EInvoiceAutoRules.IsConnectionPublishingEnabled).ToList();
            if (publishingConns.Count == 0 && autoConns.Count == 0)
            {
                NotifyIfChanged(autoRepo, new List<EInvoiceAutoNeedsManualAlert>(), anyChange);
                return;
            }

            if (autoConns.Count > 0 && ScanEligibleBills(billRepo, einvRepo, autoRepo, conns, autoConns, now, respectRunning))
                anyChange = true;

            EInvoiceAutoQueueFilter filter = BuildQueueFilter(conns, autoConns, publishingConns);
            List<EInvoiceAutoItem> due = autoRepo.LoadDueWaiting(now, EInvoiceAutoRules.BatchLimit, filter);
            var pausedStores = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var newlyNeedsManual = new List<EInvoiceAutoNeedsManualAlert>();

            foreach (EInvoiceAutoItem item in due)
            {
                if (respectRunning && !_running)
                    break;
                EInvoiceConnection effConn = EInvoiceAutoRules.ResolveActiveConnection(conns, item.StoreId);
                if (!EInvoiceAutoRules.CanQueueProcessItem(item, effConn))
                    continue;
                string storeKey = item.StoreId ?? "";
                if (pausedStores.Contains(storeKey))
                    continue;

                try
                {
                    if (ProcessOneItem(svc, autoRepo, billRepo, item, now, newlyNeedsManual, pausedStores, storeKey))
                        anyChange = true;
                }
                catch (Exception ex)
                {
                    anyChange = true;
                    HandleUnexpectedItemError(autoRepo, item, ex, now, newlyNeedsManual);
                }
            }

            NotifyIfChanged(autoRepo, newlyNeedsManual, anyChange);
        }

        private static EInvoiceAutoQueueFilter BuildQueueFilter(
            List<EInvoiceConnection> allConns,
            List<EInvoiceConnection> autoConns,
            List<EInvoiceConnection> publishingConns)
        {
            bool hasGlobalAuto = autoConns.Any(c => string.IsNullOrEmpty(c.StoreId));
            bool hasGlobalPub = publishingConns.Any(c => string.IsNullOrEmpty(c.StoreId));
            return new EInvoiceAutoQueueFilter
            {
                IncludeAuto = autoConns.Count > 0,
                AutoAllStores = hasGlobalAuto,
                AutoAllowedStoreIds = hasGlobalAuto
                    ? null
                    : autoConns.Select(c => c.StoreId ?? "").Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                AutoExcludedStoreIds = hasGlobalAuto
                    ? allConns.Where(c => c.IsActive && !string.IsNullOrEmpty(c.StoreId) && !EInvoiceAutoRules.IsConnectionAutoEnabled(c))
                        .Select(c => c.StoreId).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                    : null,
                IncludePaymentDialog = publishingConns.Count > 0,
                PaymentAllStores = hasGlobalPub,
                PaymentAllowedStoreIds = hasGlobalPub
                    ? null
                    : publishingConns.Select(c => c.StoreId ?? "").Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                PaymentExcludedStoreIds = hasGlobalPub
                    ? allConns.Where(c => c.IsActive && !string.IsNullOrEmpty(c.StoreId) && !EInvoiceAutoRules.IsConnectionPublishingEnabled(c))
                        .Select(c => c.StoreId).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                    : null
            };
        }

        private bool ReconcileManualCompletions(string dbPath, EInvoiceAutoRepository autoRepo, DateTime now, bool respectRunning)
        {
            bool changed = false;
            foreach (EInvoiceAutoItem it in autoRepo.LoadNeedsManual())
            {
                if (respectRunning && !_running)
                    break;
                EInvoiceRecord holding = EInvoiceService.FindHoldingRecord(dbPath, it.BillId);
                if (holding != null && (holding.Status == EInvoiceStatus.Succeeded || holding.Status == EInvoiceStatus.Replaced))
                {
                    it.State = EInvoiceAutoState.Done;
                    it.RecordId = holding.Id;
                    it.NextRetryAt = null;
                    it.Reason = null;
                    it.ModifiedAt = now;
                    autoRepo.Update(it);
                    changed = true;
                }
            }
            return changed;
        }

        private bool ScanEligibleBills(
            EInvoiceBillRepository billRepo,
            EInvoiceRepository einvRepo,
            EInvoiceAutoRepository autoRepo,
            List<EInvoiceConnection> allConns,
            List<EInvoiceConnection> autoConns,
            DateTime now,
            bool respectRunning)
        {
            bool added = false;
            HashSet<string> queuedIds = autoRepo.LoadAllBillIds();
            HashSet<string> holdingIds = einvRepo.LoadHoldingBillIds();
            List<string> activeSpecificStores = allConns
                .Where(c => c.IsActive && !string.IsNullOrEmpty(c.StoreId))
                .Select(c => c.StoreId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (EInvoiceConnection c in autoConns)
            {
                if (respectRunning && !_running)
                    break;
                List<EInvoiceBillSummary> bills = string.IsNullOrEmpty(c.StoreId)
                    ? billRepo.ListEligiblePaidBillsSince(c.AutoSince.Value, "", activeSpecificStores)
                    : billRepo.ListEligiblePaidBillsSince(c.AutoSince.Value, c.StoreId, null);

                foreach (EInvoiceBillSummary b in bills)
                {
                    if (respectRunning && !_running)
                        break;
                    if (string.IsNullOrEmpty(b.Id) || queuedIds.Contains(b.Id) || holdingIds.Contains(b.Id))
                        continue;
                    bool ins = autoRepo.InsertIfMissing(new EInvoiceAutoItem
                    {
                        BillId = b.Id,
                        StoreId = b.StoreId ?? "",
                        State = EInvoiceAutoState.Waiting,
                        Attempts = 0,
                        NextRetryAt = now,
                        CreatedAt = now,
                        ModifiedAt = now
                    });
                    queuedIds.Add(b.Id);
                    if (ins)
                        added = true;
                }
            }
            return added;
        }

        private void NotifyIfChanged(
            EInvoiceAutoRepository autoRepo,
            List<EInvoiceAutoNeedsManualAlert> newAlerts,
            bool anyChange)
        {
            int count = autoRepo.CountNeedsManual();
            if (count == _lastNeedsManualCount && newAlerts.Count == 0 && !anyChange)
                return;
            _lastNeedsManualCount = count;
            EventHandler<EInvoiceAutoChangedEventArgs> h = Changed;
            if (h == null)
                return;
            try
            {
                h(this, new EInvoiceAutoChangedEventArgs
                {
                    NeedsManualCount = count,
                    NewNeedsManual = newAlerts
                });
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("Lỗi sự kiện Changed hàng đợi HĐĐT: " + ex.Message);
            }
        }
    }
}
