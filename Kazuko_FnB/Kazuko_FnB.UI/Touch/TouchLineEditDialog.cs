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
        ChangeDiscount = 6,
        TransferItem = 7,
        ReprintCupLabel = 8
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
        internal static bool? LastCanReprintLabelForTest { get; private set; }

        private readonly string _itemName;
        private readonly decimal _currentQty;
        private readonly bool _canViewPrice;
        private readonly bool _canReprintLabel;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();

        private readonly Panel _qtyBox = new Panel();
        private readonly Label _lblQtyCap = new Label { Text = "THAY ĐỔI SỐ LƯỢNG" };
        private readonly Panel _qtyValPill = new Panel();
        private readonly Label _lblQtyVal = new Label();
        private readonly TouchButton[] _plusBtns = new TouchButton[4];
        private readonly TouchButton[] _minusBtns = new TouchButton[4];
        private readonly TouchButton _btnPlusOther = new TouchButton { Text = "+ Số khác" };
        private readonly TouchButton _btnMinusOther = new TouchButton { Text = "-Số khác" };

        private readonly TouchButton _btnPrice = new TouchButton { Text = "ĐỔI GIÁ" };
        private readonly TouchButton _btnTransfer = new TouchButton { Text = "CHUYỂN HÓA ĐƠN" };
        private readonly TouchButton _btnSetQty = new TouchButton { Text = "ĐẶT SỐ LƯỢNG" };
        private readonly TouchButton _btnNote = new TouchButton { Text = "SỬA GHI CHÚ" };
        private readonly TouchButton _btnDiscount = new TouchButton { Text = "GIẢM GIÁ" };
        private readonly TouchButton _btnReprintLabel = new TouchButton { Text = "IN LẠI TEM" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };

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
        internal TouchButton ReprintLabelButtonForTest { get { return _btnReprintLabel; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal Label TitleLabelForTest { get { return _lblTitle; } }
        internal Label QtyLabelForTest { get { return _lblQtyVal; } }

        public TouchLineEditDialog(string itemName, decimal currentQty, bool canViewPrice, bool canReprintLabel = false)
        {
            _itemName = itemName ?? "";
            _currentQty = currentQty;
            _canViewPrice = canViewPrice;
            _canReprintLabel = canReprintLabel;

            Text = "ĐIỀU CHỈNH MẶT HÀNG";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.OrderBackground;

            float s = DeviceDpi / 96f;
            Size = new Size(Math.Min(1366, (int)(980 * s)), Math.Min(720, (int)(560 * s)));

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _subFont = TouchPalette.CreateHeadingFont(1f, FontStyle.Bold);
            _qtyValFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);

            BuildControls();
            _built = true;
            PerformLayout();
        }

        // Đặt Size trong constructor gọi OnLayout khi nút chưa được tạo; chỉ xếp bố cục sau khi dựng xong.
        private readonly bool _built;

        public static TouchLineEditChoice Ask(IWin32Window owner, ServiceOrderLine line, bool canViewPrice, bool suppressPopup = false, bool canReprintLabel = false)
        {
            LastCanReprintLabelForTest = canReprintLabel;
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(line);
            if (suppressPopup || line == null)
                return null;
            using (var dlg = new TouchLineEditDialog(line.ItemName, line.Quantity, canViewPrice, canReprintLabel))
            {
                dlg.WindowState = FormWindowState.Maximized;
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Choice : null;
            }
        }

        public static TouchLineEditDialog CreateForPreview()
        {
            var dlg = new TouchLineEditDialog("Bê nướng", 500m, true);
            dlg.SuppressPopup = true;
            dlg.WindowState = FormWindowState.Normal;
            dlg.Size = new Size(1366, 768);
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
            _header.BackColor = TouchPalette.DialogBannerBack;
            _lblTitle.Text = "ĐIỀU CHỈNH MẶT HÀNG: " + _itemName.ToUpper();
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogBannerBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);
            Controls.Add(_header);

            _qtyBox.BackColor = TouchPalette.OrderBackground;
            _qtyBox.Paint += PaintQtyFrame;

            _lblQtyCap.Font = _subFont;
            _lblQtyCap.ForeColor = TouchPalette.TextLight;
            _lblQtyCap.BackColor = TouchPalette.OrderBackground;
            _lblQtyCap.TextAlign = ContentAlignment.MiddleCenter;

            _qtyValPill.BackColor = TouchPalette.InputSurface;
            _lblQtyVal.Text = "Số lượng ban đầu: " + NumberInput.FormatForDisplay(_currentQty, 2, true);
            _lblQtyVal.Font = _qtyValFont;
            _lblQtyVal.ForeColor = TouchPalette.TextDark;
            _lblQtyVal.BackColor = TouchPalette.InputSurface;
            _lblQtyVal.TextAlign = ContentAlignment.MiddleCenter;
            _lblQtyVal.AutoEllipsis = true;
            _qtyValPill.Controls.Add(_lblQtyVal);

            _qtyBox.Controls.Add(_lblQtyCap);
            _qtyBox.Controls.Add(_qtyValPill);

            for (int i = 0; i < 4; i++)
            {
                int delta = i + 1;
                var pb = new TouchButton { Text = "+" + delta };
                StyleButton(pb, TouchPalette.LineEditPlusBack);
                pb.Click += delegate { Pick(TouchLineEditAction.Increase, delta); };
                _plusBtns[i] = pb;
                _qtyBox.Controls.Add(pb);

                var mb = new TouchButton { Text = "-" + delta };
                StyleButton(mb, TouchPalette.LineEditMinusBack);
                mb.Click += delegate { Pick(TouchLineEditAction.Reduce, delta); };
                _minusBtns[i] = mb;
                _qtyBox.Controls.Add(mb);
            }

            StyleButton(_btnPlusOther, TouchPalette.LineEditPlusBack);
            _btnPlusOther.Click += delegate { PickOtherDelta(true); };
            StyleButton(_btnMinusOther, TouchPalette.LineEditMinusBack);
            _btnMinusOther.Click += delegate { PickOtherDelta(false); };
            _qtyBox.Controls.Add(_btnPlusOther);
            _qtyBox.Controls.Add(_btnMinusOther);
            Controls.Add(_qtyBox);

            StyleButton(_btnPrice, TouchPalette.LineEditPriceBack);
            _btnPrice.Enabled = _canViewPrice;
            _btnPrice.Click += delegate { Pick(TouchLineEditAction.ChangePrice, 0m); };

            StyleButton(_btnTransfer, TouchPalette.LineEditTransferBack);
            _btnTransfer.Click += delegate { Pick(TouchLineEditAction.TransferItem, 0m); };

            StyleButton(_btnSetQty, TouchPalette.LineEditPlusBack);
            _btnSetQty.Click += delegate { Pick(TouchLineEditAction.SetQuantity, 0m); };

            StyleButton(_btnNote, TouchPalette.LineEditNoteBack);
            _btnNote.Click += delegate { Pick(TouchLineEditAction.ChangeNote, 0m); };

            StyleButton(_btnDiscount, TouchPalette.LineEditDiscountBack);
            _btnDiscount.Enabled = _canViewPrice;
            _btnDiscount.Click += delegate { Pick(TouchLineEditAction.ChangeDiscount, 0m); };

            StyleButton(_btnReprintLabel, TouchPalette.OrderKitchenBack);
            _btnReprintLabel.Visible = _canReprintLabel;
            _btnReprintLabel.Click += delegate { Pick(TouchLineEditAction.ReprintCupLabel, 0m); };

            StyleButton(_btnCancel, TouchPalette.LineEditCancelBack);
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _btnPrice, _btnTransfer, _btnSetQty, _btnNote, _btnDiscount, _btnReprintLabel, _btnCancel
            });
        }

        private void PaintQtyFrame(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(TouchPalette.GroupFrameBorder, 1.5f))
                e.Graphics.DrawRectangle(pen, 1, 1, _qtyBox.ClientSize.Width - 3, _qtyBox.ClientSize.Height - 3);
        }

        private void StyleButton(TouchButton btn, Color fill)
        {
            btn.Font = _btnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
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

            int pad = Math.Max(6, (int)(8 * s));
            int gap = Math.Max(6, (int)(8 * s));
            int headerH = Math.Max(40, Math.Min((int)(56 * s), h * 9 / 100));
            _header.SetBounds(pad, pad, w - pad * 2, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(40, _header.Width - pad * 2), headerH);

            int contentY = _header.Bottom + pad;
            int contentH = Math.Max(200, h - contentY - pad);
            int contentW = w - pad * 2;
            int leftW = (contentW - gap) * 59 / 100;
            int rightX = pad + leftW + gap;
            int rightW = Math.Max(160, contentW - leftW - gap);

            // Bên trái: khung "THAY ĐỔI SỐ LƯỢNG", ô "Số lượng ban đầu: n", 2 cột dọc (+1..+4, + Số khác) và (-1..-4, -Số khác)
            _qtyBox.SetBounds(pad, contentY, leftW, contentH);
            int inPad = Math.Max(10, (int)(12 * s));
            int capH = Math.Max(26, (int)(30 * s));
            int pillH = Math.Max(34, (int)(38 * s));
            _lblQtyCap.SetBounds(inPad, (int)(6 * s), Math.Max(60, leftW - inPad * 2), capH);
            _qtyValPill.SetBounds(inPad, _lblQtyCap.Bottom + (int)(4 * s), Math.Max(60, leftW - inPad * 2), pillH);
            _lblQtyVal.SetBounds((int)(6 * s), 0, Math.Max(40, _qtyValPill.Width - (int)(12 * s)), pillH);

            int colsTop = _qtyValPill.Bottom + Math.Max(10, (int)(14 * s));
            int colsH = Math.Max(140, contentH - colsTop - inPad);
            int colGap = Math.Max(12, (int)(20 * s));
            int sideInset = Math.Max(inPad, (leftW - Math.Min(leftW - inPad * 2, (int)(460 * s))) / 2);
            int colW = Math.Max(90, (leftW - sideInset * 2 - colGap) / 2);
            int plusX = sideInset;
            int minusX = plusX + colW + colGap;

            int rowGap = Math.Max(8, (int)(12 * s));
            float rowH = (colsH - rowGap * 4) / 5f;
            for (int r = 0; r < 5; r++)
            {
                int y1 = colsTop + (int)Math.Round(r * (rowH + rowGap));
                int y2 = r == 4 ? colsTop + colsH : colsTop + (int)Math.Round(r * (rowH + rowGap) + rowH);
                int bh = Math.Max(34, y2 - y1);
                TouchButton leftBtn = r < 4 ? _plusBtns[r] : _btnPlusOther;
                TouchButton rightBtn = r < 4 ? _minusBtns[r] : _btnMinusOther;
                leftBtn.SetBounds(plusX, y1, colW, bh);
                rightBtn.SetBounds(minusX, y1, colW, bh);
            }

            // Bên phải: 6 nút xếp dọc đúng màu goc-sua-dong.jpg; bản trà sữa trên dòng ly thêm nút "IN LẠI TEM".
            TouchButton[] rightBtns = _canReprintLabel
                ? new[] { _btnPrice, _btnTransfer, _btnSetQty, _btnNote, _btnDiscount, _btnReprintLabel, _btnCancel }
                : new[] { _btnPrice, _btnTransfer, _btnSetQty, _btnNote, _btnDiscount, _btnCancel };
            float rBtnH = (contentH - gap * (rightBtns.Length - 1)) / (float)rightBtns.Length;
            for (int i = 0; i < rightBtns.Length; i++)
            {
                int y1 = contentY + (int)Math.Round(i * (rBtnH + gap));
                int y2 = i == rightBtns.Length - 1
                    ? contentY + contentH
                    : contentY + (int)Math.Round(i * (rBtnH + gap) + rBtnH);
                rightBtns[i].SetBounds(rightX, y1, rightW, Math.Max(36, y2 - y1));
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
