using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.Remote;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần KDS trên <see cref="RemoteOrderHost"/>: quản lý khóa KDS độc lập với khóa Order từ xa,
    /// bật máy chủ LAN cho KDS, liệt kê và thu hồi thiết bị KDS.
    /// </summary>
    internal sealed partial class RemoteOrderHost
    {
        public event EventHandler KdsDevicesChanged;

        /// <summary>Đảm bảo đã có khóa KDS (sinh mới và lưu vào remote-order.dat nếu chưa có).</summary>
        public string EnsureKdsAccessKey()
        {
            RemoteOrderSettings cfg;
            bool created;
            lock (_sync)
            {
                if (_settings == null)
                    _settings = _store.Load();
                created = _settings.EnsureKdsAccessKey();
                cfg = _settings.Clone();
            }
            if (created)
            {
                try { _store.Save(cfg); }
                catch { }
            }
            _server.SetKdsAccessKey(cfg.KdsAccessKey);
            return cfg.KdsAccessKey;
        }

        /// <summary>Đổi khóa KDS mới (chỉ xóa thiết bị KDS, không đụng khóa/phiên của Order từ xa).</summary>
        public string RotateKdsAccessKey()
        {
            string newKey = RemoteOrderSettings.GenerateAccessKey();
            RemoteOrderSettings cfg;
            lock (_sync)
            {
                if (_settings == null)
                    _settings = _store.Load();
                _settings.KdsAccessKey = newKey;
                cfg = _settings.Clone();
            }
            _store.Save(cfg);
            _server.UpdateKdsAccessKey(newKey);
            Raise(StateChanged);
            Raise(KdsDevicesChanged);
            return newKey;
        }

        /// <summary>
        /// Bật máy chủ LAN dùng chung Order từ xa (giữ nguyên cổng/IP/khóa Order từ xa) và sinh khóa KDS nếu chưa có.
        /// </summary>
        public bool EnableServerForKds(UserSession session, out string errorMessage, out bool isAccessDenied)
        {
            RemoteOrderSettings cfg = GetSettingsSnapshot();
            cfg.Enabled = true;
            cfg.EnsureKdsAccessKey();
            return ApplySettings(session, cfg, out errorMessage, out isAccessDenied);
        }

        public List<KdsDeviceInfo> ListKdsDevices()
        {
            return _server.ListKdsDevices();
        }

        public bool RevokeKdsDevice(string deviceId)
        {
            return _server.RevokeKdsDevice(deviceId);
        }
    }
}
