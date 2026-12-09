using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Remote;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần Màn hình phụ web (/cd/*) trên <see cref="RemoteOrderHost"/>:
    /// đồng bộ cờ bật/tắt web và khóa truy cập riêng từ customer-display.dat, bật máy chủ LAN dùng chung,
    /// đổi khóa, liệt kê và thu hồi thiết bị đã ghép.
    /// </summary>
    internal sealed partial class RemoteOrderHost
    {
        public event EventHandler CustomerDisplayDevicesChanged;

        private void SyncCustomerDisplayBeforeStart(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                return;
            try
            {
                var store = new CustomerDisplaySettingsStore(databasePath);
                CustomerDisplaySettings cfg = store.Load();
                if (cfg.WebEnabled && cfg.EnsureWebAccessKey())
                {
                    try { store.SaveSettingsPreserveDevices(cfg); }
                    catch { }
                }
                _server.ConfigureCustomerDisplay(databasePath, cfg.WebEnabled, cfg.WebAccessKey);
            }
            catch
            {
            }
        }

        public void ApplyCustomerDisplayWebSettings(string databasePath, CustomerDisplaySettings settings)
        {
            if (settings == null)
                return;
            _server.ConfigureCustomerDisplay(databasePath, settings.WebEnabled, settings.WebAccessKey);
            Raise(StateChanged);
        }

        public bool EnableServerForCustomerDisplay(
            UserSession session,
            CustomerDisplaySettings cdSettings,
            out string errorMessage,
            out bool isAccessDenied)
        {
            string dbPath = session != null ? (session.DatabasePath ?? "") : "";
            if (cdSettings != null)
            {
                cdSettings.WebEnabled = true;
                cdSettings.EnsureWebAccessKey();
                _server.ConfigureCustomerDisplay(dbPath, true, cdSettings.WebAccessKey);
            }

            RemoteOrderSettings cfg = GetSettingsSnapshot();
            cfg.Enabled = true;
            return ApplySettings(session, cfg, out errorMessage, out isAccessDenied);
        }

        public string RotateCustomerDisplayAccessKey(string databasePath)
        {
            string newKey = RemoteOrderSettings.GenerateAccessKey();
            var store = new CustomerDisplaySettingsStore(databasePath);
            store.RotateWebAccessKey(newKey);
            _server.RotateCustomerDisplayAccessKey(newKey);
            Raise(StateChanged);
            Raise(CustomerDisplayDevicesChanged);
            return newKey;
        }

        public List<CustomerDisplayDeviceInfo> ListCustomerDisplayDevices()
        {
            return _server.ListCustomerDisplayDevices();
        }

        public bool RevokeCustomerDisplayDevice(string deviceId)
        {
            return _server.RevokeCustomerDisplayDevice(deviceId);
        }

        public string BuildCustomerDisplayUrl(string autoDetectedIp, string accessKey)
        {
            RemoteOrderSettings cfg = GetSettingsSnapshot();
            string baseUrl = cfg.BuildBaseUrl(autoDetectedIp);
            if (baseUrl.Length == 0)
                return "";
            string key = (accessKey ?? "").Trim();
            return key.Length > 0 ? baseUrl + "/cd/?k=" + key : baseUrl + "/cd/";
        }

        public string BuildLocalCustomerDisplayUrl(string accessKey)
        {
            RemoteOrderSettings cfg = GetSettingsSnapshot();
            string baseUrl = "http://localhost:" + RemoteOrderSettings.NormalizePort(cfg.Port);
            string key = (accessKey ?? "").Trim();
            return key.Length > 0 ? baseUrl + "/cd/?k=" + key : baseUrl + "/cd/";
        }
    }
}
