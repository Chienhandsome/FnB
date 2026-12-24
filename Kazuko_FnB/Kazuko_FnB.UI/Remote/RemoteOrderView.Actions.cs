using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Theme;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Xử lý thao tác người dùng và nhận sự kiện từ luồng nền của <see cref="RemoteOrderView"/>.
    /// Mọi cập nhật control từ sự kiện server hoặc tác vụ nền đều đi qua BeginInvoke an toàn.
    /// </summary>
    internal sealed partial class RemoteOrderView
    {
        private RemoteOrderSettings CollectEditedSettings(bool enabled)
        {
            RemoteOrderSettings cur = RemoteOrderHost.Instance.GetSettingsSnapshot();
            var opt = _cboIp.SelectedItem as NetworkIpOption;
            cur.Enabled = enabled;
            cur.Port = RemoteOrderSettings.NormalizePort((int)_numPort.Value);
            cur.SelectedIp = opt != null ? (opt.Ip ?? "") : "";
            cur.ManualHost = (_txtManualHost.Text ?? "").Trim();
            return cur;
        }

        private void OnToggleEnabled()
        {
            if (!_canManage)
                return;
            bool wantOn = _chkEnabled.Checked;
            RemoteOrderSettings cfg = CollectEditedSettings(wantOn);
            string err;
            bool accessDenied;
            bool ok = RemoteOrderHost.Instance.ApplySettings(_session, cfg, out err, out accessDenied);
            int usedPort = ShowSavedPort();
            RefreshStatusAndQr();
            RefreshDevices();
            if (!ok)
            {
                if (accessDenied)
                    Msg.Warning(FindForm(), err);
                else
                    Msg.Error(FindForm(), err);
            }
            else if (wantOn && usedPort != cfg.Port)
            {
                Msg.Info(FindForm(), PortChangedText(cfg.Port, usedPort));
            }
        }

        /// <summary>Cổng đang lưu có thể khác cổng vừa nhập (cổng nhập đang bận): đưa lại lên ô.</summary>
        private int ShowSavedPort()
        {
            int port = RemoteOrderHost.Instance.GetSettingsSnapshot().Port;
            _numPort.Value = port;
            return port;
        }

        private static string PortChangedText(int wanted, int used)
        {
            return "Cổng " + wanted + " đang bận nên đã dùng cổng " + used + ". Điện thoại cần quét lại mã QR.";
        }

        private void OnApplyPortClick()
        {
            if (!_canManage)
                return;
            int newPort = RemoteOrderSettings.NormalizePort((int)_numPort.Value);
            RemoteOrderSettings cur = RemoteOrderHost.Instance.GetSettingsSnapshot();
            if (newPort == cur.Port)
                return;

            bool wasRunning = RemoteOrderHost.Instance.IsRunning;
            RemoteOrderSettings updated = CollectEditedSettings(wasRunning);
            string err;
            bool accessDenied;
            bool ok = RemoteOrderHost.Instance.ApplySettings(_session, updated, out err, out accessDenied);
            int usedPort = ShowSavedPort();
            RefreshStatusAndQr();
            RefreshDevices();
            if (!ok)
            {
                if (accessDenied)
                    Msg.Warning(FindForm(), err);
                else
                    Msg.Error(FindForm(), err);
            }
            else if (wasRunning)
            {
                Msg.Info(FindForm(), usedPort != newPort
                    ? PortChangedText(newPort, usedPort)
                    : "Đã chuyển sang cổng " + newPort + ". Nếu chưa mở cổng mới, bấm \"Cài đặt mạng\".");
            }
        }

        private void OnHostSelectionChanged()
        {
            if (!_canManage)
                return;
            var opt = _cboIp.SelectedItem as NetworkIpOption;
            string selectedIp = opt != null ? (opt.Ip ?? "") : "";
            string manualHost = (_txtManualHost.Text ?? "").Trim();
            RemoteOrderHost.Instance.SaveHostSelection(selectedIp, manualHost);
            RefreshStatusAndQr();
        }

        private void OnNetworkSetupClick()
        {
            if (!_canManage || _busyAsync)
                return;
            int port = RemoteOrderSettings.NormalizePort((int)_numPort.Value);
            _busyAsync = true;
            _btnNetSetup.Enabled = false;

            Task.Run(() => RemoteNetworkHelper.RunNetworkSetupElevated(port)).ContinueWith(t =>
            {
                PostToUi(() =>
                {
                    _busyAsync = false;
                    ApplyPermissions();
                    if (t.IsFaulted)
                    {
                        Msg.Error(FindForm(), "Lỗi cài đặt mạng: " + (t.Exception != null ? UserError.Text(t.Exception) : ""));
                        return;
                    }
                    NetworkSetupResult res = t.Result;
                    if (res.Ok)
                        Msg.Info(FindForm(), res.Message);
                    else
                        Msg.Warning(FindForm(), res.Message);
                });
            });
        }

        private void OnPingClick()
        {
            if (_busyAsync)
                return;
            RemoteOrderSettings cfg = CollectEditedSettings(RemoteOrderHost.Instance.IsRunning);
            string host = cfg.ResolveHost(_autoIp);
            int port = cfg.Port;

            _busyAsync = true;
            _btnPing.Enabled = false;
            _btnPing.Text = "Đang thử…";

            // tu-xa-may-khac §2: kiểm 3 mục (máy chủ qua IP LAN, tường lửa theo profile hiện tại, cùng dải gateway).
            Task.Run(() => RemoteNetworkDiagnostics.Run(host, port)).ContinueWith(t =>
            {
                PostToUi(() =>
                {
                    _busyAsync = false;
                    _btnPing.Text = "Kiểm tra";
                    _btnPing.Enabled = true;
                    if (t.IsFaulted)
                    {
                        Msg.Error(FindForm(), "Lỗi kiểm tra kết nối.");
                        return;
                    }
                    ConnectionCheckReport res = t.Result;
                    if (res.AllOk)
                        Msg.Info(FindForm(), "Kiểm tra kết nối:\r\n" + res.Message +
                            "\r\nĐiện thoại vẫn không vào được: dùng Wi-Fi nội bộ (không 4G, không Wi-Fi khách) và kiểm phần mềm diệt virus/tường lửa khác.");
                    else
                        Msg.Warning(FindForm(), "Kiểm tra kết nối:\r\n" + res.Message);
                });
            });
        }

        private void OnRotateKeyClick()
        {
            if (!_canManage)
                return;
            if (!Msg.Confirm(FindForm(),
                "Đổi mã kết nối mới? Mọi điện thoại đang dùng sẽ bị ngắt và phải quét lại mã QR mới."))
            {
                return;
            }
            try
            {
                RemoteOrderHost.Instance.RotateAccessKey();
                RefreshStatusAndQr();
                RefreshDevices();
                Msg.Info(FindForm(), "Đã đổi mã kết nối mới. Các thiết bị cần quét lại mã QR.");
            }
            catch (Exception ex)
            {
                Msg.Error(FindForm(), "Không đổi được mã kết nối: " + UserError.Text(ex));
            }
        }

        private void OnGuideClick()
        {
            int port = RemoteOrderSettings.NormalizePort((int)_numPort.Value);
            EInvoiceTextDialog.ShowText(
                FindForm(),
                "Hướng dẫn cài đặt Order từ xa",
                "Áp dụng cho mạng nội bộ (LAN / Wi-Fi) của quán.",
                RemoteOrderUi.BuildGuideText(port));
        }

        private void OnVietQrAccountsClick()
        {
            if (!_canManage || _session == null)
                return;
            using (var dlg = new VietQrAccountsDialog(_session))
            {
                dlg.ShowDialog(FindForm());
            }
        }

        private void OnPrintQrClick()
        {
            RemoteQrPrinter.PrintInteractive(FindForm(), _session, _txtUrl.Text);
        }

        private void OnCopyUrlClick()
        {
            string url = _txtUrl.Text;
            if (string.IsNullOrWhiteSpace(url))
                return;
            try
            {
                Clipboard.SetText(url);
                Msg.Info(FindForm(), "Đã sao chép địa chỉ kết nối.");
            }
            catch
            {
            }
        }

        private void OnDisconnectClick()
        {
            if (!_canManage || _grid.SelectedRows.Count == 0)
                return;
            var d = _grid.SelectedRows[0].Tag as RemoteDeviceInfo;
            if (d == null)
                return;
            RemoteOrderHost.Instance.DisconnectDevice(d.SessionId);
            RefreshDevices();
        }

        /// <summary>
        /// Kiểm hồ sơ mạng Windows (Public/Private) ở luồng nền; gọi lúc mở tab, khi tab hiện lại và mỗi 10 giây.
        /// Đổi sang Private xong thì cảnh báo tự mất, không cần mở lại app.
        /// </summary>
        private void CheckPublicNetworkAsync()
        {
            if (_netCheckRunning || IsDisposed)
                return;
            _netCheckRunning = true;
            Task.Run(() => RemoteNetworkHelper.IsActiveNetworkPublic()).ContinueWith(t =>
            {
                bool? isPublic = t.IsFaulted ? (bool?)null : t.Result;
                PostToUi(() =>
                {
                    _netCheckRunning = false;
                    if (t.IsFaulted || _isPublicNetwork == isPublic)
                        return;
                    _isPublicNetwork = isPublic;
                    RefreshStatusAndQr();
                });
                if (!IsHandleCreated)
                    _netCheckRunning = false;
            });
        }

        /// <summary>Mở trang trạng thái mạng của Windows để người dùng chọn "Private network" cho mạng đang dùng.</summary>
        private void OnOpenWindowsNetworkSettingsClick()
        {
            try
            {
                Process.Start(new ProcessStartInfo("ms-settings:network-status") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Msg.Warning(FindForm(), "Không mở được Cài đặt mạng của Windows: " + UserError.Text(ex)
                    + Environment.NewLine + "Vào Settings > Network & internet > Wi-Fi (hoặc Ethernet) > tên mạng, chọn Private network.");
                return;
            }
            Msg.Info(FindForm(), "Trong cửa sổ vừa mở: bấm Properties của mạng đang kết nối, chọn \"Private network\"."
                + Environment.NewLine + "Sau đó bấm \"Cài đặt mạng\" ở tab này để mở cổng tường lửa. Cảnh báo sẽ tự mất trong vài giây.");
        }

        private void OnHostStateChanged(object sender, EventArgs e)
        {
            PostToUi(RefreshStatusAndQr);
        }

        private void OnHostDevicesChanged(object sender, EventArgs e)
        {
            PostToUi(RefreshDevices);
        }

        private void PostToUi(Action action)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (!IsDisposed && !Disposing)
                        action();
                });
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void RefreshStatusAndQr()
        {
            RemoteOrderHost host = RemoteOrderHost.Instance;
            RemoteOrderSettings cfg = host.GetSettingsSnapshot();
            ThemeTokens t = ThemeManager.Current;

            string baseUrl = cfg.BuildBaseUrl(_autoIp);
            string qrUrl = cfg.BuildQrUrl(_autoIp);

            bool running = host.IsRunning;
            Color statusColor;
            if (running)
            {
                int count = RemoteOrderHost.Instance.ListDevices().Count;
                _statusPill.Text = "Đang chạy · " + count + " thiết bị";
                statusColor = t.Success;
            }
            else if (!string.IsNullOrEmpty(host.LastError))
            {
                _statusPill.Text = "Lỗi: " + host.LastError;
                statusColor = t.Danger;
            }
            else
            {
                _statusPill.Text = "Đã tắt";
                statusColor = t.TextMuted;
            }
            _statusPill.StatusColor = statusColor;
            _statusPill.FillColor = Draw.Mix(t.Surface, statusColor, 0.12f);
            _statusPill.TextColor = running ? statusColor : t.Text;
            _statusPill.SurfaceColor = t.Surface;
            _statusPill.Invalidate();

            // Cảnh báo mạng Public: khung nổi + nút "Sửa ngay" (mở Cài đặt mạng). Người không có quyền: ghi chú, không nút.
            string notice = null;
            Color noticeColor = t.Accent;
            if (_isPublicNetwork == true)
            {
                notice = "Mạng Windows đang ở chế độ Công cộng (Public). Điện thoại không vào được thì bấm \"Cài đặt mạng\" (mở cổng cho mọi loại mạng, chỉ máy cùng mạng LAN), rồi bấm \"Kiểm tra\".";
            }
            else if (!_canManage)
            {
                notice = "Chỉ quản trị hoặc người có quyền Cấu hình hệ thống mới được thay đổi cài đặt.";
                noticeColor = t.Info;
            }
            if (notice != null)
            {
                _notice.AccentColor = noticeColor;
                _notice.FillColor = Draw.Mix(t.Surface, noticeColor, 0.14f);
                _notice.SurfaceColor = t.Surface;
                _notice.SetMessage(notice, t.Text);
                _btnFixNetwork.Visible = _canManage && _isPublicNetwork == true;
                _notice.Invalidate();
            }
            SetNoticeVisible(notice != null);

            _loading = true;
            _chkEnabled.Checked = running;
            _loading = false;

            // QR chỉ hiện khi server đang chạy; tắt thì hiện ô mờ nhắc bật công tắc.
            _txtUrl.Text = qrUrl;
            bool hasUrl = running && !string.IsNullOrWhiteSpace(qrUrl);
            _btnPrintQr.Enabled = hasUrl;
            _btnCopyUrl.Enabled = hasUrl;
            _picQr.Visible = running;
            _lblQrOff.Visible = !running;
            _lblQrOff.BackColor = Draw.Mix(t.Surface, t.TextMuted, 0.10f);
            _lblQrOff.ForeColor = t.TextMuted;
            _qrArea.BackColor = t.Surface;
            UpdateQrImage(qrUrl);
        }

        private void UpdateQrImage(string qrUrl)
        {
            if (string.Equals(_lastQrUrl, qrUrl, StringComparison.Ordinal))
                return;
            _lastQrUrl = qrUrl;

            Image old = _picQr.Image;
            _picQr.Image = null;
            if (old != null)
                old.Dispose();

            if (string.IsNullOrWhiteSpace(qrUrl))
                return;
            try
            {
                _picQr.Image = QrBitmapRenderer.Render(qrUrl, 360, 4);
            }
            catch
            {
            }
        }

        private void RefreshDevices()
        {
            string selectedId = SelectedDeviceSessionId();
            List<RemoteDeviceInfo> devices = RemoteOrderHost.Instance.ListDevices();

            _grid.Rows.Clear();
            int restoreIndex = -1;
            for (int i = 0; i < devices.Count; i++)
            {
                RemoteDeviceInfo d = devices[i];
                string acct = string.IsNullOrWhiteSpace(d.DisplayName) || string.Equals(d.DisplayName, d.UserName, StringComparison.OrdinalIgnoreCase)
                    ? d.UserName
                    : d.UserName + " (" + d.DisplayName + ")";
                int idx = _grid.Rows.Add(
                    acct,
                    d.ClientIp,
                    d.HeldTable ?? "",
                    d.LastActivityAt.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
                _grid.Rows[idx].Tag = d;
                if (selectedId != null && string.Equals(d.SessionId, selectedId, StringComparison.Ordinal))
                    restoreIndex = idx;
            }

            if (restoreIndex >= 0 && restoreIndex < _grid.Rows.Count)
                _grid.Rows[restoreIndex].Selected = true;

            _lblRightTitle.Text = "Thiết bị đang kết nối (" + devices.Count + ")";
            _lblNoDevices.Visible = devices.Count == 0;
            LayoutNoDevicesLabel();
            if (RemoteOrderHost.Instance.IsRunning && _statusPill.IsHandleCreated)
                _statusPill.Text = "Đang chạy · " + devices.Count + " thiết bị";
            UpdateDisconnectButton();
        }

        private string SelectedDeviceSessionId()
        {
            if (_grid.SelectedRows.Count == 0)
                return null;
            var d = _grid.SelectedRows[0].Tag as RemoteDeviceInfo;
            return d != null ? d.SessionId : null;
        }
    }
}
