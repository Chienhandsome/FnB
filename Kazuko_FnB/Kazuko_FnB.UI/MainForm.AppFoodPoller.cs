using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Vòng đời luồng polling AppFood gắn với <see cref="MainForm"/> (docs/specs/appfood-polling/nghiep-vu.md §3, giao-dien.md §3):
    /// - Chỉ khởi động sau đăng nhập khi file _APPFOOD.FDB đã tồn tại (không tạo file mới lúc đăng nhập).
    /// - Tự khởi động khi quản trị viên lưu cấu hình Tự động trong phiên; dừng khi đăng xuất/đóng form.
    /// - Nhận sự kiện <see cref="AppFoodPoller.Changed"/> bằng BeginInvoke để phát âm báo, in chế biến tự nhận,
    ///   in phiếu hủy bếp khi hãng hủy đơn đã nhận, cập nhật chấm đỏ menu và làm mới màn AppFood nếu đang mở.
    /// </summary>
    internal sealed partial class MainForm
    {
        private AppFoodPoller _appFoodPoller;
        private bool _appFoodPollerWired;
        private bool _appFoodHasDisconnect;
        private string _appFoodDisconnectTip = "";

        /// <summary>Chỉ bật = true ở vòng đăng nhập thật trong Program.cs (tránh chạy luồng nền khi --render-main / --selftest).</summary>
        internal bool EnableAppFoodPollerOnShown { get; set; }

        private void StartAppFoodPollerIfEligible()
        {
            if (_appFoodPollerWired || SkipConfirm || !EnableAppFoodPollerOnShown)
                return;
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return;

            _appFoodPollerWired = true;
            _menu.ShowItemToolTips = true;
            AppFoodPollerSignal.RegisterConfigChanged(OnAppFoodConfigChanged);

            string path = AppFoodStore.PathFor(_session.DatabasePath);
            if (File.Exists(path))
                EnsureAppFoodPollerStarted();
        }

        private void OnAppFoodConfigChanged()
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || Disposing || _session == null || string.IsNullOrEmpty(_session.DatabasePath))
                        return;
                    if (DataLocation.Exists(AppFoodStore.PathFor(_session.DatabasePath)))
                        EnsureAppFoodPollerStarted();
                    RefreshAppFoodDisconnectState();
                    _appFoodTicks = AppFoodScanSeconds;
                    AppFoodTick();
                });
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void EnsureAppFoodPollerStarted()
        {
            if (_appFoodPoller != null)
            {
                _appFoodPoller.PollNow();
                return;
            }
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return;
            try
            {
                _appFoodPoller = new AppFoodPoller();
                _appFoodPoller.Changed += OnAppFoodPollerChanged;
                _appFoodPoller.Start(_session.DatabasePath, _session);
            }
            catch
            {
            }
        }

        private void OnAppFoodPollerChanged(object sender, AppFoodPollerChangedEventArgs e)
        {
            if (e == null || IsDisposed || Disposing || !IsHandleCreated)
                return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || Disposing)
                        return;
                    HandleAppFoodPollerChangedOnUi(e);
                });
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void HandleAppFoodPollerChangedOnUi(AppFoodPollerChangedEventArgs e)
        {
            bool watching = _tabs.SelectedKey == AppFoodUi.MenuId;
            if (e.NewOrders.Count > 0 && !watching && AppFoodUi.SoundEnabled)
            {
                PlayAppFoodNewOrderSound();
                int countNow = AppFoodService.CountNewIfExists(_session.DatabasePath, out _appFoodOldest);
                _appFoodReminder.MarkPlayed(Math.Max(countNow, e.NewOrders.Count), AppFoodNow());
            }

            if (e.PlatformCancelledAfterAccept.Count > 0 && AppFoodUi.SoundEnabled)
                System.Media.SystemSounds.Exclamation.Play();

            if (e.AutoAcceptedOrders.Count > 0 || e.PlatformCancelledAfterAccept.Count > 0)
            {
                try
                {
                    var svc = new AppFoodService(_session);
                    foreach (AppFoodOrder o in e.AutoAcceptedOrders)
                        AppFoodUi.PrintKitchenTicket(this, _session, svc, o, false, false, true);
                    foreach (AppFoodOrder o in e.PlatformCancelledAfterAccept)
                        AppFoodUi.PrintKitchenTicket(this, _session, svc, o, true, false, true);
                }
                catch
                {
                }
            }

            RefreshAppFoodDisconnectState();
            _appFoodTicks = AppFoodScanSeconds;
            AppFoodTick();

            Control view;
            if (_views.TryGetValue(AppFoodUi.MenuId, out view))
            {
                var afView = view as AppFoodView;
                if (afView != null && !afView.IsDisposed)
                    afView.RefreshFromPoller();
            }
        }

        private void RefreshAppFoodDisconnectState()
        {
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
            {
                _appFoodHasDisconnect = false;
                _appFoodDisconnectTip = "";
                return;
            }
            List<AppFoodConnection> conns = AppFoodService.LoadConnectionsIfExists(_session.DatabasePath);
            DateTime now = DateTime.Now;
            var tips = new List<string>();
            foreach (AppFoodConnection c in conns)
            {
                if (!AppFoodSyncRules.IsMenuAlerted(c, now))
                    continue;
                string name = AppFoodText.Platform(c.Platform);
                if (c.ConnState == AppFoodConnState.AuthError)
                    tips.Add(name + " lỗi tài khoản");
                else if (c.DisconnectedSince.HasValue)
                    tips.Add(name + " mất kết nối từ " + c.DisconnectedSince.Value.ToString("HH:mm", CultureInfo.InvariantCulture));
                else
                    tips.Add(name + " mất kết nối");
            }
            _appFoodHasDisconnect = tips.Count > 0;
            _appFoodDisconnectTip = string.Join("\r\n", tips.ToArray());
        }

        private void StopAppFoodPollerOnClosing()
        {
            AppFoodPollerSignal.UnregisterConfigChanged(OnAppFoodConfigChanged);
            AppFoodPoller poller = _appFoodPoller;
            _appFoodPoller = null;
            if (poller != null)
            {
                try
                {
                    poller.Changed -= OnAppFoodPollerChanged;
                    poller.Stop();
                    poller.Dispose();
                }
                catch
                {
                }
            }
        }
    }
}
