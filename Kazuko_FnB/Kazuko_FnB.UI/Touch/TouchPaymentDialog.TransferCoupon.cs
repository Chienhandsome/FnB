using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần Chuyển khoản và Coupon của <see cref="TouchPaymentDialog"/> (chuyen-khoan-coupon.md):
    /// - Chuyển khoản (CoThanhToanChuyenKhoan): nhập bằng bàn phím số / mệnh giá như ô Thẻ, dùng chung nút Tài khoản.
    /// - Coupon (CoThanhToanVoucher): bật LuaChonVoucherTuDanhSach thì mở hộp nhập mã (ValidateVoucherCode);
    ///   tắt thì nhập thẳng số tiền bằng bàn phím số; có nút "Bỏ coupon" đưa về 0 và bỏ ID.
    /// - Tập trung hàm tính tổng không tiền mặt và gợi ý Khách đưa dùng chung cho mọi ô (coupon + thẻ trả trước + điểm, thẻ, chuyển khoản).
    /// </summary>
    internal sealed partial class TouchPaymentDialog
    {
        private readonly bool _showTransferRow;
        private readonly bool _showCouponRow;
        private readonly bool _couponByCode;
        private readonly bool _showBankButtonConfig;

        private readonly Label _lblTransferCaption = new Label { Text = "CHUYỂN KHOẢN" };
        private readonly TouchButton _btnTransferVal = new TouchButton { Text = "0", RightAlignText = true };
        private readonly Label _lblCouponCaption = new Label { Text = "COUPON" };
        private readonly TouchButton _btnCouponVal = new TouchButton { Text = "0", RightAlignText = true };
        private readonly TouchButton _btnClearCoupon = new TouchButton { Text = "Bỏ coupon", MultiLine = true, Visible = false };

        private decimal _transferAmount;
        private string _rawTransfer = "0";
        private decimal _couponAmount;
        private string _rawCoupon = "0";
        private string _voucherId;
        private string _voucherCode = "";

        internal bool TransferRowVisibleForTest { get { return _showTransferRow; } }
        internal Label TransferCaptionLabelForTest { get { return _lblTransferCaption; } }
        internal TouchButton TransferFieldForTest { get { return _btnTransferVal; } }
        internal decimal TransferAmountForTest { get { return _transferAmount; } }

        internal bool CouponRowVisibleForTest { get { return _showCouponRow; } }
        internal Label CouponCaptionLabelForTest { get { return _lblCouponCaption; } }
        internal TouchButton CouponFieldForTest { get { return _btnCouponVal; } }
        internal TouchButton CouponClearButtonForTest { get { return _btnClearCoupon; } }
        internal decimal CouponAmountForTest { get { return _couponAmount; } }
        internal string VoucherIdForTest { get { return _voucherId; } }

        private void BuildTransferCouponControls()
        {
            _lblTransferCaption.Font = _capFont;
            _lblTransferCaption.ForeColor = TouchPalette.TextLight;
            _lblTransferCaption.BackColor = TouchPalette.PayPanelBack;
            _lblTransferCaption.TextAlign = ContentAlignment.MiddleLeft;
            _lblTransferCaption.Cursor = Cursors.Hand;
            _lblTransferCaption.Visible = _showTransferRow;
            _lblTransferCaption.Click += delegate { OnTransferFieldTapped(); };

            SetupEditableField(_btnTransferVal);
            _btnTransferVal.Visible = _showTransferRow;
            _btnTransferVal.Click += delegate { OnTransferFieldTapped(); };

            _lblCouponCaption.Font = _capFont;
            _lblCouponCaption.ForeColor = TouchPalette.TextLight;
            _lblCouponCaption.BackColor = TouchPalette.PayPanelBack;
            _lblCouponCaption.TextAlign = ContentAlignment.MiddleLeft;
            _lblCouponCaption.Cursor = Cursors.Hand;
            _lblCouponCaption.Visible = _showCouponRow;
            _lblCouponCaption.Click += delegate { OnCouponFieldTapped(); };

            _btnCouponVal.Font = _valFont;
            _btnCouponVal.SelectedBorderColor = TouchPalette.SelectedAreaBorder;
            _btnCouponVal.Visible = _showCouponRow;
            if (_couponByCode)
            {
                _btnCouponVal.FillColor = TouchPalette.PayPrepaidBoxBack;
                _btnCouponVal.ForeColor = TouchPalette.TextLight;
            }
            else
            {
                SetupEditableField(_btnCouponVal);
            }
            _btnCouponVal.Click += delegate { OnCouponFieldTapped(); };

            _btnClearCoupon.Font = _statusFont;
            _btnClearCoupon.FillColor = TouchPalette.PayPrepaidClearBack;
            _btnClearCoupon.ForeColor = TouchPalette.TextLight;
            _btnClearCoupon.Visible = false;
            _btnClearCoupon.Click += delegate { ClearCoupon(); };

            _centerPanel.Controls.Add(_lblTransferCaption);
            _centerPanel.Controls.Add(_btnTransferVal);
            _centerPanel.Controls.Add(_lblCouponCaption);
            _centerPanel.Controls.Add(_btnCouponVal);
            _centerPanel.Controls.Add(_btnClearCoupon);
        }

        private void ResetTransferCouponState()
        {
            _transferAmount = 0m;
            _rawTransfer = "0";
            _couponAmount = 0m;
            _rawCoupon = "0";
            _voucherId = null;
            _voucherCode = "";
            SyncCouponClearButtonVisibility();
        }

        private void StyleTransferCouponSelection(TouchPaymentInputField field)
        {
            bool transferSel = field == TouchPaymentInputField.Transfer;
            _btnTransferVal.IsSelected = transferSel;
            _btnTransferVal.FillColor = transferSel ? TouchPalette.ActiveInputBack : TouchPalette.InputSurface;
            _btnTransferVal.Invalidate();

            if (_couponByCode)
            {
                _btnCouponVal.IsSelected = false;
                _btnCouponVal.FillColor = TouchPalette.PayPrepaidBoxBack;
                _btnCouponVal.ForeColor = TouchPalette.TextLight;
            }
            else
            {
                bool couponSel = field == TouchPaymentInputField.Coupon;
                _btnCouponVal.IsSelected = couponSel;
                _btnCouponVal.FillColor = couponSel ? TouchPalette.ActiveInputBack : TouchPalette.InputSurface;
                _btnCouponVal.ForeColor = TouchPalette.TextDark;
            }
            _btnCouponVal.Invalidate();
        }

        private void RefreshTransferCouponDisplays()
        {
            _btnTransferVal.Text = NumberInput.FormatForDisplay(_transferAmount, 0, true);
            _btnCouponVal.Text = NumberInput.FormatForDisplay(_couponAmount, 0, true);
        }

        private void SyncCouponClearButtonVisibility()
        {
            _btnClearCoupon.Visible = _showCouponRow && (_couponAmount > 0m || !string.IsNullOrEmpty(_voucherId));
        }

        private void SyncBankButtonVisibility()
        {
            bool show = _showBankButtonConfig;
            _btnBankAccount.Visible = show;
            if (show)
            {
                LookupItem acc = _ctx.BankAccounts != null
                    ? _ctx.BankAccounts.Find(a => string.Equals(a.Id, _selectedAccountId, StringComparison.Ordinal))
                    : null;
                _btnBankAccount.Text = acc != null ? acc.Name : "Chọn TK";
            }
        }

        private void PickBankAccount()
        {
            if (_ctx.BankAccounts == null || _ctx.BankAccounts.Count == 0)
            {
                if (!SuppressPopup)
                {
                    using (var emptyPicker = new TouchBankAccountPickerDialog(_ctx.BankAccounts, _selectedAccountId))
                        emptyPicker.ShowDialog(this);
                }
                return;
            }
            if (SuppressPopup)
            {
                _selectedAccountId = _ctx.BankAccounts[0].Id;
                SyncBankButtonVisibility();
                UpdateChangeAndStatus();
                return;
            }
            using (var picker = new TouchBankAccountPickerDialog(_ctx.BankAccounts, _selectedAccountId))
            {
                if (picker.ShowDialog(this) == DialogResult.OK)
                {
                    _selectedAccountId = picker.SelectedAccountId ?? "";
                    SyncBankButtonVisibility();
                    UpdateChangeAndStatus();
                }
            }
        }

        private void OnTransferFieldTapped()
        {
            if (!_showTransferRow || _submitting || _completed)
                return;
            SelectInputField(TouchPaymentInputField.Transfer);
        }

        private void OnCouponFieldTapped()
        {
            if (!_showCouponRow || _submitting || _completed)
                return;
            if (_couponByCode)
            {
                PickCouponByCode();
                return;
            }
            SelectInputField(TouchPaymentInputField.Coupon);
        }

        private void PickCouponByCode()
        {
            if (!_showCouponRow || _submitting || _completed)
                return;
            VoucherInfo voucher = TouchCouponCodeDialog.Ask(
                this,
                code => _service.ValidateVoucherCode(code, _billIds),
                SuppressPopup);
            if (voucher == null)
                return;
            if (!voucher.IsValid)
            {
                Warn(voucher.Error);
                return;
            }

            _voucherId = voucher.Id;
            _voucherCode = voucher.Code ?? "";
            _couponAmount = voucher.Value < 0m ? 0m : voucher.Value;
            _rawCoupon = FormatRaw(_couponAmount);
            RecalcDefaultCash();
            SyncCouponClearButtonVisibility();
            RefreshEditableDisplays();
            UpdateChangeAndStatus();
            SelectInputField(TouchPaymentInputField.Cash);
        }

        private void ClearCoupon()
        {
            if (_submitting || _completed)
                return;
            _voucherId = null;
            _voucherCode = "";
            _couponAmount = 0m;
            _rawCoupon = "0";
            RecalcDefaultCash();
            SyncCouponClearButtonVisibility();
            if (_activeField == TouchPaymentInputField.Coupon)
                SelectInputField(TouchPaymentInputField.Cash);
            RefreshEditableDisplays();
            UpdateChangeAndStatus();
        }

        private void SetTransferAmount(decimal transferValue)
        {
            _transferAmount = transferValue < 0m ? 0m : transferValue;
            _rawTransfer = FormatRaw(_transferAmount);
            RecalcDefaultCash();
            SyncBankButtonVisibility();
            RefreshEditableDisplays();
            UpdateChangeAndStatus();
        }

        private void SetCouponManualAmount(decimal couponValue)
        {
            _voucherId = null;
            _voucherCode = "";
            _couponAmount = couponValue < 0m ? 0m : couponValue;
            _rawCoupon = FormatRaw(_couponAmount);
            RecalcDefaultCash();
            SyncCouponClearButtonVisibility();
            RefreshEditableDisplays();
            UpdateChangeAndStatus();
        }

        private bool TryHandleTransferCouponDenomination(decimal denom)
        {
            if (_activeField == TouchPaymentInputField.Transfer)
            {
                if (!_showTransferRow)
                    return true;
                decimal next = _replaceOnNext ? denom : (_transferAmount + denom);
                if (next > 9999999999m)
                    next = 9999999999m;
                _replaceOnNext = false;
                SetTransferAmount(next);
                return true;
            }
            if (_activeField == TouchPaymentInputField.Coupon)
            {
                if (!_showCouponRow || _couponByCode)
                    return true;
                decimal next = _replaceOnNext ? denom : (_couponAmount + denom);
                if (next > 9999999999m)
                    next = 9999999999m;
                _replaceOnNext = false;
                SetCouponManualAmount(next);
                return true;
            }
            return false;
        }

        private bool TryHandleTransferCouponDigit(string key)
        {
            if (_activeField == TouchPaymentInputField.Transfer)
            {
                if (!_showTransferRow)
                    return true;
                string raw = AppendDigitKey(_rawTransfer, key);
                SetTransferAmount(ParseNonNegativeInt(raw));
                return true;
            }
            if (_activeField == TouchPaymentInputField.Coupon)
            {
                if (!_showCouponRow || _couponByCode)
                    return true;
                string raw = AppendDigitKey(_rawCoupon, key);
                SetCouponManualAmount(ParseNonNegativeInt(raw));
                return true;
            }
            return false;
        }

        private bool TryHandleTransferCouponBackspace()
        {
            if (_activeField == TouchPaymentInputField.Transfer)
            {
                if (!_showTransferRow)
                    return true;
                _replaceOnNext = false;
                string raw = TrimLastDigit(_rawTransfer);
                SetTransferAmount(ParseNonNegativeInt(raw));
                return true;
            }
            if (_activeField == TouchPaymentInputField.Coupon)
            {
                if (!_showCouponRow || _couponByCode)
                    return true;
                _replaceOnNext = false;
                string raw = TrimLastDigit(_rawCoupon);
                SetCouponManualAmount(ParseNonNegativeInt(raw));
                return true;
            }
            return false;
        }

        private string AppendDigitKey(string currentRaw, string key)
        {
            string raw = currentRaw ?? "0";
            if (_replaceOnNext || raw == "0")
            {
                raw = key == "000" ? "0" : key;
                _replaceOnNext = false;
            }
            else if (raw.Length + key.Length <= 10)
            {
                raw += key;
            }
            return raw;
        }

        private static string TrimLastDigit(string raw)
        {
            return string.IsNullOrEmpty(raw) || raw.Length <= 1
                ? "0"
                : raw.Substring(0, raw.Length - 1);
        }

        private static decimal ParseNonNegativeInt(string raw)
        {
            decimal parsed;
            if (!NumberInput.TryParseForBox(raw, 0, true, out parsed) || parsed < 0m)
                return 0m;
            return parsed;
        }

        private decimal CurrentCardForCalc()
        {
            return SystemConfig.CoThanhToanThe ? _cardAmount : 0m;
        }

        private decimal CurrentTransferForCalc()
        {
            return _showTransferRow ? _transferAmount : 0m;
        }

        private decimal CurrentCouponForCalc()
        {
            return _showCouponRow ? _couponAmount : 0m;
        }

        private string CurrentAccountIdForCalc()
        {
            return _showBankButtonConfig ? _selectedAccountId : null;
        }

        private void RecalcDefaultCash()
        {
            _cashTendered = PaymentAllocationRules.CalcDefaultCash(
                CurrentNetDue(),
                CurrentNonCashForCalc(),
                CurrentCardForCalc(),
                CurrentTransferForCalc(),
                false);
            _rawCash = FormatRaw(_cashTendered);
        }
    }
}
