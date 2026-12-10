using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Kết quả chọn số lượng cần chuyển sang hóa đơn khác (TransferQty == null nghĩa là chuyển trọn dòng).</summary>
    internal sealed class TouchTransferQtyResult
    {
        public bool Confirmed { get; set; }
        public decimal? TransferQty { get; set; }
    }

    /// <summary>
    /// Hộp chọn số lượng chuyển hóa đơn (Mốc 2, giống app cảm ứng gốc):
    /// - Nút "Tất cả (n)" chuyển trọn dòng (TransferQty = null).
    /// - Nút 1, 2, 3, 4, 5 chỉ bật khi n lớn hơn đúng số đó.
    /// - Nút "Khác" chỉ bật khi n &gt; 6 (mở bàn phím số "NHẬP SỐ LƯỢNG", tối đa n).
    /// - Nút "HỦY BỎ".
    /// Hỗ trợ IScreenPreview cho id "cam-ung-chuyen-hoa-don" và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchTransferItemQtyDialog : BaseForm, IScreenPreview
    {
        internal static Func<ServiceOrderLine, TouchTransferQtyResult> PromptOverrideForTest { get; set; }

        private readonly string _itemName;
        private readonly decimal _currentQty;
        private readonly bool _built;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Panel _infoPill = new Panel();
        private readonly Label _lblInfo = new Label();
        private readonly TouchButton _btnAll = new TouchButton();
        private readonly TouchButton[] _qtyButtons = new TouchButton[5];
        private readonly TouchButton _btnOther = new TouchButton { Text = "Khác" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };

        private readonly Font _titleFont;
        private readonly Font _infoFont;
        private readonly Font _btnFont;

        public TouchTransferQtyResult Result { get; private set; }
        internal bool SuppressPopup { get; set; }

        internal Label TitleLabelForTest { get { return _lblTitle; } }
        internal Label InfoLabelForTest { get { return _lblInfo; } }
        internal TouchButton AllButtonForTest { get { return _btnAll; } }
        internal TouchButton QtyButtonForTest(int qty) { return qty >= 1 && qty <= 5 ? _qtyButtons[qty - 1] : null; }
        internal TouchButton OtherButtonForTest { get { return _btnOther; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }

        public TouchTransferItemQtyDialog(string itemName, decimal currentQty)
        {
            _itemName = itemName ?? "";
            _currentQty = currentQty > 0m ? currentQty : 0m;

            Text = "CHUYỂN HÓA ĐƠN";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.OrderBackground;

            float s = DeviceDpi / 96f;
            Size = new Size(Math.Min(1366, (int)(560 * s)), Math.Min(700, (int)(500 * s)));

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _infoFont = TouchPalette.CreateHeadingFont(1f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);

            BuildControls();
            _built = true;
            PerformLayout();
        }

        public static TouchTransferQtyResult Ask(IWin32Window owner, ServiceOrderLine line, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(line);
            if (suppressPopup || line == null)
                return null;
            using (var dlg = new TouchTransferItemQtyDialog(line.ItemName, line.Quantity))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Result : null;
            }
        }

        public static TouchTransferItemQtyDialog CreateForPreview()
        {
            var dlg = new TouchTransferItemQtyDialog("Trà đào cam sả", 8m);
            dlg.SuppressPopup = true;
            dlg.WindowState = FormWindowState.Normal;
            return dlg;
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
            }
        }

        private void BuildControls()
        {
            string qtyText = NumberInput.FormatForDisplay(_currentQty, 2, true);

            _header.BackColor = TouchPalette.DarkRedBannerBack;
            _lblTitle.Text = "CHUYỂN HÓA ĐƠN: " + _itemName.ToUpper();
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DarkRedBannerBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);

            _infoPill.BackColor = TouchPalette.InputSurface;
            _lblInfo.Text = "Số lượng hiện có: " + qtyText;
            _lblInfo.Font = _infoFont;
            _lblInfo.ForeColor = TouchPalette.TextDark;
            _lblInfo.BackColor = TouchPalette.InputSurface;
            _lblInfo.TextAlign = ContentAlignment.MiddleCenter;
            _lblInfo.AutoEllipsis = true;
            _infoPill.Controls.Add(_lblInfo);

            _btnAll.Text = "Tất cả (" + qtyText + ")";
            StyleButton(_btnAll, TouchPalette.TransferAllBack);
            _btnAll.Click += delegate { ConfirmChoice(null); };

            for (int i = 0; i < 5; i++)
            {
                int q = i + 1;
                var btn = new TouchButton
                {
                    Text = q.ToString(),
                    Enabled = _currentQty > q
                };
                StyleButton(btn, TouchPalette.NumpadKeyBack);
                int captured = q;
                btn.Click += delegate { ConfirmChoice(captured); };
                _qtyButtons[i] = btn;
            }

            StyleButton(_btnOther, TouchPalette.TransferOtherBack);
            _btnOther.Enabled = _currentQty > 6m;
            _btnOther.Click += delegate { PickOtherQuantity(); };

            StyleButton(_btnCancel, TouchPalette.LineEditCancelBack);
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(_header);
            Controls.Add(_infoPill);
            Controls.Add(_btnAll);
            for (int i = 0; i < _qtyButtons.Length; i++)
                Controls.Add(_qtyButtons[i]);
            Controls.Add(_btnOther);
            Controls.Add(_btnCancel);
        }

        private void StyleButton(TouchButton btn, Color fill)
        {
            btn.Font = _btnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
            btn.BorderColor = TouchPalette.ButtonLightBorder;
            btn.CornerRadius = 8;
        }

        private void ConfirmChoice(decimal? transferQty)
        {
            Result = new TouchTransferQtyResult { Confirmed = true, TransferQty = transferQty };
            DialogResult = DialogResult.OK;
            Close();
        }

        private void PickOtherQuantity()
        {
            if (_currentQty <= 6m)
                return;
            decimal minVal = _currentQty >= 0.01m ? 0.01m : _currentQty;
            decimal? val = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
            {
                Title = "NHẬP SỐ LƯỢNG",
                Subtitle = _itemName,
                InitialValue = 1m,
                MinValue = minVal,
                MaxValue = _currentQty,
                AllowDecimal = true,
                DecimalPlaces = 2
            }, SuppressPopup);
            if (!val.HasValue)
                return;
            ConfirmChoice(val.Value);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 260 || h < 260)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(8, (int)(10 * s));
            int gap = Math.Max(8, (int)(10 * s));
            int innerW = Math.Max(160, w - pad * 2);

            int headerH = Math.Max(42, Math.Min((int)(56 * s), h * 11 / 100));
            _header.SetBounds(pad, pad, innerW, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(40, innerW - pad * 2), headerH);

            int pillH = Math.Max(32, (int)(38 * s));
            _infoPill.SetBounds(pad, _header.Bottom + gap, innerW, pillH);
            _lblInfo.SetBounds((int)(6 * s), 0, Math.Max(40, innerW - (int)(12 * s)), pillH);

            int bodyY = _infoPill.Bottom + gap;
            int bodyH = Math.Max(180, h - bodyY - pad);

            // 4 hàng nút: [Tất cả (n)] / [1, 2, 3] / [4, 5, Khác] / [HỦY BỎ]
            float rowH = (bodyH - gap * 3) / 4f;
            int[] yTops = new int[4];
            int[] rowHs = new int[4];
            for (int r = 0; r < 4; r++)
            {
                int y1 = bodyY + (int)Math.Round(r * (rowH + gap));
                int y2 = r == 3 ? bodyY + bodyH : bodyY + (int)Math.Round(r * (rowH + gap) + rowH);
                yTops[r] = y1;
                rowHs[r] = Math.Max(36, y2 - y1);
            }

            _btnAll.SetBounds(pad, yTops[0], innerW, rowHs[0]);

            float colW = (innerW - gap * 2) / 3f;
            int[] colXs =
            {
                pad,
                pad + (int)Math.Round(colW + gap),
                pad + (int)Math.Round(2 * (colW + gap))
            };
            int[] colWs =
            {
                Math.Max(40, colXs[1] - gap - colXs[0]),
                Math.Max(40, colXs[2] - gap - colXs[1]),
                Math.Max(40, pad + innerW - colXs[2])
            };

            _qtyButtons[0].SetBounds(colXs[0], yTops[1], colWs[0], rowHs[1]);
            _qtyButtons[1].SetBounds(colXs[1], yTops[1], colWs[1], rowHs[1]);
            _qtyButtons[2].SetBounds(colXs[2], yTops[1], colWs[2], rowHs[1]);

            _qtyButtons[3].SetBounds(colXs[0], yTops[2], colWs[0], rowHs[2]);
            _qtyButtons[4].SetBounds(colXs[1], yTops[2], colWs[1], rowHs[2]);
            _btnOther.SetBounds(colXs[2], yTops[2], colWs[2], rowHs[2]);

            _btnCancel.SetBounds(pad, yTops[3], innerW, rowHs[3]);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.ButtonLightBorder, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _infoFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
