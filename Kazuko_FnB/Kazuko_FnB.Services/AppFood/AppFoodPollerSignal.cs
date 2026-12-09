using System;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Tín hiệu đánh thức luồng polling AppFood khi quản trị viên lưu cấu hình hoặc thu ngân bấm Làm mới
    /// (theo mẫu <see cref="EInvoiceAutoSignal"/>). Mọi lời gọi đều bọc lỗi để không làm gián đoạn UI.
    /// </summary>
    public static class AppFoodPollerSignal
    {
        private static readonly object Sync = new object();
        private static Action _pollNowHandler;
        private static Action _configChangedHandler;

        public static void RegisterPollNow(Action handler)
        {
            lock (Sync)
                _pollNowHandler = handler;
        }

        public static void UnregisterPollNow(Action handler)
        {
            lock (Sync)
            {
                if (_pollNowHandler == handler)
                    _pollNowHandler = null;
            }
        }

        public static void RegisterConfigChanged(Action handler)
        {
            lock (Sync)
                _configChangedHandler = handler;
        }

        public static void UnregisterConfigChanged(Action handler)
        {
            lock (Sync)
            {
                if (_configChangedHandler == handler)
                    _configChangedHandler = null;
            }
        }

        /// <summary>Hỏi ngay mọi nền tảng Tự động (gọi từ nút Làm mới ở tab Đơn hàng).</summary>
        public static void RequestPollNow()
        {
            Action h;
            lock (Sync)
                h = _pollNowHandler;
            if (h == null)
                return;
            try
            {
                h();
            }
            catch
            {
            }
        }

        /// <summary>Báo đã lưu cấu hình hoặc kiểm tra kết nối thành công để MainForm khởi động / đánh thức poller.</summary>
        public static void ConfigChanged()
        {
            Action h;
            lock (Sync)
                h = _configChangedHandler;
            if (h != null)
            {
                try
                {
                    h();
                }
                catch
                {
                }
            }
            RequestPollNow();
        }
    }
}
