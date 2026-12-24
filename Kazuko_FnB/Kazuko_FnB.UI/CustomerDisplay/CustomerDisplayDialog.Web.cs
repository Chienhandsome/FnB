using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Theme;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.CustomerDisplay
{
    /// <summary>
    /// Phần điều khiển trang web LAN /cd/* trong <see cref="CustomerDisplayDialog"/> (theo mẫu KdsScreenDialog):
    /// bật máy chủ LAN, cài đặt mạng, hiện mã QR & đường dẫn, đổi khóa, thu hồi thiết bị và mở trên máy này.
    /// </summary>
    internal sealed partial class CustomerDisplayDialog
    {
        private void OnEnableServerClick()
        {
            if (!_canManage)
                return;
            CustomerDisplaySettings current = ReadFormSettings();
            current.WebEnabled = true;
            current.EnsureWebAccessKey();
            _loadedSettings = _store.SaveSettingsPreserveDevices(current);
            _loading = true;
            try { _chkWebEnabled.Checked = true; }
            finally { _loading = false; }

            string err;
            bool accessDenied;
            bool ok = RemoteOrderHost.Instance.EnableServerForCustomerDisplay(_session, _loadedSettings, out err, out accessDenied);
            RefreshWebStatusAndQr();
            RefreshDevices();
            if (!ok)
            {
                if (accessDenied)
                    Msg.Warning(this, err);
                else
                    Msg.Error(this, err);
            }
        }

        private void OnNetworkSetupClick()
        {
            if (!_canManage || _busyNetSetup)
                return;
            RemoteOrderSettings cfg = RemoteOrderHost.Instance.GetSettingsSnapshot();
            int port = RemoteOrderSettings.NormalizePort(cfg.Port);

            _busyNetSetup = true;
            _lnkNetSetup.Enabled = false;

            Task.Run(delegate { return RemoteNetworkHelper.RunNetworkSetupElevated(port); }).ContinueWith(t =>
            {
                PostToUi(delegate
                {
                    _busyNetSetup = false;
                    _lnkNetSetup.Enabled = _canManage;
                    if (t.IsFaulted)
                    {
                        string msg = t.Exception != null ? UserError.Text(t.Exception) : "";
                        Msg.Error(this, "Lỗi cài đặt mạng: " + msg);
                        return;
                    }
                    NetworkSetupResult res = t.Result;
                    if (res.Ok)
                        Msg.Info(this, res.Message);
                    else
                        Msg.Warning(this, res.Message);
                });
            });
        }

        private void OnCopyUrlClick()
        {
            string url = _txtUrl.Text;
            if (string.IsNullOrWhiteSpace(url))
                return;
            try
            {
                Clipboard.SetText(url);
                Msg.Info(this, "Đã sao chép đường dẫn màn hình phụ.");
            }
            catch
            {
            }
        }

        private void OnRotateKeyClick()
        {
            if (!_canManage)
                return;
            if (!Msg.Confirm(this,
                "Đổi khóa màn hình phụ mới? Các thiết bị đang ghép sẽ bị ngắt và phải quét lại mã QR mới."))
            {
                return;
            }
            try
            {
                string newKey = RemoteOrderHost.Instance.RotateCustomerDisplayAccessKey(_session.DatabasePath);
                if (_loadedSettings != null)
                    _loadedSettings.WebAccessKey = newKey;
                RefreshWebStatusAndQr();
                RefreshDevices();
                Msg.Info(this, "Đã đổi khóa màn hình phụ mới. Các thiết bị cần quét lại mã QR.");
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không đổi được khóa màn hình phụ: " + UserError.Text(ex));
            }
        }

        private void OnRevokeDeviceClick()
        {
            if (!_canManage || _grid.SelectedRows.Count == 0)
                return;
            var d = _grid.SelectedRows[0].Tag as CustomerDisplayDeviceInfo;
            if (d == null)
                return;
            if (!Msg.Confirm(this, "Thu hồi thiết bị \"" + d.Name + "\"? Thiết bị này sẽ phải quét lại mã QR."))
                return;
            RemoteOrderHost.Instance.RevokeCustomerDisplayDevice(d.Id);
            RefreshDevices();
        }

        private void OnOpenLocalClick()
        {
            if (!RemoteOrderHost.Instance.IsRunning)
            {
                Msg.Warning(this, "Máy chủ LAN đang tắt. Hãy bấm \"Bật máy chủ\" trước khi mở trang web.");
                return;
            }
            if (!_chkWebEnabled.Checked)
            {
                Msg.Warning(this, "Trang web màn hình phụ đang tắt. Hãy tích bật và bấm Ghi trước.");
                return;
            }
            if (_dirty)
                OnSaveClick();

            string key = _loadedSettings != null ? (_loadedSettings.WebAccessKey ?? "") : "";
            string url = RemoteOrderHost.Instance.BuildLocalCustomerDisplayUrl(key);
            if (string.IsNullOrWhiteSpace(url))
                return;
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không mở được trình duyệt: " + UserError.Text(ex));
            }
        }

        private void OnHostStateChanged(object sender, EventArgs e)
        {
            PostToUi(RefreshWebStatusAndQr);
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

        private void RefreshWebStatusAndQr()
        {
            RemoteOrderHost host = RemoteOrderHost.Instance;
            ThemeTokens t = ThemeManager.Current;
            bool running = host.IsRunning;
            bool webOn = _chkWebEnabled.Checked;

            Color statusColor;
            if (running)
            {
                _statusPill.Text = "Máy chủ LAN chạy · cổng " + host.RunningPort;
                statusColor = t.Success;
            }
            else if (!string.IsNullOrEmpty(host.LastError))
            {
                _statusPill.Text = host.LastError;
                statusColor = t.Danger;
            }
            else
            {
                _statusPill.Text = "Chưa bật máy chủ LAN (bấm 'Cài đặt mạng' nếu chưa cấu hình)";
                statusColor = t.TextMuted;
            }

            _statusPill.StatusColor = statusColor;
            _statusPill.FillColor = Draw.Mix(t.Surface, statusColor, 0.14f);
            _statusPill.TextColor = running ? statusColor : t.Text;
            _statusPill.SurfaceColor = t.Background;
            _statusPill.Invalidate();

            _btnEnableServer.Visible = !running;
            _btnEnableServer.Enabled = _canManage && !running;
            _lnkNetSetup.Enabled = _canManage && !_busyNetSetup;

            string key = _loadedSettings != null ? (_loadedSettings.WebAccessKey ?? "") : "";
            string cdUrl = (running && webOn && key.Length > 0)
                ? host.BuildCustomerDisplayUrl(_autoIp, key)
                : "";
            _txtUrl.Text = cdUrl;

            bool hasUrl = !string.IsNullOrWhiteSpace(cdUrl);
            _btnCopyUrl.Enabled = hasUrl;
            _btnRotateKey.Enabled = _canManage && webOn;
            _btnOpenLocal.Enabled = hasUrl;

            _picQr.Visible = hasUrl;
            _lblQrOff.Visible = !hasUrl;
            _lblQrOff.BackColor = Draw.Mix(t.Surface, t.TextMuted, 0.10f);
            _lblQrOff.ForeColor = t.TextMuted;
            _lblQrOff.Text = !webOn
                ? "Tích \"Bật trang web màn hình phụ\" và bấm Ghi"
                : (!running ? "Chưa bật máy chủ LAN.\r\nBấm \"Cài đặt mạng\" rồi \"Bật máy chủ\"." : "Chưa có địa chỉ mạng LAN.");

            UpdateQrImage(cdUrl);
            UpdateDeviceButtons();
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
                _picQr.Image = QrBitmapRenderer.Render(qrUrl, 340, 4);
            }
            catch
            {
            }
        }

        private void RefreshDevices()
        {
            string selectedId = SelectedDeviceId();
            List<CustomerDisplayDeviceInfo> devices = RemoteOrderHost.Instance.ListCustomerDisplayDevices();

            _grid.Rows.Clear();
            int restoreIdx = -1;
            for (int i = 0; i < devices.Count; i++)
            {
                CustomerDisplayDeviceInfo d = devices[i];
                string lastSeen = d.LastSeenAt == DateTime.MinValue
                    ? "Chưa hỏi"
                    : d.LastSeenAt.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                int idx = _grid.Rows.Add(d.Name ?? "", d.Ip ?? "", lastSeen);
                _grid.Rows[idx].Tag = d;
                if (selectedId != null && string.Equals(d.Id, selectedId, StringComparison.Ordinal))
                    restoreIdx = idx;
            }

            if (restoreIdx >= 0 && restoreIdx < _grid.Rows.Count)
                _grid.Rows[restoreIdx].Selected = true;

            _lblDevicesTitle.Text = "Thiết bị đã ghép (" + devices.Count + ")";
            _lblNoDevices.Visible = devices.Count == 0;
            LayoutNoDevicesLabel();
            UpdateDeviceButtons();
        }

        private string SelectedDeviceId()
        {
            if (_grid.SelectedRows.Count == 0)
                return null;
            var d = _grid.SelectedRows[0].Tag as CustomerDisplayDeviceInfo;
            return d != null ? d.Id : null;
        }

        private void UpdateDeviceButtons()
        {
            _btnRevoke.Enabled = _canManage && _grid.SelectedRows.Count > 0;
        }
    }
}
