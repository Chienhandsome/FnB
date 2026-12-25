using System;
using System.Threading;

namespace Kazuko_FnB.Domain
{
    /// <summary>
    /// Giờ dùng để ghi vào phiếu và chọn "hôm nay". Máy con lấy theo giờ máy chủ (may-chu-may-con/ket-noi.md §3);
    /// các máy khác là giờ của chính máy đó.
    /// </summary>
    public static class ServerClock
    {
        private static long _offsetTicks;

        public static DateTime Now
        {
            get { return DateTime.Now.AddTicks(Interlocked.Read(ref _offsetTicks)); }
        }

        public static DateTime Today
        {
            get { return Now.Date; }
        }

        /// <summary>Máy con gọi mỗi lần hỏi máy chủ.</summary>
        public static void Follow(DateTime serverNow)
        {
            Interlocked.Exchange(ref _offsetTicks, (serverNow - DateTime.Now).Ticks);
        }

        /// <summary>Dùng lại giờ của máy này.</summary>
        public static void Reset()
        {
            Interlocked.Exchange(ref _offsetTicks, 0);
        }
    }
}
