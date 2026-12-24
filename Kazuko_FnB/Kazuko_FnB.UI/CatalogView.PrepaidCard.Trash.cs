using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>Thùng rác thẻ trả trước trên <see cref="CatalogView"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    internal sealed partial class CatalogView
    {
        private void ReloadPrepaidCardRowsForTrash()
        {
            _prepaidCardRows = _trashShown ? _prepaidCardService.LoadRecycled() : _prepaidCardService.LoadAll();
            _total = _prepaidCardRows.Count;
            BuildPrepaidCardTable();
        }

        private void MovePrepaidCardToTrash(PrepaidCardRow row)
        {
            if (!SuppressPrepaidCardPopupForTest && !ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            PrepaidCardDeleteResult res;
            try
            {
                res = _prepaidCardService.MoveToRecycle(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowPrepaidCardError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowPrepaidCardWarning(res.ErrorMessage);
                return;
            }
            LastPrepaidCardMessageForTest = null;
            Reload();
        }

        private void DeletePrepaidCardPermanently()
        {
            if (!_prepaidCardMode || !_canRemove)
                return;
            PrepaidCardRow row = CurrentPrepaidCardRow();
            if (row == null)
                return;
            if (!CanDeletePermanently)
            {
                ShowPrepaidCardWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressPrepaidCardPopupForTest && !ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            PrepaidCardDeleteResult res;
            try
            {
                res = _prepaidCardService.Delete(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowPrepaidCardError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowPrepaidCardWarning(res.ErrorMessage);
                return;
            }
            LastPrepaidCardMessageForTest = null;
            Reload();
        }

        private void RestorePrepaidCardFromTrash()
        {
            if (!_prepaidCardMode || !_canRemove || !_trashShown)
                return;
            PrepaidCardRow row = CurrentPrepaidCardRow();
            if (row == null)
                return;
            if (!SuppressPrepaidCardPopupForTest && !ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            PrepaidCardDeleteResult res;
            try
            {
                res = _prepaidCardService.Restore(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowPrepaidCardError("Không khôi phục được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowPrepaidCardWarning(res.ErrorMessage);
                return;
            }
            LastPrepaidCardMessageForTest = null;
            Reload();
        }
    }
}
