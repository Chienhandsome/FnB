using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.CustomerDisplay;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Điều phối vòng chạy chế độ POS cảm ứng (tham số --cam-ung):
    /// đăng nhập toàn màn hình -> sơ đồ bàn -> (Đóng) menu chính -> (Sử dụng dịch vụ) sơ đồ bàn mới;
    /// (Đăng xuất) quay lại đăng nhập; (Thoát khỏi hệ thống) thoát chương trình.
    /// Không bật tự sao lưu, máy chủ từ xa, HĐĐT tự động hay AppFood.
    /// </summary>
    internal static class TouchModeRunner
    {
        public const string TouchArg = "--cam-ung";
        public const string FeatureInProgressMessage = "Chức năng đang làm";
        public const string MissingDatabaseMessage = "Chưa có cơ sở dữ liệu cấu hình hợp lệ. Vui lòng thiết lập CSDL trước khi đăng nhập.";

        public static bool IsTouchArgs(string[] args)
        {
            if (args == null)
                return false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], TouchArg, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>Đọc tùy chọn size=RxC cho IScreenPreview trên các form cảm ứng.</summary>
        public static bool ParsePreviewSize(string option, out Size size)
        {
            size = Size.Empty;
            if (string.IsNullOrEmpty(option) || !option.StartsWith("size=", StringComparison.OrdinalIgnoreCase))
                return false;
            string raw = option.Substring(5).Trim();
            int sep = raw.IndexOf('x');
            if (sep < 0)
                sep = raw.IndexOf('X');
            if (sep <= 0 || sep >= raw.Length - 1)
                return false;
            int w, h;
            if (!int.TryParse(raw.Substring(0, sep), out w) || !int.TryParse(raw.Substring(sep + 1), out h))
                return false;
            if (w < 320 || h < 240)
                return false;
            size = new Size(w, h);
            return true;
        }

        /// <summary>Kiểm tra cấu hình CSDL hiện có (không tự đoán đường dẫn ngoài AppSettings).</summary>
        public static string ValidateDatabaseSettings(AppSettings settings)
        {
            if (settings == null)
                return MissingDatabaseMessage;
            if (settings.UseServer)
                return Data.KazukoConnection.Link == null ? ClientGate.NotPaired : null;
            string path = (settings.DatabasePath ?? "").Trim();
            if (path.Length == 0 || !File.Exists(path))
                return MissingDatabaseMessage;
            return null;
        }

        public static int Run(AppSettings settings)
        {
            // Mọi thông báo trong chế độ cảm ứng dùng hộp nút to (spec man-dot-1 §5).
            Msg.CustomOpenHandler = TouchMessageBox.ShowBox;
            try
            {
                LicenseMonitor.Start(settings);
                return LicenseMonitor.EnsureUnlocked() ? RunSessions(settings) : 0;
            }
            finally
            {
                Msg.CustomOpenHandler = null;
            }
        }

        private static int RunSessions(AppSettings settings)
        {
            bool firstRun = true;
            while (true)
            {
                UserSession session = null;
                string initialError = null;
                string dbError = ValidateDatabaseSettings(settings);
                string dbPath = null;
                if (firstRun && dbError == null && settings.AutoLogin && settings.RememberLogin)
                    dbError = SharedShopUi.FindDatabase(settings, out dbPath);

                if (firstRun && dbError == null && settings.AutoLogin && settings.RememberLogin
                    && !string.IsNullOrEmpty(settings.UserName))
                {
                    LoginResult r = new LoginService().Login(
                        dbPath,
                        settings.UserName,
                        settings.GetPassword() ?? "");
                    if (r.Success)
                        session = r.Session;
                    else
                        initialError = "Tự động đăng nhập không thành công: " + r.Message;
                }
                else if (dbError != null)
                {
                    initialError = dbError;
                }
                firstRun = false;

                if (session == null)
                {
                    using (var login = new TouchLoginForm(settings, initialError))
                    {
                        if (login.ShowDialog() != DialogResult.OK || login.Session == null)
                            return 0;
                        session = login.Session;
                    }
                }

                AppSession.Current = session;
                SystemConfig.Reload(session.DatabasePath);
                SharedShopUi.Start(session);
                LicenseUi.OnLoggedIn(session);
                if (!LicenseMonitor.EnsureUnlocked())
                    return 0;

                using (Control displayHost = CreateCustomerDisplayUiHost())
                {
                    StartCustomerDisplaySafe(session, displayHost);
                    EventHandler onLocked = delegate { StopCustomerDisplaySafe(); };
                    EventHandler onUnlocked = delegate { StartCustomerDisplaySafe(session, displayHost); };
                    LicenseMonitor.LockShown += onLocked;
                    LicenseMonitor.LockHidden += onUnlocked;
                    LicenseMonitor.EnablePrompts(true);
                    try
                    {
                        bool logout = false;
                        bool exitApp = false;
                        while (!logout && !exitApp)
                        {
                            if (TouchCounterRunner.RunCounterFirstStep(session, out logout))
                            {
                                if (LicenseMonitor.ExitRequested)
                                    return 0;
                                if (logout)
                                    break;
                            }
                            else
                            {
                                using (var mapForm = new TouchTableMapForm(session))
                                {
                                    LicenseMonitor.EnsureTimer();
                                    Application.Run(mapForm);
                                    if (LicenseMonitor.ExitRequested)
                                        return 0;
                                    if (mapForm.LogoutRequested)
                                    {
                                        logout = true;
                                        break;
                                    }
                                }
                            }

                            SystemConfig.Reload(session.DatabasePath);
                            using (var menuForm = new TouchMainMenuForm(session))
                            {
                                LicenseMonitor.EnsureTimer();
                                Application.Run(menuForm);
                                if (LicenseMonitor.ExitRequested)
                                    return 0;
                                switch (menuForm.ExitResult)
                                {
                                    case TouchMainMenuResult.OpenTableMap:
                                        SystemConfig.Reload(session.DatabasePath);
                                        break;
                                    case TouchMainMenuResult.Logout:
                                        logout = true;
                                        break;
                                    default:
                                        exitApp = true;
                                        break;
                                }
                            }
                        }

                        if (exitApp)
                            return 0;
                    }
                    finally
                    {
                        SharedShopUi.Stop();
                        LicenseMonitor.EnablePrompts(false);
                        LicenseMonitor.LockShown -= onLocked;
                        LicenseMonitor.LockHidden -= onUnlocked;
                        StopCustomerDisplaySafe();
                    }
                }
            }
        }

        /// <summary>
        /// Tạo control ẩn đã có sẵn HWND trên luồng UI để <see cref="CustomerDisplayScreenManager"/>
        /// BeginInvoke xuyên suốt phiên cảm ứng (khi các form cảm ứng bị đóng và tạo lại liên tục,
        /// kể cả ngay sau khi đăng nhập trước khi Application.Run bắt đầu vòng lặp thông điệp).
        /// </summary>
        internal static Control CreateCustomerDisplayUiHost()
        {
            return new HiddenUiHostControl();
        }

        internal static void StartCustomerDisplaySafe(UserSession session, Control uiHost)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath) || uiHost == null)
                return;
            try
            {
                CustomerDisplayScreenManager.Instance.Start(session, uiHost);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("TouchModeRunner.StartCustomerDisplaySafe failed: " + ex.Message);
            }
        }

        internal static void StopCustomerDisplaySafe()
        {
            try
            {
                CustomerDisplayScreenManager.Instance.Stop();
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("TouchModeRunner.StopCustomerDisplaySafe failed: " + ex.Message);
            }
        }

        private sealed class HiddenUiHostControl : Control
        {
            private const int WS_EX_NOACTIVATE = 0x08000000;
            private const int WS_EX_TOOLWINDOW = 0x00000080;

            public HiddenUiHostControl()
            {
                Visible = false;
                CreateHandle();
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
                    return cp;
                }
            }
        }
    }
}
