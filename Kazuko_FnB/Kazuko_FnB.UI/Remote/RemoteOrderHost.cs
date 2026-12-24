using System;
using System.Collections.Generic;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Quản lý vòng đời server Order từ xa duy nhất trong phiên làm việc của app desktop:
    /// - Tự khởi động sau khi vào MainForm nếu remote-order.dat đang bật (lỗi không làm văng app).
    /// - Dừng sạch khi đăng xuất hoặc đóng app.
    /// - Cung cấp hàm sinh /theme.css từ ThemeManager hiện tại cho lớp Services.
    /// </summary>
    internal sealed partial class RemoteOrderHost
    {
        private static readonly RemoteOrderHost _instance = new RemoteOrderHost();
        public static RemoteOrderHost Instance { get { return _instance; } }

        private readonly object _sync = new object();
        private readonly RemoteOrderSettingsStore _store = new RemoteOrderSettingsStore();
        private readonly RemoteOrderServer _server = new RemoteOrderServer();

        private RemoteOrderSettings _settings;
        private Control _uiHost;
        private string _databasePath = "";
        private string _storeName = "";
        private string _lastError = "";
        private bool _lastErrorAccessDenied;

        public event EventHandler StateChanged;
        public event EventHandler DevicesChanged;
        public static event Action<string> TableChanged;

        private RemoteOrderHost()
        {
            _settings = _store.Load();
            _server.SetKdsAccessKey(_settings.KdsAccessKey);
            _server.DevicesChanged += delegate { Raise(DevicesChanged); };
            _server.KdsDevicesChanged += delegate { Raise(KdsDevicesChanged); };
            _server.CustomerDisplayDevicesChanged += delegate { Raise(CustomerDisplayDevicesChanged); };
            _server.TvDevicesChanged += delegate { Raise(TvDevicesChanged); };
            _server.StateChanged += delegate { Raise(StateChanged); };
            _server.TableChanged += OnServerTableChanged;
        }

        public void AttachUiHost(Control host)
        {
            lock (_sync)
            {
                _uiHost = host;
            }
        }

        public void DetachUiHost(Control host)
        {
            lock (_sync)
            {
                if (host == null || ReferenceEquals(_uiHost, host))
                    _uiHost = null;
            }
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

                SyncCustomerDisplayBeforeStart(_databasePath);
                if (!cfg.Enabled)
                {
                    _server.Stop();
                    _lastError = "";
                    _lastErrorAccessDenied = false;
                    Raise(StateChanged);
                    return;
                }

                _server.SetKdsAccessKey(cfg.KdsAccessKey);
                string err;
                bool denied;
                bool ok = StartOnFreePort(_databasePath, _storeName, cfg, out err, out denied);

                _lastError = ok ? "" : (err ?? "");
                _lastErrorAccessDenied = !ok && denied;
                Raise(StateChanged);
            }
            catch (Exception ex)
            {
                _lastError = "Chưa bật được order từ xa: " + UserError.Text(ex);
                _lastErrorAccessDenied = false;
                Raise(StateChanged);
            }
        }

        /// <summary>
        /// Mở cổng đã lưu; cổng bận thì thử tiếp trong dải 8240–8260 (bo-cai.md §2). Đổi sang cổng nào thì lưu lại cổng đó
        /// để mã QR, KDS, TV và phần cài mạng cùng theo.
        /// </summary>
        private bool StartOnFreePort(string dbPath, string storeName, RemoteOrderSettings cfg, out string error, out bool accessDenied)
        {
            error = "";
            accessDenied = false;
            foreach (int port in RemoteOrderSettings.CandidatePorts(cfg.Port))
            {
                bool ok = _server.Start(dbPath, storeName, port, cfg.AccessKey, ProvideThemeCss,
                    HandleKitchenPrintOnUi, HandleInvoicePrintOnUi, out error, out accessDenied);
                if (!ok && _server.PortBusy)
                    continue;
                if (port != cfg.Port)
                    KeepPort(cfg, port);
                return ok;
            }
            if (RemoteOrderSettings.IsDefaultRange(cfg.Port))
                error = "Các cổng từ " + RemoteOrderSettings.DefaultPort + " đến " + RemoteOrderSettings.LastDefaultPort +
                    " đều đang bận. Hãy tắt bớt phần mềm khác hoặc nhập một cổng khác.";
            return false;
        }

        private void KeepPort(RemoteOrderSettings cfg, int port)
        {
            cfg.Port = port;
            RemoteOrderSettings saved;
            lock (_sync)
            {
                _settings.Port = port;
                saved = _settings.Clone();
            }
            try
            {
                _store.Save(saved);
            }
            catch (Exception ex)
            {
                UserError.WriteLog(ex);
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
                errorMessage = "Không lưu được cấu hình order từ xa: " + UserError.Text(ex);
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

            _server.SetKdsAccessKey(cfg.KdsAccessKey);
            SyncCustomerDisplayBeforeStart(dbPath);
            bool ok = StartOnFreePort(dbPath, storeName, cfg, out errorMessage, out isAccessDenied);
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
            return AppBrand.Name;
        }

        private RemoteKitchenResult HandleKitchenPrintOnUi(
            UserSession phoneUser,
            string billId,
            string tableId,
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
                return new RemoteKitchenResult { Ok = false, Message = "Máy quầy chưa sẵn sàng in." };
            }

            Func<RemoteKitchenResult> work = delegate
            {
                if (host.IsDisposed || host.Disposing)
                    return new RemoteKitchenResult { Ok = false, Message = "Máy quầy chưa sẵn sàng in." };

                var svc = new TableService(phoneUser);
                svc.ActivityDevice = activityDevice;
                svc.HolderMachine = TableHolder.PhoneMachine(activityDevice);

                KitchenPrintPlan plan = svc.BuildKitchenPrintPlan(
                    billId,
                    KitchenPrintCoordinator.LoadInstalledPrinters(),
                    KitchenPrintCoordinator.GetDefaultWindowsPrinter());
                if (!plan.Ok)
                {
                    string errMsg = !string.IsNullOrEmpty(plan.ErrorMessage)
                        ? plan.ErrorMessage
                        : ServicePrintConstants.KitchenNoItemToPrint;
                    return new RemoteKitchenResult { Ok = false, Message = errMsg };
                }

                var messages = new List<string>();
                Action<string> capture = delegate (string msg)
                {
                    if (!string.IsNullOrWhiteSpace(msg) && !messages.Contains(msg))
                        messages.Add(msg);
                };

                var output = new SilentRemotePrintOutputHandler(capture);
                var coordinator = new KitchenPrintCoordinator();
                bool ok = coordinator.ExecuteBatches(
                    host,
                    null,
                    svc,
                    dbPath,
                    phoneUser,
                    plan,
                    true,
                    output,
                    null,
                    capture);

                string finalMsg;
                if (messages.Count > 0)
                {
                    finalMsg = string.Join("\n", messages.ToArray());
                }
                else if (ok)
                {
                    finalMsg = plan.SkippedItemCount > 0
                        ? ("Đã gửi bếp (" + plan.SkippedItemCount + " món không thuộc trạm chế biến nên không in).")
                        : "Đã gửi bếp.";
                }
                else
                {
                    finalMsg = "Không thể in chế biến.";
                }

                return new RemoteKitchenResult
                {
                    Ok = ok,
                    Message = finalMsg,
                    PrintedBatchCount = coordinator.LastPrintedBatchCount,
                    SkippedItemCount = plan.SkippedItemCount
                };
            };

            try
            {
                if (host.InvokeRequired)
                    return (RemoteKitchenResult)host.Invoke(work);
                return work();
            }
            catch (ObjectDisposedException)
            {
                return new RemoteKitchenResult { Ok = false, Message = "Máy quầy chưa sẵn sàng in." };
            }
            catch (InvalidOperationException)
            {
                return new RemoteKitchenResult { Ok = false, Message = "Máy quầy chưa sẵn sàng in." };
            }
            catch (Exception ex)
            {
                return new RemoteKitchenResult { Ok = false, Message = "Không thể in chế biến: " + UserError.Text(ex) };
            }
        }

        private static void OnServerTableChanged(string tableId)
        {
            Action<string> h = TableChanged;
            if (h != null && !string.IsNullOrEmpty(tableId))
            {
                try { h(tableId); }
                catch { }
            }
        }

        private void Raise(EventHandler h)
        {
            if (h != null)
            {
                try { h(this, EventArgs.Empty); }
                catch { }
            }
        }

        /// <summary>
        /// In thật ra máy in nối với máy quầy qua WinFormsPrintOutputHandler nhưng gom thông báo lỗi về điện thoại
        /// thay vì bật hộp thoại modal chặn luồng UI máy quầy.
        /// </summary>
        private sealed class SilentRemotePrintOutputHandler : IPrintOutputHandler
        {
            private readonly WinFormsPrintOutputHandler _inner = new WinFormsPrintOutputHandler();
            private readonly Action<string> _capture;

            public SilentRemotePrintOutputHandler(Action<string> capture)
            {
                _capture = capture;
            }

            public void ShowPreview(IWin32Window owner, Report preparedReport, PrintTemplateRecord template, string title) { }

            public void PrintToPrinter(Report preparedReport, PrintTemplateRecord template, string printerName)
            {
                _inner.PrintToPrinter(preparedReport, template, printerName);
            }

            public string PromptSaveFile(IWin32Window owner, PrintActionKind exportKind, string defaultFileName) { return null; }
            public void ExportExcel(Report preparedReport, PrintTemplateRecord template, string filePath) { }
            public void ExportPdf(Report preparedReport, PrintTemplateRecord template, string filePath) { }
            public bool ConfirmOpenFile(IWin32Window owner, string filePath) { return false; }
            public void OpenFile(string filePath) { }

            public void ShowError(IWin32Window owner, string message)
            {
                if (_capture != null)
                    _capture(message);
            }

            public void ShowInfo(IWin32Window owner, string message)
            {
                if (_capture != null)
                    _capture(message);
            }
        }
    }
}
