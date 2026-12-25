using System;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Vòng đăng nhập → khung chính → (Đăng xuất) quay lại đăng nhập, chạy trong MỘT vòng thông điệp.
    /// Bấm Đăng nhập xong, màn đăng nhập thật vẫn đứng trên màn hình (chấp nhận đơ trong lúc tạo khung chính)
    /// và chỉ đóng khi khung chính đã vẽ xong: không splash, không có lúc màn hình trống (Chiến chốt 15/12).
    /// </summary>
    internal sealed class AppStartFlow : ApplicationContext
    {
        private readonly AppSettings _settings;
        private LoginForm _login;

        public AppStartFlow(AppSettings settings)
        {
            _settings = settings;
            string autoError = null;
            // Tự động đăng nhập chỉ áp dụng lần mở app đầu tiên, không áp dụng sau khi bấm Đăng xuất.
            string db = null;
            if (settings.AutoLogin && settings.RememberLogin && !string.IsNullOrEmpty(settings.UserName))
                autoError = SharedShopUi.FindDatabase(settings, out db);
            if (autoError == null && Data.DataLocation.CanTryOpen(db))
            {
                LoginResult r = new LoginService().Login(db, settings.UserName, settings.GetPassword() ?? "");
                if (r.Success)
                {
                    OpenMain(r.Session, null);
                    return;
                }
                autoError = "Tự động đăng nhập không thành công: " + r.Message;
            }
            ShowLogin(autoError);
        }

        private void ShowLogin(string error)
        {
            var login = new LoginForm(_settings, error) { KeepOpenOnSuccess = true };
            // Đăng xuất xong, cửa sổ app khác dễ nằm trên: kéo màn đăng nhập lên trước (yeu-cau-14-12-toi #11).
            login.Shown += (s, e) =>
            {
                login.TopMost = true;
                login.Activate();
                login.TopMost = false;
            };
            login.LoggedIn += (s, e) => OpenMain(login.Session, login);
            login.FormClosed += (s, e) =>
            {
                // Người dùng tự đóng màn đăng nhập (chưa vào khung chính) thì thoát app.
                if (ReferenceEquals(_login, login))
                {
                    _login = null;
                    ExitThread();
                }
            };
            _login = login;
            // Vẽ xong mới hiện: không thấy cảnh vẽ dần, không nhấp nháy.
            WindowCloak.ShowPaintedNow(login);
        }

        /// <summary>
        /// Tạo và hiện khung chính trong khi <paramref name="login"/> vẫn hiện; đóng màn đăng nhập
        /// sau khi khung chính vẽ xong lần đầu.
        /// </summary>
        private void OpenMain(UserSession session, LoginForm login)
        {
            if (login != null)
            {
                login.UseWaitCursor = true;
                login.Enabled = false; // bấm thêm trong lúc đơ không được mở khung chính lần hai
                login.Update();
            }

            MainForm main;
            try
            {
                // nang-cap-csdl-va-du-lieu-pos-tap §2: hộp hỏi (nếu có) hiện trên màn đăng nhập.
                MainDbUpgradeStep.Run(session);
                SharedShopUi.Start(session);
                LicenseUi.OnLoggedIn(session);
                if (!LicenseMonitor.EnsureUnlocked())
                {
                    SharedShopUi.Stop();
                    ExitThread(); // chọn Thoát hoặc Chọn dữ liệu ở màn khóa
                    return;
                }
                main = new MainForm(session);
            }
            catch
            {
                // Lỗi khi tạo khung chính vẫn văng như cũ; chỉ trả màn đăng nhập về trạng thái dùng được.
                if (login != null)
                {
                    login.UseWaitCursor = false;
                    login.Enabled = true;
                }
                throw;
            }
            main.IsLocalDatabaseForAutoBackup = AutoBackupService.IsLocalDatabase(
                _settings.UseServer, _settings.ServerHost, session.DatabasePath);
            main.EnableAutoBackupOnShown = true;
            main.EnableRemoteServerOnShown = true;
            main.EnableEInvoiceAutoOnShown = true;
            main.EnableAppFoodPollerOnShown = true;
            if (login != null)
            {
            }
            main.FormClosing += (s, e) =>
            {
                // Đăng xuất: hiện màn đăng nhập (đã vẽ xong) đè lên trước khi khung chính biến mất,
                // để không có lúc màn hình trống. FormClosing của MainForm chạy sau khi đã hỏi xác nhận.
                if (!e.Cancel && main.LogoutRequested && _login == null)
                    ShowLogin(null);
            };
            main.FormClosed += (s, e) =>
            {
                SharedShopUi.Stop();
                main.Dispose();
                if (_login == null)
                    ExitThread();
            };
            // Khung chính được tạo và vẽ trong lúc bị che; vẽ xong mới hiện đè lên màn đăng nhập,
            // rồi mới đóng màn đăng nhập (đang nằm dưới) nên không nhấp nháy, không có khoảng trống.
            WindowCloak.ShowWhenPainted(main, () =>
            {
                if (login != null)
                {
                    _login = null; // đóng do chuyển màn, không phải người dùng thoát
                    WindowCloak.SetCloaked(login, true);
                    login.Close();
                    login.Dispose();
                }
                main.Activate();
            });
        }
    }
}
