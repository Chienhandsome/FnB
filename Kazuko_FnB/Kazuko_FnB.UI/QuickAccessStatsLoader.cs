using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Tải số liệu ô thống kê màn Truy cập nhanh (docs/specs/o-thong-ke-trang-chu/nghiep-vu.md §7):
    /// tải khi màn hiện ra, tải lại mỗi 60 giây khi màn đang hiện; màn bị che hoặc cửa sổ thu nhỏ thì không tải.
    /// Truy vấn chạy nền, không chạy chồng; kết quả gán lại trên luồng giao diện.
    /// </summary>
    internal sealed class QuickAccessStatsLoader : IDisposable
    {
        public const int RefreshIntervalMs = 60000;

        private readonly Control _owner;
        private readonly Action<HomeStats> _apply;
        private readonly Timer _timer = new Timer();
        private bool _busy;
        private bool _disposed;

        public QuickAccessStatsLoader(Control owner, Action<HomeStats> apply)
        {
            if (owner == null)
                throw new ArgumentNullException("owner");
            if (apply == null)
                throw new ArgumentNullException("apply");
            _owner = owner;
            _apply = apply;
            _timer.Interval = RefreshIntervalMs;
            _timer.Tick += delegate { RefreshNow(); };
            _owner.HandleCreated += delegate { SyncWithVisibility(); };
            _owner.VisibleChanged += delegate { SyncWithVisibility(); };
        }

        /// <summary>Màn hiện: tải ngay và bật hẹn giờ; màn ẩn: tắt hẹn giờ.</summary>
        private void SyncWithVisibility()
        {
            if (_disposed)
                return;
            if (_owner.IsHandleCreated && _owner.Visible)
            {
                RefreshNow();
                _timer.Start();
            }
            else
            {
                _timer.Stop();
            }
        }

        private bool CanLoad()
        {
            if (_disposed || _busy || _owner.IsDisposed || !_owner.IsHandleCreated || !_owner.Visible)
                return false;
            Form form = _owner.FindForm();
            return form == null || form.WindowState != FormWindowState.Minimized;
        }

        /// <summary>Tải lại ngay (bỏ qua nếu lần trước chưa xong hoặc màn không hiện).</summary>
        public void RefreshNow()
        {
            if (!CanLoad())
                return;
            UserSession session = AppSession.Current;
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return;

            _busy = true;
            TaskScheduler ui = TaskScheduler.FromCurrentSynchronizationContext();
            Task.Run(() => new HomeStatsService(session).Load())
                .ContinueWith(t =>
                {
                    _busy = false;
                    if (_disposed || _owner.IsDisposed)
                        return;
                    if (t.IsFaulted)
                    {
                        System.Diagnostics.Trace.WriteLine("[HomeStats] " + t.Exception);
                        return;
                    }
                    if (t.Status == TaskStatus.RanToCompletion && t.Result != null)
                        _apply(t.Result);
                }, ui);
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _timer.Stop();
            _timer.Dispose();
        }
    }
}
