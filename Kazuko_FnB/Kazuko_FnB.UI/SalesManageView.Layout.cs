using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    internal sealed partial class SalesManageView
    {
        private void BuildLeftPane(float s)
        {
            _leftTopBar.Padding = new Padding((int)(6 * s), (int)(6 * s), (int)(6 * s), (int)(6 * s));

            int ctrlH = (int)(32 * s);
            int btnH = Math.Max((int)(36 * s), 36);

            _dtFrom.Inner.Font = _bodyFont;
            _dtFrom.Size = new Size(DateBoxWidth(s), ctrlH);
            _dtFrom.Margin = new Padding((int)(2 * s), (int)(4 * s), (int)(8 * s), (int)(4 * s));

            _dtTo.Inner.Font = _bodyFont;
            _dtTo.Size = new Size(DateBoxWidth(s), ctrlH);
            _dtTo.Margin = new Padding((int)(2 * s), (int)(4 * s), (int)(8 * s), (int)(4 * s));

            _txtFilter.Inner.Font = _bodyFont;
            _txtFilter.Placeholder = "Lọc số phiếu, khách, bàn...";
            _txtFilter.Size = new Size((int)(180 * s), ctrlH);
            _txtFilter.Margin = new Padding((int)(2 * s), (int)(4 * s), (int)(8 * s), (int)(4 * s));

            _btnReload.Font = _bodyFont;
            _btnReload.Size = new Size((int)(96 * s), btnH);
            _btnReload.Margin = new Padding((int)(2 * s), (int)(2 * s), (int)(6 * s), (int)(2 * s));

            _btnCancelBill.Font = _bodyFont;
            _btnCancelBill.Size = new Size((int)(96 * s), btnH);
            _btnCancelBill.Margin = new Padding((int)(2 * s), (int)(2 * s), 0, (int)(2 * s));

            FilterGroup.Add(_leftTopBar, MakeFlowLabel("Từ", s), _dtFrom);
            FilterGroup.Add(_leftTopBar, MakeFlowLabel("Đến", s), _dtTo);
            FilterGroup.Add(_leftTopBar, MakeFlowLabel("Lọc", s), _txtFilter);
            _leftTopBar.Controls.Add(_btnReload);
            _leftTopBar.Controls.Add(_btnCancelBill);
            _btnEInvoice.Font = _bodyFont;
            _btnEInvoice.Size = new Size((int)(104 * s), btnH);
            _btnEInvoice.Margin = new Padding((int)(6 * s), (int)(2 * s), 0, (int)(2 * s));
            _btnEInvoice.Visible = _mode == Domain.BillManageMode.Manage;
            _leftTopBar.Controls.Add(_btnEInvoice);

            BuildBillListGrid(s);
            _leftEmpty.Font = _bodyFont;
            _leftEmpty.Height = (int)(34 * s);

            _leftPane.Controls.Add(_billGrid);
            _leftPane.Controls.Add(_leftEmpty);
            _leftPane.Controls.Add(_leftTopBar);
            _billGrid.BringToFront();
        }

        private void BuildBillListGrid(float s)
        {
            _billGrid.ReadOnly = true;
            _billGrid.AllowUserToAddRows = false;
            _billGrid.AllowUserToDeleteRows = false;
            _billGrid.AllowUserToResizeRows = false;
            _billGrid.AllowUserToOrderColumns = true;
            _billGrid.MultiSelect = false;
            _billGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _billGrid.RowHeadersVisible = false;
            _billGrid.AutoGenerateColumns = false;
            _billGrid.ScrollBars = ScrollBars.Both;
            _billGrid.Font = _bodyFont;
            _billGrid.ColumnHeadersDefaultCellStyle.Font = _headingFont;
            _billGrid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            _billGrid.ColumnHeadersHeight = (int)(34 * s);
            _billGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _billGrid.RowTemplate.Height = Math.Max((int)(34 * s), 34);
            _billGrid.DataError += delegate(object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };

            AddBillCol("colBillNo", "Số phiếu", (int)(108 * s), DataGridViewContentAlignment.MiddleLeft, false);
            AddBillCol("colBillDate", "Ngày", (int)(92 * s), DataGridViewContentAlignment.MiddleCenter, false);
            AddBillCol("colCustCode", "Mã khách", (int)(86 * s), DataGridViewContentAlignment.MiddleLeft, false);
            AddBillCol("colCustName", "Khách hàng", (int)(135 * s), DataGridViewContentAlignment.MiddleLeft, false);
            AddBillCol("colTongCong", "Tổng cộng", (int)(102 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTienGiam", "Tiền giảm giá", (int)(98 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTileGiam", "Tỉ lệ giảm giá", (int)(92 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTienThue", "Tiền thuế", (int)(88 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTileThue", "Tỉ lệ thuế", (int)(82 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTienHang", "Tiền hàng", (int)(98 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colGioTT", "Giờ thanh toán", (int)(112 * s), DataGridViewContentAlignment.MiddleCenter, false);
            AddBillCol("colKhachDua", "Khách đưa", (int)(96 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTraLai", "Trả lại", (int)(86 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colVoucher", "Voucher", (int)(84 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTheTT", "Thẻ tt", (int)(84 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTruTichLuy", "Trừ tích lũy", (int)(92 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTienMat", "Tiền mặt", (int)(96 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colChuyenKhoan", "Chuyển khoản", (int)(102 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colThe", "Thẻ ATM", (int)(88 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTable", "Bàn", (int)(96 * s), DataGridViewContentAlignment.MiddleLeft, false);
            AddBillCol("colBatDau", "Bắt đầu", (int)(74 * s), DataGridViewContentAlignment.MiddleCenter, false);
            AddBillCol("colKetThuc", "Kết thúc", (int)(74 * s), DataGridViewContentAlignment.MiddleCenter, false);
            AddBillCol("colTienGio", "Tiền giờ", (int)(82 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTileGiamGio", "TL giảm giờ", (int)(86 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTienGiamGio", "Tiền giảm giờ", (int)(96 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colGuests", "Số khách", (int)(76 * s), DataGridViewContentAlignment.MiddleRight, false);
            AddBillCol("colPhiDV", "Phí dịch vụ", (int)(88 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colTilePhiDV", "TL phí DV", (int)(82 * s), DataGridViewContentAlignment.MiddleRight, true);
            AddBillCol("colOrderNo", "Số order", (int)(96 * s), DataGridViewContentAlignment.MiddleLeft, false);
        }

        private void AddBillCol(string name, string header, int width, DataGridViewContentAlignment align, bool isMoney)
        {
            var col = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                Visible = !isMoney || _canViewPrice
            };
            col.DefaultCellStyle.Alignment = align;
            if (align == DataGridViewContentAlignment.MiddleRight)
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            else if (align == DataGridViewContentAlignment.MiddleCenter)
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _billGrid.Columns.Add(col);
        }

        private void BuildRightPane(float s)
        {
            _groupBanner.Height = (int)(32 * s);
            _groupBanner.Padding = new Padding((int)(10 * s), (int)(3 * s), (int)(10 * s), (int)(3 * s));
            _lblGroupBanner.Font = _headingFont;
            _groupBanner.Controls.Add(_lblGroupBanner);

            BuildRightHeader(s);
            BuildLineToolbar(s);
            BuildDetailGrid(s);
            BuildActionColumn(s);
            BuildBottomPanel(s);

            var centerRight = new Panel { Dock = DockStyle.Fill };
            var gridHost = new Panel { Dock = DockStyle.Fill };
            gridHost.Controls.Add(_detailGrid);
            gridHost.Controls.Add(_lineBar);

            _menuPicker.Width = (int)(250 * s);
            _menuPicker.SetCanViewPrice(_canViewPrice);

            centerRight.Controls.Add(gridHost);
            centerRight.Controls.Add(_actionCol);
            centerRight.Controls.Add(_menuPicker);

            _rightPane.Controls.Add(centerRight);
            _rightPane.Controls.Add(_headerPanel);
            _rightPane.Controls.Add(_groupBanner);
            _rightPane.Controls.Add(_bottomPanel);
        }

        private void BuildRightHeader(float s)
        {
            _headerPanel.Height = (int)(76 * s);
            _headerPanel.Padding = new Padding((int)(6 * s), (int)(4 * s), (int)(6 * s), (int)(4 * s));

            // Cột nhãn và ô ngày đo theo chữ thật (font + DPI), không đặt cứng: tránh nhãn bị cắt ("Ng", "Số"…) và ngày cụt.
            var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 8, RowCount = 2 };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelColumnWidth(s, _bodyFont, "Giờ vào", "Khách (F12)")));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118 * s));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelColumnWidth(s, _bodyFont, "Ngày")));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DateBoxWidth(s) + 6 * s));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelColumnWidth(s, _bodyFont, "Số phiếu", "Ghi chú")));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelColumnWidth(s, _bodyFont, "Số khách")));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 34 * s));
            tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 34 * s));

            // Ô đầu phiếu bọc khung bo góc như màn Sử dụng dịch vụ (Chiến 08/12): đặt khung vào bảng, không đặt ô trần.
            Control startTime = StyleHeaderBox(_txtStartTime);
            _dtBillDate.Dock = DockStyle.Fill; // DateBox đã là khung bo góc
            _dtBillDate.Margin = new Padding(2, 3, 4, 3);
            _dtBillDate.Inner.Font = _bodyFont;
            Control billNo = StyleHeaderBox(_txtBillNo);
            Control guests = StyleHeaderBox(_numGuests);
            Control customer = StyleHeaderBox(_cboCustomer);
            Control billNote = StyleHeaderBox(_txtBillNote);

            tbl.Controls.Add(MakeLabel("Giờ vào"), 0, 0);
            tbl.Controls.Add(startTime, 1, 0);
            tbl.Controls.Add(MakeLabel("Ngày"), 2, 0);
            tbl.Controls.Add(_dtBillDate, 3, 0);
            tbl.Controls.Add(MakeLabel("Số phiếu"), 4, 0);
            tbl.Controls.Add(billNo, 5, 0);
            tbl.Controls.Add(MakeLabel("Số khách"), 6, 0);
            tbl.Controls.Add(guests, 7, 0);

            tbl.Controls.Add(MakeLabel("Khách (F12)"), 0, 1);
            tbl.Controls.Add(customer, 1, 1);
            tbl.SetColumnSpan(customer, 3);
            tbl.Controls.Add(MakeLabel("Ghi chú"), 4, 1);
            tbl.Controls.Add(billNote, 5, 1);
            tbl.SetColumnSpan(billNote, 3);

            _headerPanel.Controls.Add(tbl);
        }

        private void BuildLineToolbar(float s)
        {
            // Gọn như màn Sử dụng dịch vụ (35798fd): thanh nút dòng 28 theo DPI, rộng theo chữ.
            _lineBar.Padding = new Padding((int)(4 * s), (int)(3 * s), (int)(4 * s), (int)(3 * s));
            int h = BarHeight(s);
            // Nút +/− rộng gần gấp đôi trước (dễ chạm, Chiến chốt 12/12, SM2), dấu vẽ cỡ chữ lớn hơn; không rộng bằng
            // "Đặt SL" để khung hẹp (Quản lý bán hàng ở 1366) không đẩy CK% xuống dòng.
            int pmW = Math.Max(h, (int)(52 * s));
            SetupBarButton(_btnPlus, pmW, h, s);
            SetupBarButton(_btnMinus, pmW, h, s);
            _btnPlus.Font = _btnMinus.Font = new Font(_bodyFont.FontFamily, _bodyFont.Size + 3f, FontStyle.Bold);
            foreach (FlatButton b in new[] { _btnSetQty, _btnPrice, _btnNote, _btnLineDiscount })
                SetupBarButton(b, Math.Max(h, TextRenderer.MeasureText(b.Text, _bodyFont).Width + (int)(20 * s)), h, s);
            _lineBar.Controls.AddRange(new Control[] { _btnPlus, _btnMinus, _btnSetQty, _btnPrice, _btnNote, _btnLineDiscount });
        }

        private void BuildDetailGrid(float s)
        {
            _detailGrid.ReadOnly = true;
            _detailGrid.AllowUserToAddRows = false;
            _detailGrid.AllowUserToDeleteRows = false;
            _detailGrid.AllowUserToResizeRows = false;
            _detailGrid.MultiSelect = false;
            _detailGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _detailGrid.RowHeadersVisible = false;
            _detailGrid.AutoGenerateColumns = false;
            _detailGrid.Font = _bodyFont;
            _detailGrid.RowTemplate.Height = Math.Max((int)(36 * s), 34);
            _detailGrid.ColumnHeadersHeight = (int)(34 * s);
            _detailGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _detailGrid.DataError += delegate(object sender, DataGridViewDataErrorEventArgs e)
            {
                DetailDataErrorCountForTest++;
                e.ThrowException = false;
            };

            AddDetailCol("colItemName", "Tên hàng", (int)(150 * s), DataGridViewContentAlignment.MiddleLeft, true, false);
            _detailGrid.Columns["colItemName"].MinimumWidth = (int)(96 * s);
            AddDetailCol("colUnit", "ĐVT", (int)(58 * s), DataGridViewContentAlignment.MiddleCenter, false, false);
            AddDetailCol("colQty", "SL", (int)(54 * s), DataGridViewContentAlignment.MiddleRight, false, false);
            AddDetailCol("colPrice", "Đơn giá", (int)(82 * s), DataGridViewContentAlignment.MiddleRight, false, true);
            AddDetailCol("colDisc", "CK%", (int)(52 * s), DataGridViewContentAlignment.MiddleRight, false, true);
            AddDetailCol("colAmount", "Thành tiền", (int)(92 * s), DataGridViewContentAlignment.MiddleRight, false, true);
            AddDetailCol("colNote", "Ghi chú", (int)(96 * s), DataGridViewContentAlignment.MiddleLeft, false, false);
        }

        private void AddDetailCol(string name, string header, int width, DataGridViewContentAlignment align, bool fill, bool isMoney)
        {
            var col = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                Visible = !isMoney || _canViewPrice
            };
            col.DefaultCellStyle.Alignment = align;
            if (fill)
                col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            _detailGrid.Columns.Add(col);
        }

        private FlowLayoutPanel _actionFlow;
        private bool _arrangingActions;

        private void BuildActionColumn(float s)
        {
            int colW = SalesActionColumnStyle.InitialColumnWidth(s);
            int btnH = SalesActionColumnStyle.SingleLineHeight(s);
            _actionCol.Width = colW;
            _actionCol.Padding = new Padding((int)(3 * s));

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            };
            _actionFlow = flow;
            int innerW = colW - (int)(8 * s);
            _lblAddQty.Size = new Size(innerW, (int)(20 * s));
            _lblAddQty.Font = _bodyFont;
            _numAddQty.Font = _bodyFont;
            Control addQty = Framed(_numAddQty);
            addQty.Dock = DockStyle.None;
            addQty.Size = new Size(innerW, (int)(28 * s));
            // Lề ngang 0: lề mặc định làm ô rộng hơn cột và sinh thanh cuộn ngang.
            _lblAddQty.Margin = new Padding(0, (int)(3 * s), 0, 0);
            addQty.Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s));

            flow.Controls.Add(_lblAddQty);
            flow.Controls.Add(addQty);
            SalesActionColumnStyle.ConfigureButton(_btnAdd, "plus", "add");
            SalesActionColumnStyle.ConfigureButton(_btnReduce, "minus", "primary");
            SalesActionColumnStyle.ConfigureButton(_btnDelete, "delete_row", "danger");
            SalesActionColumnStyle.ConfigureButton(_btnGroupDiscount, "pie_chart", "neutral");
            SalesActionColumnStyle.ConfigureButton(_btnReturn, _mode == Domain.BillManageMode.Manage ? "inspection" : "import", "neutral");
            foreach (FlatButton b in new[] { _btnAdd, _btnReduce, _btnDelete, _btnGroupDiscount, _btnReturn })
            {
                b.Size = new Size(innerW, btnH);
                b.Font = _bodyFont;
                b.Margin = SalesActionColumnStyle.ButtonMargin(s);
                b.VisibleChanged += delegate { ArrangeActions(); };
                flow.Controls.Add(b);
            }
            SalesActionColumnStyle.ApplyFlowButtonFonts(flow, _bodyFont, _compact, _actionFonts);
            _actionCol.Controls.Add(flow);
            _actionCol.SizeChanged += delegate { ArrangeActions(); };
        }

        private void ArrangeActions()
        {
            if (_arrangingActions)
                return;
            _arrangingActions = true;
            try
            {
                SalesActionColumnStyle.Arrange(_actionCol, _actionFlow, null, null, _compact, DeviceDpi / 96f);
            }
            finally
            {
                _arrangingActions = false;
            }
        }

        private void BuildBottomPanel(float s)
        {
            int btnH = (int)(36 * s);
            _bottomPanel.Height = (int)(116 * s);
            _bottomPanel.Padding = new Padding((int)(6 * s), (int)(4 * s), (int)(6 * s), (int)(4 * s));

            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelColumnWidth(s, _bodyFont, "Tiền hàng", "Phí DV (%)")));
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26f));
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Math.Max(
                LabelColumnWidth(s, _bodyFont, "Giảm giá (%)", "Tiền phí"), LabelColumnWidth(s, _headingFont, "TỔNG CỘNG"))));
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelColumnWidth(s, _bodyFont, "Tiền", "Thuế (%)")));
            _totalsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52f));
            for (int r = 0; r < 3; r++)
                _totalsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));

            _totalsGrid.Controls.Add(MakeLabel("Tiền hàng"), 0, 0);
            _totalsGrid.Controls.Add(StyleTotalBox(_numTienHang, false), 1, 0);
            _totalsGrid.Controls.Add(MakeLabel("Giảm giá (%)"), 2, 0);
            _totalsGrid.Controls.Add(StyleTotalBox(_numTileGiam, false), 3, 0);
            _totalsGrid.Controls.Add(MakeLabel("Tiền"), 4, 0);
            _totalsGrid.Controls.Add(StyleTotalBox(_numTienGiam, false), 5, 0);

            _totalsGrid.Controls.Add(MakeLabel("Phí DV (%)"), 0, 1);
            _totalsGrid.Controls.Add(StyleTotalBox(_numTilePhi, false), 1, 1);
            _totalsGrid.Controls.Add(MakeLabel("Tiền phí"), 2, 1);
            _totalsGrid.Controls.Add(StyleTotalBox(_numPhiDichVu, false), 3, 1);
            _totalsGrid.Controls.Add(MakeLabel("Thuế (%)"), 4, 1);
            var taxHost = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
            taxHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
            taxHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));
            taxHost.Controls.Add(StyleTotalBox(_numTileThue, false), 0, 0);
            taxHost.Controls.Add(StyleTotalBox(_numTienThue, false), 1, 0);
            _totalsGrid.Controls.Add(taxHost, 5, 1);

            var lblTotal = MakeLabel("TỔNG CỘNG");
            lblTotal.Font = _headingFont;
            _totalsGrid.Controls.Add(lblTotal, 2, 2);
            Control tongCong = StyleTotalBox(_numTongCong, true);
            _totalsGrid.Controls.Add(tongCong, 3, 2);
            _totalsGrid.SetColumnSpan(tongCong, 3);
            _totalsGrid.Visible = _canViewPrice;

            int btnW = (int)(164 * s);
            _bottomButtons.Width = btnW + (int)(14 * s);
            _bottomButtons.Padding = new Padding((int)(6 * s), (int)(4 * s), 0, 0);
            _btnUpdate.Size = new Size(btnW, btnH);
            _btnUpdate.Font = _headingFont;
            _btnUpdate.Margin = new Padding(0, (int)(2 * s), 0, (int)(6 * s));
            _btnReprint.Size = new Size(btnW, btnH);
            _btnReprint.Font = _bodyFont;
            _btnReprint.Margin = new Padding(0, (int)(2 * s), 0, 0);
            _bottomButtons.Controls.Add(_btnUpdate);
            _bottomButtons.Controls.Add(_btnReprint);

            _bottomPanel.Controls.Add(_totalsGrid);
            _bottomPanel.Controls.Add(_bottomButtons);
        }

        private Label MakeFlowLabel(string text, float s)
        {
            return new Label
            {
                Text = text,
                AutoSize = false,
                Size = new Size(TextRenderer.MeasureText(text, _bodyFont).Width + (int)(8 * s), (int)(32 * s)),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = _bodyFont,
                Margin = new Padding((int)(4 * s), (int)(4 * s), 0, (int)(2 * s))
            };
        }

        /// <summary>Bề rộng cột nhãn = chữ dài nhất (đo thật) + lề, để nhãn không bị cắt hay xuống dòng.</summary>
        internal static float LabelColumnWidth(float s, Font font, params string[] texts)
        {
            int w = 0;
            foreach (string t in texts)
                w = Math.Max(w, TextRenderer.MeasureText(t, font).Width);
            return w + 14 * s;
        }

        /// <summary>Bề rộng ô ngày đủ chứa "00/00/0000" và nút lịch.</summary>
        private int DateBoxWidth(float s)
        {
            return Math.Max((int)(124 * s), TextRenderer.MeasureText("00/00/0000", _bodyFont).Width + (int)(48 * s));
        }

        private Label MakeLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = _bodyFont,
                Padding = new Padding(0, 0, 4, 0)
            };
        }

        private void SetupBarButton(FlatButton btn, int w, int h, float s)
        {
            btn.Size = new Size(w, h);
            btn.Font = _bodyFont;
            btn.Margin = new Padding(0, 0, (int)(4 * s), 0);
        }

        /// <summary>Thanh nút dòng trên lưới: 28 theo DPI.</summary>
        private static int BarHeight(float s)
        {
            return (int)(28 * s);
        }

        /// <summary>Ô đầu phiếu bọc khung bo góc (FieldFrame); trả về khung để đặt vào bảng.</summary>
        private Control StyleHeaderBox(Control c)
        {
            c.Font = _bodyFont;
            Control f = Framed(c);
            f.Margin = new Padding(2, 3, 4, 3);
            return f;
        }

        /// <summary>Ô số phần tổng bọc khung bo góc; trả về khung để đặt vào bảng.</summary>
        private Control StyleTotalBox(NumberBox box, bool bold)
        {
            box.Font = bold ? _headingFont : _bodyFont;
            box.TextAlign = HorizontalAlignment.Right;
            Control f = Framed(box);
            f.Margin = new Padding(2, 3, 4, 3);
            return f;
        }

        /// <summary>Bỏ viền gốc của ô, bọc khung bo góc cùng kiểu InputBox; khung đi theo theme ở ApplyTheme.</summary>
        private Control Framed(Control c)
        {
            var text = c as TextBoxBase;
            if (text != null)
                text.BorderStyle = BorderStyle.None;
            var num = c as UpDownBase;
            if (num != null)
                num.BorderStyle = BorderStyle.None;
            var combo = c as ComboBox;
            if (combo != null)
                combo.FlatStyle = FlatStyle.Flat; // ThemeApplier không tô vào trong FieldFrame
            var frame = new FieldFrame(c, 0) { Dock = DockStyle.Fill };
            _fieldFrames.Add(frame);
            return frame;
        }
    }
}
