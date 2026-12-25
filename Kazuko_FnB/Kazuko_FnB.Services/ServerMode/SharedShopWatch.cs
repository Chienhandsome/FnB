using System;
using System.Collections.Generic;
using System.Threading;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>
    /// Chạy nền suốt phiên đăng nhập. Máy con: hỏi máy chủ mỗi 10 giây xem còn được dùng không, lấy giờ máy chủ.
    /// Cả hai loại máy: đọc lại cấu hình và trạm chế biến mỗi 30 giây khi quán có nhiều máy, để thấy máy khác vừa đổi.
    /// </summary>
    public sealed class SharedShopWatch : IDisposable
    {
        private const int AskMs = 10000;
        private const int ReloadEvery = 3; // lần hỏi

        private readonly string _databasePath;
        private readonly ServerLink _link;
        private readonly Timer _timer;
        private int _running;
        private int _count;
        private volatile bool _stopped;

        /// <summary>Phát một lần trên luồng nền: máy con phải rời dữ liệu. Tham số là câu báo.</summary>
        public event Action<string> MustLeave;

        /// <summary>Kết nối hỏng đúng lúc lưu nhưng có lại ngay nên không báo đứt; đã tra xong. Phát trên luồng nền.</summary>
        public event Action<List<string>> SavesChecked;

        public SharedShopWatch(string databasePath)
        {
            _databasePath = databasePath;
            _link = DataLocation.IsRemotePath(databasePath) ? KazukoConnection.Link : null;
            _timer = new Timer(delegate { Tick(); });
            if (_link == null)
                return;
            Monitor = new ServerMonitor(_link);
            Monitor.MustLeave += Leave;
        }

        /// <summary>Dò đứt mạng; null ở máy chủ.</summary>
        public ServerMonitor Monitor { get; private set; }

        public void Start()
        {
            if (Monitor != null)
                Monitor.Start();
            _timer.Change(_link != null ? 0 : AskMs, AskMs);
        }

        private void Tick()
        {
            if (_stopped || (Monitor != null && Monitor.IsLost) || Interlocked.Exchange(ref _running, 1) != 0)
                return;
            try
            {
                if (UnknownSaves.NeedSettling)
                {
                    List<string> messages = UnknownSaves.Settle(_databasePath);
                    Action<List<string>> h = SavesChecked;
                    if (h != null && messages != null && messages.Count > 0)
                        h(messages);
                }
                bool reload = ++_count % ReloadEvery == 0;
                if (_link != null)
                    AskServer(reload);
                else if (reload && KazukoConnection.IsServed(_databasePath))
                    ClientRegistry.RefreshShared();
                if (reload && !_stopped && SharedShop.IsShared)
                {
                    SystemConfig.Reload(_databasePath);
                    KitchenStationCache.Invalidate();
                }
            }
            catch (Exception ex)
            {
                UserError.WriteLog(ex); // đứt mạng: lần sau hỏi lại
            }
            finally
            {
                Interlocked.Exchange(ref _running, 0);
            }
        }

        private void AskServer(bool touch)
        {
            SharedShopState state = ClientGate.Read(_link, touch);
            string error = ClientGate.Judge(_link, state);
            if (error != null)
                Leave(error);
        }

        private void Leave(string error)
        {
            if (_stopped)
                return;
            _stopped = true;
            Action<string> h = MustLeave;
            if (h != null)
                h(error);
        }

        public void Dispose()
        {
            _stopped = true;
            _timer.Dispose();
            if (Monitor != null)
                Monitor.Dispose();
        }
    }
}
