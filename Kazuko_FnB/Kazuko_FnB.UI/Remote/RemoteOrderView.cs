using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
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
        private const int EmSetCueBanner = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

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
        private readonly Label _lblLeftTitle = new Label { Text = "Trạng thái & cài đặt", Dock = DockStyle.Top, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly ThemedCheckBox _chkEnabled = new ThemedCheckBox { Text = "Cho phép order từ xa", AutoSize = false };
        private readonly Label _lblStatus = new Label { AutoSize = false, UseMnemonic = false };
        private readonly NumberBox _numPort = new NumberBox { Minimum = 1m, Maximum = 65535m, DecimalPlaces = 0, ThousandsSeparator = false, Value = RemoteOrderSettings.DefaultPort };
        private readonly FlatButton _btnApplyPort;
        private readonly ComboBox _cboIp = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly TextBox _txtManualHost = new TextBox();
        private readonly FlatButton _btnNetSetup;
        private readonly FlatButton _btnPing;
        private readonly FlatButton _btnRotateKey;
        private readonly FlatButton _btnGuide;
        private readonly FlatButton _btnVietQr;

        // ---- Cột giữa: QR lớn + địa chỉ dạng chữ ----
        private readonly Panel _midCard = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Label _lblMidTitle = new Label { Text = "Mã QR kết nối", AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly FlatButton _btnPrintQr;
        private readonly PictureBox _picQr = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom };
        private readonly TextBox _txtUrl = new TextBox { ReadOnly = true };
        private readonly FlatButton _btnCopyUrl;
        private readonly Label _lblQrHint = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };

        // ---- Cột phải: Thiết bị đang kết nối ----
        private readonly Panel _rightCard = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Label _lblRightTitle = new Label { Text = "Thiết bị đang kết nối (0)", AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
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
            _btnPrintQr = MakeButton(s, "In QR", null, delegate { OnPrintQrClick(); });
            _btnCopyUrl = MakeButton(s, "Sao chép", null, delegate { OnCopyUrlClick(); });
            _btnDisconnect = MakeButton(s, "Ngắt", "danger", delegate { OnDisconnectClick(); });
            _btnRefresh = MakeButton(s, "Làm mới", null, delegate { RefreshDevices(); });

            BuildLayout(s);
            ApplyPermissions();

            _chkEnabled.CheckedChanged += delegate { if (!_loading) OnToggleEnabled(); };
            _cboIp.SelectedIndexChanged += delegate { if (!_loading) OnHostSelectionChanged(); };
            _txtManualHost.Leave += delegate { if (!_loading) OnHostSelectionChanged(); };
            _txtManualHost.KeyDown += delegate (object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    OnHostSelectionChanged();
                }
            };
            _txtManualHost.HandleCreated += delegate
            {
                SendMessage(_txtManualHost.Handle, EmSetCueBanner, (IntPtr)1, "Để trống = dùng IP ở trên");
            };
            _grid.SelectionChanged += delegate { UpdateDisconnectButton(); };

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

        private void BuildLayout(float s)
        {
            int pad = (int)(6 * s);
            Padding = new Padding(pad);

            _columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            _columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            _columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 37f));
            _columns.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            BuildLeftCard(s);
            BuildMiddleCard(s);
            BuildRightCard(s);

            _leftCard.Margin = new Padding(0, 0, pad, 0);
            _midCard.Margin = new Padding(0, 0, pad, 0);
            _rightCard.Margin = new Padding(0);

            _columns.Controls.Add(_leftCard, 0, 0);
            _columns.Controls.Add(_midCard, 1, 0);
            _columns.Controls.Add(_rightCard, 2, 0);
            Controls.Add(_columns);
        }

        private void BuildLeftCard(float s)
        {
            int pad = (int)(8 * s);
            _leftCard.Padding = new Padding(pad);
            _lblLeftTitle.Font = _headerFont;
            _lblLeftTitle.Height = (int)(24 * s);

            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 8,
                Tag = "surface"
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(30 * s))); // Công tắc
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(54 * s))); // Trạng thái + cảnh báo Public
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(32 * s))); // Cổng
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(32 * s))); // Chọn IP
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(32 * s))); // Nhập tay
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(38 * s))); // Nút hàng 1
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(38 * s))); // Nút hàng 2
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(38 * s))); // Tài khoản VietQR

            _chkEnabled.Font = _boldFont;
            _chkEnabled.Dock = DockStyle.Fill;
            body.Controls.Add(_chkEnabled, 0, 0);

            _lblStatus.Font = _smallFont;
            _lblStatus.Dock = DockStyle.Fill;
            _lblStatus.TextAlign = ContentAlignment.TopLeft;
            body.Controls.Add(_lblStatus, 0, 1);

            // Hàng Cổng
            var portRow = MakeInputRow(s, "Cổng:", 72);
            var portRight = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Tag = "surface" };
            portRight.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            portRight.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            _numPort.Font = _font;
            _numPort.Dock = DockStyle.Fill;
            _numPort.Margin = new Padding(0, (int)(2 * s), (int)(4 * s), (int)(2 * s));
            _btnApplyPort.Dock = DockStyle.Fill;
            _btnApplyPort.Margin = new Padding(0, (int)(1 * s), 0, (int)(1 * s));
            portRight.Controls.Add(_numPort, 0, 0);
            portRight.Controls.Add(_btnApplyPort, 1, 0);
            portRow.Controls.Add(portRight, 1, 0);
            body.Controls.Add(portRow, 0, 2);

            // Hàng Chọn IP
            var ipRow = MakeInputRow(s, "IP QR:", 72);
            _cboIp.Font = _font;
            var ipFrame = new FieldFrame(_cboIp, 0) { Dock = DockStyle.Fill, Margin = new Padding(0, (int)(2 * s), 0, (int)(2 * s)) };
            _frames.Add(ipFrame);
            ipRow.Controls.Add(ipFrame, 1, 0);
            body.Controls.Add(ipRow, 0, 3);

            // Hàng Nhập tay
            var hostRow = MakeInputRow(s, "Nhập tay:", 72);
            _txtManualHost.Font = _font;
            _txtManualHost.Dock = DockStyle.Fill;
            _txtManualHost.Margin = new Padding(0, (int)(3 * s), 0, (int)(2 * s));
            hostRow.Controls.Add(_txtManualHost, 1, 0);
            body.Controls.Add(hostRow, 0, 4);

            // Hàng nút 1, 2 & Tài khoản VietQR
            body.Controls.Add(MakeTwoButtonRow(s, _btnNetSetup, _btnPing), 0, 5);
            body.Controls.Add(MakeTwoButtonRow(s, _btnRotateKey, _btnGuide), 0, 6);
            _btnVietQr.Dock = DockStyle.Fill;
            _btnVietQr.Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s));
            body.Controls.Add(_btnVietQr, 0, 7);

            _leftCard.Controls.Add(body);
            _leftCard.Controls.Add(_lblLeftTitle);
            body.BringToFront();
        }

        private void BuildMiddleCard(float s)
        {
            int pad = (int)(8 * s);
            _midCard.Padding = new Padding(pad);

            var topBar = new TableLayoutPanel { Dock = DockStyle.Top, Height = (int)(34 * s), ColumnCount = 2, RowCount = 1, Tag = "surface" };
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(78 * s)));
            _lblMidTitle.Font = _headerFont;
            _lblMidTitle.Dock = DockStyle.Fill;
            _btnPrintQr.Dock = DockStyle.Fill;
            _btnPrintQr.Margin = new Padding((int)(4 * s), (int)(2 * s), 0, (int)(2 * s));
            topBar.Controls.Add(_lblMidTitle, 0, 0);
            topBar.Controls.Add(_btnPrintQr, 1, 0);

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = (int)(60 * s), Tag = "surface" };
            var urlRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = (int)(30 * s), ColumnCount = 2, RowCount = 1, Tag = "surface" };
            urlRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            urlRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(74 * s)));
            _txtUrl.Font = _smallFont;
            _txtUrl.Dock = DockStyle.Fill;
            _txtUrl.Margin = new Padding(0, (int)(2 * s), (int)(4 * s), (int)(2 * s));
            _btnCopyUrl.Dock = DockStyle.Fill;
            _btnCopyUrl.Font = _smallFont;
            _btnCopyUrl.Margin = new Padding(0, (int)(1 * s), 0, (int)(1 * s));
            urlRow.Controls.Add(_txtUrl, 0, 0);
            urlRow.Controls.Add(_btnCopyUrl, 1, 0);

            _lblQrHint.Font = _smallFont;
            _lblQrHint.Dock = DockStyle.Fill;
            _lblQrHint.TextAlign = ContentAlignment.MiddleCenter;
            _lblQrHint.Text = "Quét QR bằng camera điện thoại trong Wi-Fi nội bộ";

            bottom.Controls.Add(_lblQrHint);
            bottom.Controls.Add(urlRow);
            _lblQrHint.BringToFront();

            _picQr.Padding = new Padding((int)(4 * s));

            _midCard.Controls.Add(_picQr);
            _midCard.Controls.Add(bottom);
            _midCard.Controls.Add(topBar);
            _picQr.BringToFront();
        }

        private void BuildRightCard(float s)
        {
            int pad = (int)(8 * s);
            _rightCard.Padding = new Padding(pad);

            var topBar = new TableLayoutPanel { Dock = DockStyle.Top, Height = (int)(34 * s), ColumnCount = 3, RowCount = 1, Tag = "surface" };
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(72 * s)));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(80 * s)));

            _lblRightTitle.Font = _headerFont;
            _lblRightTitle.Dock = DockStyle.Fill;
            _btnDisconnect.Dock = DockStyle.Fill;
            _btnDisconnect.Margin = new Padding((int)(4 * s), (int)(2 * s), (int)(4 * s), (int)(2 * s));
            _btnRefresh.Dock = DockStyle.Fill;
            _btnRefresh.Margin = new Padding(0, (int)(2 * s), 0, (int)(2 * s));

            topBar.Controls.Add(_lblRightTitle, 0, 0);
            topBar.Controls.Add(_btnDisconnect, 1, 0);
            topBar.Controls.Add(_btnRefresh, 2, 0);

            RemoteOrderUi.StyleGrid(_grid, s, _font);
            _grid.Columns.Add(RemoteOrderUi.Column(s, "Tài khoản", 88, true));
            _grid.Columns.Add(RemoteOrderUi.Column(s, "IP", 96));
            _grid.Columns.Add(RemoteOrderUi.Column(s, "Bàn đang giữ", 84));
            _grid.Columns.Add(RemoteOrderUi.Column(s, "Thao tác gần nhất", 96));

            _rightCard.Controls.Add(_grid);
            _rightCard.Controls.Add(topBar);
            _grid.BringToFront();
        }

        private TableLayoutPanel MakeInputRow(float s, string caption, int labelWidth)
        {
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Tag = "surface" };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(labelWidth * s)));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            row.Controls.Add(new Label
            {
                Text = caption,
                Font = _font,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            }, 0, 0);
            return row;
        }

        private static TableLayoutPanel MakeTwoButtonRow(float s, FlatButton left, FlatButton right)
        {
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Tag = "surface" };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            int g = (int)(3 * s);
            left.Dock = DockStyle.Fill;
            left.Margin = new Padding(0, g, g, g);
            right.Dock = DockStyle.Fill;
            right.Margin = new Padding(g, g, 0, g);
            row.Controls.Add(left, 0, 0);
            row.Controls.Add(right, 1, 0);
            return row;
        }

        private void ApplyPermissions()
        {
            _chkEnabled.Enabled = _canManage;
            _numPort.Enabled = _canManage;
            _btnApplyPort.Enabled = _canManage;
            _cboIp.Enabled = _canManage;
            _txtManualHost.ReadOnly = !_canManage;
            _btnNetSetup.Enabled = _canManage;
            _btnRotateKey.Enabled = _canManage;
            _btnVietQr.Visible = _canManage;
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
            RefreshStatusAndQr();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                RemoteOrderHost.Instance.StateChanged -= OnHostStateChanged;
                RemoteOrderHost.Instance.DevicesChanged -= OnHostDevicesChanged;
                ThemeManager.ThemeChanged -= OnThemeChanged;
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
