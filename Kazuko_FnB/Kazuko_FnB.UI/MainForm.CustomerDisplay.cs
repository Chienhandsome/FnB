using System;
using System.Diagnostics;
using Kazuko_FnB.UI.CustomerDisplay;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Vòng đời màn hình phụ gắn với <see cref="MainForm"/>:
    /// - Khởi động sau khi đăng nhập (nạp thông tin quán/logo ở luồng nền, mở cửa sổ màn 2 nếu CoManHinhPhu = 30 và có ≥ 2 màn hình).
    /// - Đóng cửa sổ màn 2, gỡ DisplaySettingsChanged và dừng luồng cây giá khi đăng xuất/thoát app.
    /// </summary>
    internal sealed partial class MainForm
    {
        private bool _customerDisplayStarted;

        private void StartCustomerDisplayIfEligible()
        {
            if (_customerDisplayStarted || SkipConfirm || !EnableRemoteServerOnShown)
                return;
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return;
            _customerDisplayStarted = true;
            try
            {
                CustomerDisplayScreenManager.Instance.Start(_session, this);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("StartCustomerDisplayIfEligible failed: " + ex.Message);
            }
        }

        private void StopCustomerDisplayOnClosing()
        {
            if (!_customerDisplayStarted)
                return;
            _customerDisplayStarted = false;
            try
            {
                CustomerDisplayScreenManager.Instance.Stop();
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("StopCustomerDisplayOnClosing failed: " + ex.Message);
            }
        }
    }
}
