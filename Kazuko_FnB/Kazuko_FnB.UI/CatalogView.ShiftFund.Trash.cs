using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>Thùng rác ca làm việc, lý do thu chi và tài khoản ngân hàng trên <see cref="CatalogView"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    internal sealed partial class CatalogView
    {
        // ------------------------------------------------------------------ Ca làm việc

        private void ReloadShiftRowsForTrash()
        {
            _shiftRows = _trashShown ? _shiftService.LoadRecycled() : _shiftService.LoadAll();
            _total = _shiftRows.Count;
            BuildShiftTable();
        }

        private void MoveShiftToTrash(ShiftRow row)
        {
            if (!SuppressShiftPopupForTest && !ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            ShiftDeleteResult res;
            try
            {
                res = _shiftService.MoveToRecycle(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowShiftWarning("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowShiftWarning(res.ErrorMessage);
                return;
            }
            LastShiftMessageForTest = null;
            Reload();
        }

        private void DeleteShiftPermanently()
        {
            if (!_shiftMode || !_canRemove)
                return;
            ShiftRow row = CurrentShiftRow();
            if (row == null)
                return;
            if (!CanDeletePermanently)
            {
                ShowShiftWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressShiftPopupForTest && !ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            ShiftDeleteResult res;
            try
            {
                res = _shiftService.Delete(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowShiftWarning("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowShiftWarning(res.ErrorMessage);
                return;
            }
            LastShiftMessageForTest = null;
            Reload();
        }

        private void RestoreShiftFromTrash()
        {
            if (!_shiftMode || !_canRemove || !_trashShown)
                return;
            ShiftRow row = CurrentShiftRow();
            if (row == null)
                return;
            if (!SuppressShiftPopupForTest && !ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            ShiftDeleteResult res;
            try
            {
                res = _shiftService.Restore(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowShiftWarning("Không khôi phục được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowShiftWarning(res.ErrorMessage);
                return;
            }
            LastShiftMessageForTest = null;
            Reload();
        }

        // ------------------------------------------------------------------ Lý do thu chi

        private void ReloadReasonRowsForTrash()
        {
            _reasonRows = _trashShown ? _reasonRepo.LoadRecycledCashReasons() : _reasonRepo.LoadAll();
            _total = _reasonRows.Count;
            BuildReasonTable();
        }

        private void MoveReasonToTrash(string id)
        {
            if (!SuppressFundCatalogPopupForTest && !ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            SimpleCatalogDeleteResult res;
            try
            {
                res = _reasonRepo.MoveCashReasonToRecycle(
                    id, ActorId,
                    name => AuditText.CashReasonRecycledEntries(_databasePath, AppSession.Current, id, name));
            }
            catch (DataAccessException ex)
            {
                ShowFundCatalogWarning("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowFundCatalogWarning(res.ErrorMessage);
                return;
            }
            LastFundCatalogMessageForTest = null;
            Reload();
        }

        private void DeleteReasonPermanently()
        {
            if (!_reasonMode || !_canRemove)
                return;
            string id = CurrentFundCatalogId();
            if (string.IsNullOrEmpty(id))
                return;
            if (!CanDeletePermanently)
            {
                ShowFundCatalogWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressFundCatalogPopupForTest && !ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            SimpleCatalogDeleteResult res;
            try
            {
                res = _reasonRepo.Delete(
                    id,
                    name => AuditText.CashReasonDeletedEntries(_databasePath, AppSession.Current, id, name));
            }
            catch (DataAccessException ex)
            {
                ShowFundCatalogWarning("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowFundCatalogWarning(res.ErrorMessage);
                return;
            }
            LastFundCatalogMessageForTest = null;
            Reload();
        }

        private void RestoreReasonFromTrash()
        {
            if (!_reasonMode || !_canRemove || !_trashShown)
                return;
            string id = CurrentFundCatalogId();
            if (string.IsNullOrEmpty(id))
                return;
            if (!SuppressFundCatalogPopupForTest && !ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            SimpleCatalogDeleteResult res;
            try
            {
                res = _reasonRepo.RestoreCashReason(id, ActorId);
            }
            catch (DataAccessException ex)
            {
                ShowFundCatalogWarning("Không khôi phục được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowFundCatalogWarning(res.ErrorMessage);
                return;
            }
            LastFundCatalogMessageForTest = null;
            Reload();
        }

        // ------------------------------------------------------------------ Tài khoản ngân hàng

        private void ReloadBankAccountRowsForTrash()
        {
            _bankRows = _trashShown ? _bankRepo.LoadRecycledBankAccounts() : _bankRepo.LoadAll();
            _total = _bankRows.Count;
            BuildBankAccountTable();
        }

        private void MoveBankAccountToTrash(string id)
        {
            if (!SuppressFundCatalogPopupForTest && !ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            SimpleCatalogDeleteResult res;
            try
            {
                res = _bankRepo.MoveBankAccountToRecycle(
                    id, ActorId,
                    name => AuditText.BankAccountRecycledEntries(_databasePath, AppSession.Current, id, name));
            }
            catch (DataAccessException ex)
            {
                ShowFundCatalogWarning("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowFundCatalogWarning(res.ErrorMessage);
                return;
            }
            LastFundCatalogMessageForTest = null;
            Reload();
        }

        private void DeleteBankAccountPermanently()
        {
            if (!_bankAccountMode || !_canRemove)
                return;
            string id = CurrentFundCatalogId();
            if (string.IsNullOrEmpty(id))
                return;
            if (!CanDeletePermanently)
            {
                ShowFundCatalogWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressFundCatalogPopupForTest && !ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            SimpleCatalogDeleteResult res;
            try
            {
                res = _bankRepo.Delete(
                    id,
                    name => AuditText.BankAccountDeletedEntries(_databasePath, AppSession.Current, id, name));
            }
            catch (DataAccessException ex)
            {
                ShowFundCatalogWarning("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowFundCatalogWarning(res.ErrorMessage);
                return;
            }
            LastFundCatalogMessageForTest = null;
            Reload();
        }

        private void RestoreBankAccountFromTrash()
        {
            if (!_bankAccountMode || !_canRemove || !_trashShown)
                return;
            string id = CurrentFundCatalogId();
            if (string.IsNullOrEmpty(id))
                return;
            if (!SuppressFundCatalogPopupForTest && !ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            SimpleCatalogDeleteResult res;
            try
            {
                res = _bankRepo.RestoreBankAccount(id, ActorId);
            }
            catch (DataAccessException ex)
            {
                ShowFundCatalogWarning("Không khôi phục được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowFundCatalogWarning(res.ErrorMessage);
                return;
            }
            LastFundCatalogMessageForTest = null;
            Reload();
        }
    }
}
