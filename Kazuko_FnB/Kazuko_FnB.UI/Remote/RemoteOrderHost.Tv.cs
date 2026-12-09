using System;
using System.Collections.Generic;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Services.Tv;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần TV quảng cáo (/tv/*) trên <see cref="RemoteOrderHost"/>:
    /// cấp mã ghép 1 lần (15 phút), thu hồi TV, gửi lệnh Tải lại, lấy trạng thái runtime trong bộ nhớ
    /// và kiểm tra cảnh báo IP máy quầy đổi so với IP lúc ghép.
    /// </summary>
    internal sealed partial class RemoteOrderHost
    {
        public event EventHandler TvDevicesChanged;

        public TvPairCodeTicket IssueTvPairCode(string deviceId, string autoDetectedIp)
        {
            string hostIp = ResolveCurrentLanHost(autoDetectedIp);
            return _server.IssueTvPairCode(deviceId, hostIp);
        }

        public bool RevokeTvDevice(string databasePath, string deviceId)
        {
            string db = !string.IsNullOrWhiteSpace(databasePath) ? databasePath : GetCurrentDatabasePath();
            return _server.RevokeTvDevice(db, deviceId);
        }

        public void RequestTvReload(string deviceId)
        {
            _server.RequestTvReload(deviceId);
        }

        public Dictionary<string, TvDeviceRuntimeInfo> GetTvRuntimeSnapshots()
        {
            return _server.GetTvRuntimeSnapshots();
        }

        public void NotifyTvConfigChanged()
        {
            _server.NotifyTvConfigChanged();
        }

        public string ResolveCurrentLanHost(string autoDetectedIp)
        {
            RemoteOrderSettings cfg = GetSettingsSnapshot();
            string ip = (autoDetectedIp ?? "").Trim();
            if (ip.Length == 0)
            {
                try
                {
                    ip = RemoteNetworkHelper.GetDefaultIpv4(RemoteNetworkHelper.GetLocalIpv4Options());
                }
                catch
                {
                    ip = "";
                }
            }
            return cfg != null ? cfg.ResolveHost(ip) : ip;
        }

        public string BuildTvPairUrl(string autoDetectedIp, string pairCode)
        {
            RemoteOrderSettings cfg = GetSettingsSnapshot();
            int port = IsRunning ? RunningPort : RemoteOrderSettings.NormalizePort(cfg.Port);
            string host = ResolveCurrentLanHost(autoDetectedIp);
            if (string.IsNullOrWhiteSpace(host))
                return "";
            string code = (pairCode ?? "").Trim();
            string baseUrl = "http://" + host + ":" + port + "/tv/";
            return code.Length > 0 ? baseUrl + "?pair=" + Uri.EscapeDataString(code) : baseUrl;
        }

        public string BuildLocalTvPairUrl(string pairCode)
        {
            RemoteOrderSettings cfg = GetSettingsSnapshot();
            int port = IsRunning ? RunningPort : RemoteOrderSettings.NormalizePort(cfg.Port);
            string code = (pairCode ?? "").Trim();
            string baseUrl = "http://localhost:" + port + "/tv/";
            return code.Length > 0 ? baseUrl + "?pair=" + Uri.EscapeDataString(code) : baseUrl;
        }

        public TvIpMismatchResult CheckTvIpMismatch(string databasePath, string autoDetectedIp)
        {
            string db = !string.IsNullOrWhiteSpace(databasePath) ? databasePath : GetCurrentDatabasePath();
            if (string.IsNullOrWhiteSpace(db))
                return new TvIpMismatchResult();

            string currentHost = ResolveCurrentLanHost(autoDetectedIp);
            TvConfig cfg = new TvConfigStore(db).Load();
            return TvNetworkRules.CheckPairedIpMismatch(currentHost, cfg.Devices);
        }

        private string GetCurrentDatabasePath()
        {
            lock (_sync)
            {
                return _databasePath ?? "";
            }
        }
    }
}
