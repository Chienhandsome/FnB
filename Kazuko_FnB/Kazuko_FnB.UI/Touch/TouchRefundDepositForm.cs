using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phiếu chi trả lại tiền đặt trước bản cảm ứng: cùng trường, giá trị mặc định và cách ghi với RefundDepositDialog
    /// (docs/specs/su-dung-dich-vu.md §3.7.2, quy-tien.md §4.2 Q7). Đóng mà chưa lưu thì cảnh báo và hỏi xác nhận.
    /// </summary>
    internal sealed class TouchRefundDepositForm : TouchFormShell
    {
        private readonly TableService _service;
        private readonly PaymentExecutionResult _payment;
        private readonly List<LookupItem> _banks;
        private readonly List<LookupItem> _reasons;
        private readonly TouchCheckBox _transfer = new TouchCheckBox { Text = "Chuyển khoản từ tài khoản ngân hàng" };
        private readonly TouchButton _pickBank;
        private readonly TextBox _number;
        private readonly TextBox _date;
        private readonly TextBox _customer;
        private readonly TextBox _amountBox;
        private readonly TextBox _bank;
        private readonly TextBox _reason;
        private readonly TextBox _note;

        private DateTime _refundDate;
        private decimal _amount;
        private string _bankId = "";
        private string _reasonId = "";
        private string _lastAutoNumber = "";
        private bool _saved;

        public TouchRefundDepositForm(TableService service, PaymentExecutionResult payment, List<LookupItem> bankAccounts)
            : base("PHIẾU CHI - TRẢ LẠI TIỀN ĐẶT TRƯỚC", false)
        {
            if (service == null) throw new ArgumentNullException("service");
            if (payment == null) throw new ArgumentNullException("payment");
            _service = service;
            _payment = payment;
            _banks = bankAccounts ?? new List<LookupItem>();
            try { _reasons = service.LoadExpenseReasons().ToList(); }
            catch { _reasons = new List<LookupItem>(); }
            _refundDate = payment.PaymentDate == DateTime.MinValue ? ServerClock.Today : payment.PaymentDate.Date;

            AddMessage("Khách đã đặt trước dư cho hóa đơn " + payment.PaidBillNames + ". Lưu để trừ đúng quỹ tiền.");
            if (!string.IsNullOrWhiteSpace(payment.RefundDepositWarning))
                AddMessage(payment.RefundDepositWarning, true);
            _number = AddField("SỐ PHIẾU CHI", readOnly: true, side: CreateSideButton("SỬA", delegate { EditText(_number, "SỐ PHIẾU CHI"); }));
            _date = AddField("NGÀY CHI", readOnly: true, side: CreateSideButton("CHỌN", PickDate));
            bool linked = !string.IsNullOrEmpty(payment.CustomerId);
            TouchButton editCustomer = CreateSideButton("SỬA", delegate { EditText(_customer, "NGƯỜI NHẬN"); });
            editCustomer.Enabled = !linked;
            _customer = AddField("NGƯỜI NHẬN", readOnly: true, side: editCustomer);
            _amountBox = AddField("SỐ TIỀN TRẢ LẠI", readOnly: true, side: CreateSideButton("SỬA", EditAmount));
            _transfer.BackColor = TouchPalette.DialogBackground;
            _transfer.ForeColor = TouchPalette.ReadableForeColor(TouchPalette.DialogBackground);
            AddControl("HÌNH THỨC", _transfer);
            _pickBank = CreateSideButton("CHỌN", PickBank);
            _bank = AddField("TÀI KHOẢN CHI", readOnly: true, side: _pickBank);
            _reason = AddField("LÝ DO CHI", readOnly: true, side: CreateSideButton("CHỌN", PickReason));
            AddMessage("Công nợ: không thay đổi.");
            _note = AddField("DIỄN GIẢI", readOnly: true, side: CreateSideButton("SỬA", delegate { EditText(_note, "DIỄN GIẢI"); }));

            RefreshNumber();
            _date.Text = _refundDate.ToString("dd/MM/yyyy");
            _customer.Text = payment.CustomerName ?? "";
            SetAmount(Math.Max(0m, payment.ExcessDeposit));
            _note.Text = ServicePaymentConstants.RefundDepositNote(payment.PaidBillNames);
            if (_reasons.Count > 0)
                SetReason(_reasons[0].Id);
            _pickBank.Enabled = false;
            _transfer.CheckedChanged += delegate
            {
                _pickBank.Enabled = _transfer.Checked;
                if (!_transfer.Checked)
                    SetBank("");
            };

            AddButton("ĐÓNG", TouchPalette.NumpadCancelBack, Close);
            AddButton("LƯU PHIẾU CHI", TouchPalette.NumpadOkBack, Save);
            FinishBuild();
        }

        private void RefreshNumber()
        {
            string current = _number.Text.Trim();
            // Số người dùng tự sửa thì giữ nguyên.
            if (current.Length > 0 && !string.Equals(current, _lastAutoNumber, StringComparison.Ordinal))
                return;
            try
            {
                string next = _service.GenerateRefundVoucherNumber(_refundDate);
                if (!string.IsNullOrEmpty(next))
                {
                    _number.Text = next;
                    _lastAutoNumber = next;
                }
            }
            catch { }
        }

        private void EditText(TextBox box, string title)
        {
            string value = TouchTextPromptDialog.Ask(this, title, "", box.Text, false);
            if (value != null)
                box.Text = value;
        }

        private void PickDate()
        {
            DateTime? picked = TouchDatePickerDialog.Ask(this, _refundDate, ServerClock.Today);
            if (!picked.HasValue)
                return;
            _refundDate = picked.Value.Date;
            _date.Text = _refundDate.ToString("dd/MM/yyyy");
            RefreshNumber();
        }

        private void EditAmount()
        {
            decimal? value = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
            {
                Title = "SỐ TIỀN TRẢ LẠI",
                InitialValue = _amount,
                MinValue = 0m,
                MaxValue = 9999999999m,
                AllowDecimal = true,
                DecimalPlaces = 2
            });
            if (value.HasValue)
                SetAmount(value.Value);
        }

        private void SetAmount(decimal value)
        {
            _amount = Math.Min(9999999999m, value);
            _amountBox.Text = _amount.ToString("#,##0.##", AppCulture.Vi);
        }

        private void PickBank()
        {
            string id;
            if (TouchLookupPickerDialog.Ask(this, "TÀI KHOẢN CHI", _banks, _bankId, true, out id))
                SetBank(id);
        }

        private void PickReason()
        {
            string id;
            if (TouchLookupPickerDialog.Ask(this, "LÝ DO CHI", _reasons, _reasonId, true, out id))
                SetReason(id);
        }

        private void SetBank(string id)
        {
            _bankId = id ?? "";
            _bank.Text = NameOf(_banks, _bankId);
        }

        private void SetReason(string id)
        {
            _reasonId = id ?? "";
            _reason.Text = NameOf(_reasons, _reasonId);
        }

        private static string NameOf(List<LookupItem> items, string id)
        {
            LookupItem item = items.FirstOrDefault(i => i.Id == id);
            return item == null ? "" : item.Name;
        }

        private void Save()
        {
            RefundVoucherResult result = _service.SaveRefundDepositVoucher(new RefundVoucherInput
            {
                Number = _number.Text.Trim(),
                Date = _refundDate,
                PrimaryBillId = _payment.PrimaryBillId,
                CustomerId = _payment.CustomerId,
                CustomerName = _customer.Text.Trim(),
                Address = _payment.CustomerAddress ?? "",
                StoreId = _payment.StoreId,
                ReasonId = _reasonId,
                Note = _note.Text.Trim(),
                Amount = _amount,
                Transfer = _transfer.Checked,
                BankAccountId = _transfer.Checked ? _bankId : null
            });
            if (!result.Ok)
            {
                Msg.Warning(this, result.ErrorMessage);
                return;
            }
            _saved = true;
            SavedNumberNotice.Show(this, _number, result.SavedNumber, false);
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (!_saved && !e.Cancel && !Msg.Confirm(this, ServicePaymentConstants.RefundDismissWarning))
                e.Cancel = true;
        }
    }
}
