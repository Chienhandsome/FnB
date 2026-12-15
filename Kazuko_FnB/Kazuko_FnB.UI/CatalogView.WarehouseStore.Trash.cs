using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>Thùng rác kho hàng và cửa hàng trên <see cref="CatalogView"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    internal sealed partial class CatalogView
    {
        // ------------------------------------------------------------------ Kho hàng

        private void ReloadWarehouseRowsForTrash()
        {
            _warehouseRows = _trashShown ? _warehouseService.LoadRecycled() : _warehouseService.LoadAll();
            _total = _warehouseRows.Count;
            BuildWarehouseTable();
        }

        private void MoveWarehouseToTrash(WarehouseRow row)
        {
            if (!SuppressWarehousePopupForTest && !ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            WarehouseDeleteResult res;
            try
            {
                res = _warehouseService.MoveToRecycle(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowWarehouseWarning("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowWarehouseWarning(res.ErrorMessage);
                return;
            }
            LastWarehouseMessageForTest = null;
            Reload();
        }

        private void DeleteWarehousePermanently()
        {
            if (!_warehouseMode || !_canRemove)
                return;
            WarehouseRow row = CurrentWarehouseRow();
            if (row == null)
                return;
            if (!CanDeletePermanently)
            {
                ShowWarehouseWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressWarehousePopupForTest && !ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            WarehouseDeleteResult res;
            try
            {
                res = _warehouseService.Delete(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowWarehouseWarning("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowWarehouseWarning(res.ErrorMessage);
                return;
            }
            LastWarehouseMessageForTest = null;
            Reload();
        }

        private void RestoreWarehouseFromTrash()
        {
            if (!_warehouseMode || !_canRemove || !_trashShown)
                return;
            WarehouseRow row = CurrentWarehouseRow();
            if (row == null)
                return;
            if (!SuppressWarehousePopupForTest && !ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            WarehouseDeleteResult res;
            try
            {
                res = _warehouseService.Restore(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowWarehouseWarning("Không khôi phục được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowWarehouseWarning(res.ErrorMessage);
                return;
            }
            LastWarehouseMessageForTest = null;
            Reload();
        }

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
