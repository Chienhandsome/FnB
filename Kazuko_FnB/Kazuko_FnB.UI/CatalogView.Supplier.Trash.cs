using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>Thùng rác nhà cung cấp trên <see cref="CatalogView"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    internal sealed partial class CatalogView
    {
        private void ReloadSupplierRowsForTrash()
        {
            _supplierRows = _trashShown ? _supplierService.LoadRecycled() : _supplierService.LoadAll();
            _total = _supplierRows.Count;
            BuildSupplierTable();
        }

        private void MoveSupplierToTrash(SupplierRow row)
        {
            if (!SuppressSupplierPopupForTest && !ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            SupplierDeleteResult res;
            try
            {
                res = _supplierService.MoveToRecycle(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowSupplierError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowSupplierWarning(res.ErrorMessage);
                return;
            }
            LastSupplierMessageForTest = null;
            Reload();
        }

        private void DeleteSupplierPermanently()
        {
            if (!_supplierMode || !_canRemove)
                return;
            SupplierRow row = CurrentSupplierRow();
            if (row == null)
                return;
            if (!CanDeletePermanently)
            {
                ShowSupplierWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressSupplierPopupForTest && !ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            SupplierDeleteResult res;
            try
            {
                res = _supplierService.Delete(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowSupplierError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowSupplierWarning(res.ErrorMessage);
                return;
            }
            LastSupplierMessageForTest = null;
            Reload();
        }

        private void RestoreSupplierFromTrash()
        {
            if (!_supplierMode || !_canRemove || !_trashShown)
                return;
            SupplierRow row = CurrentSupplierRow();
            if (row == null)
                return;
            if (!SuppressSupplierPopupForTest && !ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            SupplierDeleteResult res;
            try
            {
                res = _supplierService.Restore(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowSupplierError("Không khôi phục được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowSupplierWarning(res.ErrorMessage);
                return;
            }
            LastSupplierMessageForTest = null;
            Reload();
        }
    }
}
