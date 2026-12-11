using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;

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
        public const string ServerModeNotSupportedMessage = "Chế độ máy chủ Firebird chưa được hỗ trợ trong phiên bản này.";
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
                return ServerModeNotSupportedMessage;
            string path = (settings.DatabasePath ?? "").Trim();
            if (path.Length == 0 || !File.Exists(path))
                return MissingDatabaseMessage;
            return null;
        }

        public static int Run(AppSettings settings)
        {
            bool firstRun = true;
            while (true)
            {
                UserSession session = null;
                string initialError = null;
                string dbError = ValidateDatabaseSettings(settings);

                if (firstRun && dbError == null && settings.AutoLogin && settings.RememberLogin
                    && !string.IsNullOrEmpty(settings.UserName))
                {
                    LoginResult r = new LoginService().Login(
                        settings.DatabasePath,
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

                bool logout = false;
                bool exitApp = false;
                while (!logout && !exitApp)
                {
                    using (var mapForm = new TouchTableMapForm(session))
                    {
                        Application.Run(mapForm);
                        if (mapForm.LogoutRequested)
                        {
                            logout = true;
                            break;
                        }
                    }

                    SystemConfig.Reload(session.DatabasePath);
                    using (var menuForm = new TouchMainMenuForm(session))
                    {
                        Application.Run(menuForm);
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
        }
    }
}
