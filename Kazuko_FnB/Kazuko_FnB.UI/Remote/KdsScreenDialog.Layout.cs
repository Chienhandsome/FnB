using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Bố cục hộp thoại <see cref="KdsScreenDialog"/>: thanh trạng thái máy chủ LAN ở trên + 2 cột gọn
    /// (trái 42%: QR KDS + đường dẫn + Chép / Đổi khóa; phải 58%: lưới thiết bị KDS + Thu hồi / Làm mới).
    /// Không cuộn dọc ở 1366×768 / 125% DPI.
    /// </summary>
    internal sealed partial class KdsScreenDialog
    {
        private readonly TableLayoutPanel _statusBar = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 3,
            RowCount = 1
        };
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

        private readonly TableLayoutPanel _columns = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };

        private readonly Panel _qrCard = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Label _lblQrTitle = new Label
        {
            Text = "Mã QR màn hình bếp",
            Dock = DockStyle.Top,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly Panel _qrArea = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly PictureBox _picQr = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom };
        private readonly Label _lblQrOff = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Tag = "muted",
            Text = "Bật máy chủ LAN để hiện mã QR KDS"
        };
        private readonly InputBox _txtUrl = new InputBox();
        private readonly TableLayoutPanel _qrBtnRow = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Tag = "surface" };
        private FlatButton _btnCopyUrl;
        private FlatButton _btnRotateKey;
        private readonly Label _lblQrHint = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.TopCenter,
            Tag = "muted",
            Text = "Quét QR trên TV / máy tính bảng bếp trong Wi-Fi nội bộ"
        };

        private readonly Panel _devicesCard = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Label _lblDevicesTitle = new Label
        {
            Text = "Thiết bị KDS (0)",
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private FlatButton _btnRevoke;
        private FlatButton _btnRefresh;
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _lblNoDevices = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Tag = "muted",
            Text = "Chưa có thiết bị KDS nào"
        };
        private readonly FlatButton _btnOpenLocal;

        private void BuildBody(float s)
        {
            int gap = (int)(10 * s);

            _statusBar.Height = (int)(40 * s);
            _statusBar.Padding = new Padding(0, 0, 0, (int)(6 * s));
            _statusBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _statusBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _statusBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(108 * s)));
            _statusBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _statusPill.Font = _boldFont;
            _statusPill.Margin = new Padding(0, 0, (int)(8 * s), 0);

            _btnEnableServer = RemoteOrderUi.Button(s, _boldFont, "Bật", "primary", delegate { OnEnableServerClick(); });
            _btnEnableServer.Width = (int)(74 * s);
            _btnEnableServer.Height = (int)(32 * s);
            _btnEnableServer.Margin = new Padding(0, (int)(1 * s), (int)(8 * s), (int)(1 * s));

            _lnkNetSetup.Font = _boldFont;
            _lnkNetSetup.LinkClicked += delegate { OnNetworkSetupClick(); };

            _statusBar.Controls.Add(_statusPill, 0, 0);
            _statusBar.Controls.Add(_btnEnableServer, 1, 0);
            _statusBar.Controls.Add(_lnkNetSetup, 2, 0);

            _columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
            _columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
            _columns.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            BuildQrCard(s);
            BuildDevicesCard(s);

            _qrCard.Margin = new Padding(0, 0, gap, 0);
            _devicesCard.Margin = new Padding(0);
            _columns.Controls.Add(_qrCard, 0, 0);
            _columns.Controls.Add(_devicesCard, 1, 0);

            Body.Controls.Add(_columns);
            Body.Controls.Add(_statusBar);
            _columns.BringToFront();
        }

        private void BuildQrCard(float s)
        {
            _qrCard.Padding = new Padding((int)(10 * s));
            _lblQrTitle.Font = _headerFont;
            _lblQrTitle.Height = (int)(26 * s);

            _txtUrl.Inner.Font = _smallFont;
            _txtUrl.ReadOnly = true;

            _btnCopyUrl = MakeCardButton(s, "Chép đường dẫn", null, delegate { OnCopyUrlClick(); });
            _btnRotateKey = MakeCardButton(s, "Đổi khóa", null, delegate { OnRotateKdsKeyClick(); });

            _qrBtnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56f));
            _qrBtnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44f));
            _qrBtnRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            _btnCopyUrl.Dock = DockStyle.Fill;
            _btnCopyUrl.Margin = new Padding(0, 0, (int)(4 * s), 0);
            _btnRotateKey.Dock = DockStyle.Fill;
            _btnRotateKey.Margin = new Padding((int)(4 * s), 0, 0, 0);
            _qrBtnRow.Controls.Add(_btnCopyUrl, 0, 0);
            _qrBtnRow.Controls.Add(_btnRotateKey, 1, 0);

            _lblQrHint.Font = _smallFont;
            _lblQrOff.Font = _font;

            _qrArea.Controls.Add(_picQr);
            _qrArea.Controls.Add(_lblQrOff);
            _qrArea.Controls.Add(_txtUrl);
            _qrArea.Controls.Add(_qrBtnRow);
            _qrArea.Controls.Add(_lblQrHint);
            _qrArea.Layout += delegate { LayoutQrArea(); };

            _qrCard.Controls.Add(_qrArea);
            _qrCard.Controls.Add(_lblQrTitle);
            _qrArea.BringToFront();
        }

        private void LayoutQrArea()
        {
            float s = Dpi;
            int w = _qrArea.ClientSize.Width;
            int h = _qrArea.ClientSize.Height;
            int urlH = (int)(32 * s);
            int btnH = (int)(34 * s);
            int hintH = (int)(28 * s);
            int gap = (int)(6 * s);
            int qr = Math.Max(48, Math.Min(w, h - urlH - btnH - hintH - gap * 3));
            int blockH = qr + urlH + btnH + hintH + gap * 3;
            int top = Math.Max(0, (h - blockH) / 2);

            var qrRect = new Rectangle((w - qr) / 2, top, qr, qr);
            _picQr.Bounds = qrRect;
            _lblQrOff.Bounds = qrRect;
            _txtUrl.SetBounds(0, top + qr + gap, w, urlH);
            _qrBtnRow.SetBounds(0, top + qr + gap + urlH + gap, w, btnH);
            _lblQrHint.SetBounds(0, top + qr + gap + urlH + gap + btnH + gap, w, hintH);
        }

        private void BuildDevicesCard(float s)
        {
            _devicesCard.Padding = new Padding((int)(10 * s));

            var topBar = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = (int)(36 * s),
                ColumnCount = 3,
                RowCount = 1,
                Tag = "surface"
            };
            _lblDevicesTitle.Font = _headerFont;
            _lblDevicesTitle.Dock = DockStyle.Fill;
            _btnRevoke = MakeCardButton(s, "Thu hồi", "danger", delegate { OnRevokeDeviceClick(); });
            _btnRevoke.Dock = DockStyle.Fill;
            _btnRevoke.Margin = new Padding((int)(4 * s), (int)(2 * s), (int)(4 * s), (int)(2 * s));
            _btnRefresh = MakeCardButton(s, "Làm mới", null, delegate { RefreshDevices(); });
            _btnRefresh.Icon = IconCatalog.Named("refresh");
            _btnRefresh.Dock = DockStyle.Fill;
            _btnRefresh.Margin = new Padding(0, (int)(2 * s), 0, (int)(2 * s));

            int refreshIconW = _btnRefresh.Icon != null ? (int)Math.Round((_btnRefresh.IconSize + 6) * s) : 0;
            int refreshColW = Math.Max((int)(86 * s) + refreshIconW, TextRenderer.MeasureText(_btnRefresh.Text, _font).Width + refreshIconW + (int)Math.Ceiling(26 * s));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(84 * s)));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, refreshColW));
            topBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            topBar.Controls.Add(_lblDevicesTitle, 0, 0);
            topBar.Controls.Add(_btnRevoke, 1, 0);
            topBar.Controls.Add(_btnRefresh, 2, 0);

            RemoteOrderUi.StyleGrid(_grid, s, _font);
            _grid.ColumnHeadersHeight = (int)(34 * s);
            _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            _grid.Columns.Add(RemoteOrderUi.Column(s, "Tên thiết bị", 100, true));
            _grid.Columns.Add(FitHeader(RemoteOrderUi.Column(s, "IP", 100), s));
            _grid.Columns.Add(FitHeader(RemoteOrderUi.Column(s, "Trạm", 96), s));
            _grid.Columns.Add(FitHeader(RemoteOrderUi.Column(s, "Lần cuối kết nối", 112), s));

            _lblNoDevices.Font = _font;
            _grid.Controls.Add(_lblNoDevices);
            _grid.Resize += delegate { LayoutNoDevicesLabel(); };

            var gridHost = new Panel { Dock = DockStyle.Fill, Tag = "surface", Padding = new Padding(0, (int)(6 * s), 0, 0) };
            gridHost.Controls.Add(_grid);
            _devicesCard.Controls.Add(gridHost);
            _devicesCard.Controls.Add(topBar);
            gridHost.BringToFront();
        }

        private FlatButton MakeCardButton(float s, string text, string kind, EventHandler onClick)
        {
            FlatButton b = RemoteOrderUi.Button(s, _font, text, kind, onClick);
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
    }
}
