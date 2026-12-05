using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Cột nút giữa lưới và cây món: một cột; không đủ chiều cao thì xếp hai cột thay vì cuộn.
    /// Không bao giờ để thanh cuộn ngang.
    /// </summary>
    internal sealed partial class ServiceOrderView
    {
        private FlowLayoutPanel _actionFlow;
        private Label _lblAddQty;
        private bool _arrangingActions;

        internal FlowLayoutPanel ActionFlowForTest { get { return _actionFlow; } }

        private void BuildActionColumn(float s)
        {
            int colW = (int)(116 * s);
            int btnH = Math.Max((int)(44 * s), 44);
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
            _numAddQty.Size = new Size(innerW, (int)(32 * s));
            _numAddQty.Font = _bodyFont;

            FlatButton[] topBtns = { _btnMoveTable, _btnMergeTable };
            foreach (FlatButton b in topBtns)
                AddActionBtn(flow, b, innerW, btnH, s);

            flow.Controls.Add(_lblAddQty);
            flow.Controls.Add(_numAddQty);

            FlatButton[] mainBtns = { _btnAdd, _btnReduce, _btnDelete, _btnGroupDiscount, _btnKitchenPrint };
            foreach (FlatButton b in mainBtns)
                AddActionBtn(flow, b, innerW, btnH, s);

            _actionCol.Controls.Add(flow);
            _actionCol.SizeChanged += delegate { ArrangeActions(); };
        }

        private void AddActionBtn(FlowLayoutPanel flow, FlatButton btn, int w, int h, float s)
        {
            btn.Size = new Size(w, h);
            btn.Font = _bodyFont;
            btn.Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s));
            btn.VisibleChanged += delegate { ArrangeActions(); };
            flow.Controls.Add(btn);
        }

        /// <summary>Chọn một hay hai cột theo chiều cao thật và các nút đang được phép hiện.</summary>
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
                    if (!c.Visible)
                        continue;
                    shown.Add(c);
                    if (c is FlatButton)
                        textW = Math.Max(textW, TextRenderer.MeasureText(c.Text, c.Font).Width);
                }
                int avail = _actionCol.ClientSize.Height - _actionCol.Padding.Vertical;
                int oneColumn = 0;
                foreach (Control c in shown)
                    oneColumn += c.Height + c.Margin.Vertical;
                bool two = oneColumn > avail;
                int gap = (int)(4 * s);
                int minW = _compact ? 96 : 104, maxW = _compact ? 108 : 128;
                int btnW = Math.Min(Math.Max((int)(minW * s), textW + (int)(16 * s)), (int)(maxW * s));
                int rowW = two ? btnW * 2 + gap : btnW;

                flow.SuspendLayout();
                // Tắt cuộn trước khi xếp lại: thanh cuộn dọc còn sót làm hẹp vùng xếp, ép nút về một cột.
                flow.AutoScroll = false;
                flow.FlowDirection = two ? FlowDirection.LeftToRight : FlowDirection.TopDown;
                flow.WrapContents = two;
                int needed = 0, inRow = 0;
                for (int i = 0; i < shown.Count; i++)
                {
                    Control c = shown[i];
                    bool full = !(c is FlatButton);
                    bool nextFull = i + 1 < shown.Count && !(shown[i + 1] is FlatButton);
                    c.Width = full ? rowW : btnW;
                    c.Margin = new Padding(0, c.Margin.Top, two && !full ? gap : 0, c.Margin.Bottom);
                    bool breaks = two && (full || nextFull || inRow == 1);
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
