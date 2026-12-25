using System;
using System.Collections.Generic;
using System.Threading;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>
    /// Máy con dò máy chủ (may-chu-may-con/ket-noi.md §4): 5 giây một lần, hỏng 2 lần liền thì coi là đứt và cắt mọi kết nối,
    /// để màn hình đang chờ thoát ra ngay. Có mạng lại thì kiểm quyền vào, dọn kết nối cũ, tra các lần lưu dở rồi mới báo.
    /// </summary>
    public sealed class ServerMonitor : IDisposable
    {
        private const int AskMs = 5000;
        private const int AskAgainMs = 1000;
        private const int ReachMs = 2000;

        private readonly ServerLink _link;
        private readonly Timer _timer;
        private int _failed;
        private volatile bool _stopped;

        /// <summary>Phát trên luồng nền.</summary>
        public event Action Lost;

        /// <summary>Phát trên luồng nền; tham số là các câu về những lần lưu bị đứt giữa chừng.</summary>
        public event Action<List<string>> Restored;

        /// <summary>Nối lại được nhưng máy này không được dùng nữa (bị gỡ, lệch phiên bản, máy chủ đổi dữ liệu).</summary>
        public event Action<string> MustLeave;

        public ServerMonitor(ServerLink link)
        {
            _link = link;
            _timer = new Timer(delegate { Tick(); });
        }

        public bool IsLost { get; private set; }

        public void Start()
        {
            Next(AskMs);
        }

        private void Next(int delayMs)
        {
            try
            {
                if (!_stopped)
                    _timer.Change(delayMs, Timeout.Infinite);
            }
            catch (ObjectDisposedException)
            {
            }
        }

        private void Tick()
        {
            if (_stopped)
                return;
            int wait = AskMs;
            try
            {
                if (IsLost)
                    wait = TryRestore() ? AskMs : AskAgainMs;
                else if (ClientGate.CanReach(_link.Address, _link.Port, ReachMs))
                    _failed = 0;
                else if (++_failed < 2)
                    wait = AskAgainMs;
                else
                    BecomeLost();
            }
            catch (Exception ex)
            {
                UserError.WriteLog(ex);
            }
            Next(wait);
        }

        private void BecomeLost()
        {
            IsLost = true;
            _failed = 0;
            KazukoConnection.CutLink(true);
            UnknownSaves.MarkBroken();
            KazukoConnection.ReleaseIdle();
            Action h = Lost;
            if (h != null && !_stopped)
                h();
        }

        private bool TryRestore()
        {
            if (!ClientGate.FindServer(_link))
                return false;
            KazukoConnection.AllowLink();
            try
            {
                string error = ClientGate.Judge(_link, ClientGate.Read(_link, true));
                if (error != null)
                {
                    _stopped = true;
                    Action<string> leave = MustLeave;
                    if (leave != null)
                        leave(error);
                    return true;
                }
                List<string> messages = UnknownSaves.Settle(_link.DatabasePath);
                if (messages == null)
                {
                    KazukoConnection.CutLink(true);
                    return false;
                }
                IsLost = false;
                Action<List<string>> h = Restored;
                if (h != null && !_stopped)
                    h(messages);
                return true;
            }
            catch (DataAccessException ex)
            {
                UserError.WriteLog(ex);
                KazukoConnection.CutLink(true); // mạng chập chờn: vẫn coi là đứt
                return false;
            }
        }

        public void Dispose()
        {
            _stopped = true;
            _timer.Dispose();
            if (IsLost)
                KazukoConnection.AllowLink(); // màn đăng nhập tự dò và tự báo
        }
    }
}
