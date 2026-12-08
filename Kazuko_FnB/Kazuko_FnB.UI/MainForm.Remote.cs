using System;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Vòng đời server Order từ xa gắn với <see cref="MainForm"/>:
    /// tự khởi động sau khi đăng nhập nếu cấu hình đang bật (không làm văng app khi lỗi),
    /// và dừng sạch khi đăng xuất hoặc đóng ứng dụng.
    /// </summary>
    internal sealed partial class MainForm
    {
        private bool _remoteServerStarted;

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
        }

        private void StopRemoteServerOnClosing()
        {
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
