using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Báo đơn AppFood mới bằng nút chuông trên thanh tiêu đề (Chiến chốt 13/12/2026, thay cho nhấp nháy mục menu
    /// ở docs/specs/appfood/giao-dien.md §3): huy hiệu số đơn Mới khi tab AppFood không đang xem; huy hiệu đỏ khi có đơn
    /// quá hạn cảnh báo hoặc nền tảng mất kết nối; bấm chuông mở tab AppFood. Quét mỗi 10 giây bằng đồng hồ 1 giây của form;
    /// không tạo file AppFood nếu chưa có.
    /// </summary>
    internal sealed partial class MainForm
    {
        private const int AppFoodScanSeconds = 10;
        private int _appFoodTicks;
        private int _appFoodNew;
        private DateTime? _appFoodOldest;
        private bool _appFoodBellWired;
        private readonly AppFoodNewOrderReminder _appFoodReminder = new AppFoodNewOrderReminder();

        internal Action AppFoodSoundPlayerForTest { get; set; }
        internal Func<DateTime> AppFoodClockForTest { get; set; }

        private DateTime AppFoodNow()
        {
            return AppFoodClockForTest != null ? AppFoodClockForTest() : DateTime.Now;
        }

        private void PlayAppFoodNewOrderSound()
        {
            if (AppFoodSoundPlayerForTest != null)
                AppFoodSoundPlayerForTest();
            else
                System.Media.SystemSounds.Asterisk.Play();
        }

        internal void SimulateAppFoodPollerChangedForTest(AppFoodPollerChangedEventArgs e)
        {
            HandleAppFoodPollerChangedOnUi(e);
        }

        internal void SimulateAppFoodTickForTest()
        {
            _appFoodTicks = AppFoodScanSeconds;
            AppFoodTick();
        }

        internal void OpenAppFoodTabForTest()
        {
            OpenAppFoodFromBell();
        }

        internal void SelectHomeTabForTest()
        {
            _tabs.Select(HomeKey);
        }

        private void AppFoodTick()
        {
            if (string.IsNullOrEmpty(_session.DatabasePath))
                return;
            if (!FeatureGate.Has(FeaturePart.AppFood)) // không đếm, không kêu, không hiện chuông
            {
                _bar.ShowBell = false;
                return;
            }
            DateTime now = AppFoodNow();
            bool watching = _tabs.SelectedKey == AppFoodUi.MenuId;
            if (watching)
            {
                _appFoodNew = 0;
                _appFoodTicks = AppFoodScanSeconds;
                _appFoodReminder.SyncBaseline(0, now);
            }
            else
            {
                int remindSec = AppFoodUi.RemindNewOrderSeconds;
                bool remindDue = remindSec > 0
                    && AppFoodUi.SoundEnabled
                    && _appFoodReminder.HasPendingNew
                    && _appFoodReminder.LastSoundAt.HasValue
                    && (now - _appFoodReminder.LastSoundAt.Value).TotalSeconds >= remindSec;
                if (++_appFoodTicks >= AppFoodScanSeconds || remindDue)
                {
                    _appFoodTicks = 0;
                    _appFoodNew = AppFoodService.CountNewIfExists(_session.DatabasePath, out _appFoodOldest);
                    RefreshAppFoodDisconnectState();
                    if (_appFoodReminder.ShouldPlay(_appFoodNew, now, AppFoodUi.SoundEnabled, remindSec))
                        PlayAppFoodNewOrderSound();
                }
            }
            ToolStripItem item = FindAppFoodItem();
            _bar.ShowBell = item != null; // không có quyền / không có menu AppFood thì không hiện chuông
            if (item == null)
                return;
            if (!_appFoodBellWired)
            {
                _appFoodBellWired = true;
                _bar.BellClicked += delegate { OpenAppFoodFromBell(); };
            }
            // Mục menu giữ chữ thường (bỏ nhấp nháy, bỏ số đếm trên menu).
            if (item.Text != AppFoodUi.Title || !string.IsNullOrEmpty(item.ToolTipText))
            {
                item.Text = AppFoodUi.Title;
                item.ForeColor = ThemeManager.Current.Text;
                item.ToolTipText = "";
                _menu.PerformLayout();
            }
            bool late = _appFoodNew > 0 && _appFoodOldest.HasValue
                && now - _appFoodOldest.Value > TimeSpan.FromMinutes(AppFoodRules.DefaultWarnMinutes);
            _bar.SetBell(_appFoodNew, late || _appFoodHasDisconnect, BellTip(late));
        }

        private string BellTip(bool late)
        {
            string tip = _appFoodNew > 0
                ? AppFoodUi.Title + ": " + _appFoodNew + " đơn mới chờ xử lý" + (late ? " (có đơn quá hạn)" : "")
                : AppFoodUi.Title + ": không có đơn mới";
            if (_appFoodHasDisconnect && !string.IsNullOrEmpty(_appFoodDisconnectTip))
                tip += "\r\n" + _appFoodDisconnectTip;
            return tip;
        }

        private void OpenAppFoodFromBell()
        {
            ToolStripItem item = FindAppFoodItem();
            var node = item == null ? null : item.Tag as MenuNode;
            if (node != null)
                HandleNode(node);
        }

        private ToolStripItem FindAppFoodItem()
        {
            foreach (ToolStripItem it in _menu.Items)
            {
                var node = it.Tag as MenuNode;
                if (node != null && node.Id == AppFoodUi.MenuId)
                    return it;
            }
            return null;
        }
    }
}
