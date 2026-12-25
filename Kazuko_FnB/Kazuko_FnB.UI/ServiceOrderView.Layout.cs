using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Dựng bố cục như app gốc: bốn cột chạy hết chiều cao (sơ đồ bàn | hóa đơn | cột nút | chọn món).
    /// Cột hóa đơn: đầu phiếu 3 hàng (giờ vào + Bắt đầu và Khách hàng bên trái; Ngày, Số phiếu, Số khách xếp dọc bên phải),
    /// thanh nút dòng, lưới chi tiết, đáy có hai tab dọc TỔNG / GHI CHÚ; tổng tiền xếp dọc canh phải.
    /// </summary>
    internal sealed partial class ServiceOrderView
    {
        private readonly Panel _billHost = new Panel { Dock = DockStyle.Fill };
        private readonly VerticalTabStrip _bottomTabs = new VerticalTabStrip { Dock = DockStyle.Left };
        private readonly Panel _totalsPage = new Panel { Dock = DockStyle.Fill };
        private readonly Panel _notePage = new Panel { Dock = DockStyle.Fill, Visible = false };
        private TableLayoutPanel _headerGrid;
        private Font _totalFont;

        internal VerticalTabStrip BottomTabsForTest { get { return _bottomTabs; } }
        internal TextBox BillNoteBoxForTest { get { return _txtBillNote; } }
        internal Panel HeaderPanelForTest { get { return _headerPanel; } }
        internal TableLayoutPanel HeaderGridForTest { get { return _headerGrid; } }

        /// <summary>
        /// Chiều cao nút trên màn bán hàng, gọn như app gốc: 30 theo DPI (125% là 37px).
        /// Chiến chốt 08/12: bỏ sàn 44px cảm ứng ở màn này.
        /// </summary>
        private static int TouchHeight(float s)
        {
            return (int)(30 * s);
        }

        /// <summary>Thanh nút dòng trên lưới thấp hơn nữa (gốc là thanh công cụ mỏng): 28 theo DPI.</summary>
        private static int BarHeight(float s)
        {
            return (int)(28 * s);
        }

        private void ComposeLayout(float s)
        {
            var gridHost = new Panel { Dock = DockStyle.Fill };
            gridHost.Controls.Add(_detailGrid);
            gridHost.Controls.Add(_lineBar);

            _billHost.Controls.Add(gridHost);
            _billHost.Controls.Add(_headerPanel);
            _billHost.Controls.Add(_bottomPanel);
            _billHost.Controls.Add(_autoPrintBar);

            _mainSplit.Panel1.Controls.Add(_tableMap);
            InitCounterBar(s);
            _mainSplit.Panel2.Controls.Add(_billHost);
            _mainSplit.Panel2.Controls.Add(_actionCol);
            _mainSplit.Panel2.Controls.Add(_menuPicker);
            _mainSplit.Panel2.SizeChanged += delegate { UpdatePickerWidth(); };
            // Theo bề rộng khung chia (đã nhận kích thước mới), không theo sự kiện của màn: lúc đó khung còn cỡ cũ.
            _mainSplit.SizeChanged += delegate { ApplyWidthMode(); PlaceMainSplit(); };
            Controls.Add(_mainSplit);
            UpdatePickerWidth();
        }

        /// <summary>Cột chọn món rộng theo tỉ lệ khung phải như app gốc (khoảng một phần ba), có chặn trên/dưới.</summary>
        private void UpdatePickerWidth()
        {
            float s = DeviceDpi / 96f;
            int panelW = _mainSplit.Panel2.ClientSize.Width;
            if (panelW <= 0)
                return;
            double share = _compact ? 0.30 : 0.34;
            int w = (int)Math.Max((_compact ? 200 : 240) * s, Math.Min(460 * s, panelW * share));
            if (_menuPicker.Width != w)
                _menuPicker.Width = w;
        }

        private void BuildHeader(float s)
        {
            _headerPanel.Padding = new Padding((int)(6 * s), (int)(4 * s), (int)(6 * s), (int)(4 * s));

            var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 3 };
            _headerGrid = tbl;
            // Cột nhãn đo theo chữ thật để "Khách hàng (F12)" không bị cắt ở 1366×768 @ 125% DPI;
            // hai ô nhập co giãn theo bề ngang (Percent); cột 3 là khe nhỏ giữa hai nửa.
            float leftLabelW = Math.Max(74 * s,
                TextRenderer.MeasureText("Khách hàng (F12)", _bodyFont).Width + 10 * s);
            float rightLabelW = Math.Max(74 * s,
                Math.Max(TextRenderer.MeasureText("Số phiếu", _bodyFont).Width,
                    TextRenderer.MeasureText("Số khách", _bodyFont).Width) + 10 * s);
            float startBtnW = Math.Max(82 * s,
                TextRenderer.MeasureText(_btnStart.Text, _headingFont).Width + 20 * s);
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, leftLabelW));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, startBtnW));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 8 * s));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, rightLabelW));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            float[] rows = { 34 * s, 34 * s, 32 * s };
            float total = 0;
            foreach (float r in rows)
            {
                tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, r));
                total += r;
            }
            _headerPanel.Height = (int)total + _headerPanel.Padding.Vertical;

            _btnStart.Height = TouchHeight(s);
            _btnStart.Dock = DockStyle.Fill;
            _btnStart.Margin = new Padding((int)(4 * s), 0, 0, 0);
            _btnStart.Font = _headingFont;

            // Ô đầu phiếu bọc khung bo góc (Chiến 08/12): đặt khung vào bảng, không đặt ô trần.
            Control startTime = StyleHeaderBox(_txtStartTime);
            Control date = StyleHeaderBox(_txtDate);
            Control billNo = StyleHeaderBox(_txtBillNo);
            Control guests = StyleHeaderBox(_numGuests);
            Control customer = StyleHeaderBox(_cboCustomer);

            tbl.Controls.Add(MakeLabel("Giờ vào"), 0, 0);
            tbl.Controls.Add(startTime, 1, 0);
            tbl.Controls.Add(_btnStart, 2, 0);
            tbl.Controls.Add(MakeLabel("Ngày"), 4, 0);
            tbl.Controls.Add(date, 5, 0);

            tbl.Controls.Add(MakeLabel("Khách hàng (F12)"), 0, 1);
            tbl.Controls.Add(customer, 1, 1);
            tbl.SetColumnSpan(customer, 2);
            tbl.Controls.Add(MakeLabel("Số phiếu"), 4, 1);
            tbl.Controls.Add(billNo, 5, 1);

            tbl.Controls.Add(MakeLabel("Số khách"), 4, 2);
            tbl.Controls.Add(guests, 5, 2);

            _headerPanel.Controls.Add(tbl);
        }

        private void BuildBottomPanel(float s)
        {
            _totalFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize * 1.5f, FontStyle.Bold);
            _bottomPanel.Padding = new Padding((int)(4 * s), (int)(4 * s), (int)(6 * s), (int)(4 * s));

            _bottomTabs.Width = (int)(30 * s);
            _bottomTabs.Font = _bodyFont;
            _bottomTabs.AddTab("TỔNG");
            _bottomTabs.AddTab("GHI CHÚ");
            _bottomTabs.SelectedIndexChanged += delegate
            {
                _totalsPage.Visible = _bottomTabs.SelectedIndex == 0;
                _notePage.Visible = _bottomTabs.SelectedIndex == 1;
            };

            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            int labelW = Math.Max((int)(110 * s), TextRenderer.MeasureText("Tổng cộng", _totalFont).Width + (int)(12 * s));
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, labelW));
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70 * s));
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 22 * s));
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170 * s));

            StyleTotalBox(_numTienHang, false);
            StyleTotalBox(_numTileGiam, false);
            StyleTotalBox(_numTienGiam, false);
            StyleTotalBox(_numTilePhi, false);
            StyleTotalBox(_numPhiDichVu, false);
            StyleTotalBox(_numTileThue, false);
            StyleTotalBox(_numTienThue, false);
            Control tongCong = StyleTotalBox(_numTongCong, true);
            _numTongCong.Font = _totalFont;

            // App gốc (SetupViTriTongCong): dòng Phí DV, Thuế chỉ hiện khi bật CoPhiDichVu / CoThueSuat.
            int row = 0;
            float height = 0;
            AddTotalRow(row++, "Tiền hàng", null, _numTienHang, 34 * s, ref height);
            AddTotalRow(row++, "Giảm giá", _numTileGiam, _numTienGiam, 34 * s, ref height);
            if (SystemConfig.CoPhiDichVu)
                AddTotalRow(row++, "Phí DV", _numTilePhi, _numPhiDichVu, 34 * s, ref height);
            if (SystemConfig.CoThueSuat)
                AddTotalRow(row++, "Thuế", _numTileThue, _numTienThue, 34 * s, ref height);

            var lblTotal = MakeLabel("Tổng cộng");
            lblTotal.Font = _totalFont;
            _totalsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 48 * s));
            height += 48 * s;
            _totalsGrid.Controls.Add(lblTotal, 1, row);
            _totalsGrid.Controls.Add(tongCong, 2, row);
            _totalsGrid.SetColumnSpan(tongCong, 3);
            _totalsGrid.RowCount = row + 1;

            InitPromotionUi();
            _totalsGrid.SetRowSpan(_lblBillPromo, row + 1);

            _totalsPage.Controls.Add(_totalsGrid);
            _txtBillNote.Dock = DockStyle.Fill;
            _txtBillNote.Font = _bodyFont;
            _notePage.Padding = new Padding((int)(4 * s));
            _notePage.Controls.Add(_txtBillNote);

            _bottomPanel.Height = (int)height + _bottomPanel.Padding.Vertical;
            _bottomPanel.Controls.Add(_totalsPage);
            _bottomPanel.Controls.Add(_notePage);
            _bottomPanel.Controls.Add(_bottomTabs);
        }

        private void AddTotalRow(int row, string label, NumberBox rate, NumberBox amount, float h, ref float height)
        {
            _totalsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
            height += h;
            _totalsGrid.Controls.Add(MakeLabel(label), 1, row);
            if (rate != null)
            {
                _totalsGrid.Controls.Add(rate.Parent, 2, row); // khung bo góc bọc ô
                var pct = MakeLabel("%");
                pct.TextAlign = ContentAlignment.MiddleLeft;
                pct.Padding = new Padding(0);
                _totalsGrid.Controls.Add(pct, 3, row);
            }
            _totalsGrid.Controls.Add(amount.Parent, 4, row);
        }

        private void ApplyLayoutTheme(ThemeTokens t)
        {
            _bottomTabs.ApplyTheme(t);
            _billHost.BackColor = t.Background;
            ApplyCounterTheme(t);
        }
    }
}
