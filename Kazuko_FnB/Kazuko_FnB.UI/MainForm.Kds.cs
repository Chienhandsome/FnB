using System;
using System.Threading;
using System.Threading.Tasks;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Dọn dẹp định kỳ bảng món KDS gắn với vòng đời <see cref="MainForm"/> (docs/specs/kds/nghiep-vu.md §6):
    /// - Chạy nền sau đăng nhập (không chặn UI, không tạo file phụ mới nếu chưa có).
    /// - Lặp mỗi giờ trong phiên để tự chuyển Xong các món treo quá 12 giờ và xóa dòng quá 30 ngày.
    /// - Không chạm control WinForms từ luồng nền.
    /// </summary>
    internal sealed partial class MainForm
    {
        private bool _kdsCleanupStarted;
        private System.Threading.Timer _kdsCleanupTimer;

        private void StartKdsCleanupIfEligible()
        {
            if (_kdsCleanupStarted || SkipConfirm || !EnableRemoteServerOnShown)
                return;
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return;

            _kdsCleanupStarted = true;
            string dbPath = _session.DatabasePath;

            Task.Run(delegate { KdsService.RunCleanupIfExists(dbPath); });

            int hourMs = (int)TimeSpan.FromHours(1).TotalMilliseconds;
            _kdsCleanupTimer = new System.Threading.Timer(
                delegate { KdsService.RunCleanupIfExists(dbPath); },
                null,
                hourMs,
                hourMs);
        }

        private void StopKdsCleanupOnClosing()
        {
            System.Threading.Timer timer = Interlocked.Exchange(ref _kdsCleanupTimer, null);
            if (timer != null)
            {
                try { timer.Dispose(); }
                catch { }
            }
        }
    }
}
