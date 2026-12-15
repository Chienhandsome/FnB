using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Tab "Từ xa" (docs/specs/order-tu-xa/giao-dien.md §1): 3 cột gọn, không cuộn dọc ở 1366×768 (kể cả 125%/150% DPI).
    /// Trái: công tắc bật/tắt, trạng thái, cổng, chọn IP / nhập tay, Cài đặt mạng, Kiểm tra, Đổi mã, Hướng dẫn.
    /// Giữa: QR lớn + địa chỉ dạng chữ. Phải: lưới thiết bị đang kết nối + nút Ngắt.
    /// </summary>
    internal sealed partial class RemoteOrderView : Panel
    {
        private readonly UserSession _session;
        private readonly bool _canManage;
        private readonly Font _font;
        private readonly Font _boldFont;
        private readonly Font _headerFont;
        private readonly Font _smallFont;

        private readonly TableLayoutPanel _columns = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1
        };

        // ---- Cột trái: Trạng thái & cài đặt ----
        private readonly Panel _leftCard = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Label _lblLeftTitle = new Label { Text = "Trạng thái & cài đặt", Dock = DockStyle.Top, AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly RemoteToggleSwitch _chkEnabled = new RemoteToggleSwitch { Text = "Cho phép order từ xa" };
        private readonly NumberBox _numPort = new NumberBox { Minimum = 1m, Maximum = 65535m, DecimalPlaces = 0, ThousandsSeparator = false, Value = RemoteOrderSettings.DefaultPort, BorderStyle = BorderStyle.None };
        private readonly FlatButton _btnApplyPort;
        private readonly ComboBox _cboIp = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly InputBox _txtManualHost = new InputBox();
        private readonly FlatButton _btnNetSetup;
        private readonly FlatButton _btnPing;
        private readonly FlatButton _btnRotateKey;
        private readonly FlatButton _btnGuide;
        private readonly FlatButton _btnVietQr;
        private readonly FlatButton _btnFixNetwork;

        // ---- Cột giữa: QR lớn + địa chỉ dạng chữ ----
        private readonly Panel _midCard = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Label _lblMidTitle = new Label { Text = "Mã QR kết nối", AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly FlatButton _btnPrintQr;
        private readonly PictureBox _picQr = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom };
        private readonly InputBox _txtUrl = new InputBox();
        private readonly FlatButton _btnCopyUrl;
        private readonly Label _lblQrHint = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };

        // ---- Cột phải: Thiết bị đang kết nối ----
        private readonly Panel _rightCard = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Label _lblRightTitle = new Label { Text = "Thiết bị đang kết nối (0)", AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly FlatButton _btnDisconnect;
        private readonly FlatButton _btnRefresh;
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };

        private readonly List<FlatButton> _buttons = new List<FlatButton>();
        private readonly List<FieldFrame> _frames = new List<FieldFrame>();
        private List<NetworkIpOption> _ipOptions = new List<NetworkIpOption>();
        private string _autoIp = "127.0.0.1";
        private bool? _isPublicNetwork;
        private bool _loading = true;
        private bool _busyAsync;
        private string _lastQrUrl;
        private readonly Timer _netCheckTimer = new Timer { Interval = 10000 };
        private bool _netCheckRunning;

        public RemoteOrderView(UserSession session)
        {
            _session = session;
            _canManage = RemoteOrderUi.CanManage(session);
            DoubleBuffered = true;
            Dock = DockStyle.Fill;

            float s = DeviceDpi / 96f;
            _font = RemoteOrderUi.Font(9.5f, false);
            _boldFont = RemoteOrderUi.Font(9.5f, true);
            _headerFont = RemoteOrderUi.Font(10.5f, true);
            _smallFont = RemoteOrderUi.Font(8.5f, false);

            _btnApplyPort = MakeButton(s, "Lưu cổng", null, delegate { OnApplyPortClick(); });
            _btnNetSetup = MakeButton(s, "Cài đặt mạng", null, delegate { OnNetworkSetupClick(); });
            _btnPing = MakeButton(s, "Kiểm tra", null, delegate { OnPingClick(); });
            _btnRotateKey = MakeButton(s, "Đổi mã kết nối", null, delegate { OnRotateKeyClick(); });
            _btnGuide = MakeButton(s, "Hướng dẫn", null, delegate { OnGuideClick(); });
            _btnVietQr = MakeButton(s, "Tài khoản VietQR", null, delegate { OnVietQrAccountsClick(); });
            _btnFixNetwork = MakeButton(s, "Mở cài đặt", "primary", delegate { OnOpenWindowsNetworkSettingsClick(); });
            _btnPrintQr = MakeButton(s, "In QR", null, delegate { OnPrintQrClick(); });
            _btnCopyUrl = MakeButton(s, "Sao chép", null, delegate { OnCopyUrlClick(); });
            _btnDisconnect = MakeButton(s, "Ngắt", "danger", delegate { OnDisconnectClick(); });
            _btnRefresh = MakeButton(s, "Làm mới", null, delegate { RefreshDevices(); });
            _btnRefresh.Icon = IconCatalog.Named("refresh");

            BuildLayout(s);
            ApplyPermissions();

            _chkEnabled.CheckedChanged += delegate { if (!_loading) OnToggleEnabled(); };
            _cboIp.SelectedIndexChanged += delegate { if (!_loading) OnHostSelectionChanged(); };
            _txtManualHost.Leave += delegate { if (!_loading) OnHostSelectionChanged(); };
            _txtManualHost.Inner.KeyDown += delegate (object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    OnHostSelectionChanged();
                }
            };
            _grid.SelectionChanged += delegate { UpdateDisconnectButton(); };
            VisibleChanged += delegate { if (Visible) CheckPublicNetworkAsync(); };
            _netCheckTimer.Tick += delegate { if (Visible) CheckPublicNetworkAsync(); };
            _netCheckTimer.Start();

            RemoteOrderHost.Instance.StateChanged += OnHostStateChanged;
            RemoteOrderHost.Instance.DevicesChanged += OnHostDevicesChanged;
            ThemeManager.ThemeChanged += OnThemeChanged;

            LoadInitialState();
            ApplyTheme(ThemeManager.Current);
            _loading = false;
            CheckPublicNetworkAsync();
        }

        private FlatButton MakeButton(float s, string text, string kind, EventHandler click)
        {
            FlatButton b = RemoteOrderUi.Button(s, _font, text, kind, click);
            _buttons.Add(b);
            return b;
        }

        private void ApplyPermissions()
        {
            _chkEnabled.Enabled = _canManage;
            _numPort.Enabled = _canManage;
            _btnApplyPort.Enabled = _canManage;
            _cboIp.Enabled = _canManage;
            _txtManualHost.ReadOnly = !_canManage;
            _btnFixNetwork.Visible = _canManage;
            _btnNetSetup.Enabled = _canManage;
            _btnRotateKey.Enabled = _canManage;
            SetVietQrRowVisible(_canManage);
            _btnVietQr.Enabled = _canManage;
            UpdateDisconnectButton();
        }

        private void UpdateDisconnectButton()
        {
            _btnDisconnect.Enabled = _canManage && _grid.SelectedRows.Count > 0;
        }

        private void LoadInitialState()
        {
            _ipOptions = RemoteNetworkHelper.GetLocalIpv4Options();
            _autoIp = RemoteNetworkHelper.GetDefaultIpv4(_ipOptions);

            RemoteOrderSettings cfg = RemoteOrderHost.Instance.GetSettingsSnapshot();
            _cboIp.Items.Clear();
            _cboIp.Items.Add(new NetworkIpOption { Ip = "", DisplayText = "Tự chọn (" + _autoIp + ")" });
            int selIdx = 0;
            for (int i = 0; i < _ipOptions.Count; i++)
            {
                _cboIp.Items.Add(_ipOptions[i]);
                if (!string.IsNullOrEmpty(cfg.SelectedIp) &&
                    string.Equals(_ipOptions[i].Ip, cfg.SelectedIp, StringComparison.OrdinalIgnoreCase))
                {
                    selIdx = i + 1;
                }
            }
            _cboIp.SelectedIndex = selIdx;
            _numPort.Value = RemoteOrderSettings.NormalizePort(cfg.Port);
            _txtManualHost.Text = cfg.ManualHost ?? "";
            _chkEnabled.Checked = RemoteOrderHost.Instance.IsRunning;

            RefreshStatusAndQr();
            RefreshDevices();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme(ThemeManager.Current);
        }

        private void ApplyTheme(ThemeTokens t)
        {
            ThemeApplier.Apply(this, t);
            BackColor = t.Background;
            _columns.BackColor = t.Background;
            _leftCard.BackColor = t.Surface;
            _midCard.BackColor = t.Surface;
            _rightCard.BackColor = t.Surface;
            _picQr.BackColor = t.Surface;
            foreach (FieldFrame f in _frames)
                f.ApplyTheme(t, t.Surface);
            foreach (FlatButton b in _buttons)
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
            ThemeApplier.ApplyGrid(_grid, t);
            ApplyLeftPaneStyle(t);
            RefreshStatusAndQr();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                RemoteOrderHost.Instance.StateChanged -= OnHostStateChanged;
                RemoteOrderHost.Instance.DevicesChanged -= OnHostDevicesChanged;
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _netCheckTimer.Stop();
                _netCheckTimer.Dispose();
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
