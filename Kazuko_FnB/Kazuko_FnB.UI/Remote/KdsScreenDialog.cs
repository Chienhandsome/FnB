using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Hộp thoại "MÀN HÌNH BẾP (KDS)" mở từ Quản trị ▸ Cấu hình máy in ▸ tab Trạm chế biến
    /// (docs/specs/kds/giao-dien.md §1): trạng thái máy chủ LAN dùng chung Order từ xa, mã QR KDS,
    /// chép đường dẫn, đổi khóa KDS độc lập, danh sách thiết bị KDS + thu hồi, và mở trên chính máy quầy.
    /// </summary>
    internal sealed partial class KdsScreenDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly bool _canManage;
        private readonly Font _font;
        private readonly Font _boldFont;
        private readonly Font _headerFont;
        private readonly Font _smallFont;

        private readonly List<FlatButton> _cardButtons = new List<FlatButton>();
        private readonly Timer _refreshTimer = new Timer { Interval = 5000 };

        private string _autoIp = "127.0.0.1";
        private string _lastQrUrl;
        private bool _busyNetSetup;

        public KdsScreenDialog(UserSession session)
            : base(
                "MÀN HÌNH BẾP (KDS)",
                "Kết nối TV / máy tính bảng bếp qua mạng LAN (dùng chung máy chủ Order từ xa)",
                840,
                460)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            _session = session;
            _canManage = RemoteOrderUi.CanManage(session);

            float s = Dpi;
            _font = RemoteOrderUi.Font(9.5f, false);
            _boldFont = RemoteOrderUi.Font(9.5f, true);
            _headerFont = RemoteOrderUi.Font(10.5f, true);
            _smallFont = RemoteOrderUi.Font(8.5f, false);

            FlatButton btnClose = AddButton("Đóng", null, delegate { Close(); });
            _btnOpenLocal = AddButton("Mở trên máy này", "primary", delegate { OnOpenLocalClick(); });
            CancelButton = btnClose;

            BuildBody(s);
            LoadInitialState();

            _grid.SelectionChanged += delegate { UpdateDeviceButtons(); };
            _refreshTimer.Tick += delegate { RefreshDevices(); };
            _refreshTimer.Start();

            RemoteOrderHost.Instance.StateChanged += OnHostStateChanged;
            RemoteOrderHost.Instance.KdsDevicesChanged += OnHostKdsDevicesChanged;

            ApplyDialogTheme();
        }

        private void LoadInitialState()
        {
            List<NetworkIpOption> ipOptions = RemoteNetworkHelper.GetLocalIpv4Options();
            _autoIp = RemoteNetworkHelper.GetDefaultIpv4(ipOptions);

            if (RemoteOrderHost.Instance.IsRunning)
                RemoteOrderHost.Instance.EnsureKdsAccessKey();

            RefreshStatusAndQr();
            RefreshDevices();
        }

        private void OnEnableServerClick()
        {
            if (!_canManage)
                return;
            string err;
            bool accessDenied;
            bool ok = RemoteOrderHost.Instance.EnableServerForKds(_session, out err, out accessDenied);
            RefreshStatusAndQr();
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

            Task.Run(() => RemoteNetworkHelper.RunNetworkSetupElevated(port)).ContinueWith(t =>
            {
                PostToUi(() =>
                {
                    _busyNetSetup = false;
                    _lnkNetSetup.Enabled = _canManage;
                    if (t.IsFaulted)
                    {
                        string msg = t.Exception != null ? t.Exception.GetBaseException().Message : "";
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
                Msg.Info(this, "Đã sao chép đường dẫn màn hình bếp.");
            }
            catch
            {
            }
        }

        private void OnRotateKdsKeyClick()
        {
            if (!_canManage)
                return;
            if (!Msg.Confirm(this,
                "Đổi khóa KDS mới? Các màn hình bếp đang ghép sẽ bị ngắt và phải quét lại mã QR mới."))
            {
                return;
            }
            try
            {
                RemoteOrderHost.Instance.RotateKdsAccessKey();
                RefreshStatusAndQr();
                RefreshDevices();
                Msg.Info(this, "Đã đổi khóa KDS mới. Các thiết bị màn hình bếp cần quét lại mã QR.");
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không đổi được khóa KDS: " + ex.Message);
            }
        }

        private void OnRevokeDeviceClick()
        {
            if (!_canManage || _grid.SelectedRows.Count == 0)
                return;
            var d = _grid.SelectedRows[0].Tag as KdsDeviceInfo;
            if (d == null)
                return;
            if (!Msg.Confirm(this, "Thu hồi quyền màn hình bếp \"" + d.Name + "\"? Thiết bị này sẽ phải quét lại mã QR."))
                return;
            RemoteOrderHost.Instance.RevokeKdsDevice(d.Id);
            RefreshDevices();
        }

        private void OnOpenLocalClick()
        {
            if (!RemoteOrderHost.Instance.IsRunning)
            {
                Msg.Warning(this, "Máy chủ LAN đang tắt. Hãy bấm \"Bật\" trước khi mở màn hình bếp.");
                return;
            }
            RemoteOrderHost.Instance.EnsureKdsAccessKey();
            RemoteOrderSettings cfg = RemoteOrderHost.Instance.GetSettingsSnapshot();
            string url = cfg.BuildLocalKdsUrl();
            if (string.IsNullOrWhiteSpace(url))
                return;
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không mở được trình duyệt: " + ex.Message);
            }
        }

        private void OnHostStateChanged(object sender, EventArgs e)
        {
            PostToUi(RefreshStatusAndQr);
        }

        private void OnHostKdsDevicesChanged(object sender, EventArgs e)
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
            bool running = host.IsRunning;

            Color statusColor;
            if (running)
            {
                _statusPill.Text = "Máy chủ LAN đang chạy · cổng " + host.RunningPort;
                statusColor = t.Success;
            }
            else if (!string.IsNullOrEmpty(host.LastError))
            {
                _statusPill.Text = "Lỗi máy chủ LAN: " + host.LastError;
                statusColor = t.Danger;
            }
            else
            {
                _statusPill.Text = "Máy chủ LAN đang tắt (dùng chung Order từ xa)";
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

            string kdsUrl = running ? cfg.BuildKdsUrl(_autoIp) : "";
            _txtUrl.Text = kdsUrl;

            bool hasUrl = running && !string.IsNullOrWhiteSpace(kdsUrl);
            _btnCopyUrl.Enabled = hasUrl;
            _btnRotateKey.Enabled = _canManage && running;
            _btnOpenLocal.Enabled = hasUrl;

            _picQr.Visible = hasUrl;
            _lblQrOff.Visible = !hasUrl;
            _lblQrOff.BackColor = Draw.Mix(t.Surface, t.TextMuted, 0.10f);
            _lblQrOff.ForeColor = t.TextMuted;

            UpdateQrImage(kdsUrl);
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
                _picQr.Image = QrBitmapRenderer.Render(qrUrl, 360, 4);
            }
            catch
            {
            }
        }

        private void RefreshDevices()
        {
            string selectedId = SelectedDeviceId();
            List<KdsDeviceInfo> devices = RemoteOrderHost.Instance.ListKdsDevices();

            _grid.Rows.Clear();
            int restoreIdx = -1;
            for (int i = 0; i < devices.Count; i++)
            {
                KdsDeviceInfo d = devices[i];
                string station = string.IsNullOrWhiteSpace(d.StationName) ? "Chưa chọn" : d.StationName;
                string lastSeen = d.LastSeenAt == DateTime.MinValue
                    ? "Chưa kết nối"
                    : d.LastSeenAt.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                int idx = _grid.Rows.Add(d.Name ?? "", d.Ip ?? "", station, lastSeen);
                _grid.Rows[idx].Tag = d;
                if (selectedId != null && string.Equals(d.Id, selectedId, StringComparison.Ordinal))
                    restoreIdx = idx;
            }

            if (restoreIdx >= 0 && restoreIdx < _grid.Rows.Count)
                _grid.Rows[restoreIdx].Selected = true;

            _lblDevicesTitle.Text = "Thiết bị KDS (" + devices.Count + ")";
            _lblNoDevices.Visible = devices.Count == 0;
            LayoutNoDevicesLabel();
            UpdateDeviceButtons();
        }

        private string SelectedDeviceId()
        {
            if (_grid.SelectedRows.Count == 0)
                return null;
            var d = _grid.SelectedRows[0].Tag as KdsDeviceInfo;
            return d != null ? d.Id : null;
        }

        private void UpdateDeviceButtons()
        {
            _btnRevoke.Enabled = _canManage && _grid.SelectedRows.Count > 0;
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            _statusBar.BackColor = t.Background;
            _columns.BackColor = t.Background;
            _qrCard.BackColor = t.Surface;
            _devicesCard.BackColor = t.Surface;
            _qrArea.BackColor = t.Surface;
            _picQr.BackColor = t.Surface;
            _lnkNetSetup.BackColor = t.Background;
            _lnkNetSetup.LinkColor = t.Primary;
            _lnkNetSetup.ActiveLinkColor = t.Primary;
            _lnkNetSetup.VisitedLinkColor = t.Primary;

            ThemeApplier.ApplyButton(_btnEnableServer, t, _btnEnableServer.Tag as string);
            _btnEnableServer.SurfaceColor = t.Background;

            for (int i = 0; i < _cardButtons.Count; i++)
            {
                FlatButton b = _cardButtons[i];
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
                b.SurfaceColor = t.Surface;
            }
            ThemeApplier.ApplyGrid(_grid, t);
            RefreshStatusAndQr();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                RemoteOrderHost.Instance.StateChanged -= OnHostStateChanged;
                RemoteOrderHost.Instance.KdsDevicesChanged -= OnHostKdsDevicesChanged;
                _refreshTimer.Stop();
                _refreshTimer.Dispose();
                if (_picQr.Image != null)
                {
                    _picQr.Image.Dispose();
                    _picQr.Image = null;
                }
                _font.Dispose();
                _boldFont.Dispose();
                _headerFont.Dispose();
                _smallFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
