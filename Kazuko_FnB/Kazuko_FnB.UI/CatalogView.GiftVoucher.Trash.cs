using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>Thùng rác voucher trên <see cref="CatalogView"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    internal sealed partial class CatalogView
    {
        private void ReloadGiftVoucherRowsForTrash()
        {
            _giftVoucherRows = _trashShown ? _giftVoucherService.LoadRecycled() : _giftVoucherService.LoadAll();
            _total = _giftVoucherRows.Count;
            BuildGiftVoucherTable();
        }

        private void MoveGiftVoucherToTrash(GiftVoucherRow row)
        {
            if (!SuppressGiftVoucherPopupForTest && !ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            GiftVoucherDeleteResult res;
            try
            {
                res = _giftVoucherService.MoveToRecycle(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowGiftVoucherError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowGiftVoucherWarning(res.ErrorMessage);
                return;
            }
            LastGiftVoucherMessageForTest = null;
            Reload();
        }

        private void DeleteGiftVoucherPermanently()
        {
            if (!_giftVoucherMode || !_canRemove)
                return;
            GiftVoucherRow row = CurrentGiftVoucherRow();
            if (row == null)
                return;
            if (!CanDeletePermanently)
            {
                ShowGiftVoucherWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressGiftVoucherPopupForTest && !ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            GiftVoucherDeleteResult res;
            try
            {
                res = _giftVoucherService.Delete(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowGiftVoucherError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowGiftVoucherWarning(res.ErrorMessage);
                return;
            }
            LastGiftVoucherMessageForTest = null;
            Reload();
        }

        private void RestoreGiftVoucherFromTrash()
        {
            if (!_giftVoucherMode || !_canRemove || !_trashShown)
                return;
            GiftVoucherRow row = CurrentGiftVoucherRow();
            if (row == null)
                return;
            if (!SuppressGiftVoucherPopupForTest && !ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            GiftVoucherDeleteResult res;
            try
            {
                res = _giftVoucherService.Restore(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowGiftVoucherError("Không khôi phục được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowGiftVoucherWarning(res.ErrorMessage);
                return;
            }
            LastGiftVoucherMessageForTest = null;
            Reload();
        }
    }
}
