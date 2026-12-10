using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Hành động người dùng chọn trong hộp G4 "Khác".</summary>
    internal enum TouchLineEditAction
    {
        None = 0,
        Increase = 1,
        Reduce = 2,
        SetQuantity = 3,
        ChangePrice = 4,
        ChangeNote = 5,
        ChangeDiscount = 6
    }

    internal sealed class TouchLineEditChoice
    {
        public TouchLineEditAction Action { get; set; }
        public decimal Delta { get; set; }
    }

    /// <summary>
    /// Hộp sửa dòng "Khác" (G4, giao-dien.md):
    /// - Trái: số lượng hiện tại, +1..+4, -1..-4, "+ Số khác", "- Số khác".
    /// - Phải: Đổi giá, Chuyển hóa đơn (mốc 2 báo Chức năng đang làm), Đặt số lượng, Sửa ghi chú, Giảm giá, Hủy bỏ.
    /// Hỗ trợ IScreenPreview cho id "cam-ung-sua-dong" và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchLineEditDialog : BaseForm, IScreenPreview
    {
        internal static Func<ServiceOrderLine, TouchLineEditChoice> PromptOverrideForTest { get; set; }

        private readonly string _itemName;
        private readonly decimal _currentQty;
        private readonly bool _canViewPrice;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblSubtitle = new Label();

        private readonly Panel _qtyBox = new Panel();
        private readonly Label _lblQtyCap = new Label { Text = "SỐ LƯỢNG HIỆN TẠI" };
        private readonly Label _lblQtyVal = new Label();
        private readonly TouchButton[] _plusBtns = new TouchButton[4];
        private readonly TouchButton[] _minusBtns = new TouchButton[4];
        private readonly TouchButton _btnPlusOther = new TouchButton { Text = "+ Số khác" };
        private readonly TouchButton _btnMinusOther = new TouchButton { Text = "- Số khác" };

        private readonly TouchButton _btnPrice = new TouchButton { Text = "Đổi giá" };
        private readonly TouchButton _btnTransfer = new TouchButton { Text = "Chuyển hóa đơn" };
        private readonly TouchButton _btnSetQty = new TouchButton { Text = "Đặt số lượng" };
        private readonly TouchButton _btnNote = new TouchButton { Text = "Sửa ghi chú" };
        private readonly TouchButton _btnDiscount = new TouchButton { Text = "Giảm giá" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "Hủy bỏ" };

        private readonly Font _titleFont;
        private readonly Font _subFont;
        private readonly Font _qtyValFont;
        private readonly Font _btnFont;

        public TouchLineEditChoice Choice { get; private set; }
        internal bool SuppressPopup { get; set; }
        internal string LastInfoForTest { get; private set; }

        internal TouchButton PlusButtonForTest(int delta) { return delta >= 1 && delta <= 4 ? _plusBtns[delta - 1] : null; }
        internal TouchButton MinusButtonForTest(int delta) { return delta >= 1 && delta <= 4 ? _minusBtns[delta - 1] : null; }
        internal TouchButton PlusOtherButtonForTest { get { return _btnPlusOther; } }
        internal TouchButton MinusOtherButtonForTest { get { return _btnMinusOther; } }
        internal TouchButton PriceButtonForTest { get { return _btnPrice; } }
        internal TouchButton TransferButtonForTest { get { return _btnTransfer; } }
        internal TouchButton SetQtyButtonForTest { get { return _btnSetQty; } }
        internal TouchButton NoteButtonForTest { get { return _btnNote; } }
        internal TouchButton DiscountButtonForTest { get { return _btnDiscount; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }

        public TouchLineEditDialog(string itemName, decimal currentQty, bool canViewPrice)
        {
            _itemName = itemName ?? "";
            _currentQty = currentQty;
            _canViewPrice = canViewPrice;

            Text = "SỬA DÒNG MÓN";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.OrderBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(740 * s), (int)(510 * s));

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _subFont = TouchPalette.CreateBodyFont(0.5f, FontStyle.Regular);
            _qtyValFont = TouchPalette.CreateHeadingFont(14f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            BuildControls();
            _built = true;
            PerformLayout();
        }

        // Đặt Size trong constructor gọi OnLayout khi nút chưa được tạo; chỉ xếp bố cục sau khi dựng xong.
        private readonly bool _built;

        public static TouchLineEditChoice Ask(IWin32Window owner, ServiceOrderLine line, bool canViewPrice, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(line);
            if (suppressPopup || line == null)
                return null;
            using (var dlg = new TouchLineEditDialog(line.ItemName, line.Quantity, canViewPrice))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Choice : null;
            }
        }

        public static TouchLineEditDialog CreateForPreview()
        {
            var dlg = new TouchLineEditDialog("Trà đào cam sả", 3m, true);
            dlg.SuppressPopup = true;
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
            _header.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.Text = "SỬA DÒNG MÓN";
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblTitle.AutoEllipsis = true;

            _lblSubtitle.Text = _itemName;
            _lblSubtitle.Font = _subFont;
            _lblSubtitle.ForeColor = TouchPalette.TextLight;
            _lblSubtitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblSubtitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblSubtitle.AutoEllipsis = true;

            _header.Controls.Add(_lblTitle);
            _header.Controls.Add(_lblSubtitle);
            Controls.Add(_header);

            _qtyBox.BackColor = TouchPalette.BillSurface;
            _lblQtyCap.Font = _subFont;
            _lblQtyCap.ForeColor = TouchPalette.TextMuted;
            _lblQtyCap.BackColor = TouchPalette.BillSurface;
            _lblQtyCap.TextAlign = ContentAlignment.MiddleCenter;

            _lblQtyVal.Text = NumberInput.FormatForDisplay(_currentQty, 2, true);
            _lblQtyVal.Font = _qtyValFont;
            _lblQtyVal.ForeColor = TouchPalette.TextDark;
            _lblQtyVal.BackColor = TouchPalette.BillSurface;
            _lblQtyVal.TextAlign = ContentAlignment.MiddleCenter;

            _qtyBox.Controls.Add(_lblQtyCap);
            _qtyBox.Controls.Add(_lblQtyVal);
            Controls.Add(_qtyBox);

            for (int i = 0; i < 4; i++)
            {
                int delta = i + 1;
                var pb = new TouchButton { Text = "+" + delta };
                StyleButton(pb, TouchPalette.SuccessButtonBack);
                pb.Click += delegate { Pick(TouchLineEditAction.Increase, delta); };
                _plusBtns[i] = pb;
                Controls.Add(pb);

                var mb = new TouchButton { Text = "-" + delta };
                StyleButton(mb, TouchPalette.WarningButtonBack);
                mb.Click += delegate { Pick(TouchLineEditAction.Reduce, delta); };
                _minusBtns[i] = mb;
                Controls.Add(mb);
            }

            StyleButton(_btnPlusOther, TouchPalette.SuccessButtonBack);
            _btnPlusOther.Click += delegate { PickOtherDelta(true); };
            StyleButton(_btnMinusOther, TouchPalette.WarningButtonBack);
            _btnMinusOther.Click += delegate { PickOtherDelta(false); };

            StyleButton(_btnPrice, TouchPalette.PrimaryButtonBack);
            _btnPrice.Enabled = _canViewPrice;
            _btnPrice.Click += delegate { Pick(TouchLineEditAction.ChangePrice, 0m); };

            StyleButton(_btnTransfer, TouchPalette.OrderMoveBack);
            _btnTransfer.Click += delegate
            {
                LastInfoForTest = TouchModeRunner.FeatureInProgressMessage;
                if (!SuppressPopup)
                    Msg.Info(this, TouchModeRunner.FeatureInProgressMessage);
            };

            StyleButton(_btnSetQty, TouchPalette.PrimaryButtonBack);
            _btnSetQty.Click += delegate { Pick(TouchLineEditAction.SetQuantity, 0m); };

            StyleButton(_btnNote, TouchPalette.OrderMergeBack);
            _btnNote.Click += delegate { Pick(TouchLineEditAction.ChangeNote, 0m); };

            StyleButton(_btnDiscount, TouchPalette.OrderDiscountBack);
            _btnDiscount.Enabled = _canViewPrice;
            _btnDiscount.Click += delegate { Pick(TouchLineEditAction.ChangeDiscount, 0m); };

            StyleButton(_btnCancel, TouchPalette.DangerButtonBack);
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _btnPlusOther, _btnMinusOther,
                _btnPrice, _btnTransfer, _btnSetQty, _btnNote, _btnDiscount, _btnCancel
            });
        }

        private void StyleButton(TouchButton btn, Color fill)
        {
            btn.Font = _btnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
            btn.BorderColor = TouchPalette.ButtonLightBorder;
            btn.CornerRadius = 6;
        }

        private void Pick(TouchLineEditAction action, decimal delta)
        {
            Choice = new TouchLineEditChoice { Action = action, Delta = delta };
            DialogResult = DialogResult.OK;
            Close();
        }

        private void PickOtherDelta(bool isIncrease)
        {
            decimal? val = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
            {
                Title = isIncrease ? "TĂNG SỐ LƯỢNG" : "GIẢM SỐ LƯỢNG",
                Subtitle = _itemName,
                InitialValue = 1m,
                MinValue = 0.01m,
                MaxValue = 99999m,
                AllowDecimal = true,
                DecimalPlaces = 2
            }, SuppressPopup);
            if (!val.HasValue)
                return;
            Pick(isIncrease ? TouchLineEditAction.Increase : TouchLineEditAction.Reduce, val.Value);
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
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 300 || h < 240)
                return;

            int pad = (int)(12 * s);
            int gap = (int)(8 * s);
            int headerH = (int)(60 * s);
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, (int)(6 * s), w - pad * 2, (int)(26 * s));
            _lblSubtitle.SetBounds(pad, (int)(34 * s), w - pad * 2, (int)(22 * s));

            int contentY = headerH + pad;
            int contentH = Math.Max(180, h - contentY - pad);
            int contentW = w - pad * 2;
            int leftW = (contentW - gap * 2) * 56 / 100;
            int rightX = pad + leftW + gap * 2;
            int rightW = Math.Max(120, contentW - leftW - gap * 2);

            // Cột trái: ô SL hiện tại (trên), +1..+4, -1..-4, + Số khác / - Số khác
            int qtyH = Math.Max((int)(90 * s), contentH * 28 / 100);
            _qtyBox.SetBounds(pad, contentY, leftW, qtyH);
            _lblQtyCap.SetBounds((int)(6 * s), (int)(8 * s), leftW - (int)(12 * s), (int)(24 * s));
            _lblQtyVal.SetBounds((int)(6 * s), (int)(32 * s), leftW - (int)(12 * s), Math.Max(30, qtyH - (int)(38 * s)));

            int rowsY = contentY + qtyH + gap;
            int rowsH = Math.Max(120, contentH - qtyH - gap);
            int rowH = (rowsH - gap * 2) / 3;
            int cellW = (leftW - gap * 3) / 4;

            for (int i = 0; i < 4; i++)
            {
                int x = pad + i * (cellW + gap);
                int cw = i == 3 ? (pad + leftW - x) : cellW;
                _plusBtns[i].SetBounds(x, rowsY, cw, rowH);
                _minusBtns[i].SetBounds(x, rowsY + rowH + gap, cw, rowH);
            }

            int lastRowY = rowsY + (rowH + gap) * 2;
            int lastRowH = Math.Max(36, contentY + contentH - lastRowY);
            int halfW = (leftW - gap) / 2;
            _btnPlusOther.SetBounds(pad, lastRowY, halfW, lastRowH);
            _btnMinusOther.SetBounds(pad + halfW + gap, lastRowY, leftW - halfW - gap, lastRowH);

            // Cột phải: 6 nút xếp dọc đều nhau
            TouchButton[] rightBtns = { _btnPrice, _btnTransfer, _btnSetQty, _btnNote, _btnDiscount, _btnCancel };
            float rBtnH = (contentH - gap * (rightBtns.Length - 1)) / (float)rightBtns.Length;
            for (int i = 0; i < rightBtns.Length; i++)
            {
                int y1 = contentY + (int)Math.Round(i * (rBtnH + gap));
                int y2 = i == rightBtns.Length - 1
                    ? contentY + contentH
                    : contentY + (int)Math.Round(i * (rBtnH + gap) + rBtnH);
                rightBtns[i].SetBounds(rightX, y1, rightW, Math.Max(34, y2 - y1));
            }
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
                _subFont.Dispose();
                _qtyValFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
