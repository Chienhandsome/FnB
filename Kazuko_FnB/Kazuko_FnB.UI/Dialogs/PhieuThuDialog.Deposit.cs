using System;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Phần ghi phiếu cọc và nhớ giờ sửa cuối (chặn hai máy sửa chồng) của <see cref="PhieuThuDialog"/>.</summary>
    internal sealed partial class PhieuThuDialog
    {
        /// <summary>Giờ sửa cuối của phiếu lúc mở; null khi lập mới hoặc phiếu chưa sửa lần nào.</summary>
        private DateTime? _loadedModifiedAt;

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

        /// <summary>Ghi phiếu cọc từ ô nhập; hỏng thì báo và trả false.</summary>
        private bool WriteDeposit()
        {
            BookingDeposit existing = ResolveExistingDeposit();

            var dep = new BookingDeposit
            {
                Id = existing == null ? null : existing.Id,
                ModifiedAt = _loadedModifiedAt,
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
                ShowWarning(dep.ErrorMessage);
                _number.Focus();
                _number.SelectAll();
                return false;
            }

            LastWarningForTest = null;
            SavedId = savedId;
            SavedNumber = dep.Number;
            SavedNumberNotice.Show(this, _number, SavedNumber, SuppressPopup);
            _editingId = savedId;
            _loadedModifiedAt = dep.ModifiedAt;
            _depositPreset.ExistingReceiptId = savedId;
            _isNew = false;
            AnySaved = true;
            return true;
        }
    }
}
