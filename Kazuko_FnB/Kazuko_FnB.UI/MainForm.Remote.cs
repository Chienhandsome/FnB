using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Vòng đời server Order từ xa gắn với <see cref="MainForm"/>:
    /// - Tự khởi động sau khi đăng nhập nếu cấu hình đang bật (không làm văng app khi lỗi).
    /// - Khi người dùng đóng app lúc server đang chạy: hỏi 3 lựa chọn [Thu xuống khay] [Thoát hẳn] [Hủy].
    /// - Quản lý biểu tượng khay hệ thống (NotifyIcon + ThemedContextMenu) và giải phóng sạch khi thoát.
    /// </summary>
    internal sealed partial class MainForm
    {
        private const string TrayTooltipText = AppBrand.Name + " — đang nhận order từ xa";

        private bool _remoteServerStarted;
        private NotifyIcon _trayIcon;
        private ThemedContextMenu _trayMenu;
        private FormWindowState _preTrayWindowState = FormWindowState.Maximized;

        /// <summary>Chỉ bật = true ở vòng đăng nhập thật trong Program.cs (tránh bật server khi --render-main / --selftest).</summary>
        internal bool EnableRemoteServerOnShown { get; set; }

        private void StartRemoteServerIfEligible()
        {
            if (_remoteServerStarted || SkipConfirm || !EnableRemoteServerOnShown)
                return;
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return;
            _remoteServerStarted = true;
            try
            {
                RemoteOrderHost.Instance.AttachUiHost(this);
                RemoteOrderHost.Instance.StartIfEnabled(_session);
            }
            catch
            {
            }
            StartKdsCleanupIfEligible();
            StartCustomerDisplayIfEligible();
        }

        /// <summary>
        /// Xác nhận khi người dùng đóng app (menu Thoát, nút ✕, Alt+F4):
        /// nếu server order từ xa đang chạy thì hiện hộp 3 lựa chọn (Thu xuống khay / Thoát hẳn / Hủy);
        /// ngược lại giữ nguyên hộp xác nhận cũ.
        /// </summary>
        private bool ConfirmExitOrMinimizeToTray()
        {
            if (SkipConfirm)
                return true;
            if (!RemoteOrderHost.Instance.IsRunning)
                return Confirm(BuildExitConfirmSpec());

            RemoteExitChoice choice = RemoteExitConfirmDialog.ShowPrompt(this);
            if (choice == RemoteExitChoice.MinimizeToTray)
            {
                MinimizeToSystemTray();
                return false;
            }
            return choice == RemoteExitChoice.Exit;
        }

        private void MinimizeToSystemTray()
        {
            EnsureTrayIcon();
            _preTrayWindowState = WindowState == FormWindowState.Minimized ? FormWindowState.Maximized : WindowState;
            _trayIcon.Icon = Icon ?? SystemIcons.Application;
            _trayIcon.Visible = true;
            Hide();
        }

        private void EnsureTrayIcon()
        {
            if (_trayIcon != null)
                return;

            _trayMenu = new ThemedContextMenu();
            _trayMenu.AddItem("Mở lại", delegate { RestoreFromSystemTray(); });
            _trayMenu.AddSeparator();
            _trayMenu.AddItem("Thoát hẳn", delegate { ExitFromSystemTray(); });

            _trayIcon = new NotifyIcon
            {
                Icon = Icon ?? SystemIcons.Application,
                Text = TrayTooltipText,
                ContextMenuStrip = _trayMenu,
                Visible = false
            };
            _trayIcon.DoubleClick += delegate { RestoreFromSystemTray(); };
        }

        /// <summary>Mở app lần hai khi khung chính đang thu xuống khay (SingleInstance).</summary>
        internal void ShowFromOtherLaunch()
        {
            RestoreFromSystemTray();
        }

        private void RestoreFromSystemTray()
        {
            if (IsDisposed || Disposing)
                return;
            if (_trayIcon != null)
                _trayIcon.Visible = false;
            if (!Visible)
                Show();
            if (WindowState == FormWindowState.Minimized)
                WindowState = _preTrayWindowState;
            Activate();
            BringToFront();
        }

        private void ExitFromSystemTray()
        {
            if (IsDisposed || Disposing)
                return;
            DisposeTrayIcon();
            _closingConfirmed = true;
            Close();
        }

        private void DisposeTrayIcon()
        {
            if (_trayIcon != null)
            {
                try
                {
                    _trayIcon.Visible = false;
                    _trayIcon.ContextMenuStrip = null;
                    _trayIcon.Dispose();
                }
                catch
                {
                }
                _trayIcon = null;
            }
            if (_trayMenu != null)
            {
                try
                {
                    _trayMenu.Dispose();
                }
                catch
                {
                }
                _trayMenu = null;
            }
        }

        private void StopRemoteServerOnClosing()
        {
            StopCustomerDisplayOnClosing();
            StopKdsCleanupOnClosing();
            DisposeTrayIcon();
            try
            {
                RemoteOrderHost.Instance.DetachUiHost(this);
                RemoteOrderHost.Instance.StopForSessionEnd();
            }
            catch
            {
            }
        }
    }
}
