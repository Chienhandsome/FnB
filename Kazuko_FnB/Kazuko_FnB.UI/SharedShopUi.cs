using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần giao diện của quán nhiều máy, dùng chung cho bản desktop và cảm ứng: chọn dữ liệu để đăng nhập, hỏi chuyển máy con
    /// sang dữ liệu mới, và rời dữ liệu khi máy chủ yêu cầu.
    /// </summary>
    internal static class SharedShopUi
    {
        private static SharedShopWatch _watch;
        private static Control _host;
        private static ServerLostNotice _lost;

        /// <summary>Vừa có mạng lại sau khi đứt: màn đang mở bàn hay bill thì nạp lại. Phát trên luồng giao diện.</summary>
        internal static event Action Reconnected;

        /// <summary>
        /// Dữ liệu để đăng nhập: ở máy chủ nếu máy này đang nối tới máy chủ, ngược lại là tệp đã chọn. Trả câu báo khi chưa
        /// vào được.
        /// </summary>
        internal static string FindDatabase(AppSettings settings, out string databasePath)
        {
            if (settings.UseServer)
                return ClientGate.Prepare(out databasePath);
            databasePath = (settings.DatabasePath ?? "").Trim();
            return null;
        }

        /// <summary>Gọi trên luồng giao diện ngay sau khi đăng nhập xong.</summary>
        internal static void Start(UserSession session)
        {
            Stop();
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return;
            if (!DataLocation.IsRemotePath(session.DatabasePath))
                AnnounceServer(session);
            if (_host == null)
            {
                _host = new Control();
                IntPtr created = _host.Handle; // có HWND trên luồng giao diện thì luồng nền mới gọi về được
            }
            _watch = new SharedShopWatch(session.DatabasePath);
            _watch.MustLeave += message => _host.BeginInvoke((Action)delegate { Leave(message); });
            _watch.SavesChecked += messages => _host.BeginInvoke((Action)delegate { HideLost(messages); });
            if (_watch.Monitor != null)
            {
                _watch.Monitor.Lost += () => _host.BeginInvoke((Action)ShowLost);
                _watch.Monitor.Restored += messages => _host.BeginInvoke((Action)delegate { HideLost(messages); });
            }
            _watch.Start();
        }

        private static void ShowLost()
        {
            if (_lost != null || _watch == null || LicenseMonitor.ExitRequested)
                return;
            _lost = new ServerLostNotice(KazukoConnection.Link.MachineName, delegate
            {
                CloseLost();
                Stop();
                LicenseMonitor.ExitApp();
            });
            _lost.ShowOverAll();
        }

        private static void HideLost(List<string> messages)
        {
            Action done = delegate
            {
                if (_lost != null)
                    _lost.Dispose();
                _lost = null;
                if (messages.Count > 0)
                    Msg.Info(Form.ActiveForm, "Đã kết nối lại máy chủ." + Environment.NewLine + string.Join(Environment.NewLine, messages));
                Action h = Reconnected;
                if (h != null)
                    h();
            };
            if (_lost == null)
                done();
            else
                _lost.Finish(done);
        }

        private static void CloseLost()
        {
            if (_lost == null)
                return;
            _lost.Unlock();
            _lost.Dispose();
            _lost = null;
        }

        internal static void Stop()
        {
            if (_watch != null)
                _watch.Dispose();
            _watch = null;
        }

        private static void AnnounceServer(UserSession session)
        {
            try
            {
                int elsewhere = ClientRegistry.Announce(session.DatabasePath);
                if (elsewhere == 0)
                    return;
                if (!ClientRegistry.CanMoveTo(session.DatabasePath))
                {
                    Msg.Warning(null, "Dữ liệu vừa mở nằm ngoài thư mục của máy chủ. " + elsewhere
                        + " máy con vẫn dùng dữ liệu cũ, nên số liệu hai bên sẽ khác nhau.");
                    return;
                }
                if (Msg.Confirm(null, "Có " + elsewhere + " máy con đang dùng dữ liệu khác với dữ liệu vừa mở. Chuyển các máy con sang "
                    + Path.GetFileName(session.DatabasePath) + "?"))
                {
                    ClientRegistry.MoveTo(session.DatabasePath);
                    ClientRegistry.Announce(session.DatabasePath);
                }
            }
            catch (DataAccessException ex)
            {
                Msg.Warning(null, "Chưa chuẩn bị xong dữ liệu cho máy con. " + UserError.Text(ex));
            }
        }

        /// <summary>
        /// Phục hồi ở máy chủ đang có máy con: hỏi có chuyển cả quán sang dữ liệu vừa phục hồi không. null = hủy.
        /// </summary>
        internal static bool? AskMoveAfterRestore(IWin32Window owner, UserSession session)
        {
            int count = session != null && KazukoConnection.IsServed(session.DatabasePath) ? ClientRegistry.Load().Count : 0;
            if (count == 0)
                return false;
            switch (Msg.YesNoCancel(owner, "Quán đang có " + count + " máy con. Khôi phục xong có cho máy chủ và các máy con dùng luôn dữ liệu"
                + " vừa khôi phục không?" + Environment.NewLine + "Chọn Có: các máy con bị ngắt trong lúc khôi phục."
                + Environment.NewLine + "Chọn Không: cả quán vẫn dùng dữ liệu hiện tại."))
            {
                case DialogResult.Yes: return true;
                case DialogResult.No: return false;
                default: return null;
            }
        }

        /// <summary>Máy chủ mở lại với dữ liệu vừa phục hồi.</summary>
        internal static void SwitchTo(string databasePath)
        {
            AppSettings settings = LicenseMonitor.Settings;
            if (settings == null)
                return;
            settings.DatabasePath = databasePath;
            settings.UseServer = false;
            try
            {
                settings.Save();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Msg.Warning(null, "Chưa lưu được lựa chọn dữ liệu trên máy này. Hãy đăng xuất rồi chọn tệp " + databasePath + ".");
                return;
            }
            LicenseMonitor.RestartApp();
        }

        /// <summary>
        /// Mở lại phần mềm: đóng được mọi màn, mọi hộp đang mở, và màn đăng nhập tự nói vì sao chưa vào được.
        /// </summary>
        private static void Leave(string message)
        {
            Stop();
            CloseLost();
            KazukoConnection.ReleaseIdle();
            Msg.Warning(Form.ActiveForm, message + Environment.NewLine + "Phần mềm sẽ mở lại.");
            LicenseMonitor.RestartApp();
        }
    }
}
