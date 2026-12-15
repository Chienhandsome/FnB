using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Bố cục tab "Từ xa" (3 thẻ 30% / 30% / 40%). Trái: công tắc, viên trạng thái, khung cảnh báo,
    /// nhóm "Kết nối" và nhóm "Quản lý". Giữa: QR vuông + địa chỉ + gợi ý dồn thành một khối giữa thẻ.
    /// Phải: lưới thiết bị, chữ "Chưa có thiết bị" khi trống.
    /// </summary>
    internal sealed partial class RemoteOrderView
    {
        private const int NoticeRowIndex = 2;
        private const int VietQrRowIndex = 10;

        private readonly RemoteStatusPill _statusPill = new RemoteStatusPill();
        private readonly RemoteNoticeBox _notice = new RemoteNoticeBox();
        private readonly Panel _qrArea = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Label _lblQrOff = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter, Tag = "muted" };
        private readonly TableLayoutPanel _urlRow = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Tag = "surface" };
        private readonly Label _lblNoDevices = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter, Tag = "muted", Text = "Chưa có thiết bị nào kết nối" };
        private readonly Label _lblSectionConnect = new Label { Text = "Kết nối", AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.BottomLeft, Tag = "muted" };
        private readonly Label _lblSectionManage = new Label { Text = "Quản lý", AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.BottomLeft, Tag = "muted" };
        private TableLayoutPanel _leftBody;
        private float _scale = 1f;

        private void BuildLayout(float s)
        {
            _scale = s;
            int pad = (int)(6 * s);
            Padding = new Padding(pad);

            _columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
            _columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
            _columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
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
            _leftCard.Padding = new Padding((int)(10 * s));
            _lblLeftTitle.Font = _headerFont;
            _lblLeftTitle.Height = (int)(28 * s);

            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 12, Tag = "surface" };
            _leftBody = body;
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            AddRow(body, 44 * s);  // 0 Công tắc lớn (#9)
            AddRow(body, 38 * s);  // 1 Viên trạng thái
            AddRow(body, 0);       // 2 Khung cảnh báo (chỉ hiện khi cần)
            AddRow(body, 26 * s);  // 3 Tiêu đề nhóm "Kết nối"
            AddRow(body, 38 * s);  // 4 Cổng
            AddRow(body, 38 * s);  // 5 IP QR
            AddRow(body, 38 * s);  // 6 Nhập tay
            AddRow(body, 42 * s);  // 7 Cài đặt mạng | Kiểm tra
            AddRow(body, 30 * s);  // 8 Tiêu đề nhóm "Quản lý"
            AddRow(body, 42 * s);  // 9 Đổi mã kết nối | Hướng dẫn
            AddRow(body, 42 * s);  // 10 Tài khoản VietQR
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // 11 Phần trống dồn xuống đáy

            _chkEnabled.Font = _headerFont;
            _chkEnabled.Dock = DockStyle.Fill;
            body.Controls.Add(_chkEnabled, 0, 0);

            _statusPill.Font = _boldFont;
            _statusPill.Dock = DockStyle.Fill;
            _statusPill.Margin = new Padding(0, (int)(2 * s), 0, (int)(2 * s));
            body.Controls.Add(_statusPill, 0, 1);

            _notice.Dock = DockStyle.Fill;
            _notice.Margin = new Padding(0, (int)(4 * s), 0, (int)(2 * s));
            _notice.Padding = new Padding((int)(12 * s), (int)(6 * s), (int)(8 * s), (int)(6 * s));
            _notice.MessageFont = _smallFont;
            _notice.SetActionButton(_btnFixNetwork, (int)(96 * s));
            _btnFixNetwork.Margin = new Padding(0);
            _notice.Visible = false;
            body.Controls.Add(_notice, 0, NoticeRowIndex);

            _lblSectionConnect.Font = _boldFont;
            _lblSectionConnect.Dock = DockStyle.Fill;
            body.Controls.Add(_lblSectionConnect, 0, 3);

            // Cổng: nhãn | ô số | nút "Lưu cổng" rộng cố định (không để nút co lại mất chữ).
            var portRow = MakeInputRow(s, "Cổng:", 3);
            portRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(96 * s)));
            _numPort.Font = _font;
            var portFrame = new FieldFrame(_numPort, 0) { Dock = DockStyle.Fill, Margin = new Padding(0, (int)(2 * s), (int)(6 * s), (int)(2 * s)) };
            _frames.Add(portFrame);
            _btnApplyPort.Dock = DockStyle.Fill;
            _btnApplyPort.Margin = new Padding(0, (int)(2 * s), 0, (int)(2 * s));
            portRow.Controls.Add(portFrame, 1, 0);
            portRow.Controls.Add(_btnApplyPort, 2, 0);
            body.Controls.Add(portRow, 0, 4);

            var ipRow = MakeInputRow(s, "IP QR:", 2);
            _cboIp.Font = _font;
            var ipFrame = new FieldFrame(_cboIp, 0) { Dock = DockStyle.Fill, Margin = new Padding(0, (int)(2 * s), 0, (int)(2 * s)) };
            _frames.Add(ipFrame);
            ipRow.Controls.Add(ipFrame, 1, 0);
            body.Controls.Add(ipRow, 0, 5);

            var hostRow = MakeInputRow(s, "Nhập tay:", 2);
            _txtManualHost.Inner.Font = _font;
            _txtManualHost.Placeholder = "Để trống = dùng IP ở trên";
            _txtManualHost.Dock = DockStyle.Fill;
            _txtManualHost.Margin = new Padding(0, (int)(2 * s), 0, (int)(2 * s));
            hostRow.Controls.Add(_txtManualHost, 1, 0);
            body.Controls.Add(hostRow, 0, 6);

            body.Controls.Add(MakeTwoButtonRow(s, _btnNetSetup, _btnPing), 0, 7);

            _lblSectionManage.Font = _boldFont;
            _lblSectionManage.Dock = DockStyle.Fill;
            body.Controls.Add(_lblSectionManage, 0, 8);

            body.Controls.Add(MakeTwoButtonRow(s, _btnRotateKey, _btnGuide), 0, 9);
            _btnVietQr.Dock = DockStyle.Fill;
            _btnVietQr.Margin = new Padding(0, (int)(4 * s), 0, (int)(4 * s));
            body.Controls.Add(_btnVietQr, 0, VietQrRowIndex);

            _leftCard.Controls.Add(body);
            _leftCard.Controls.Add(_lblLeftTitle);
            body.BringToFront();
        }

        private void BuildMiddleCard(float s)
        {
            _midCard.Padding = new Padding((int)(10 * s));

            var topBar = new TableLayoutPanel { Dock = DockStyle.Top, Height = (int)(36 * s), ColumnCount = 2, RowCount = 1, Tag = "surface" };
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(84 * s)));
            _lblMidTitle.Font = _headerFont;
            _lblMidTitle.Dock = DockStyle.Fill;
            _btnPrintQr.Dock = DockStyle.Fill;
            _btnPrintQr.Margin = new Padding((int)(4 * s), (int)(2 * s), 0, (int)(2 * s));
            topBar.Controls.Add(_lblMidTitle, 0, 0);
            topBar.Controls.Add(_btnPrintQr, 1, 0);

            _urlRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _urlRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(84 * s)));
            _urlRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            _txtUrl.Inner.Font = _boldFont;
            _txtUrl.ReadOnly = true;
            _txtUrl.Dock = DockStyle.Fill;
            _txtUrl.Margin = new Padding(0, (int)(2 * s), (int)(6 * s), (int)(2 * s));
            _btnCopyUrl.Dock = DockStyle.Fill;
            _btnCopyUrl.Margin = new Padding(0, (int)(2 * s), 0, (int)(2 * s));
            _urlRow.Controls.Add(_txtUrl, 0, 0);
            _urlRow.Controls.Add(_btnCopyUrl, 1, 0);

            _lblQrHint.Font = _smallFont;
            _lblQrHint.TextAlign = ContentAlignment.TopCenter;
            _lblQrHint.Text = "Quét QR bằng camera điện thoại trong Wi-Fi nội bộ";

            _lblQrOff.Font = _font;
            _lblQrOff.Text = "Bật \"Cho phép order từ xa\" để hiện mã QR";
            _lblQrOff.Visible = false;

            _picQr.Dock = DockStyle.None;
            _qrArea.Controls.Add(_picQr);
            _qrArea.Controls.Add(_lblQrOff);
            _qrArea.Controls.Add(_urlRow);
            _qrArea.Controls.Add(_lblQrHint);
            _qrArea.Layout += delegate { LayoutQrArea(); };

            _midCard.Controls.Add(_qrArea);
            _midCard.Controls.Add(topBar);
            _qrArea.BringToFront();
        }

        /// <summary>QR vuông lớn nhất vừa thẻ; địa chỉ + gợi ý ngay dưới QR; cả khối căn giữa theo chiều dọc.</summary>
        private void LayoutQrArea()
        {
            float s = _scale;
            int w = _qrArea.ClientSize.Width;
            int h = _qrArea.ClientSize.Height;
            int urlH = (int)(36 * s);
            int hintH = (int)(26 * s);
            int gap = (int)(8 * s);
            int qr = Math.Max(40, Math.Min(w, h - urlH - hintH - gap));
            int blockH = qr + gap + urlH + hintH;
            int top = Math.Max(0, (h - blockH) / 2);
            var qrRect = new Rectangle((w - qr) / 2, top, qr, qr);
            _picQr.Bounds = qrRect;
            _lblQrOff.Bounds = qrRect;
            _urlRow.SetBounds(0, top + qr + gap, w, urlH);
            _lblQrHint.SetBounds(0, top + qr + gap + urlH + (int)(4 * s), w, hintH);
        }

        private void BuildRightCard(float s)
        {
            _rightCard.Padding = new Padding((int)(10 * s));

            int refreshIconW = _btnRefresh.Icon != null ? (int)Math.Round((_btnRefresh.IconSize + 6) * s) : 0;
            int refreshColW = Math.Max((int)(88 * s) + refreshIconW, TextRenderer.MeasureText(_btnRefresh.Text, _font).Width + refreshIconW + (int)Math.Ceiling(26 * s));
            var topBar = new TableLayoutPanel { Dock = DockStyle.Top, Height = (int)(36 * s), ColumnCount = 3, RowCount = 1, Tag = "surface" };
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(76 * s)));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, refreshColW));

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
            _grid.ColumnHeadersHeight = (int)(36 * s);
            _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            _grid.Columns.Add(RemoteOrderUi.Column(s, "Tài khoản", 110, true));
            _grid.Columns.Add(FitHeader(RemoteOrderUi.Column(s, "IP", 110), s));
            _grid.Columns.Add(FitHeader(RemoteOrderUi.Column(s, "Bàn đang giữ", 100), s));
            _grid.Columns.Add(FitHeader(RemoteOrderUi.Column(s, "Thao tác gần nhất", 110), s));

            _lblNoDevices.Font = _font;
            _grid.Controls.Add(_lblNoDevices);
            _grid.Resize += delegate { LayoutNoDevicesLabel(); };

            var gridHost = new Panel { Dock = DockStyle.Fill, Tag = "surface", Padding = new Padding(0, (int)(6 * s), 0, 0) };
            gridHost.Controls.Add(_grid);
            _rightCard.Controls.Add(gridHost);
            _rightCard.Controls.Add(topBar);
            gridHost.BringToFront();
        }

        /// <summary>Cột đủ rộng cho tiêu đề một dòng (tiêu đề in đậm khi theme tô lưới).</summary>
        private DataGridViewTextBoxColumn FitHeader(DataGridViewTextBoxColumn col, float s)
        {
            int need = TextRenderer.MeasureText(col.HeaderText, _boldFont).Width + (int)(22 * s);
            if (col.Width < need)
                col.Width = need;
            return col;
        }

        private void LayoutNoDevicesLabel()
        {
            int top = _grid.ColumnHeadersHeight;
            _lblNoDevices.SetBounds(0, top, _grid.ClientSize.Width, Math.Max(0, _grid.ClientSize.Height - top));
        }

        /// <summary>Hiện/ẩn khung cảnh báo bằng cách đổi chiều cao hàng (không để lại khoảng trống khi ẩn).</summary>
        private void SetNoticeVisible(bool visible)
        {
            float h = visible ? 62 * _scale : 0f;
            RowStyle row = _leftBody.RowStyles[NoticeRowIndex];
            if (_notice.Visible == visible && Math.Abs(row.Height - h) < 0.5f)
                return;
            row.Height = h;
            _notice.Visible = visible;
        }

        private void SetVietQrRowVisible(bool visible)
        {
            _leftBody.RowStyles[VietQrRowIndex].Height = visible ? 42 * _scale : 0f;
            _btnVietQr.Visible = visible;
        }

        private static void AddRow(TableLayoutPanel body, float height)
        {
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)height));
        }

        /// <summary>Hàng nhãn + ô nhập; <paramref name="columns"/> = 2 (nhãn | ô) hoặc 3 (nhãn | ô | nút, cột 3 do bên gọi thêm).</summary>
        private TableLayoutPanel MakeInputRow(float s, string caption, int columns)
        {
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = columns, RowCount = 1, Tag = "surface", Margin = new Padding(0) };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(78 * s)));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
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
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Tag = "surface", Margin = new Padding(0) };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            int g = (int)(4 * s);
            left.Dock = DockStyle.Fill;
            left.Margin = new Padding(0, g, g, g);
            right.Dock = DockStyle.Fill;
            right.Margin = new Padding(g, g, 0, g);
            row.Controls.Add(left, 0, 0);
            row.Controls.Add(right, 1, 0);
            return row;
        }
    }
}
