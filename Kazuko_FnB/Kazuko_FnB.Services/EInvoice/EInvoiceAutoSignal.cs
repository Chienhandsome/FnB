using System;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Tín hiệu đánh thức hàng đợi HĐĐT tự động sau khi thanh toán hoặc đổi cấu hình
    /// (docs/specs/hddt-tu-dong/nghiep-vu.md §2, §4). Mọi lời gọi đều bọc lỗi để không ảnh hưởng luồng thanh toán.
    /// </summary>
    public static class EInvoiceAutoSignal
    {
        private static readonly object Sync = new object();
        private static Action _wakeHandler;
        private static Action _configChangedHandler;

        public static void Register(Action wakeHandler)
        {
            lock (Sync)
                _wakeHandler = wakeHandler;
        }

        public static void Unregister(Action wakeHandler)
        {
            lock (Sync)
            {
                if (_wakeHandler == wakeHandler)
                    _wakeHandler = null;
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

        /// <summary>Gọi ngay sau khi ExecutePayment thành công (máy quầy và Order từ xa).</summary>
        public static void PaymentCompleted()
        {
            Wake();
        }

        /// <summary>Đánh thức hàng đợi chạy ngay vòng kế.</summary>
        public static void Wake()
        {
            Action h;
            lock (Sync)
                h = _wakeHandler;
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

        /// <summary>Báo đã lưu cấu hình kết nối (để MainForm khởi động hoặc đánh thức hàng đợi nếu vừa bật Tự động).</summary>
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
            Wake();
        }
    }
}
