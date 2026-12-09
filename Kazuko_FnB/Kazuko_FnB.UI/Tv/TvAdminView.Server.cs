using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net.NetworkInformation;
using System.Windows.Forms;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Tv
{
    /// <summary>
    /// Phần kết nối máy chủ LAN, cảnh báo đổi IP máy quầy (NetworkAddressChanged) và làm mới trạng thái runtime TV
    /// cho <see cref="TvAdminView"/>.
    /// </summary>
    internal sealed partial class TvAdminView
    {
        private readonly RemoteNoticeBox _ipWarningBox = new RemoteNoticeBox
        {
            Dock = DockStyle.Bottom,
            Visible = false
        };
        private readonly Timer _runtimeTimer = new Timer { Interval = 4000 };

        private FlatButton _btnIpGuide;
        private TvIpMismatchResult _ipMismatch;

        private void InitTvServerIntegration(float s)
        {
            _btnIpGuide = RegisterButton(TvUiHelpers.MakeButton(s, _smallFont, "Hướng dẫn", null, delegate { OnIpGuideClick(); }));
            _btnIpGuide.Margin = new Padding(0);

            _ipWarningBox.Height = (int)Math.Round(44 * s);
            _ipWarningBox.Padding = new Padding((int)Math.Round(10 * s), (int)Math.Round(4 * s), (int)Math.Round(8 * s), (int)Math.Round(4 * s));
            _ipWarningBox.MessageFont = _smallFont;
            _ipWarningBox.SetActionButton(_btnIpGuide, (int)Math.Round(96 * s));

            _runtimeTimer.Tick += OnRuntimeTimerTick;
            _runtimeTimer.Start();

            RemoteOrderHost.Instance.TvDevicesChanged += OnTvDevicesChangedFromServer;
            NetworkChange.NetworkAddressChanged += OnNetworkAddressChanged;
        }

        private void DisposeTvServerIntegration()
        {
            _runtimeTimer.Stop();
            _runtimeTimer.Tick -= OnRuntimeTimerTick;
            _runtimeTimer.Dispose();
            RemoteOrderHost.Instance.TvDevicesChanged -= OnTvDevicesChangedFromServer;
            NetworkChange.NetworkAddressChanged -= OnNetworkAddressChanged;
        }

        private void OnRuntimeTimerTick(object sender, EventArgs e)
        {
            if (IsDisposed || Disposing || !Visible)
                return;
            if (_tabs.SelectedTab == _tabDevices)
                RefreshDevicesRuntimeCells();
        }

        private void OnTvDevicesChangedFromServer(object sender, EventArgs e)
        {
            PostToUi(delegate
            {
                SyncServerManagedDeviceFieldsFromDisk();
                RefreshDevicesGrid();
                RefreshServerStatusBanner();
            });
        }

        private void OnNetworkAddressChanged(object sender, EventArgs e)
        {
            PostToUi(delegate
            {
                ReloadAutoIp();
                RefreshServerStatusBanner();
            });
        }

        private void ReloadAutoIp()
        {
            try
            {
                List<NetworkIpOption> ipOptions = RemoteNetworkHelper.GetLocalIpv4Options();
                _autoIp = RemoteNetworkHelper.GetDefaultIpv4(ipOptions);
            }
            catch
            {
                _autoIp = "";
            }
        }

        /// <summary>
        /// Đồng bộ riêng TokenHash và PairedIp từ tv-config.dat trên đĩa vào bản làm việc _config
        /// mà không làm mất thay đổi chưa lưu của người dùng ở các tab.
        /// </summary>
        private void SyncServerManagedDeviceFieldsFromDisk()
        {
            if (_config == null || _config.Devices == null)
                return;
            try
            {
                TvConfig onDisk = _service.LoadConfig();
                if (onDisk == null || onDisk.Devices == null)
                    return;

                var byId = new Dictionary<string, TvDevice>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < onDisk.Devices.Count; i++)
                {
                    TvDevice d = onDisk.Devices[i];
                    if (d != null && !string.IsNullOrWhiteSpace(d.Id))
                        byId[d.Id] = d;
                }

                for (int i = 0; i < _config.Devices.Count; i++)
                {
                    TvDevice local = _config.Devices[i];
                    TvDevice disk;
                    if (local != null && !string.IsNullOrWhiteSpace(local.Id) && byId.TryGetValue(local.Id, out disk))
                    {
                        local.TokenHash = disk.TokenHash ?? "";
                        local.PairedIp = disk.PairedIp ?? "";
                    }
                }
            }
            catch
            {
            }
        }

        private void UpdateIpMismatchBanner(ThemeTokens t, string currentHostIp)
        {
            if (_config == null || _config.Devices == null)
            {
                _ipMismatch = new TvIpMismatchResult();
            }
            else
            {
                _ipMismatch = TvNetworkRules.CheckPairedIpMismatch(currentHostIp, _config.Devices);
            }

            bool showWarn = _ipMismatch != null && _ipMismatch.HasMismatch;
            if (showWarn)
            {
                Color warn = t.Warning;
                _ipWarningBox.AccentColor = warn;
                _ipWarningBox.FillColor = Draw.Mix(t.Surface, warn, 0.18f);
                _ipWarningBox.SurfaceColor = t.Background;
                _ipWarningBox.SetMessage(TvNetworkRules.FormatMismatchWarning(_ipMismatch), t.Text);
                ThemeApplier.ApplyButton(_btnIpGuide, t, null);
                _btnIpGuide.SurfaceColor = _ipWarningBox.FillColor;
                _ipWarningBox.Visible = true;
                _ipWarningBox.Invalidate();
            }
            else
            {
                _ipWarningBox.Visible = false;
            }

            int baseH = (int)Math.Round(42 * _scale);
            int warnH = showWarn ? _ipWarningBox.Height + (int)Math.Round(6 * _scale) : 0;
            if (_topBar.Height != baseH + warnH)
                _topBar.Height = baseH + warnH;
        }

        private void OnIpGuideClick()
        {
            string guide =
                "HƯỚNG DẪN GIỮ IP CỐ ĐỊNH CHO MÁY QUẦY\r\n" +
                "======================================================================\r\n" +
                "\r\n" +
                "Vì trình duyệt trên TV không tự dò IP mới trong mạng LAN, khi máy quầy đổi IP\r\n" +
                "các TV đã ghép sẽ mất kết nối và cần quét lại mã QR.\r\n" +
                "\r\n" +
                "CÁCH 1 — Đặt DHCP Reservation trên modem / router (khuyên dùng):\r\n" +
                "1. Mở trang quản trị modem/router (thường là 192.168.1.1 hoặc 192.168.0.1).\r\n" +
                "2. Vào mục DHCP Server → Address Reservation / Static Lease.\r\n" +
                "3. Chọn máy quầy (theo địa chỉ MAC) và gán cố định IP hiện tại.\r\n" +
                "4. Lưu lại; từ sau router luôn cấp đúng một IP cho máy quầy.\r\n" +
                "\r\n" +
                "CÁCH 2 — Đặt IP tĩnh trực tiếp trên Windows:\r\n" +
                "1. Mở Settings → Network & internet → Wi-Fi hoặc Ethernet → Edit IP assignment.\r\n" +
                "2. Chọn Manual → bật IPv4, nhập IP nằm ngoài dải cấp tự động của router,\r\n" +
                "   Subnet mask (255.255.255.0), Gateway (IP modem) và DNS (8.8.8.8).\r\n" +
                "\r\n" +
                "LƯU Ý THÊM:\r\n" +
                "• Nên tắt chế độ tự ngủ (Sleep) trên máy quầy để TV không bị mất nguồn media.\r\n" +
                "• Sau khi đổi sang IP cố định, mở lại tab TV và bấm \"Ghép / Ghép lại\" để TV nhận địa chỉ mới.";

            EInvoiceTextDialog.ShowText(
                FindForm(),
                "Hướng dẫn đặt IP cố định cho máy quầy",
                "Giữ IP máy quầy không đổi để TV luôn tự nối lại sau khi khởi động.",
                guide);
        }
    }
}
