using System;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Nối khung chính với <see cref="LicenseMonitor"/> (docs/specs/theo-kivaro): khóa thì đóng màn hình phụ, mở khóa thì
    /// mở lại; nhãn nhắc hạn ở Trang chủ; bật nhắc khai báo. Máy chủ order, HĐĐT, AppFood tự dừng ở lớp Services.
    /// </summary>
    internal sealed partial class MainForm
    {
        private bool _licenseWired;

        private void WireLicenseIfEligible()
        {
            // Cùng điều kiện với máy chủ từ xa: chỉ phiên thật, không phải --render-main hay selftest.
            if (_licenseWired || SkipConfirm || !EnableRemoteServerOnShown)
                return;
            _licenseWired = true;
            LicenseMonitor.LockShown += OnLicenseLocked;
            LicenseMonitor.LockHidden += OnLicenseUnlocked;
            LicenseMonitor.StateChanged += OnLicenseStateChanged;
            LicenseMonitor.EnablePrompts(true);
            ShowLicenseNotice();
        }

        private void UnwireLicense()
        {
            if (!_licenseWired)
                return;
            _licenseWired = false;
            LicenseMonitor.LockShown -= OnLicenseLocked;
            LicenseMonitor.LockHidden -= OnLicenseUnlocked;
            LicenseMonitor.StateChanged -= OnLicenseStateChanged;
            LicenseMonitor.EnablePrompts(false);
        }

        private void OnLicenseLocked(object sender, EventArgs e)
        {
            StopCustomerDisplayOnClosing();
        }

        private void OnLicenseUnlocked(object sender, EventArgs e)
        {
            StartCustomerDisplayIfEligible();
            ShowLicenseNotice();
        }

        private void OnLicenseStateChanged(object sender, EventArgs e)
        {
            ShowLicenseNotice();
        }

        private void ShowLicenseNotice()
        {
            if (_home != null)
                _home.SetNotice(LicenseExpiry.Notice(LicenseGate.Current, DateTime.Today));
        }
    }
}
