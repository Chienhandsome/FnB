using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Theme;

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
            RefreshStatusAndQr();
            RefreshDevices();
            if (!ok)
            {
                if (accessDenied)
                    Msg.Warning(FindForm(), err);
                else
                    Msg.Error(FindForm(), err);
            }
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
                Msg.Info(FindForm(), "Đã chuyển sang cổng " + newPort + ". Nếu chưa mở cổng mới, bấm \"Cài đặt mạng\".");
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
                        Msg.Error(FindForm(), "Lỗi cài đặt mạng: " + (t.Exception != null ? t.Exception.GetBaseException().Message : ""));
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

            Task.Run(() => RemoteNetworkHelper.TestPing(host, port)).ContinueWith(t =>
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
                    PingTestResult res = t.Result;
                    if (res.Ok)
                        Msg.Info(FindForm(), res.Message);
                    else
                        Msg.Warning(FindForm(), res.Message);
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
                Msg.Error(FindForm(), "Không đổi được mã kết nối: " + ex.Message);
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

        private void CheckPublicNetworkAsync()
        {
            Task.Run(() => RemoteNetworkHelper.IsActiveNetworkPublic()).ContinueWith(t =>
            {
                if (t.IsFaulted)
                    return;
                bool? isPublic = t.Result;
                if (isPublic == true)
                {
                    PostToUi(() =>
                    {
                        _isPublicNetwork = true;
                        RefreshStatusAndQr();
                    });
                }
            });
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

            var statusLines = new List<string>();
            if (host.IsRunning)
            {
                statusLines.Add("Đang chạy ở " + baseUrl);
                _lblStatus.ForeColor = t.Success;
            }
            else if (!string.IsNullOrEmpty(host.LastError))
            {
                statusLines.Add("Lỗi: " + host.LastError);
                _lblStatus.ForeColor = t.Danger;
            }
            else
            {
                statusLines.Add("Đã tắt");
                _lblStatus.ForeColor = t.TextMuted;
            }

            if (_isPublicNetwork == true)
                statusLines.Add("Cảnh báo: Mạng Windows đang ở chế độ Public — cần chuyển sang Private để điện thoại kết nối được.");
            else if (!_canManage)
                statusLines.Add("Chỉ quản trị hoặc người có quyền Cấu hình hệ thống mới được thay đổi cài đặt.");

            _lblStatus.Text = string.Join("\r\n", statusLines.ToArray());

            _loading = true;
            _chkEnabled.Checked = host.IsRunning;
            _loading = false;

            _txtUrl.Text = qrUrl;
            _btnPrintQr.Enabled = !string.IsNullOrWhiteSpace(qrUrl);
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
