using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Quản lý vòng đời server Order từ xa duy nhất trong phiên làm việc của app desktop:
    /// - Tự khởi động sau khi vào MainForm nếu remote-order.dat đang bật (lỗi không làm văng app).
    /// - Dừng sạch khi đăng xuất hoặc đóng app.
    /// - Cung cấp hàm sinh /theme.css từ ThemeManager hiện tại cho lớp Services.
    /// </summary>
    internal sealed class RemoteOrderHost
    {
        private static readonly RemoteOrderHost _instance = new RemoteOrderHost();
        public static RemoteOrderHost Instance { get { return _instance; } }

        private readonly object _sync = new object();
        private readonly RemoteOrderSettingsStore _store = new RemoteOrderSettingsStore();
        private readonly RemoteOrderServer _server = new RemoteOrderServer();

        private RemoteOrderSettings _settings;
        private string _databasePath = "";
        private string _storeName = "";
        private string _lastError = "";
        private bool _lastErrorAccessDenied;

        public event EventHandler StateChanged;
        public event EventHandler DevicesChanged;

        private RemoteOrderHost()
        {
            _settings = _store.Load();
            _server.DevicesChanged += delegate { Raise(DevicesChanged); };
            _server.StateChanged += delegate { Raise(StateChanged); };
        }

        public bool IsRunning
        {
            get { return _server.IsRunning; }
        }

        public int RunningPort
        {
            get { return _server.Port; }
        }

        public string LastError
        {
            get { return _lastError; }
        }

        public bool LastErrorAccessDenied
        {
            get { return _lastErrorAccessDenied; }
        }

        public RemoteOrderSettings GetSettingsSnapshot()
        {
            lock (_sync)
            {
                if (_settings == null)
                    _settings = _store.Load();
                return _settings.Clone();
            }
        }

        /// <summary>Khởi động server sau khi đăng nhập thành công nếu cấu hình đang bật. Không bao giờ ném ngoại lệ.</summary>
        public void StartIfEnabled(UserSession session)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return;
            try
            {
                RemoteOrderSettings cfg;
                lock (_sync)
                {
                    _databasePath = session.DatabasePath;
                    _storeName = ResolveStoreName(session);
                    _settings = _store.Load();
                    if (_settings.Enabled && _settings.EnsureAccessKey())
                    {
                        try { _store.Save(_settings); } catch { }
                    }
                    cfg = _settings.Clone();
                }

                if (!cfg.Enabled)
                {
                    _server.Stop();
                    _lastError = "";
                    _lastErrorAccessDenied = false;
                    Raise(StateChanged);
                    return;
                }

                string err;
                bool denied;
                bool ok = _server.Start(
                    _databasePath,
                    _storeName,
                    cfg.Port,
                    cfg.AccessKey,
                    ProvideThemeCss,
                    out err,
                    out denied);

                _lastError = ok ? "" : (err ?? "");
                _lastErrorAccessDenied = !ok && denied;
                Raise(StateChanged);
            }
            catch (Exception ex)
            {
                _lastError = "Lỗi khởi động server: " + ex.Message;
                _lastErrorAccessDenied = false;
                Raise(StateChanged);
            }
        }

        /// <summary>Lưu cấu hình và bật/tắt/khởi động lại server từ tab "Từ xa".</summary>
        public bool ApplySettings(UserSession session, RemoteOrderSettings updated, out string errorMessage, out bool isAccessDenied)
        {
            errorMessage = "";
            isAccessDenied = false;

            RemoteOrderSettings cfg = (updated ?? new RemoteOrderSettings()).Clone();
            cfg.Port = RemoteOrderSettings.NormalizePort(cfg.Port);
            if (cfg.Enabled)
                cfg.EnsureAccessKey();

            string dbPath;
            string storeName;
            lock (_sync)
            {
                if (session != null && !string.IsNullOrEmpty(session.DatabasePath))
                {
                    _databasePath = session.DatabasePath;
                    _storeName = ResolveStoreName(session);
                }
                dbPath = _databasePath;
                storeName = _storeName;
                _settings = cfg.Clone();
            }

            try
            {
                _store.Save(cfg);
            }
            catch (Exception ex)
            {
                errorMessage = "Không lưu được file cấu hình remote-order.dat: " + ex.Message;
                _lastError = errorMessage;
                Raise(StateChanged);
                return false;
            }

            if (!cfg.Enabled)
            {
                _server.Stop();
                _lastError = "";
                _lastErrorAccessDenied = false;
                Raise(StateChanged);
                return true;
            }

            bool ok = _server.Start(dbPath, storeName, cfg.Port, cfg.AccessKey, ProvideThemeCss, out errorMessage, out isAccessDenied);
            if (!ok)
            {
                // Giữ cấu hình khác nhưng trả Enabled về false để trạng thái công tắc khớp thực tế.
                cfg.Enabled = false;
                lock (_sync)
                {
                    _settings = cfg.Clone();
                }
                try { _store.Save(cfg); } catch { }
            }

            _lastError = ok ? "" : (errorMessage ?? "");
            _lastErrorAccessDenied = !ok && isAccessDenied;
            Raise(StateChanged);
            return ok;
        }

        /// <summary>Chỉ cập nhật IP chọn / nhập tay mà không cần khởi động lại server.</summary>
        public void SaveHostSelection(string selectedIp, string manualHost)
        {
            RemoteOrderSettings cfg;
            lock (_sync)
            {
                if (_settings == null)
                    _settings = _store.Load();
                _settings.SelectedIp = (selectedIp ?? "").Trim();
                _settings.ManualHost = (manualHost ?? "").Trim();
                cfg = _settings.Clone();
            }
            try { _store.Save(cfg); } catch { }
        }

        public string RotateAccessKey()
        {
            string newKey = RemoteOrderSettings.GenerateAccessKey();
            RemoteOrderSettings cfg;
            lock (_sync)
            {
                if (_settings == null)
                    _settings = _store.Load();
                _settings.AccessKey = newKey;
                cfg = _settings.Clone();
            }
            _store.Save(cfg);
            _server.UpdateAccessKey(newKey);
            Raise(StateChanged);
            return newKey;
        }

        public List<RemoteDeviceInfo> ListDevices()
        {
            return _server.ListDevices();
        }

        public bool DisconnectDevice(string sessionId)
        {
            return _server.DisconnectDevice(sessionId);
        }

        public void StopForSessionEnd()
        {
            try
            {
                _server.Stop();
            }
            catch
            {
            }
            _lastError = "";
            _lastErrorAccessDenied = false;
            Raise(StateChanged);
        }

        private static string ProvideThemeCss()
        {
            return RemoteOrderUi.BuildThemeCss(ThemeManager.Current);
        }

        private static string ResolveStoreName(UserSession session)
        {
            if (session != null && session.CurrentStore != null && !string.IsNullOrWhiteSpace(session.CurrentStore.Name))
                return session.CurrentStore.Name.Trim();
            return "KAZUKO F&B";
        }

        private void Raise(EventHandler h)
        {
            if (h != null)
            {
                try { h(this, EventArgs.Empty); }
                catch { }
            }
        }
    }
}
