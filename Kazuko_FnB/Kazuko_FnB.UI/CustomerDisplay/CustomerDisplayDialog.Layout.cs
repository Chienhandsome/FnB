using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.CustomerDisplay
{
    /// <summary>
    /// Bố cục 2 tab cho <see cref="CustomerDisplayDialog"/>: Tab 1 (Nội dung + Màn hình 2 + Cây giá),
    /// Tab 2 (Trang web LAN: cờ bật + thanh trạng thái + QR + danh sách thiết bị).
    /// </summary>
    internal sealed partial class CustomerDisplayDialog
    {
        private readonly FlatButton _btnSave;
        private readonly ThemedTabControl _tabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly TabPage _tabGeneral = new TabPage("Hiển thị & Cây giá");
        private readonly TabPage _tabWeb = new TabPage("Trang web (LAN)");

        // ---- Tab 1: Nội dung + Màn hình 2 + Cây giá ----
        private readonly TextBox _txtGreeting = new TextBox { MaxLength = CustomerDisplaySettings.MaxMessageLength };
        private readonly TextBox _txtThankYou = new TextBox { MaxLength = CustomerDisplaySettings.MaxMessageLength };
        private readonly NumberBox _numThanksSec = new NumberBox
        {
            Minimum = CustomerDisplaySettings.MinThankYouSeconds,
            Maximum = CustomerDisplaySettings.MaxThankYouSeconds,
            DecimalPlaces = 0,
            ThousandsSeparator = false
        };
        private readonly ThemedCheckBox _chkShowName = new ThemedCheckBox { Text = "Hiện tên quán", AutoSize = false };
        private readonly ThemedCheckBox _chkShowAddress = new ThemedCheckBox { Text = "Hiện địa chỉ", AutoSize = false };
        private readonly ThemedCheckBox _chkShowPhone = new ThemedCheckBox { Text = "Hiện điện thoại", AutoSize = false };
        private readonly ThemedCheckBox _chkShowLogo = new ThemedCheckBox { Text = "Hiện logo", AutoSize = false };
        private readonly ComboBox _cboScreen = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private FlatButton _btnPreviewScreen;
        private readonly Label _lblPoleInfo = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private FlatButton _btnTestPole;

        // ---- Tab 2: Trang web LAN ----
        private readonly ThemedCheckBox _chkWebEnabled = new ThemedCheckBox { Text = "Bật trang web màn hình phụ", AutoSize = false };
        private readonly RemoteStatusPill _statusPill = new RemoteStatusPill { Dock = DockStyle.Fill };
        private FlatButton _btnEnableServer;
        private readonly LinkLabel _lnkNetSetup = new LinkLabel
        {
            Text = "Cài đặt mạng",
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            LinkBehavior = LinkBehavior.HoverUnderline
        };
        private readonly TableLayoutPanel _webTopBar = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 4, RowCount = 1 };
        private readonly TableLayoutPanel _webColumns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        private readonly Panel _qrCard = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Panel _qrArea = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly PictureBox _picQr = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom };
        private readonly Label _lblQrOff = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Tag = "muted",
            Text = "Bật trang web và máy chủ LAN để hiện mã QR"
        };
        private readonly InputBox _txtUrl = new InputBox();
        private readonly TableLayoutPanel _qrBtnRow = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, Tag = "surface" };
        private FlatButton _btnCopyUrl;
        private FlatButton _btnRotateKey;
        private FlatButton _btnOpenLocal;

        private readonly Panel _devicesCard = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Label _lblDevicesTitle = new Label { Text = "Thiết bị đã ghép (0)", AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private FlatButton _btnRevoke;
        private FlatButton _btnRefresh;
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _lblNoDevices = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Tag = "muted",
            Text = "Chưa có thiết bị nào ghép màn hình phụ"
        };

        private void BuildBody(float s)
        {
            BuildGeneralTab(s);
            BuildWebTab(s);

            _tabs.TabPages.Add(_tabGeneral);
            _tabs.TabPages.Add(_tabWeb);
            Body.Controls.Add(_tabs);
        }

        private void BuildGeneralTab(float s)
        {
            _tabGeneral.Padding = new Padding((int)(10 * s));

            var grpContent = BuildContentGroup(s);
            var idleBar = BuildIdlePlaylistBar(s);
            idleBar.Visible = Services.FeatureGate.Has(Services.FeaturePart.Tv); // danh sách phát thuộc phần TV
            var grpScreen = BuildScreenGroup(s);
            var grpPole = BuildPoleGroup(s);

            var sp1 = new Panel { Dock = DockStyle.Top, Height = (int)(4 * s) };
            var spIdle = new Panel { Dock = DockStyle.Top, Height = (int)(4 * s) };
            var sp2 = new Panel { Dock = DockStyle.Top, Height = (int)(4 * s) };

            _tabGeneral.Controls.Add(grpPole);
            _tabGeneral.Controls.Add(sp2);
            _tabGeneral.Controls.Add(grpScreen);
            _tabGeneral.Controls.Add(spIdle);
            _tabGeneral.Controls.Add(idleBar);
            _tabGeneral.Controls.Add(sp1);
            _tabGeneral.Controls.Add(grpContent);
            grpPole.BringToFront();
        }

        private ThemedGroupBox BuildContentGroup(float s)
        {
            var grp = new ThemedGroupBox
            {
                Text = "Nội dung hiển thị",
                Dock = DockStyle.Top,
                Height = (int)(142 * s),
                Padding = new Padding((int)(10 * s), (int)(20 * s), (int)(10 * s), (int)(6 * s)),
                Font = _boldFont
            };

            var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4 };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(146 * s)));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 4; r++)
                tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));

            _txtGreeting.Font = _font;
            _txtGreeting.Dock = DockStyle.Fill;
            _txtGreeting.Margin = new Padding(0, (int)(2 * s), 0, (int)(2 * s));

            _txtThankYou.Font = _font;
            _txtThankYou.Dock = DockStyle.Fill;
            _txtThankYou.Margin = new Padding(0, (int)(2 * s), 0, (int)(2 * s));

            var secRow = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            _numThanksSec.Font = _font;
            _numThanksSec.SetBounds(0, (int)(2 * s), (int)(74 * s), (int)(26 * s));
            var lblSecHint = new Label
            {
                Text = "giây (0 – 30; chọn 0 để về màn chờ ngay)",
                AutoSize = false,
                UseMnemonic = false,
                Tag = "muted",
                Font = _smallFont,
                TextAlign = ContentAlignment.MiddleLeft
            };
            lblSecHint.SetBounds(_numThanksSec.Right + (int)(8 * s), 0, (int)(360 * s), (int)(28 * s));
            secRow.Controls.Add(_numThanksSec);
            secRow.Controls.Add(lblSecHint);

            var chkRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0) };
            for (int c = 0; c < 4; c++)
                chkRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            chkRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            ThemedCheckBox[] checks = { _chkShowName, _chkShowAddress, _chkShowPhone, _chkShowLogo };
            for (int i = 0; i < checks.Length; i++)
            {
                checks[i].Font = _font;
                checks[i].Dock = DockStyle.Fill;
                checks[i].Margin = new Padding(0);
                chkRow.Controls.Add(checks[i], i, 0);
            }

            tbl.Controls.Add(MakeFieldLabel("Câu chào:"), 0, 0);
            tbl.Controls.Add(_txtGreeting, 1, 0);
            tbl.Controls.Add(MakeFieldLabel("Lời cảm ơn:"), 0, 1);
            tbl.Controls.Add(_txtThankYou, 1, 1);
            tbl.Controls.Add(MakeFieldLabel("Hiện cảm ơn:"), 0, 2);
            tbl.Controls.Add(secRow, 1, 2);
            tbl.Controls.Add(MakeFieldLabel("Thông tin quán:"), 0, 3);
            tbl.Controls.Add(chkRow, 1, 3);

            grp.Controls.Add(tbl);
            return grp;
        }

        private ThemedGroupBox BuildScreenGroup(float s)
        {
            var grp = new ThemedGroupBox
            {
                Text = "Màn hình 2 (máy quầy)",
                Dock = DockStyle.Top,
                Height = (int)(76 * s),
                Padding = new Padding((int)(10 * s), (int)(20 * s), (int)(10 * s), (int)(6 * s)),
                Font = _boldFont
            };

            var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2 };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(146 * s)));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(126 * s)));
            tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(32 * s)));
            tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _cboScreen.Font = _font;
            _cboScreen.Dock = DockStyle.Fill;
            _cboScreen.Margin = new Padding(0, (int)(3 * s), (int)(8 * s), (int)(3 * s));

            _btnPreviewScreen = RemoteOrderUi.Button(s, _font, "Mở thử (10s)", null, delegate { OnPreviewScreenClick(); });
            _btnPreviewScreen.Dock = DockStyle.Fill;
            _btnPreviewScreen.Margin = new Padding(0, (int)(1 * s), 0, (int)(1 * s));

            var lblHint = new Label
            {
                Text = "Bật/tắt cửa sổ màn hình 2 bằng ô 'Có màn hình phụ' ở nhóm Cảm ứng (Cấu hình toàn hệ thống).",
                Dock = DockStyle.Fill,
                AutoSize = false,
                UseMnemonic = false,
                Tag = "muted",
                Font = _smallFont,
                TextAlign = ContentAlignment.MiddleLeft
            };

            tbl.Controls.Add(MakeFieldLabel("Chọn màn hình:"), 0, 0);
            tbl.Controls.Add(_cboScreen, 1, 0);
            tbl.Controls.Add(_btnPreviewScreen, 2, 0);
            tbl.Controls.Add(lblHint, 0, 1);
            tbl.SetColumnSpan(lblHint, 3);

            grp.Controls.Add(tbl);
            return grp;
        }

        private ThemedGroupBox BuildPoleGroup(float s)
        {
            var grp = new ThemedGroupBox
            {
                Text = "Cây hiển thị giá (cổng COM)",
                Dock = DockStyle.Fill,
                Padding = new Padding((int)(10 * s), (int)(20 * s), (int)(10 * s), (int)(6 * s)),
                Font = _boldFont
            };

            var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(126 * s)));
            tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(30 * s)));
            tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _lblPoleInfo.Font = _font;
            _lblPoleInfo.Dock = DockStyle.Fill;

            _btnTestPole = RemoteOrderUi.Button(s, _font, "Thử cây giá", null, delegate { OnTestPoleDisplayClick(); });
            _btnTestPole.Dock = DockStyle.Fill;
            _btnTestPole.Margin = new Padding((int)(8 * s), (int)(1 * s), 0, (int)(1 * s));

            var lblHint = new Label
            {
                Text = "Cài đặt bật/tắt, cổng COM và kiểu 1 dòng/2 dòng ở nhóm Thiết bị khác trong Cấu hình toàn hệ thống.",
                Dock = DockStyle.Fill,
                AutoSize = false,
                UseMnemonic = false,
                Tag = "muted",
                Font = _smallFont,
                TextAlign = ContentAlignment.MiddleLeft
            };

            tbl.Controls.Add(_lblPoleInfo, 0, 0);
            tbl.Controls.Add(_btnTestPole, 1, 0);
            tbl.Controls.Add(lblHint, 0, 1);
            tbl.SetColumnSpan(lblHint, 2);

            grp.Controls.Add(tbl);
            return grp;
        }

        private void BuildWebTab(float s)
        {
            _tabWeb.Padding = new Padding((int)(10 * s));
            int gap = (int)(10 * s);

            _webTopBar.Height = (int)(38 * s);
            _webTopBar.Padding = new Padding(0, 0, 0, (int)(4 * s));
            _webTopBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(218 * s)));
            _webTopBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _webTopBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _webTopBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(104 * s)));
            _webTopBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _chkWebEnabled.Font = _boldFont;
            _chkWebEnabled.Dock = DockStyle.Fill;
            _chkWebEnabled.Margin = new Padding(0, 0, (int)(6 * s), 0);

            _statusPill.Font = _smallFont;
            _statusPill.Margin = new Padding(0, 0, (int)(6 * s), 0);

            _btnEnableServer = RemoteOrderUi.Button(s, _boldFont, "Bật máy chủ", "primary", delegate { OnEnableServerClick(); });
            _btnEnableServer.Width = (int)(104 * s);
            _btnEnableServer.Height = (int)(30 * s);
            _btnEnableServer.Margin = new Padding(0, (int)(1 * s), (int)(6 * s), (int)(1 * s));

            _lnkNetSetup.Font = _boldFont;
            _lnkNetSetup.LinkClicked += delegate { OnNetworkSetupClick(); };

            _webTopBar.Controls.Add(_chkWebEnabled, 0, 0);
            _webTopBar.Controls.Add(_statusPill, 1, 0);
            _webTopBar.Controls.Add(_btnEnableServer, 2, 0);
            _webTopBar.Controls.Add(_lnkNetSetup, 3, 0);

            _webColumns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44f));
            _webColumns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56f));
            _webColumns.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            BuildQrCard(s);
            BuildDevicesCard(s);

            _qrCard.Margin = new Padding(0, 0, gap, 0);
            _devicesCard.Margin = new Padding(0);
            _webColumns.Controls.Add(_qrCard, 0, 0);
            _webColumns.Controls.Add(_devicesCard, 1, 0);

            _tabWeb.Controls.Add(_webColumns);
            _tabWeb.Controls.Add(_webTopBar);
            _webColumns.BringToFront();
        }

        private void BuildQrCard(float s)
        {
            _qrCard.Padding = new Padding((int)(8 * s));

            _txtUrl.Inner.Font = _smallFont;
            _txtUrl.ReadOnly = true;

            _btnCopyUrl = MakeCardButton(s, "Chép link", null, delegate { OnCopyUrlClick(); });
            _btnRotateKey = MakeCardButton(s, "Đổi khóa", null, delegate { OnRotateKeyClick(); });
            _btnOpenLocal = MakeCardButton(s, "Mở máy này", "primary", delegate { OnOpenLocalClick(); });

            _qrBtnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
            _qrBtnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
            _qrBtnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36f));
            _qrBtnRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _btnCopyUrl.Dock = DockStyle.Fill;
            _btnCopyUrl.Margin = new Padding(0, 0, (int)(3 * s), 0);
            _btnRotateKey.Dock = DockStyle.Fill;
            _btnRotateKey.Margin = new Padding((int)(2 * s), 0, (int)(2 * s), 0);
            _btnOpenLocal.Dock = DockStyle.Fill;
            _btnOpenLocal.Margin = new Padding((int)(3 * s), 0, 0, 0);

            _qrBtnRow.Controls.Add(_btnCopyUrl, 0, 0);
            _qrBtnRow.Controls.Add(_btnRotateKey, 1, 0);
            _qrBtnRow.Controls.Add(_btnOpenLocal, 2, 0);

            _lblQrOff.Font = _smallFont;

            _qrArea.Controls.Add(_picQr);
            _qrArea.Controls.Add(_lblQrOff);
            _qrArea.Controls.Add(_txtUrl);
            _qrArea.Controls.Add(_qrBtnRow);
            _qrArea.Layout += delegate { LayoutQrArea(); };

            _qrCard.Controls.Add(_qrArea);
        }

        private void LayoutQrArea()
        {
            float s = Dpi;
            int w = _qrArea.ClientSize.Width;
            int h = _qrArea.ClientSize.Height;
            int urlH = (int)(30 * s);
            int btnH = (int)(32 * s);
            int gap = (int)(6 * s);
            int qr = Math.Max(48, Math.Min(w, h - urlH - btnH - gap * 2));
            int blockH = qr + urlH + btnH + gap * 2;
            int top = Math.Max(0, (h - blockH) / 2);

            var qrRect = new Rectangle((w - qr) / 2, top, qr, qr);
            _picQr.Bounds = qrRect;
            _lblQrOff.Bounds = qrRect;
            _txtUrl.SetBounds(0, top + qr + gap, w, urlH);
            _qrBtnRow.SetBounds(0, top + qr + gap + urlH + gap, w, btnH);
        }

        private void BuildDevicesCard(float s)
        {
            _devicesCard.Padding = new Padding((int)(8 * s));

            var topBar = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = (int)(34 * s),
                ColumnCount = 3,
                RowCount = 1,
                Tag = "surface"
            };
            _lblDevicesTitle.Font = _headerFont;
            _lblDevicesTitle.Dock = DockStyle.Fill;
            _btnRevoke = MakeCardButton(s, "Thu hồi", "danger", delegate { OnRevokeDeviceClick(); });
            _btnRevoke.Dock = DockStyle.Fill;
            _btnRevoke.Margin = new Padding((int)(4 * s), (int)(1 * s), (int)(4 * s), (int)(1 * s));
            _btnRefresh = MakeCardButton(s, "Làm mới", null, delegate { RefreshDevices(); });
            _btnRefresh.Icon = IconCatalog.Named("refresh");
            _btnRefresh.Dock = DockStyle.Fill;
            _btnRefresh.Margin = new Padding(0, (int)(1 * s), 0, (int)(1 * s));

            int refreshIconW = _btnRefresh.Icon != null ? (int)Math.Round((_btnRefresh.IconSize + 6) * s) : 0;
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(82 * s)));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Math.Max((int)(84 * s) + refreshIconW, TextRenderer.MeasureText(_btnRefresh.Text, _smallFont).Width + refreshIconW + (int)Math.Ceiling(26 * s))));
            topBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            topBar.Controls.Add(_lblDevicesTitle, 0, 0);
            topBar.Controls.Add(_btnRevoke, 1, 0);
            topBar.Controls.Add(_btnRefresh, 2, 0);

            RemoteOrderUi.StyleGrid(_grid, s, _font);
            _grid.ColumnHeadersHeight = (int)(32 * s);
            _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            _grid.Columns.Add(RemoteOrderUi.Column(s, "Tên trình duyệt", 120, true));
            _grid.Columns.Add(FitHeader(RemoteOrderUi.Column(s, "IP", 104), s));
            _grid.Columns.Add(FitHeader(RemoteOrderUi.Column(s, "Lần cuối hỏi", 104), s));

            _lblNoDevices.Font = _font;
            _grid.Controls.Add(_lblNoDevices);
            _grid.Resize += delegate { LayoutNoDevicesLabel(); };

            var gridHost = new Panel { Dock = DockStyle.Fill, Tag = "surface", Padding = new Padding(0, (int)(6 * s), 0, 0) };
            gridHost.Controls.Add(_grid);
            _devicesCard.Controls.Add(gridHost);
            _devicesCard.Controls.Add(topBar);
            gridHost.BringToFront();
        }

        private Label MakeFieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = false,
                Dock = DockStyle.Fill,
                Font = _font,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

        private FlatButton MakeCardButton(float s, string text, string kind, EventHandler onClick)
        {
            FlatButton b = RemoteOrderUi.Button(s, _smallFont, text, kind, onClick);
            _cardButtons.Add(b);
            return b;
        }

        private DataGridViewTextBoxColumn FitHeader(DataGridViewTextBoxColumn col, float s)
        {
            int need = TextRenderer.MeasureText(col.HeaderText, _boldFont).Width + (int)(20 * s);
            if (col.Width < need)
                col.Width = need;
            return col;
        }

        private void LayoutNoDevicesLabel()
        {
            int top = _grid.ColumnHeadersHeight;
            _lblNoDevices.SetBounds(0, top, _grid.ClientSize.Width, Math.Max(0, _grid.ClientSize.Height - top));
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            if (_btnEnableServer == null)
                return;
            ThemeTokens t = ThemeManager.Current;
            _tabGeneral.BackColor = t.Background;
            _tabWeb.BackColor = t.Background;
            _webTopBar.BackColor = t.Background;
            _webColumns.BackColor = t.Background;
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
            RefreshWebStatusAndQr();
        }
    }
}
