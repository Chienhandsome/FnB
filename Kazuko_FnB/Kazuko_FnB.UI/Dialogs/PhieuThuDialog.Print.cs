using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Phần nút "Lưu &amp; In" / "Lưu &amp; Xem in", phím tắt Ctrl+P và hook kiểm thử của <see cref="PhieuThuDialog"/>
    /// (docs/specs/in-phieu/giao-dien.md). Lưu hỏng hoặc chế độ chỉ đọc thì không in; phiếu đã lưu chưa sửa in thẳng;
    /// lưu xong giữ hộp phiếu mở như BookingEditDialog / QuoteEditDialog.
    /// </summary>
    internal sealed partial class PhieuThuDialog
    {
        private readonly DocumentPrintCoordinator _printCoordinator = new DocumentPrintCoordinator();
        private FlatButton _btnSavePrint;
        private FlatButton _btnSaveViewPrint;
        private string _printSnapshot;

        internal FlatButton SavePrintButtonForTest { get { return _btnSavePrint; } }
        internal FlatButton SaveViewPrintButtonForTest { get { return _btnSaveViewPrint; } }
        internal string LastPrintMessageForTest { get; private set; }
        internal IPrintOutputHandler PrintOutputHandlerForTest { get; set; }
        internal Func<IWin32Window, IList<PrintTemplateRecord>, PrintSelectionResult> PrintTemplatePickerForTest { get; set; }
        internal Func<string, List<PrintTemplateRecord>> PrintTemplateLoaderForTest { get; set; }

        private void AddPrintButtons()
        {
            _btnSaveViewPrint = AddButton("Lưu & Xem in", null, delegate { SaveAndViewPrint(); });
            _btnSavePrint = AddButton("Lưu & In", null, delegate { SaveAndPrint(); });
        }

        private void ApplyPrintButtonsState()
        {
            if (_btnSavePrint == null || _btnSaveViewPrint == null)
                return;
            bool visible = !_readOnly;
            _btnSavePrint.Visible = visible;
            _btnSavePrint.Enabled = visible;
            _btnSaveViewPrint.Visible = visible;
            _btnSaveViewPrint.Enabled = visible;
        }

        private void CapturePrintSnapshot()
        {
            _printSnapshot = BuildPrintSnapshot();
        }

        private bool IsDirtyForPrint()
        {
            return _printSnapshot == null || BuildPrintSnapshot() != _printSnapshot;
        }

        private string BuildPrintSnapshot()
        {
            var sb = new StringBuilder();
            sb.Append(_number == null ? "" : _number.Text).Append('|');
            sb.Append(_date == null ? "" : _date.Value.ToString("yyyyMMdd")).Append('|');
            sb.Append(_objectType == null ? -1 : _objectType.SelectedIndex).Append('|');
            sb.Append(_employee == null ? "" : (_employee.SelectedId ?? "")).Append('|');
            sb.Append(_customer == null ? "" : (_customer.SelectedId ?? "")).Append('|');
            sb.Append(_supplier == null ? "" : (_supplier.SelectedId ?? "")).Append('|');
            sb.Append(_partyName == null ? "" : _partyName.Text).Append('|');
            sb.Append(_partyAddress == null ? "" : _partyAddress.Text).Append('|');
            sb.Append(_store == null ? "" : (_store.SelectedId ?? "")).Append('|');
            sb.Append(_reason == null ? "" : (_reason.SelectedId ?? "")).Append('|');
            sb.Append(GetAmount()).Append('|');
            sb.Append(_transfer != null && _transfer.Checked).Append('|');
            sb.Append(_bank == null ? "" : (_bank.SelectedId ?? "")).Append('|');
            sb.Append(GetOptionalText(_description)).Append('|');
            sb.Append(GetOptionalText(_originalDoc)).Append('|');
            sb.Append(GetOptionalText(_note)).Append('|');
            sb.Append(_noDebtChange != null && _noDebtChange.Checked);
            return sb.ToString();
        }

        private bool TryHandlePrintKey(Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.P)
                && _btnSavePrint != null && _btnSavePrint.Visible && _btnSavePrint.Enabled)
            {
                SaveAndPrint();
                return true;
            }
            return false;
        }

        internal bool SaveAndPrint()
        {
            return SaveThenPrint(true, _btnSavePrint);
        }

        internal bool SaveAndViewPrint()
        {
            return SaveThenPrint(false, _btnSaveViewPrint);
        }

        private bool SaveThenPrint(bool directDefault, FlatButton triggerButton)
        {
            if (_printCoordinator.IsBusy || _readOnly)
                return false;

            string existingId = !_isNew && !string.IsNullOrEmpty(_editingId)
                ? _editingId
                : (_isDepositMode && _depositPreset != null ? _depositPreset.ExistingReceiptId : null);
            bool hasSavedId = !string.IsNullOrEmpty(existingId);

            string targetId;
            if (IsDirtyForPrint() || !hasSavedId)
            {
                if (!SaveWithoutClosingForPrint())
                    return false;
                targetId = SavedId;
            }
            else
            {
                targetId = existingId;
            }

            if (string.IsNullOrEmpty(targetId))
                return false;

            return _printCoordinator.PrintVoucher(
                this,
                triggerButton,
                _session.DatabasePath,
                _session,
                _kind,
                targetId,
                directDefault,
                PrintOutputHandlerForTest,
                PrintTemplatePickerForTest,
                PrintTemplateLoaderForTest,
                delegate (string msg) { LastPrintMessageForTest = msg; });
        }

        private bool SaveWithoutClosingForPrint()
        {
            if (_isDepositMode)
                return SaveDepositWithoutClosing();

            VoucherRow row = ReadFormToRow();
            VoucherSaveResult res;
            try
            {
                if (_isPrepaidCardMode)
                {
                    row.Kind = _kind;
                    row.IsAdvance = false;
                    row.PayrollId = null;
                    row.PrepaidCardId = _prepaidCardPreset.CardId;
                    row.NoDebtChange = false;
                    res = _prepaidCardVoucherService.Save(row);
                }
                else if (_isSalaryPayoutMode)
                {
                    row.Kind = VoucherKind.Expense;
                    row.IsAdvance = false;
                    row.PayrollId = _salaryPayoutPreset.PayrollId;
                    row.ObjectType = PhieuThuRules.Employee;
                    row.EmployeeId = _salaryPayoutPreset.EmployeeId;
                    row.ObjectName = !string.IsNullOrWhiteSpace(_salaryPayoutPreset.EmployeeName)
                        ? _salaryPayoutPreset.EmployeeName
                        : (_partyName.Text ?? "").Trim();
                    row.CustomerId = null;
                    row.SupplierId = null;
                    row.NoDebtChange = false;
                    res = _salaryPayoutService.Save(row);
                }
                else if (_isSalaryAdvanceMode)
                {
                    row.Kind = VoucherKind.Expense;
                    row.IsAdvance = true;
                    row.ObjectType = PhieuThuRules.Employee;
                    row.CustomerId = null;
                    row.SupplierId = null;
                    row.Transfer = false;
                    row.BankAccountId = null;
                    row.NoDebtChange = false;
                    res = _salaryAdvanceService.Save(row, _advanceMonthLimit);
                }
                else
                {
                    res = _voucherService.Save(row);
                }
            }
            catch (DataAccessException ex)
            {
                ShowError("Không ghi được dữ liệu: " + UserError.Text(ex));
                return false;
            }

            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                FocusVoucherErrorField(res.ErrorMessage);
                return false;
            }

            LastWarningForTest = null;
            SavedId = res.SavedId;
            SavedNumber = res.SavedNumber;
            _editingId = res.SavedId;
            AnySaved = true;
            bool wasNew = _isNew;
            _isNew = false;
            if (wasNew && !_isPrepaidCardMode && !_isSalaryPayoutMode && !_isSalaryAdvanceMode)
            {
                _readOnly = !_voucherService.CanEdit;
                SetTitle(BuildTitle(_kind, false, _readOnly));
                ApplyModeState();
            }
            CapturePrintSnapshot();
            RaiseSaved();
            return true;
        }

        private BookingDeposit ResolveExistingDeposit()
        {
            string targetId = !string.IsNullOrEmpty(_editingId)
                ? _editingId
                : (_depositPreset == null ? null : _depositPreset.ExistingReceiptId);
            if (string.IsNullOrEmpty(targetId))
                return null;
            try { return _phieuThuRepo.LoadReceipt(targetId); }
            catch (DataAccessException) { return null; }
        }

        private bool SaveDepositWithoutClosing()
        {
            if (_editingId == null && LicenseUi.BlocksNew(this))
                return false;
            var missing = new List<string>();
            foreach (string name in _form.EditorNames)
            {
                FieldMap map = _form.MapOf(name);
                Control c = _form.Editor(name);
                if (map == null || !map.Required || !c.Enabled)
                    continue;
                if (IsEmpty(c))
                {
                    LayoutControl lbl = map.LabelControl == null ? null : _layout.Find(map.LabelControl);
                    missing.Add(lbl != null ? lbl.Text.Trim() : map.DataField);
                }
            }

            string error = PhieuThuRules.Validate(missing, _transfer.Checked, _bank.SelectedId != null);
            if (error != null)
            {
                ShowWarning(error);
                if (error == PhieuThuRules.BankAccountMissing && !SuppressPopup)
                    _bank.DroppedDown = true;
                return false;
            }

            BookingDeposit existing = ResolveExistingDeposit();
            var dep = new BookingDeposit
            {
                Id = existing == null ? null : existing.Id,
                BookingId = _depositPreset.BookingId,
                Number = (_number.Text ?? "").Trim(),
                Date = _date.Value.Date,
                ObjectType = _objectType.SelectedIndex < 0 ? 0 : _objectType.SelectedIndex,
                CustomerId = _objectType.SelectedIndex == PhieuThuRules.Customer ? _customer.SelectedId : null,
                CustomerName = (_partyName.Text ?? "").Trim(),
                Address = (_partyAddress.Text ?? "").Trim(),
                EmployeeId = _employee.SelectedId,
                StoreId = _store.SelectedId,
                ReasonId = _reason.SelectedId,
                Note = GetOptionalText(_description),
                Amount = GetAmount(),
                Transfer = _transfer.Checked,
                BankAccountId = _bank.SelectedId
            };

            string savedId;
            try
            {
                savedId = _phieuThuRepo.SaveDeposit(dep, _session.UserId);
            }
            catch (DataAccessException ex)
            {
                ShowError("Không ghi được dữ liệu: " + UserError.Text(ex));
                return false;
            }
            if (savedId == null)
            {
                ShowWarning(VoucherConstants.NumberDuplicate(dep.Number));
                _number.Focus();
                _number.SelectAll();
                return false;
            }

            LastWarningForTest = null;
            SavedId = savedId;
            SavedNumber = dep.Number;
            _editingId = savedId;
            _depositPreset.ExistingReceiptId = savedId;
            _isNew = false;
            AnySaved = true;
            CapturePrintSnapshot();
            RaiseSaved();
            return true;
        }

        private void FocusVoucherErrorField(string errorMessage)
        {
            if (errorMessage == VoucherConstants.BankAccountMissing && _bank.Enabled)
            {
                _bank.Focus();
                if (!SuppressPopup)
                    _bank.DroppedDown = true;
            }
            else if (errorMessage != null && errorMessage.IndexOf("Số phiếu", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _number.Focus();
                _number.SelectAll();
            }
            else if (errorMessage == VoucherConstants.AmountMustBePositive && _amount != null)
            {
                _amount.Focus();
            }
        }
    }
}
