using System;
using System.Collections.Generic;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Tv;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Phần TV quảng cáo (/tv/*) trên <see cref="RemoteOrderServer"/>:
    /// quản lý mã ghép 1 lần, runtime trong bộ nhớ của từng TV và bộ khóa IP riêng cho /tv/*.
    /// Token TV tách biệt hoàn toàn với Order từ xa, KDS và màn hình phụ.
    /// </summary>
    public sealed partial class RemoteOrderServer
    {
        private readonly TvPairingManager _tvPairing = new TvPairingManager();
        private readonly TvDeviceRuntimeStore _tvRuntime = new TvDeviceRuntimeStore();
        private readonly RemoteIpLockout _tvLockout = new RemoteIpLockout();
        private TvRouter _tvRouter;
        private string _tvDatabasePath = "";

        public event EventHandler TvDevicesChanged;

        private void InitTv()
        {
            _tvRuntime.RuntimeChanged += delegate { RaiseEvent(TvDevicesChanged); };
        }

        private TvRouter CreateTvRouter(string databasePath, string storeName)
        {
            _tvDatabasePath = databasePath ?? "";
            return new TvRouter(
                _tvDatabasePath,
                storeName,
                CustomerDisplayHub.Instance,
                _tvPairing,
                _tvRuntime,
                _tvLockout,
                delegate { RaiseEvent(TvDevicesChanged); });
        }

        private void CleanupTvOnStop()
        {
            _tvRouter = null;
            _tvPairing.Clear();
        }

        public TvPairCodeTicket IssueTvPairCode(string deviceId, string serverIp)
        {
            return _tvPairing.CreatePairCode(deviceId, serverIp, DateTime.Now);
        }

        public bool RevokeTvDevice(string databasePath, string deviceId)
        {
            string id = (deviceId ?? "").Trim();
            if (id.Length == 0)
                return false;

            string db = !string.IsNullOrWhiteSpace(databasePath) ? databasePath : _tvDatabasePath;
            _tvPairing.InvalidateForDevice(id);
            _tvRuntime.ClearDevice(id);

            bool updated = false;
            if (!string.IsNullOrWhiteSpace(db))
            {
                new TvConfigStore(db).Update(cfg =>
                {
                    TvDevice d = TvService.FindDevice(cfg, id);
                    if (d != null)
                    {
                        d.TokenHash = "";
                        d.PairedIp = "";
                        d.LastSeenAt = null;
                        d.LastIp = "";
                        d.NowPlaying = "";
                        d.LastError = "";
                        updated = true;
                    }
                });
            }

            NotifyTvConfigChanged();
            RaiseEvent(TvDevicesChanged);
            return updated;
        }

        public void RequestTvReload(string deviceId)
        {
            _tvRuntime.RequestReload(deviceId);
        }

        public Dictionary<string, TvDeviceRuntimeInfo> GetTvRuntimeSnapshots()
        {
            return _tvRuntime.GetAllSnapshots();
        }

        public void NotifyTvConfigChanged()
        {
            TvRouter router;
            lock (_sync)
            {
                router = _tvRouter;
            }
            if (router != null)
                router.InvalidateConfigCache();
        }
    }
}
