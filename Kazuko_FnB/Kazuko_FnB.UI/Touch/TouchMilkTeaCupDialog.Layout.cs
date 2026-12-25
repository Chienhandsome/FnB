using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Phần bố cục đáp ứng DPI (mọi nút cao tối thiểu 48px ở 100% nhân theo DPI) cho <see cref="TouchMilkTeaCupDialog"/>.</summary>
    internal sealed partial class TouchMilkTeaCupDialog
    {
        private sealed class TouchToppingRow
        {
            public MilkTeaTopping Topping;
            public Panel Host;
            public TouchButton NameButton;
            public TouchButton MinusButton;
            public Label QtyLabel;
            public TouchButton PlusButton;
        }

        private void BuildToppingsSection()
        {
            _pnlToppingsHost.BackColor = TouchPalette.OrderBackground;
            _pnlToppingsHost.Visible = _editor.Toppings.Count > 0;
            _lblToppingsCap.Font = _capFont;
            _lblToppingsCap.ForeColor = TouchPalette.TextLight;
            _lblToppingsCap.BackColor = TouchPalette.OrderBackground;
            _lblToppingsCap.TextAlign = ContentAlignment.TopLeft;

            _toppingsScroll.BackColor = TouchPalette.OrderBackground;
            for (int i = 0; i < _editor.Toppings.Count; i++)
            {
                MilkTeaTopping top = _editor.Toppings[i];
                TouchToppingRow row = CreateToppingRow(top);
                _toppingRows.Add(row);
                _toppingsScroll.Controls.Add(row.Host);
            }

            _pnlToppingsHost.Controls.Add(_lblToppingsCap);
            _pnlToppingsHost.Controls.Add(_toppingsScroll);
        }

        private TouchToppingRow CreateToppingRow(MilkTeaTopping top)
        {
            var host = new Panel { BackColor = TouchPalette.OrderBackground };
            string badge = _editor.GetToppingStatusBadge(top);
            string displayName = badge != null
                ? (top.ProductName ?? "") + " (" + badge + ")"
                : (_canViewPrice
                    ? (top.ProductName ?? "") + "  " + NumberInput.FormatForDisplay(top.Price, 0, true)
                    : (top.ProductName ?? ""));
            var btnName = new TouchButton
            {
                Text = displayName,
                Font = _smallBtnFont,
                Enabled = badge == null,
                FillColor = TouchPalette.NumpadKeyBack,
                ForeColor = TouchPalette.TextLight
            };
            var btnMinus = new TouchButton
            {
                Text = "−",
                Font = _btnFont,
                FillColor = TouchPalette.NeutralButtonBack,
                ForeColor = TouchPalette.TextLight
            };
            var lblQty = new Label
            {
                Text = "0",
                Font = _priceFont,
                ForeColor = TouchPalette.TextLight,
                BackColor = TouchPalette.OrderBackground,
                TextAlign = ContentAlignment.MiddleCenter
            };
            var btnPlus = new TouchButton
            {
                Text = "+",
                Font = _btnFont,
                FillColor = TouchPalette.PrimaryButtonBack,
                ForeColor = TouchPalette.TextLight
            };

            string pid = top.ProductId;
            btnName.Click += delegate
            {
                if (_editor.IncrementTopping(pid))
                    SyncFromEditor();
            };
            btnMinus.Click += delegate
            {
                if (_editor.DecrementTopping(pid))
                    SyncFromEditor();
            };
            btnPlus.Click += delegate
            {
                if (_editor.IncrementTopping(pid))
                    SyncFromEditor();
            };

            host.Controls.AddRange(new Control[] { btnName, btnMinus, lblQty, btnPlus });
            return new TouchToppingRow
            {
                Topping = top,
                Host = host,
                NameButton = btnName,
                MinusButton = btnMinus,
                QtyLabel = lblQty,
                PlusButton = btnPlus
            };
        }

        private void BuildBottomControls()
        {
            _bottomBar.BackColor = TouchPalette.OrderBackground;

            _btnNote.Font = _smallBtnFont;
            _btnNote.FillColor = TouchPalette.InputSurface;
            _btnNote.ForeColor = TouchPalette.TextDark;
            _btnNote.Click += delegate { PromptNote(); };

            _btnQtyMinus.Font = _btnFont;
            _btnQtyMinus.FillColor = TouchPalette.NeutralButtonBack;
            _btnQtyMinus.ForeColor = TouchPalette.TextLight;
            _btnQtyMinus.Click += delegate
            {
                if (_editor.DecrementCupCount())
                    SyncFromEditor();
            };

            _btnQtyValue.Font = _btnFont;
            _btnQtyValue.FillColor = TouchPalette.BillPillMain;
            _btnQtyValue.ForeColor = TouchPalette.TextLight;
            _btnQtyValue.Click += delegate { PromptCupCount(); };

            _btnQtyPlus.Font = _btnFont;
            _btnQtyPlus.FillColor = TouchPalette.PrimaryButtonBack;
            _btnQtyPlus.ForeColor = TouchPalette.TextLight;
            _btnQtyPlus.Click += delegate
            {
                if (_editor.IncrementCupCount())
                    SyncFromEditor();
            };

            _lblUnitPrice.Font = _priceFont;
            _lblUnitPrice.ForeColor = TouchPalette.TextLight;
            _lblUnitPrice.BackColor = TouchPalette.OrderBackground;
            _lblUnitPrice.TextAlign = ContentAlignment.MiddleRight;

            _lblError.Font = _smallBtnFont;
            _lblError.ForeColor = TouchPalette.LoginErrorFore;
            _lblError.BackColor = TouchPalette.OrderBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;
            _lblError.AutoEllipsis = true;

            _btnClose.Font = _titleFont;
            _btnClose.FillColor = TouchPalette.NeutralButtonBack;
            _btnClose.ForeColor = TouchPalette.TextLight;
            _btnClose.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            _btnConfirm.Font = _titleFont;
            _btnConfirm.FillColor = TouchPalette.SuccessButtonBack;
            _btnConfirm.ForeColor = TouchPalette.TextLight;
            _btnConfirm.Click += delegate { ConfirmAndClose(); };

            _bottomBar.Controls.AddRange(new Control[]
            {
                _btnNote, _btnQtyMinus, _btnQtyValue, _btnQtyPlus,
                _lblUnitPrice, _lblError, _btnClose, _btnConfirm
            });
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 320 || h < 280)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(8, (int)Math.Round(10 * s));
            int gap = Math.Max(6, (int)Math.Round(8 * s));
            int minBtnH = Math.Max(48, (int)Math.Ceiling(48f * s));
            int capW = Math.Max(84, (int)Math.Round(96 * s));
            int innerW = Math.Max(240, w - pad * 2);

            int headerH = Math.Max(minBtnH, (int)Math.Round(52 * s));
            _header.SetBounds(pad, pad, innerW, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(80, innerW - pad * 2), headerH);

            int y = _header.Bottom + gap;
            y = LayoutChoiceGroup(_pnlSize, _sizeButtonList, pad, y, innerW, capW, minBtnH, gap, s);
            if (_pnlSugar.Visible)
                y = LayoutChoiceGroup(_pnlSugar, _sugarButtonList, pad, y, innerW, capW, minBtnH, gap, s);
            if (_pnlIce.Visible)
                y = LayoutChoiceGroup(_pnlIce, _iceButtonList, pad, y, innerW, capW, minBtnH, gap, s);

            int actionH = Math.Max(minBtnH, (int)Math.Round(54 * s));
            int errH = (int)Math.Round(22 * s);
            int bottomH = minBtnH + gap + errH + (int)Math.Round(4 * s) + actionH;
            int bottomY = Math.Max(y + minBtnH, h - pad - bottomH);
            _bottomBar.SetBounds(pad, bottomY, innerW, Math.Max(bottomH, h - pad - bottomY));
            LayoutBottomBar(innerW, minBtnH, actionH, errH, gap, s);

            if (_pnlToppingsHost.Visible)
            {
                int topH = Math.Max(minBtnH + gap, bottomY - y - gap);
                _pnlToppingsHost.SetBounds(pad, y, innerW, topH);
                _lblToppingsCap.SetBounds(0, (int)Math.Round(12 * s), capW, Math.Max(30, topH));
                int scrollX = capW + gap;
                int scrollW = Math.Max(140, innerW - scrollX);
                _toppingsScroll.SetBounds(scrollX, 0, scrollW, topH);
                LayoutToppingRows(scrollW, minBtnH, gap, s);
            }
        }

        private int LayoutChoiceGroup(
            TouchGroupPanel host,
            List<TouchButton> buttons,
            int x,
            int y,
            int totalW,
            int capW,
            int minBtnH,
            int gap,
            float s)
        {
            int inset = Math.Max(5, (int)Math.Round(6 * s));
            int contentX = capW + gap;
            int contentW = Math.Max(120, totalW - contentX - inset);
            int bx = contentX;
            int by = inset;
            int maxY = inset + minBtnH;

            for (int i = 0; i < buttons.Count; i++)
            {
                TouchButton b = buttons[i];
                int textW = TextRenderer.MeasureText(b.Text ?? "", b.Font).Width + (int)Math.Round(30 * s);
                int bw = Math.Max((int)Math.Round(96 * s), Math.Min(contentW, textW));
                if (bx > contentX && bx + bw > contentX + contentW)
                {
                    bx = contentX;
                    by += minBtnH + gap;
                }
                b.SetBounds(bx, by, bw, minBtnH);
                bx += bw + gap;
                if (by + minBtnH > maxY)
                    maxY = by + minBtnH;
            }

            int groupH = maxY + inset;
            host.SetBounds(x, y, totalW, groupH);
            host.CaptionWidth = capW;
            return y + groupH + gap;
        }

        private void LayoutToppingRows(int scrollW, int minBtnH, int gap, float s)
        {
            if (_toppingRows.Count == 0)
                return;
            int scrollBarW = SystemInformation.VerticalScrollBarWidth + (int)Math.Round(6 * s);
            int availW = Math.Max(220, scrollW - scrollBarW);
            int cols = (_toppingRows.Count > 3 && availW >= (int)Math.Round(680 * s)) ? 2 : 1;
            int colW = cols == 2 ? (availW - gap) / 2 : availW;
            int stepW = minBtnH;
            int qtyW = Math.Max((int)Math.Round(36 * s), (int)Math.Round(40 * s));

            _toppingsScroll.SuspendLayout();
            try
            {
                for (int i = 0; i < _toppingRows.Count; i++)
                {
                    TouchToppingRow r = _toppingRows[i];
                    int col = cols == 2 ? (i % 2) : 0;
                    int row = cols == 2 ? (i / 2) : i;
                    int rx = col * (colW + gap);
                    int ry = row * (minBtnH + gap);
                    r.Host.SetBounds(rx, ry, colW, minBtnH);

                    int plusX = colW - stepW;
                    int qtyX = plusX - qtyW;
                    int minusX = qtyX - stepW;
                    int nameW = Math.Max(80, minusX - gap);

                    r.NameButton.SetBounds(0, 0, nameW, minBtnH);
                    r.MinusButton.SetBounds(minusX, 0, stepW, minBtnH);
                    r.QtyLabel.SetBounds(qtyX, 0, qtyW, minBtnH);
                    r.PlusButton.SetBounds(plusX, 0, stepW, minBtnH);
                }
            }
            finally
            {
                _toppingsScroll.ResumeLayout(true);
            }
        }

        private void LayoutBottomBar(int innerW, int minBtnH, int actionH, int errH, int gap, float s)
        {
            int priceW = Math.Max((int)Math.Round(180 * s), innerW * 20 / 100);
            int qtyValW = Math.Max((int)Math.Round(116 * s), innerW * 12 / 100);
            int qtyClusterW = minBtnH * 2 + qtyValW + gap * 2;
            int noteW = Math.Max(140, innerW - qtyClusterW - priceW - gap * 2);

            _btnNote.SetBounds(0, 0, noteW, minBtnH);
            int qx = noteW + gap;
            _btnQtyMinus.SetBounds(qx, 0, minBtnH, minBtnH);
            _btnQtyValue.SetBounds(qx + minBtnH + gap, 0, qtyValW, minBtnH);
            _btnQtyPlus.SetBounds(qx + minBtnH + gap + qtyValW + gap, 0, minBtnH, minBtnH);
            _lblUnitPrice.SetBounds(innerW - priceW, 0, priceW, minBtnH);

            int errY = minBtnH + (int)Math.Round(4 * s);
            _lblError.SetBounds(0, errY, innerW, errH);

            int actY = errY + errH + (int)Math.Round(4 * s);
            int closeW = Math.Max((int)Math.Round(160 * s), innerW * 24 / 100);
            int confirmW = Math.Max((int)Math.Round(260 * s), innerW - closeW - gap);
            _btnClose.SetBounds(0, actY, closeW, actionH);
            _btnConfirm.SetBounds(innerW - confirmW, actY, confirmW, actionH);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.ButtonLightBorder, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        private sealed class TouchGroupPanel : Panel
        {
            private readonly string _caption;
            private bool _highlightError;

            public Font CaptionFont { get; set; }
            public int CaptionWidth { get; set; }

            public bool HighlightError
            {
                get { return _highlightError; }
                set
                {
                    if (_highlightError == value)
                        return;
                    _highlightError = value;
                    Invalidate();
                }
            }

            public TouchGroupPanel(string caption)
            {
                _caption = caption ?? "";
                DoubleBuffered = true;
                ResizeRedraw = true;
                BackColor = TouchPalette.OrderBackground;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                float s = DeviceDpi / 96f;
                Color borderColor = _highlightError ? TouchPalette.TotalHighlightFore : TouchPalette.GroupFrameBorder;
                float borderW = _highlightError ? Math.Max(3f, 3f * s) : 1f;
                using (var pen = new Pen(borderColor, borderW))
                    e.Graphics.DrawRectangle(pen, borderW / 2f, borderW / 2f, Math.Max(2f, Width - borderW), Math.Max(2f, Height - borderW));

                var capRect = new Rectangle((int)Math.Round(8 * s), 0, Math.Max(40, CaptionWidth - (int)Math.Round(8 * s)), Height);
                TextRenderer.DrawText(
                    e.Graphics,
                    _caption,
                    CaptionFont ?? Font,
                    capRect,
                    TouchPalette.TextLight,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private sealed class TouchScrollPanel : Panel
        {
            protected override Point ScrollToControl(Control activeControl)
            {
                return DisplayRectangle.Location;
            }
        }
    }
}
