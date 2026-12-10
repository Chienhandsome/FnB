using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Kết quả nhập món mở (loại 3) trên POS cảm ứng.</summary>
    internal sealed class TouchOpenItemResult
    {
        public string ItemName { get; set; }
        public decimal UnitPrice { get; set; }
        public string UnitId { get; set; }
    }

    /// <summary>
    /// Hộp nhập món mở cho POS cảm ứng (N2): nhập tên hàng (có bàn phím chữ tự vẽ) và đơn giá (qua bàn phím số G5).
    /// Hỗ trợ hook PromptOverrideForTest để selftest kiểm tra không chặn.
    /// </summary>
    internal sealed class TouchOpenItemDialog : BaseForm
    {
        internal static Func<ServiceMenuItem, TouchOpenItemResult> PromptOverrideForTest { get; set; }

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblName = new Label();
        private readonly TextBox _txtName = new TextBox();
        private readonly Label _lblPrice = new Label();
        private readonly TouchButton _btnPrice = new TouchButton();
        private readonly Label _lblError = new Label();
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard();
        private readonly TouchButton _btnOk = new TouchButton { Text = "Đồng ý" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "Hủy bỏ" };

        private readonly Font _titleFont;
        private readonly Font _bodyFont;
        private readonly Font _priceFont;
        private readonly string _defaultUnitId;
        private decimal _unitPrice;

        public TouchOpenItemResult Result { get; private set; }
        internal TouchQwertyKeyboard KeyboardForTest { get { return _keyboard; } }

        public TouchOpenItemDialog(ServiceMenuItem item, List<LookupItem> units)
        {
            _defaultUnitId = item != null ? item.UnitId : (units != null && units.Count > 0 ? units[0].Id : null);
            _unitPrice = item != null ? Math.Max(0m, item.SellPrice) : 0m;

            Text = "MẶT HÀNG MỞ";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            BackColor = TouchPalette.DialogBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(720 * s), (int)(520 * s));

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _bodyFont = TouchPalette.CreateBodyFont(1f, FontStyle.Regular);
            _priceFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);

            BuildControls(item != null ? (item.Name ?? "") : "");
        }

        public static TouchOpenItemResult Ask(IWin32Window owner, ServiceMenuItem item, List<LookupItem> units)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(item);
            using (var dlg = new TouchOpenItemDialog(item, units))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Result : null;
            }
        }

        private void BuildControls(string initialName)
        {
            _header.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.Text = "NHẬP THÔNG TIN MÓN MỞ";
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _header.Controls.Add(_lblTitle);

            _lblName.Text = "Tên món:";
            _lblName.Font = _bodyFont;
            _lblName.ForeColor = TouchPalette.TextDark;
            _lblName.BackColor = TouchPalette.DialogBackground;
            _lblName.TextAlign = ContentAlignment.MiddleLeft;

            _txtName.Text = initialName;
            _txtName.Font = _priceFont;
            _txtName.BackColor = TouchPalette.InputSurface;
            _txtName.ForeColor = TouchPalette.TextDark;

            _lblPrice.Text = "Đơn giá (chạm để nhập):";
            _lblPrice.Font = _bodyFont;
            _lblPrice.ForeColor = TouchPalette.TextDark;
            _lblPrice.BackColor = TouchPalette.DialogBackground;
            _lblPrice.TextAlign = ContentAlignment.MiddleLeft;

            _btnPrice.Font = _priceFont;
            _btnPrice.FillColor = TouchPalette.InputSurface;
            _btnPrice.ForeColor = TouchPalette.TextDark;
            _btnPrice.BorderColor = TouchPalette.PrimaryButtonBack;
            _btnPrice.Click += delegate { PickPrice(); };
            RefreshPriceText();

            _lblError.Font = _bodyFont;
            _lblError.ForeColor = TouchPalette.TotalHighlightFore;
            _lblError.BackColor = TouchPalette.DialogBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;

            _keyboard.AttachTarget(() => _txtName);
            _keyboard.CloseRequested += delegate { DialogResult = DialogResult.Cancel; Close(); };

            _btnOk.Font = _titleFont;
            _btnOk.FillColor = TouchPalette.SuccessButtonBack;
            _btnOk.ForeColor = TouchPalette.TextLight;
            _btnOk.Click += delegate { TryConfirm(); };

            _btnCancel.Font = _titleFont;
            _btnCancel.FillColor = TouchPalette.DangerButtonBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _header, _lblName, _txtName, _lblPrice, _btnPrice, _lblError, _keyboard, _btnOk, _btnCancel
            });
        }

        private void PickPrice()
        {
            decimal? entered = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
            {
                Title = "NHẬP ĐƠN GIÁ MÓN MỞ",
                Subtitle = _txtName.Text.Trim(),
                InitialValue = _unitPrice,
                MinValue = 0m,
                MaxValue = 999999999m,
                AllowDecimal = true,
                DecimalPlaces = 2
            });
            if (entered.HasValue)
            {
                _unitPrice = entered.Value;
                RefreshPriceText();
            }
        }

        private void RefreshPriceText()
        {
            _btnPrice.Text = NumberInput.FormatForDisplay(_unitPrice, 2, true);
        }

        private void TryConfirm()
        {
            string name = (_txtName.Text ?? "").Trim();
            if (name.Length == 0)
            {
                _lblError.Text = "Mời bạn nhập tên mặt hàng.";
                _txtName.Focus();
                return;
            }
            Result = new TouchOpenItemResult
            {
                ItemName = name,
                UnitPrice = _unitPrice,
                UnitId = _defaultUnitId
            };
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 200 || h < 200)
                return;

            int pad = (int)(14 * s);
            int gap = (int)(8 * s);
            int headerH = (int)(48 * s);
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, 0, w - pad * 2, headerH);

            int y = headerH + pad;
            int cw = w - pad * 2;
            int half = (cw - gap) * 62 / 100;
            int rightW = cw - half - gap;

            _lblName.SetBounds(pad, y, half, (int)(24 * s));
            _lblPrice.SetBounds(pad + half + gap, y, rightW, (int)(24 * s));
            y += (int)(26 * s);

            _txtName.SetBounds(pad, y, half, (int)(40 * s));
            _btnPrice.SetBounds(pad + half + gap, y, rightW, (int)(40 * s));
            y += (int)(44 * s);

            _lblError.SetBounds(pad, y, cw, (int)(22 * s));
            y += (int)(24 * s);

            int bottomH = (int)(52 * s);
            int kbH = Math.Max(140, h - y - bottomH - pad * 2);
            _keyboard.SetBounds(pad, y, cw, kbH);

            int by = h - pad - bottomH;
            int bw = (cw - gap) / 2;
            _btnOk.SetBounds(pad, by, bw, bottomH);
            _btnCancel.SetBounds(pad + bw + gap, by, cw - bw - gap, bottomH);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.DialogHeaderBackground, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _bodyFont.Dispose();
                _priceFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
