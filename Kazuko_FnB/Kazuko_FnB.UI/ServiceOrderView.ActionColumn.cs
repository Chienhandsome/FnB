using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Cột nút giữa hóa đơn và cột chọn món, chạy hết chiều cao như app gốc: trên là Chuyển bàn, Gộp bàn, Số lượng,
    /// Thêm, Giảm, Xóa; dồn xuống đáy là % theo nhóm, In chế biến, Khác ▾, Thanh toán, Thống kê.
    /// Nút app gốc không có ở cột này (In tạm tính, In lại bill, TT chung, Hủy bill) gom vào menu "Khác ▾".
    /// Không đủ chiều cao thì xếp hai cột thay vì cuộn; không bao giờ để thanh cuộn ngang.
    /// </summary>
    internal sealed partial class ServiceOrderView
    {
        private FlowLayoutPanel _actionFlow;
        private Label _lblAddQty;
        private readonly Panel _actionSpacer = new Panel { Height = 0, Margin = new Padding(0) };
        private readonly FlatButton _btnMore = new FlatButton { Text = "Khác ▾" };
        private ThemedContextMenu _moreMenu;
        private bool _arrangingActions;

        internal FlowLayoutPanel ActionFlowForTest { get { return _actionFlow; } }
        internal FlatButton MoreButtonForTest { get { return _btnMore; } }
        internal ThemedContextMenu MoreMenuForTest { get { return _moreMenu; } }

        private void BuildActionColumn(float s)
        {
            int colW = SalesActionColumnStyle.InitialColumnWidth(s);
            int btnH = SalesActionColumnStyle.SingleLineHeight(s);
            int tallBtnH = SalesActionColumnStyle.TwoLineHeight(s);
            int moreH = (int)Math.Round(28 * s);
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
            _lblAddQty = new Label { Text = "Số lượng", Size = new Size(innerW, (int)(20 * s)), Font = _bodyFont, TextAlign = ContentAlignment.BottomLeft };
            _numAddQty.Font = _bodyFont;
            Control addQty = Framed(_numAddQty);
            addQty.Dock = DockStyle.None;
            addQty.Size = new Size(innerW, (int)(28 * s));

            AddActionBtn(flow, _btnMoveTable, innerW, btnH, s);
            AddActionBtn(flow, _btnMergeTable, innerW, btnH, s);
            AddActionBtn(flow, _btnSplitTable, innerW, btnH, s);
            WireSplitTable();
            flow.Controls.Add(_lblAddQty);
            flow.Controls.Add(addQty);
            AddActionBtn(flow, _btnAdd, innerW, btnH, s);
            AddActionBtn(flow, _btnReduce, innerW, btnH, s);
            AddActionBtn(flow, _btnDelete, innerW, btnH, s);

            _actionSpacer.Width = innerW;
            flow.Controls.Add(_actionSpacer);

            AddActionBtn(flow, _btnGroupDiscount, innerW, btnH, s);
            AddActionBtn(flow, _btnKitchenPrint, innerW, tallBtnH, s);
            AddActionBtn(flow, _btnMore, innerW, moreH, s);
            AddActionBtn(flow, _btnPay, innerW, tallBtnH, s);
            _btnPay.Font = _headingFont;
            AddActionBtn(flow, _btnStats, innerW, tallBtnH, s);

            // Nút chỉ còn là lệnh của menu "Khác ▾": giữ kích thước chạm để dùng lại khi cần đặt lại lên màn.
            foreach (FlatButton b in new[] { _btnTempPrint, _btnReprint, _btnGroupPay, _btnCancelBill, _btnTransferItem })
            {
                b.Size = new Size(innerW, btnH);
                b.Font = _bodyFont;
            }
            BuildMoreMenu();
            SetActionIcons();
            SalesActionColumnStyle.ApplyFlowButtonFonts(flow, _bodyFont, _compact, _actionFonts);

            _actionCol.Controls.Add(flow);
            _actionCol.SizeChanged += delegate { ArrangeActions(); };
        }

        private void BuildMoreMenu()
        {
            _moreMenu = new ThemedContextMenu();
            ToolStripMenuItem temp = _moreMenu.AddItem("In tạm tính", delegate { _btnTempPrint.RaiseClick(); });
            ToolStripMenuItem reprint = _moreMenu.AddItem("In lại bill (F8)", delegate { _btnReprint.RaiseClick(); });
            ToolStripMenuItem groupPay = _moreMenu.AddItem("TT chung", delegate { _btnGroupPay.RaiseClick(); });
            _moreMenu.AddSeparator();
            ToolStripMenuItem cancel = _moreMenu.AddItem("Hủy bill", delegate { _btnCancelBill.RaiseClick(); });
            _moreMenu.Opening += delegate
            {
                temp.Visible = _canViewPrice;
                groupPay.Visible = _canViewPrice;
                temp.Enabled = _btnTempPrint.Enabled;
                reprint.Enabled = _btnReprint.Enabled;
                groupPay.Enabled = _btnGroupPay.Enabled;
                cancel.Enabled = _btnCancelBill.Enabled;
            };
            _btnMore.Click += delegate { _moreMenu.Show(_btnMore, new Point(0, _btnMore.Height)); };
            Disposed += delegate { _moreMenu.Dispose(); };
        }

        /// <summary>Icon trên chữ và màu vai trò (Phương án B) cho các nút cột thao tác (trừ "Khác ▾").</summary>
        private void SetActionIcons()
        {
            SalesActionColumnStyle.ConfigureButton(_btnMoveTable, "synchronize", "neutral");
            SalesActionColumnStyle.ConfigureButton(_btnMergeTable, "link", "neutral");
            SalesActionColumnStyle.ConfigureButton(_btnSplitTable, "export", "neutral");
            SalesActionColumnStyle.ConfigureButton(_btnAdd, "plus", "add");
            SalesActionColumnStyle.ConfigureButton(_btnReduce, "minus", "primary");
            SalesActionColumnStyle.ConfigureButton(_btnDelete, "delete_row", "danger");
            SalesActionColumnStyle.ConfigureButton(_btnGroupDiscount, "pie_chart", "neutral");
            SalesActionColumnStyle.ConfigureButton(_btnKitchenPrint, "print", "print");
            _btnMore.Tag = "neutral";
            SalesActionColumnStyle.ConfigureButton(_btnPay, "money_transfer", "primary");
            SalesActionColumnStyle.ConfigureButton(_btnStats, "statistics", "edit");
        }

        private void AddActionBtn(FlowLayoutPanel flow, FlatButton btn, int w, int h, float s)
        {
            btn.Size = new Size(w, h);
            btn.Font = _bodyFont;
            btn.Margin = SalesActionColumnStyle.ButtonMargin(s);
            btn.VisibleChanged += delegate { ArrangeActions(); };
            flow.Controls.Add(btn);
        }

        /// <summary>
        /// Một cột: khoảng đệm giữa hai nhóm giãn để nhóm Thanh toán nằm sát đáy. Không đủ chiều cao thì hai cột
        /// (khoảng đệm về 0); vẫn không đủ thì cuộn dọc.
        /// </summary>
        private void ArrangeActions()
        {
            if (_arrangingActions)
                return;
            _arrangingActions = true;
            try
            {
                SalesActionColumnStyle.Arrange(_actionCol, _actionFlow, _actionSpacer, _btnDelete, _compact, DeviceDpi / 96f);
            }
            finally
            {
                _arrangingActions = false;
            }
        }
    }
}
