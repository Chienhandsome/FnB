using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Theme;
using Microsoft.Win32;

namespace Kazuko_FnB.UI.CustomerDisplay
{
    /// <summary>
    /// Quản lý vòng đời cửa sổ màn hình phụ trên màn hình thứ 2 của máy quầy
    /// (docs/specs/man-hinh-phu/giao-dien.md §2):
    /// - Mở sau đăng nhập khi CoManHinhPhu = 30 và có ≥ 2 màn hình.
    /// - Theo dõi SystemEvents.DisplaySettingsChanged (cắm/rút màn hình khi đang chạy).
    /// - Đóng khi đăng xuất/thoát app hoặc khi tắt cờ CoManHinhPhu trong Cấu hình.
    /// - Đọc DB/file cấu hình ở luồng nền rồi BeginInvoke về luồng UI.
    /// </summary>
    internal sealed class CustomerDisplayScreenManager
    {
        private static readonly CustomerDisplayScreenManager _instance = new CustomerDisplayScreenManager();
        public static CustomerDisplayScreenManager Instance { get { return _instance; } }

        private readonly object _sync = new object();
        private Control _uiHost;
        private UserSession _session;
        private CustomerDisplayForm _form;
        private string _selectedScreenDevice = "";
        private bool _started;

        /// <summary>Chỉ dùng cho selftest mô phỏng số màn hình mà không mở cửa sổ thật trên màn 2.</summary>
        internal Func<Screen[]> ScreensProviderForTest { get; set; }
        internal bool IsWindowOpenForTest { get { return _form != null && !_form.IsDisposed && _form.Visible; } }
        internal bool IsStartedForTest { get { lock (_sync) return _started; } }

        public void Start(UserSession session, Control uiHost)
        {
            if (session == null || uiHost == null)
                return;

            bool hookEvents;
            lock (_sync)
            {
                _session = session;
                _uiHost = uiHost;
                hookEvents = !_started;
                _started = true;
            }

            if (hookEvents)
            {
                SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
                ThemeManager.ThemeChanged += OnThemeChanged;
                FeatureGate.Changed += OnFeaturesChanged;
            }

            RefreshFromConfig(session);
        }

        /// <summary>Nạp lại thông tin quán, logo, customer-display.dat và áp lại cờ mở/đóng cửa sổ màn 2.</summary>
        public void RefreshFromConfig(UserSession session = null)
        {
            UserSession activeSession;
            lock (_sync)
            {
                if (session != null)
                    _session = session;
                activeSession = _session;
            }
            if (activeSession == null || string.IsNullOrEmpty(activeSession.DatabasePath))
                return;

            string dbPath = activeSession.DatabasePath;
            CustomerDisplayThemeColors themeColors = CustomerDisplayThemeHelper.ToThemeColors(ThemeManager.Current);

            Task.Run(delegate
            {
                try
                {
                    CustomerDisplaySettings settings = new CustomerDisplaySettingsStore(dbPath).Load();
                    byte[] logoBytes;
                    CustomerDisplayStoreInfo store = CustomerDisplayThemeHelper.LoadStoreInfoAndLogo(dbPath, out logoBytes);

                    lock (_sync)
                    {
                        _selectedScreenDevice = settings.SelectedScreenDevice ?? "";
                    }

                    CustomerDisplayHub.Instance.SetDatabasePath(dbPath);
                    CustomerDisplayHub.Instance.Configure(store, settings, themeColors, logoBytes, true);
                    RemoteOrderHost.Instance.ApplyCustomerDisplayWebSettings(dbPath, settings);
                    PostToUi(ApplyWindowPolicyOnUi);
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning("CustomerDisplayScreenManager.RefreshFromConfig failed: " + ex.Message);
                }
            });
        }

        public void Stop()
        {
            bool wasStarted;
            lock (_sync)
            {
                wasStarted = _started;
                _started = false;
                _session = null;
            }

            if (wasStarted)
            {
                try { SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged; } catch { }
                try { ThemeManager.ThemeChanged -= OnThemeChanged; } catch { }
                FeatureGate.Changed -= OnFeaturesChanged;
            }

            try { CloseWindowOnUi(); } catch { }
            try { CustomerDisplayHub.Instance.ShowIdle(); } catch { }
            try { PoleDisplayWriter.Current.Stop(); } catch { }

            lock (_sync)
            {
                _uiHost = null;
            }
        }

        /// <summary>Chọn màn hình hiển thị mục tiêu (ưu tiên thiết bị đã lưu, mặc định màn đầu tiên không phải màn chính).</summary>
        public static Screen ResolveTargetScreen(Screen[] screens, string preferredDeviceName)
        {
            if (screens == null || screens.Length < 2)
                return null;

            string pref = (preferredDeviceName ?? "").Trim();
            if (pref.Length > 0)
            {
                for (int i = 0; i < screens.Length; i++)
                {
                    if (screens[i] != null && string.Equals(screens[i].DeviceName, pref, StringComparison.OrdinalIgnoreCase))
                        return screens[i];
                }
            }

            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i] != null && !screens[i].Primary)
                    return screens[i];
            }
            return screens[1];
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            PostToUi(ApplyWindowPolicyOnUi);
        }

        /// <summary>Đổi gói khi app đang mở: nạp lại để đóng hoặc mở cửa sổ màn 2 theo phần MANPHU, TV.</summary>
        private void OnFeaturesChanged(object sender, EventArgs e)
        {
            RefreshFromConfig();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            try
            {
                CustomerDisplayHub.Instance.UpdateTheme(CustomerDisplayThemeHelper.ToThemeColors(ThemeManager.Current));
            }
            catch
            {
            }
        }

        private void ApplyWindowPolicyOnUi()
        {
            bool started;
            string preferred;
            lock (_sync)
            {
                started = _started;
                preferred = _selectedScreenDevice;
            }
            if (!started)
            {
                CloseWindowOnUi();
                return;
            }

            bool enabled = SystemConfig.CoManHinhPhu && FeatureGate.Has(FeaturePart.ManPhu);
            Func<Screen[]> provider = ScreensProviderForTest;
            Screen[] screens = provider != null ? provider() : Screen.AllScreens;
            if (!enabled || screens == null || screens.Length < 2)
            {
                CloseWindowOnUi();
                return;
            }

            Screen target = ResolveTargetScreen(screens, preferred);
            if (target == null)
            {
                CloseWindowOnUi();
                return;
            }

            try
            {
                if (_form == null || _form.IsDisposed)
                {
                    _form = new CustomerDisplayForm(CustomerDisplayHub.Instance, false);
                    _form.PlaceOnScreen(target);
                    _form.Show();
                }
                else
                {
                    _form.PlaceOnScreen(target);
                    if (!_form.Visible)
                        _form.Show();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("CustomerDisplayScreenManager open/move window failed: " + ex.Message);
            }
        }

        private void CloseWindowOnUi()
        {
            CustomerDisplayForm form = _form;
            _form = null;
            if (form == null || form.IsDisposed)
                return;
            try
            {
                if (form.InvokeRequired && form.IsHandleCreated)
                    form.BeginInvoke((Action)delegate { try { if (!form.IsDisposed) { form.Close(); form.Dispose(); } } catch { } });
                else
                {
                    form.Close();
                    form.Dispose();
                }
            }
            catch
            {
            }
        }

        private void PostToUi(Action action)
        {
            Control host;
            lock (_sync)
                host = _uiHost;
            if (host == null || host.IsDisposed || host.Disposing || !host.IsHandleCreated)
                return;
            try
            {
                host.BeginInvoke((Action)delegate
                {
                    if (!host.IsDisposed && !host.Disposing)
                        action();
                });
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }
    }
}
