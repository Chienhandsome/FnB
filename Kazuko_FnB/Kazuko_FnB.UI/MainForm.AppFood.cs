using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Báo đơn AppFood mới trên thanh menu (docs/specs/appfood/giao-dien.md §3): khi tab AppFood không đang xem mà có đơn Mới,
    /// mục "AppFood" nhấp nháy kèm số đơn; số chuyển đỏ khi có đơn quá hạn cảnh báo. Quét mỗi 10 giây bằng đồng hồ 1 giây của form;
    /// không tạo file AppFood nếu chưa có.
    /// </summary>
    internal sealed partial class MainForm
    {
        private const int AppFoodScanSeconds = 10;
        private int _appFoodTicks;
        private int _appFoodNew;
        private DateTime? _appFoodOldest;
        private bool _appFoodBlink;

        private void AppFoodTick()
        {
            if (string.IsNullOrEmpty(_session.DatabasePath))
                return;
            bool watching = _tabs.SelectedKey == AppFoodUi.MenuId;
            if (watching)
            {
                _appFoodNew = 0;
                _appFoodTicks = AppFoodScanSeconds;
            }
            else if (++_appFoodTicks >= AppFoodScanSeconds)
            {
                _appFoodTicks = 0;
                _appFoodNew = AppFoodService.CountNewIfExists(_session.DatabasePath, out _appFoodOldest);
                RefreshAppFoodDisconnectState();
            }
            ToolStripItem item = FindAppFoodItem();
            if (item == null)
                return;
            if (_appFoodNew <= 0 && !_appFoodHasDisconnect)
            {
                if (item.Text != AppFoodUi.Title || !string.IsNullOrEmpty(item.ToolTipText))
                {
                    item.Text = AppFoodUi.Title;
                    item.ForeColor = ThemeManager.Current.Text;
                    item.ToolTipText = "";
                    _menu.PerformLayout();
                }
                return;
            }
            if (_appFoodNew <= 0 && _appFoodHasDisconnect)
            {
                string discText = "● " + AppFoodUi.Title;
                if (item.Text != discText || item.ToolTipText != _appFoodDisconnectTip)
                {
                    item.Text = discText;
                    item.ForeColor = ThemeManager.Current.Danger;
                    item.ToolTipText = _appFoodDisconnectTip;
                    _menu.PerformLayout();
                }
                return;
            }
            _appFoodBlink = !_appFoodBlink;
            bool late = _appFoodHasDisconnect || (_appFoodOldest.HasValue
                && DateTime.Now - _appFoodOldest.Value > TimeSpan.FromMinutes(AppFoodRules.DefaultWarnMinutes));
            item.Text = ((_appFoodBlink || _appFoodHasDisconnect) ? "● " : "") + AppFoodUi.Title + " (" + _appFoodNew + ")";
            item.ForeColor = late ? ThemeManager.Current.Danger : ThemeManager.Current.Text;
            item.ToolTipText = _appFoodHasDisconnect ? _appFoodDisconnectTip : "";
            _menu.PerformLayout();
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
