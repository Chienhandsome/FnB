using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>Thùng rác cửa hàng trên <see cref="CatalogView"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    internal sealed partial class CatalogView
    {
        // ------------------------------------------------------------------ Cửa hàng

        private void ReloadStoreRowsForTrash()
        {
            _storeRows = _trashShown ? _storeService.LoadRecycled() : _storeService.LoadAll();
            _total = _storeRows.Count;
            BuildStoreTable();
        }

        private void MoveStoreToTrash(StoreRow row)
        {
            if (!SuppressStorePopupForTest && !ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            StoreDeleteResult res;
            try
            {
                res = _storeService.MoveToRecycle(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowStoreWarning("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowStoreWarning(res.ErrorMessage);
                return;
            }
            LastStoreMessageForTest = null;
            Reload();
        }

        private void DeleteStorePermanently()
        {
            if (!_storeMode || !_canRemove)
                return;
            StoreRow row = CurrentStoreRow();
            if (row == null)
                return;
            if (!CanDeletePermanently)
            {
                ShowStoreWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressStorePopupForTest && !ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            StoreDeleteResult res;
            try
            {
                res = _storeService.Delete(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowStoreWarning("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowStoreWarning(res.ErrorMessage);
                return;
            }
            LastStoreMessageForTest = null;
            Reload();
        }

        private void RestoreStoreFromTrash()
        {
            if (!_storeMode || !_canRemove || !_trashShown)
                return;
            StoreRow row = CurrentStoreRow();
            if (row == null)
                return;
            if (!SuppressStorePopupForTest && !ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            StoreDeleteResult res;
            try
            {
                res = _storeService.Restore(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowStoreWarning("Không khôi phục được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowStoreWarning(res.ErrorMessage);
                return;
            }
            LastStoreMessageForTest = null;
            Reload();
        }
    }
}
