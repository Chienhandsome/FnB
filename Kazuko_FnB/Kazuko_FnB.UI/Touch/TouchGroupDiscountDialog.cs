using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp giảm giá theo nhóm bản cảm ứng (G7, giao-dien.md):
    /// bốn ô % Đồ ăn, Đồ uống, Dịch vụ, Đồ khác; bàn phím số tự vẽ; nút Thực hiện và Hủy bỏ.
    /// Hỗ trợ IScreenPreview cho id "cam-ung-giam-gia-nhom" và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchGroupDiscountDialog : BaseForm, IScreenPreview
    {
        internal static Func<GroupDiscountInput> PromptOverrideForTest { get; set; }

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();

        private readonly Label[] _fieldLabels = new Label[4];
        private readonly TouchButton[] _fieldButtons = new TouchButton[4];
        private readonly Label[] _pctLabels = new Label[4];
        private readonly decimal[] _rates = new decimal[4];
        private readonly Label _lblError = new Label();

        private readonly TouchButton _btnApply = new TouchButton { Text = "THỰC HIỆN" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };

        private readonly Font _titleFont;
        private readonly Font _labelFont;
        private readonly Font _valFont;
        private readonly Font _btnFont;

        private static readonly string[] GroupCaptions = { "ĐỒ ĂN", "ĐỒ UỐNG", "DỊCH VỤ", "ĐỒ KHÁC" };

        public GroupDiscountInput Result
        {
            get
            {
                return new GroupDiscountInput
                {
                    FoodRate = _rates[0],
                    DrinkRate = _rates[1],
                    ServiceRate = _rates[2],
                    OtherRate = _rates[3]
                };
            }
        }

        internal bool SuppressPopup { get; set; }
        internal TouchButton FieldButtonForTest(int idx) { return idx >= 0 && idx < 4 ? _fieldButtons[idx] : null; }
        internal TouchButton ApplyButtonForTest { get { return _btnApply; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal Label TitleLabelForTest { get { return _lblTitle; } }

        public TouchGroupDiscountDialog()
        {
            Text = "GIẢM GIÁ THEO NHÓM HÀNG";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.OrderBackground;

            float s = DeviceDpi / 96f;
            Size = new Size(Math.Min(1366, (int)(980 * s)), Math.Min(720, (int)(560 * s)));

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _labelFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _valFont = TouchPalette.CreateHeadingFont(4f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            BuildControls();
            RefreshFields();
            _built = true;
            PerformLayout();
        }

        // Đặt Size trong constructor gọi OnLayout khi nút chưa được tạo; chỉ xếp bố cục sau khi dựng xong.
        private readonly bool _built;

        public static GroupDiscountInput Ask(IWin32Window owner, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest();
            if (suppressPopup)
                return null;
            using (var dlg = new TouchGroupDiscountDialog())
            {
                dlg.WindowState = FormWindowState.Maximized;
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Result : null;
            }
        }

        public static TouchGroupDiscountDialog CreateForPreview()
        {
            var dlg = new TouchGroupDiscountDialog();
            dlg._rates[0] = 10m;
            dlg._rates[1] = 15m;
            dlg.RefreshFields();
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
            _header.BackColor = TouchPalette.DarkRedBannerBack;
            _lblTitle.Text = "GIẢM GIÁ THEO NHÓM HÀNG";
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DarkRedBannerBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);
            Controls.Add(_header);

            for (int i = 0; i < 4; i++)
            {
                var lbl = new Label
                {
                    Text = GroupCaptions[i],
                    Font = _labelFont,
                    ForeColor = TouchPalette.TextLight,
                    BackColor = TouchPalette.OrderBackground,
                    TextAlign = ContentAlignment.MiddleLeft
                };
                var btn = new TouchButton
                {
                    Font = _valFont,
                    FillColor = TouchPalette.InputSurface,
                    ForeColor = TouchPalette.TextDark,
                    BorderColor = TouchPalette.ButtonLightBorder,
                    CornerRadius = 6,
                    RightAlignText = true
                };
                var pct = new Label
                {
                    Text = "%",
                    Font = _labelFont,
                    ForeColor = TouchPalette.TextLight,
                    BackColor = TouchPalette.OrderBackground,
                    TextAlign = ContentAlignment.MiddleLeft
                };
                int captured = i;
                btn.Click += delegate { EditFieldRate(captured); };
                _fieldLabels[i] = lbl;
                _fieldButtons[i] = btn;
                _pctLabels[i] = pct;
                Controls.Add(lbl);
                Controls.Add(btn);
                Controls.Add(pct);
            }

            _lblError.Font = _labelFont;
            _lblError.ForeColor = TouchPalette.LoginErrorFore;
            _lblError.BackColor = TouchPalette.OrderBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;
            _lblError.AutoEllipsis = true;
            Controls.Add(_lblError);

            _btnApply.Font = _btnFont;
            _btnApply.FillColor = TouchPalette.LineEditPlusBack;
            _btnApply.ForeColor = TouchPalette.TextLight;
            _btnApply.BorderColor = TouchPalette.ButtonLightBorder;
            _btnApply.CornerRadius = 8;
            _btnApply.Click += delegate { TryConfirm(); };

            _btnCancel.Font = _btnFont;
            _btnCancel.FillColor = TouchPalette.LineEditCancelBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.BorderColor = TouchPalette.ButtonLightBorder;
            _btnCancel.CornerRadius = 8;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(_btnApply);
            Controls.Add(_btnCancel);
        }

        private void EditFieldRate(int idx)
        {
            if (idx < 0 || idx >= 4)
                return;
            _lblError.Text = "";
            decimal? entered = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
            {
                Title = "GIẢM GIÁ " + GroupCaptions[idx],
                Subtitle = "",
                InitialValue = _rates[idx],
                MinValue = 0m,
                MaxValue = 100m,
                AllowDecimal = true,
                DecimalPlaces = 2
            }, SuppressPopup);
            if (!entered.HasValue)
                return;
            _rates[idx] = Math.Max(0m, Math.Min(100m, entered.Value));
            RefreshFields();
        }

        private void RefreshFields()
        {
            for (int i = 0; i < 4; i++)
                _fieldButtons[i].Text = NumberInput.FormatForDisplay(_rates[i], 2, true);
        }

        private void TryConfirm()
        {
            for (int i = 0; i < 4; i++)
            {
                if (_rates[i] < 0m || _rates[i] > 100m)
                {
                    _lblError.Text = "Tỉ lệ giảm giá phải từ 0 đến 100%.";
                    return;
                }
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
            else if (e.KeyCode == Keys.Enter)
            {
                TryConfirm();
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

            int pad = Math.Max(8, (int)(10 * s));
            int gap = Math.Max(8, (int)(10 * s));
            int headerH = Math.Max(40, Math.Min((int)(52 * s), h * 8 / 100));
            _header.SetBounds(pad, pad, w - pad * 2, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(40, _header.Width - pad * 2), headerH);

            int y = _header.Bottom + Math.Max(14, (int)(18 * s));
            int rowH = Math.Max(38, Math.Min((int)(46 * s), h * 7 / 100));
            int rowGap = Math.Max(10, (int)(14 * s));
            int pctW = Math.Max(26, (int)(32 * s));
            int boxW = Math.Max((int)(180 * s), Math.Min((int)(240 * s), w * 20 / 100));
            int pctX = w - pad - pctW;
            int boxX = pctX - (int)(6 * s) - boxW;
            int lblW = Math.Max(120, boxX - pad - gap);

            for (int i = 0; i < 4; i++)
            {
                int ry = y + i * (rowH + rowGap);
                _fieldLabels[i].SetBounds(pad + (int)(4 * s), ry, lblW, rowH);
                _fieldButtons[i].SetBounds(boxX, ry, boxW, rowH);
                _pctLabels[i].SetBounds(pctX, ry, pctW, rowH);
            }

            int btnH = Math.Max(46, (int)(52 * s));
            int btnW = Math.Max(130, Math.Min((int)(168 * s), (w - pad * 3) / 4));
            int by = h - pad - btnH;
            int cancelX = w - pad - btnW;
            int applyX = cancelX - gap - btnW;
            _btnApply.SetBounds(applyX, by, btnW, btnH);
            _btnCancel.SetBounds(cancelX, by, btnW, btnH);

            int errY = y + 4 * (rowH + rowGap);
            _lblError.SetBounds(pad, errY, Math.Max(100, applyX - pad * 2), Math.Max(26, by - errY - gap));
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
                _labelFont.Dispose();
                _valFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
