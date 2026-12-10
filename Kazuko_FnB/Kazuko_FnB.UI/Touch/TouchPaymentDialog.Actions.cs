using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Touch
{
    internal sealed partial class TouchPaymentDialog
    {
        public static TouchPaymentDialog CreateForPreview(UserSession session)
        {
            var svc = new TableService(session);
            PaymentDialogContext ctx = null;
            List<ServiceTableInfo> tables = svc.LoadTables();
            ServiceTableInfo busy = tables.Find(t => !string.IsNullOrEmpty(t.ActiveBillId));
            if (busy != null)
            {
                PaymentDialogContext prepared = svc.PreparePayment(busy.ActiveBillId, busy.Id);
                if (prepared != null && prepared.Ok)
                    ctx = prepared;
            }
            if (ctx == null)
            {
                ctx = new PaymentDialogContext
                {
                    Ok = true,
                    PrimaryBillId = "",
                    PrimaryTableId = "",
                    TotalBills = 250000m,
                    TotalDeposit = 0m,
                    ServerDate = DateTime.Today,
                    InitialCustomerState = new CustomerPaymentState { OldDebt = 0m }
                };
            }
            var dlg = new TouchPaymentDialog(svc, session, ctx, false);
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

        private void InitAmounts()
        {
            decimal oldDebt = _ctx.InitialCustomerState != null ? _ctx.InitialCustomerState.OldDebt : 0m;
            decimal netDue = CurrentNetDue();
            _cardAmount = 0m;
            _rawCard = "0";
            _cashTendered = PaymentAllocationRules.CalcDefaultCash(netDue, 0m, 0m, 0m, false);
            _rawCash = FormatRaw(_cashTendered);
            _replaceOnNext = true;

            _lblOldDebtVal.Text = NumberInput.FormatForDisplay(oldDebt, 0, true);
            _lblBillAmountVal.Text = NumberInput.FormatForDisplay(_ctx.TotalBills, 0, true);
            _lblTotalVal.Text = NumberInput.FormatForDisplay(netDue, 0, true);

            SelectInputField(TouchPaymentInputField.Cash);
            RefreshEditableDisplays();
            UpdateChangeAndStatus();
        }

        private decimal CurrentNetDue()
        {
            return PaymentAllocationRules.CalcNetDue(
                _ctx.TotalBills,
                _ctx.InitialCustomerState != null ? _ctx.InitialCustomerState.OldDebt : 0m,
                _ctx.TotalDeposit);
        }

        private void SelectInputField(TouchPaymentInputField field)
        {
            _activeField = field;
            _replaceOnNext = true;
            _btnCashVal.IsSelected = field == TouchPaymentInputField.Cash;
            _btnCashVal.FillColor = field == TouchPaymentInputField.Cash ? TouchPalette.ActiveInputBack : TouchPalette.InputSurface;
            _btnCardVal.IsSelected = field == TouchPaymentInputField.Card;
            _btnCardVal.FillColor = field == TouchPaymentInputField.Card ? TouchPalette.ActiveInputBack : TouchPalette.InputSurface;
            _btnCashVal.Invalidate();
            _btnCardVal.Invalidate();
            SyncBankButtonVisibility();
        }

        private void OnCardFieldTapped()
        {
            if (!SystemConfig.CoThanhToanThe)
            {
                Warn("Chức năng thanh toán thẻ chưa được kích hoạt trong cấu hình hệ thống.");
                return;
            }
            SelectInputField(TouchPaymentInputField.Card);
        }

        private void NotifyPrepaidInProgress()
        {
            LastInfoForTest = TouchModeRunner.FeatureInProgressMessage;
            if (!SuppressPopup)
                Msg.Info(this, TouchModeRunner.FeatureInProgressMessage);
        }

        internal void SelectBankAccountForTest(string accountId)
        {
            _selectedAccountId = accountId ?? "";
            SyncBankButtonVisibility();
            UpdateChangeAndStatus();
        }

        private void SyncBankButtonVisibility()
        {
            bool show = SystemConfig.CoThanhToanThe
                && _ctx.BankAccounts != null
                && _ctx.BankAccounts.Count > 0
                && (_cardAmount > 0m || _activeField == TouchPaymentInputField.Card);
            _btnBankAccount.Visible = show;
            if (show)
            {
                LookupItem acc = _ctx.BankAccounts.Find(a => string.Equals(a.Id, _selectedAccountId, StringComparison.Ordinal));
                _btnBankAccount.Text = acc != null ? acc.Name : "Chọn TK";
            }
        }

        private void PickBankAccount()
        {
            if (_ctx.BankAccounts == null || _ctx.BankAccounts.Count == 0)
                return;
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

        private void ApplyDenomination(decimal denom)
        {
            if (_submitting || _completed)
                return;
            if (_activeField == TouchPaymentInputField.Card)
            {
                if (!SystemConfig.CoThanhToanThe)
                {
                    Warn("Chức năng thanh toán thẻ chưa được kích hoạt trong cấu hình hệ thống.");
                    return;
                }
                decimal next = _replaceOnNext ? denom : (_cardAmount + denom);
                if (next > 9999999999m)
                    next = 9999999999m;
                _replaceOnNext = false;
                SetCardAmount(next);
            }
            else
            {
                decimal next = _replaceOnNext ? denom : (_cashTendered + denom);
                if (next > 9999999999m)
                    next = 9999999999m;
                _replaceOnNext = false;
                _cashTendered = next;
                _rawCash = FormatRaw(_cashTendered);
                RefreshEditableDisplays();
                UpdateChangeAndStatus();
            }
        }

        private void HandleDigitKey(string key)
        {
            if (_submitting || _completed)
                return;
            if (_activeField == TouchPaymentInputField.Card && !SystemConfig.CoThanhToanThe)
                return;

            string raw = _activeField == TouchPaymentInputField.Card ? _rawCard : _rawCash;
            if (_replaceOnNext || raw == "0")
            {
                raw = key == "000" ? "0" : key;
                _replaceOnNext = false;
            }
            else if (raw.Length + key.Length <= 10)
            {
                raw += key;
            }

            ApplyRawValue(raw);
        }

        private void HandleBackspace()
        {
            if (_submitting || _completed)
                return;
            _replaceOnNext = false;
            string raw = _activeField == TouchPaymentInputField.Card ? _rawCard : _rawCash;
            if (string.IsNullOrEmpty(raw) || raw.Length <= 1)
                raw = "0";
            else
                raw = raw.Substring(0, raw.Length - 1);
            ApplyRawValue(raw);
        }

        private void ApplyRawValue(string raw)
        {
            decimal parsed;
            if (!NumberInput.TryParseForBox(raw, 0, true, out parsed) || parsed < 0m)
                parsed = 0m;
            if (_activeField == TouchPaymentInputField.Card)
            {
                SetCardAmount(parsed);
            }
            else
            {
                _cashTendered = parsed;
                _rawCash = FormatRaw(parsed);
                RefreshEditableDisplays();
                UpdateChangeAndStatus();
            }
        }

        private void SetCardAmount(decimal cardValue)
        {
            _cardAmount = cardValue;
            _rawCard = FormatRaw(cardValue);
            // Giống PaymentDialog.OnNonCashOrElectronicChanged: nhập tiền thẻ thì gợi ý lại tiền mặt còn lại.
            _cashTendered = PaymentAllocationRules.CalcDefaultCash(CurrentNetDue(), 0m, _cardAmount, 0m, false);
            _rawCash = FormatRaw(_cashTendered);
            SyncBankButtonVisibility();
            RefreshEditableDisplays();
            UpdateChangeAndStatus();
        }

        private void RefreshEditableDisplays()
        {
            _btnCashVal.Text = NumberInput.FormatForDisplay(_cashTendered, 0, true);
            _btnCardVal.Text = NumberInput.FormatForDisplay(_cardAmount, 0, true);
        }

        private void UpdateChangeAndStatus()
        {
            decimal due = CurrentNetDue();
            decimal cardForCalc = SystemConfig.CoThanhToanThe ? _cardAmount : 0m;
            FundPaymentResult res = FundRules.SettlePayment(new FundPaymentInput
            {
                Due = due,
                CashTendered = _cashTendered,
                Transfer = 0m,
                Card = cardForCalc,
                NonCash = 0m,
                AccountId = cardForCalc > 0m ? _selectedAccountId : null
            });

            _lblTotalVal.Text = NumberInput.FormatForDisplay(due, 0, true);
            _lblChangeVal.Text = NumberInput.FormatForDisplay(string.IsNullOrEmpty(res.Error) ? res.Change : 0m, 0, true);

            if (!string.IsNullOrEmpty(res.Error))
            {
                _lblStatus.Text = res.Error;
            }
            else if (_ctx.TotalDeposit > 0m)
            {
                _lblStatus.Text = "Đã trừ đặt trước: " + NumberInput.FormatForDisplay(_ctx.TotalDeposit, 0, true);
            }
            else
            {
                _lblStatus.Text = "";
            }
        }

        private void DoTempPrint()
        {
            if (_submitting || _completed || _invoicePrintCoordinator.IsBusy)
                return;
            if (!SystemConfig.ChoPhepInTamTinh)
            {
                Warn("Chức năng in tạm tính chưa được bật trong cấu hình.");
                return;
            }

            TempPrintPrepareResult prep = _service.PrepareAndRecordTempPrint(_ctx.PrimaryBillId, _ctx.PrimaryTableId, null);
            if (prep.NeedsReLogin)
            {
                UserSession verified = ReLoginOverrideForTest != null
                    ? ReLoginOverrideForTest(prep.RequiredFunctionId, "In tạm tính")
                    : TouchReLoginDialog.Ask(this, _session.DatabasePath, prep.RequiredFunctionId, "In tạm tính", SuppressPopup);
                if (verified == null)
                {
                    if (SuppressPopup && ReLoginOverrideForTest == null)
                        Warn(ServiceOrderConstants.NoPermission);
                    return;
                }
                prep = _service.PrepareAndRecordTempPrint(_ctx.PrimaryBillId, _ctx.PrimaryTableId, verified);
            }
            if (!prep.Ok)
            {
                Warn(prep.ErrorMessage);
                return;
            }

            TempPrinted = true;
            IKitchenPrinterStore store = KitchenPrinterStoreForTest ?? KitchenPrintCoordinator.CreateDefaultPrinterStore();
            _invoicePrintCoordinator.PrintTempBill(
                this,
                _btnTempPrint,
                _session.DatabasePath,
                _session,
                prep.Document,
                store,
                PrintOutputHandlerForTest,
                null,
                PrintTemplateLoaderForTest,
                delegate (string msg) { LastPrintMessageForTest = msg; });
        }

        internal void TriggerSubmitForTest(bool printAfterClose)
        {
            SubmitPayment(printAfterClose);
        }

        private void SubmitPayment(bool printAfterClose)
        {
            if (_submitting || _completed)
                return;
            if (!printAfterClose && SystemConfig.BatBuocInKhiThanhToan)
                return;

            _submitting = true;
            SetSubmitButtonsEnabled(false);
            try
            {
                decimal cardToSend = SystemConfig.CoThanhToanThe ? _cardAmount : 0m;
                var req = new PaymentRequest
                {
                    PrimaryBillId = _ctx.PrimaryBillId,
                    PrimaryTableId = _ctx.PrimaryTableId,
                    GroupGuid = _ctx.GroupGuid,
                    CustomerId = _ctx.InitialCustomerId,
                    CashTendered = _cashTendered,
                    Transfer = 0m,
                    Card = cardToSend,
                    AccountId = cardToSend > 0m ? _selectedAccountId : null,
                    Voucher = 0m,
                    PrepaidCard = 0m,
                    PointsMoney = 0m,
                    PrintAfterClose = printAfterClose,
                    ConfirmDateTransfer = _dateTransferConfirmed
                };

                UserSession overrideUser = null;
                for (int step = 0; step < 5; step++)
                {
                    ExecuteAttemptsForTest++;
                    PaymentExecutionResult res = _service.ExecutePayment(req, overrideUser);
                    if (res.Ok)
                    {
                        _completed = true;
                        ExecutionResult = res;
                        DialogResult = DialogResult.OK;
                        Close();
                        return;
                    }
                    if (res.NeedsReLogin)
                    {
                        UserSession verified = ReLoginOverrideForTest != null
                            ? ReLoginOverrideForTest(res.RequiredFunctionId, "Thanh toán")
                            : TouchReLoginDialog.Ask(this, _session.DatabasePath, res.RequiredFunctionId, "Thanh toán", SuppressPopup);
                        if (verified == null)
                        {
                            if (SuppressPopup && ReLoginOverrideForTest == null)
                                Warn(res.ErrorMessage);
                            return;
                        }
                        overrideUser = verified;
                        continue;
                    }
                    if (res.NeedsDateTransferConfirmation)
                    {
                        DateTime oldDate = _ctx.Bills.Count > 0 ? _ctx.Bills[0].OpenDate : res.PaymentDate;
                        bool ok = AutoConfirmPromptsForTest
                            || (ConfirmDateTransferOverrideForTest != null
                                ? ConfirmDateTransferOverrideForTest(oldDate, res.PaymentDate)
                                : TouchOldDateWarningDialog.Ask(this, oldDate, res.PaymentDate, SuppressPopup));
                        if (!ok)
                        {
                            Warn(res.ErrorMessage);
                            return;
                        }
                        req.ConfirmDateTransfer = true;
                        continue;
                    }
                    if (res.NeedsDebtConfirmation)
                    {
                        bool ok = AutoConfirmPromptsForTest
                            || (ConfirmDebtOverrideForTest != null
                                ? ConfirmDebtOverrideForTest(res.ErrorMessage)
                                : (!SuppressPopup && TouchConfirmDialog.Ask(this, "XÁC NHẬN GHI NỢ", res.ErrorMessage, false)));
                        if (!ok)
                        {
                            Warn(res.ErrorMessage);
                            return;
                        }
                        req.ConfirmDebt = true;
                        continue;
                    }

                    Warn(res.ErrorMessage);
                    return;
                }
            }
            finally
            {
                _submitting = false;
                if (!_completed && !IsDisposed)
                    SetSubmitButtonsEnabled(true);
            }
        }

        private void SetSubmitButtonsEnabled(bool enabled)
        {
            _btnCloseAndPrint.Enabled = enabled;
            _btnCloseNoPrint.Enabled = enabled && !SystemConfig.BatBuocInKhiThanhToan;
            _btnTempPrint.Enabled = enabled && SystemConfig.ChoPhepInTamTinh;
            _btnCancel.Enabled = enabled;
        }

        private void Warn(string message)
        {
            LastWarningForTest = message;
            _lblStatus.Text = message ?? "";
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        private static string FormatRaw(decimal value)
        {
            decimal rounded = Math.Round(Math.Max(0m, value), 0, MidpointRounding.AwayFromZero);
            return decimal.Truncate(rounded).ToString("0", System.Globalization.CultureInfo.InvariantCulture);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape && !_submitting)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
            else if (e.KeyCode == Keys.Back)
            {
                HandleBackspace();
            }
        }
    }
}
