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
            int colW = (int)(116 * s);
            int btnH = TouchHeight(s);
            _actionCol.Width = colW;
            _actionCol.Padding = new Padding((int)(4 * s));

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            };
            _actionFlow = flow;
            int innerW = colW - (int)(12 * s);
            _lblAddQty = new Label { Text = "Số lượng", Size = new Size(innerW, (int)(22 * s)), Font = _bodyFont, TextAlign = ContentAlignment.BottomLeft };
            _numAddQty.Font = _bodyFont;
            Control addQty = Framed(_numAddQty);
            addQty.Dock = DockStyle.None;
            addQty.Size = new Size(innerW, (int)(30 * s));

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
            AddActionBtn(flow, _btnKitchenPrint, innerW, btnH, s);
            AddActionBtn(flow, _btnMore, innerW, btnH, s);
            AddActionBtn(flow, _btnPay, innerW, Math.Max((int)(36 * s), btnH), s);
            _btnPay.Font = _headingFont;
            AddActionBtn(flow, _btnStats, innerW, btnH, s);

            // Nút chỉ còn là lệnh của menu "Khác ▾": giữ kích thước chạm để dùng lại khi cần đặt lại lên màn.
            foreach (FlatButton b in new[] { _btnTempPrint, _btnReprint, _btnGroupPay, _btnCancelBill, _btnTransferItem })
            {
                b.Size = new Size(innerW, btnH);
                b.Font = _bodyFont;
            }
            BuildMoreMenu();
            SetActionIcons();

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

        /// <summary>Icon trước chữ cho các nút cột thao tác (trừ "Khác ▾"), ảnh dùng chung từ IconCatalog.</summary>
        private void SetActionIcons()
        {
            var map = new Dictionary<FlatButton, string>
            {
                { _btnMoveTable, "synchronize" },
                { _btnMergeTable, "link" },
                { _btnSplitTable, "export" },
                { _btnAdd, "plus" },
                { _btnReduce, "minus" },
                { _btnDelete, "delete_row" },
                { _btnGroupDiscount, "pie_chart" },
                { _btnKitchenPrint, "print" },
                { _btnPay, "money_transfer" },
                { _btnStats, "statistics" }
            };
            foreach (KeyValuePair<FlatButton, string> kv in map)
            {
                kv.Key.Icon = IconCatalog.Named(kv.Value);
                kv.Key.IconSize = 16;
            }
        }

        private void AddActionBtn(FlowLayoutPanel flow, FlatButton btn, int w, int h, float s)
        {
            btn.Size = new Size(w, h);
            btn.Font = _bodyFont;
            btn.Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s));
            btn.VisibleChanged += delegate { ArrangeActions(); };
            flow.Controls.Add(btn);
        }

        /// <summary>
        /// Một cột: khoảng đệm giữa hai nhóm giãn để nhóm Thanh toán nằm sát đáy. Không đủ chiều cao thì hai cột
        /// (khoảng đệm về 0); vẫn không đủ thì cuộn dọc.
        /// </summary>
        private void ArrangeActions()
        {
            FlowLayoutPanel flow = _actionFlow;
            if (flow == null || _arrangingActions || !flow.Visible || _actionCol.Height <= 0)
                return;
            _arrangingActions = true;
            try
            {
                float s = DeviceDpi / 96f;
                var shown = new List<Control>();
                int textW = 0;
                foreach (Control c in flow.Controls)
                {
                    if (c == _actionSpacer || !c.Visible)
                        continue;
                    shown.Add(c);
                    var fb = c as FlatButton;
                    if (fb != null) // có icon trước chữ thì cộng chỗ cho icon (Chiến 13/12/2026)
                        textW = Math.Max(textW, TextRenderer.MeasureText(c.Text, c.Font).Width
                            + (fb.Icon != null ? (int)((fb.IconSize + 6) * s) : 0));
                }
                int avail = _actionCol.ClientSize.Height - _actionCol.Padding.Vertical;
                int oneColumn = 0;
                foreach (Control c in shown)
                    oneColumn += c.Height + c.Margin.Vertical;
                bool two = oneColumn > avail;
                int gap = (int)(4 * s);
                int minW = _compact ? 96 : 104, maxW = _compact ? 132 : 156;
                int btnW = Math.Min(Math.Max((int)(minW * s), textW + (int)(16 * s)), (int)(maxW * s));
                int rowW = two ? btnW * 2 + gap : btnW;

                flow.SuspendLayout();
                // Tắt cuộn trước khi xếp lại: thanh cuộn dọc còn sót làm hẹp vùng xếp, ép nút về một cột.
                flow.AutoScroll = false;
                flow.FlowDirection = two ? FlowDirection.LeftToRight : FlowDirection.TopDown;
                flow.WrapContents = two;
                _actionSpacer.Width = rowW;
                _actionSpacer.Height = two ? 0 : Math.Max(0, avail - oneColumn - (int)(2 * s));
                flow.SetFlowBreak(_actionSpacer, two);
                int needed = 0, inRow = 0;
                for (int i = 0; i < shown.Count; i++)
                {
                    Control c = shown[i];
                    bool full = !(c is FlatButton);
                    Control next = i + 1 < shown.Count ? shown[i + 1] : null;
                    bool nextFull = next != null && !(next is FlatButton);
                    // Nhóm dưới bắt đầu hàng mới (khoảng đệm đứng giữa hai nhóm).
                    bool groupEnd = c == _btnDelete;
                    c.Width = full ? rowW : btnW;
                    c.Margin = new Padding(0, c.Margin.Top, two && !full ? gap : 0, c.Margin.Bottom);
                    bool breaks = two && (full || nextFull || groupEnd || inRow == 1);
                    flow.SetFlowBreak(c, breaks);
                    if (!two || full || inRow == 0)
                        needed += c.Height + c.Margin.Vertical;
                    inRow = !two || breaks || full ? 0 : inRow + 1;
                }
                int width = rowW + (two ? gap : 0) + _actionCol.Padding.Horizontal + (int)(4 * s);
                bool tooShort = needed > avail;
                if (tooShort)
                    width += SystemInformation.VerticalScrollBarWidth; // quá thấp: chỉ cuộn dọc.
                _actionCol.Width = width;
                flow.ResumeLayout(true);
                flow.AutoScroll = tooShort;
            }
            finally
            {
                _arrangingActions = false;
            }
        }
    }
}
