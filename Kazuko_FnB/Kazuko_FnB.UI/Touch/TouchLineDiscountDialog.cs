using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp đặt giảm giá 1 dòng món bản cảm ứng (cùng dữ liệu và luật quy đổi % ↔ tiền như ServiceLineDiscountDialog):
    /// trái gồm Đơn giá gốc, Giảm giá (%), Tiền giảm, Giá sau giảm; phải là bàn phím số tự vẽ trong app.
    /// </summary>
    internal sealed class TouchLineDiscountDialog : BaseForm
    {
        internal static Func<ServiceOrderLine, decimal?> PromptOverrideForTest { get; set; }

        private readonly decimal _unitPrice;
        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblSubtitle = new Label();

        private readonly Label _lblPriceCap = new Label { Text = "Đơn giá gốc:" };
        private readonly Label _lblPriceVal = new Label();
        private readonly Label _lblRateCap = new Label { Text = "Giảm giá (%):" };
        private readonly TouchButton _btnRate = new TouchButton();
        private readonly Label _lblAmtCap = new Label { Text = "Tiền giảm:" };
        private readonly TouchButton _btnAmt = new TouchButton();
        private readonly Label _lblAfterCap = new Label { Text = "Giá sau giảm:" };
        private readonly Label _lblAfterVal = new Label();
        private readonly Label _lblError = new Label();

        private readonly List<TouchButton> _numKeys = new List<TouchButton>();
        private readonly Dictionary<string, TouchButton> _keyMap = new Dictionary<string, TouchButton>(StringComparer.Ordinal);
        private readonly TouchButton _btnOk = new TouchButton { Text = "Đồng ý" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "Hủy bỏ" };

        private readonly Font _titleFont;
        private readonly Font _subFont;
        private readonly Font _valFont;
        private readonly Font _keyFont;

        private bool _editingRate = true;
        private string _rawInput = "0";
        private bool _replaceOnNext = true;
        private decimal _discountRate;
        private decimal _discountAmount;

        public decimal DiscountRate { get { return _discountRate; } }
        public decimal DiscountAmount { get { return _discountAmount; } }

        internal TouchButton RateFieldForTest { get { return _btnRate; } }
        internal TouchButton AmountFieldForTest { get { return _btnAmt; } }
        internal TouchButton OkButtonForTest { get { return _btnOk; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal TouchButton KeyForTest(string k) { TouchButton b; return _keyMap.TryGetValue(k, out b) ? b : null; }

        public TouchLineDiscountDialog(string itemName, decimal unitPrice, decimal currentRate)
        {
            _unitPrice = Math.Max(0m, unitPrice);
            _discountRate = Math.Max(0m, Math.Min(100m, currentRate));
            _discountAmount = ServiceOrderItemRules.CalcLineDiscountAmount(_unitPrice, _discountRate);

            Text = "ĐẶT GIẢM GIÁ";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.DialogBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(740 * s), (int)(480 * s));

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _subFont = TouchPalette.CreateBodyFont(0.5f, FontStyle.Regular);
            _valFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _keyFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);

            BuildControls(itemName ?? "");
            SelectField(true);
            RefreshFields();
            _built = true;
            PerformLayout();
        }

        // Đặt Size trong constructor gọi OnLayout khi nút chưa được tạo; chỉ xếp bố cục sau khi dựng xong.
        private readonly bool _built;

        public static decimal? Ask(IWin32Window owner, ServiceOrderLine line, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(line);
            if (suppressPopup || line == null)
                return null;
            using (var dlg = new TouchLineDiscountDialog(line.ItemName, line.UnitPrice, line.DiscountRate))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? (decimal?)dlg.DiscountRate : null;
            }
        }

        private void BuildControls(string itemName)
        {
            _header.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.Text = "ĐẶT GIẢM GIÁ";
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;

            _lblSubtitle.Text = itemName;
            _lblSubtitle.Font = _subFont;
            _lblSubtitle.ForeColor = TouchPalette.TextLight;
            _lblSubtitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblSubtitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblSubtitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);
            _header.Controls.Add(_lblSubtitle);

            foreach (Label l in new[] { _lblPriceCap, _lblRateCap, _lblAmtCap, _lblAfterCap })
            {
                l.Font = _subFont;
                l.ForeColor = TouchPalette.TextDark;
                l.BackColor = TouchPalette.DialogBackground;
                l.TextAlign = ContentAlignment.MiddleLeft;
            }
            SetupReadOnlyLabel(_lblPriceVal);
            SetupReadOnlyLabel(_lblAfterVal);

            SetupEditField(_btnRate);
            _btnRate.Click += delegate { SelectField(true); };
            SetupEditField(_btnAmt);
            _btnAmt.Click += delegate { SelectField(false); };

            _lblError.Font = _subFont;
            _lblError.ForeColor = TouchPalette.TotalHighlightFore;
            _lblError.BackColor = TouchPalette.DialogBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;

            string[] keys = { "7", "8", "9", "4", "5", "6", "1", "2", "3", "0", ".", "⌫", "000", "Xóa" };
            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i];
                var btn = new TouchButton
                {
                    Text = k,
                    Font = _keyFont,
                    FillColor = (k == "⌫" || k == "Xóa")
                        ? TouchPalette.WarningButtonBack
                        : (k == "." || k == "000" ? TouchPalette.KeyAccentBack : TouchPalette.KeyButtonBack),
                    ForeColor = (k == "⌫" || k == "Xóa") ? TouchPalette.TextLight : TouchPalette.TextDark
                };
                string captured = k;
                btn.Click += delegate { HandleKey(captured); };
                _numKeys.Add(btn);
                _keyMap[k] = btn;
                Controls.Add(btn);
            }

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
                _header,
                _lblPriceCap, _lblPriceVal,
                _lblRateCap, _btnRate,
                _lblAmtCap, _btnAmt,
                _lblAfterCap, _lblAfterVal,
                _lblError, _btnOk, _btnCancel
            });
        }

        private void SetupReadOnlyLabel(Label lbl)
        {
            lbl.Font = _valFont;
            lbl.ForeColor = TouchPalette.TextDark;
            lbl.BackColor = TouchPalette.ReadOnlySurface;
            lbl.TextAlign = ContentAlignment.MiddleRight;
            lbl.Padding = new Padding(0, 0, 10, 0);
        }

        private void SetupEditField(TouchButton btn)
        {
            btn.Font = _valFont;
            btn.FillColor = TouchPalette.InputSurface;
            btn.ForeColor = TouchPalette.TextDark;
            btn.BorderColor = TouchPalette.PrimaryButtonBack;
            btn.SelectedBorderColor = TouchPalette.WarningButtonBack;
        }

        private void SelectField(bool editRate)
        {
            _editingRate = editRate;
            _btnRate.IsSelected = editRate;
            _btnRate.FillColor = editRate ? TouchPalette.ActiveInputBack : TouchPalette.InputSurface;
            _btnAmt.IsSelected = !editRate;
            _btnAmt.FillColor = !editRate ? TouchPalette.ActiveInputBack : TouchPalette.InputSurface;
            decimal current = editRate ? _discountRate : _discountAmount;
            _rawInput = current == 0m ? "0" : NumberInput.FormatForDisplay(current, 2, false).Replace(',', '.');
            _replaceOnNext = true;
            _lblError.Text = "";
            _btnRate.Invalidate();
            _btnAmt.Invalidate();
        }

        private void HandleKey(string key)
        {
            _lblError.Text = "";
            if (key == "Xóa")
            {
                _rawInput = "0";
                _replaceOnNext = true;
                ApplyRawInput();
                return;
            }
            if (key == "⌫")
            {
                _replaceOnNext = false;
                _rawInput = _rawInput.Length <= 1 ? "0" : _rawInput.Substring(0, _rawInput.Length - 1);
                ApplyRawInput();
                return;
            }
            if (key == ".")
            {
                if (_replaceOnNext)
                {
                    _rawInput = "0.";
                    _replaceOnNext = false;
                }
                else if (_rawInput.IndexOf('.') < 0)
                {
                    _rawInput += ".";
                }
                ApplyRawInput();
                return;
            }

            if (_replaceOnNext)
            {
                _rawInput = key == "000" ? "0" : key;
                _replaceOnNext = false;
            }
            else if (_rawInput == "0")
            {
                _rawInput = key == "000" ? "0" : key;
            }
            else if (_rawInput.Length + key.Length <= 12)
            {
                _rawInput += key;
            }
            ApplyRawInput();
        }

        private void ApplyRawInput()
        {
            decimal parsed;
            if (!NumberInput.TryParseForBox(_rawInput, 2, false, out parsed))
                parsed = 0m;

            if (_editingRate)
            {
                if (parsed > 100m)
                {
                    _lblError.Text = "Tỉ lệ giảm giá chỉ từ 0 đến 100%.";
                    parsed = 100m;
                    _rawInput = "100";
                }
                _discountRate = Math.Max(0m, Math.Min(100m, parsed));
                _discountAmount = ServiceOrderItemRules.CalcLineDiscountAmount(_unitPrice, _discountRate);
            }
            else
            {
                if (parsed > _unitPrice)
                {
                    _lblError.Text = "Tiền giảm không vượt quá đơn giá.";
                    parsed = _unitPrice;
                    _rawInput = NumberInput.FormatForDisplay(_unitPrice, 2, false).Replace(',', '.');
                }
                _discountAmount = Math.Max(0m, Math.Min(_unitPrice, parsed));
                _discountRate = ServiceOrderItemRules.CalcLineDiscountRate(_unitPrice, _discountAmount);
            }
            RefreshFields();
        }

        private void RefreshFields()
        {
            _lblPriceVal.Text = NumberInput.FormatForDisplay(_unitPrice, 0, true);
            _btnRate.Text = _editingRate && _rawInput.EndsWith(".", StringComparison.Ordinal)
                ? _rawInput + " %"
                : NumberInput.FormatForDisplay(_discountRate, 2, true) + " %";
            _btnAmt.Text = NumberInput.FormatForDisplay(_discountAmount, 0, true);
            _lblAfterVal.Text = NumberInput.FormatForDisplay(Math.Max(0m, _unitPrice - _discountAmount), 0, true);
        }

        private void TryConfirm()
        {
            if (_discountRate < 0m || _discountRate > 100m)
            {
                _lblError.Text = "Giá trị giảm giá không hợp lệ.";
                return;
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

            int pad = (int)(12 * s);
            int gap = (int)(8 * s);
            int headerH = (int)(58 * s);
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, (int)(6 * s), w - pad * 2, (int)(26 * s));
            _lblSubtitle.SetBounds(pad, (int)(32 * s), w - pad * 2, (int)(22 * s));

            int bottomH = (int)(52 * s);
            int y = headerH + pad;
            int contentH = Math.Max(180, h - y - bottomH - pad * 2);
            int cw = w - pad * 2;
            int leftW = (cw - gap * 2) * 52 / 100;
            int rightX = pad + leftW + gap * 2;
            int rightW = Math.Max(140, cw - leftW - gap * 2);

            int rowH = (int)(48 * s);
            int capW = (int)(126 * s);
            int valW = Math.Max(80, leftW - capW - gap);

            PlaceFieldRow(pad, y, capW, valW, rowH, gap, _lblPriceCap, _lblPriceVal);
            PlaceFieldRow(pad, y + (rowH + gap), capW, valW, rowH, gap, _lblRateCap, _btnRate);
            PlaceFieldRow(pad, y + (rowH + gap) * 2, capW, valW, rowH, gap, _lblAmtCap, _btnAmt);
            PlaceFieldRow(pad, y + (rowH + gap) * 3, capW, valW, rowH, gap, _lblAfterCap, _lblAfterVal);
            _lblError.SetBounds(pad, y + (rowH + gap) * 4, leftW, Math.Max(22, contentH - (rowH + gap) * 4));

            // Bàn phím số bên phải: 4 hàng 3 cột + 1 hàng 2 nút (000, Xóa)
            float krh = (contentH - gap * 4) / 5f;
            float kcw = (rightW - gap * 2) / 3f;
            for (int r = 0; r < 4; r++)
            {
                int ry1 = y + (int)Math.Round(r * (krh + gap));
                int ry2 = y + (int)Math.Round(r * (krh + gap) + krh);
                for (int c = 0; c < 3; c++)
                {
                    int rx1 = rightX + (int)Math.Round(c * (kcw + gap));
                    int rx2 = c == 2 ? rightX + rightW : rightX + (int)Math.Round(c * (kcw + gap) + kcw);
                    _numKeys[r * 3 + c].SetBounds(rx1, ry1, Math.Max(20, rx2 - rx1), Math.Max(24, ry2 - ry1));
                }
            }
            int r5Y = y + (int)Math.Round(4 * (krh + gap));
            int r5H = Math.Max(28, y + contentH - r5Y);
            int halfR = (rightW - gap) / 2;
            _numKeys[12].SetBounds(rightX, r5Y, halfR, r5H);
            _numKeys[13].SetBounds(rightX + halfR + gap, r5Y, rightW - halfR - gap, r5H);

            int by = h - pad - bottomH;
            int bw = (cw - gap) / 2;
            _btnOk.SetBounds(pad, by, bw, bottomH);
            _btnCancel.SetBounds(pad + bw + gap, by, cw - bw - gap, bottomH);
        }

        private static void PlaceFieldRow(int x, int y, int capW, int valW, int h, int gap, Label cap, Control val)
        {
            cap.SetBounds(x, y, capW, h);
            val.SetBounds(x + capW + gap, y, valW, h);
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
                _subFont.Dispose();
                _valFont.Dispose();
                _keyFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
