using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>Thùng rác mặt hàng trên <see cref="CatalogView"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    internal sealed partial class CatalogView
    {
        /// <summary>Nạp lại lưới mặt hàng theo nút đang chọn (đang dùng hay thùng rác), giữ cột và bộ lọc.</summary>
        private void ReloadProductRowsForTrash()
        {
            _productRows = _trashShown ? _productRepo.LoadRecycledProducts() : _productRepo.LoadProducts();
            _total = _productRows.Count;
            BuildProductTable();
        }

        /// <summary>Xóa ở danh sách thường: hỏi rồi đưa vào thùng rác (không chặn vì đang dùng).</summary>
        private void MoveProductToTrash(ProductRow row)
        {
            if (!ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            ProductDeleteResult res;
            try
            {
                res = _productRepo.MoveProductToRecycle(
                    row.Id, ActorId,
                    deletedName => AuditText.ProductRecycledEntries(_databasePath, AppSession.Current, row.Id, deletedName));
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                Msg.Warning(this, res.ErrorMessage);
                return;
            }
            RefreshProductAndSelect(null);
        }

        /// <summary>Shift+Delete, hoặc Xóa khi đang ở thùng rác: xóa vĩnh viễn (chặn khi còn tham chiếu).</summary>
        private void DeleteProductPermanently()
        {
            if (!_productMode || !_canRemove)
                return;
            ProductRow row = CurrentProductRow();
            if (row == null)
                return;
            if (!CanDeletePermanently)
            {
                Msg.Warning(this, RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            ProductDeleteResult res;
            try
            {
                res = _productRepo.DeleteProduct(
                    row.Id,
                    deletedName => AuditText.ProductDeletedEntries(_databasePath, AppSession.Current, row.Id, deletedName));
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                Msg.Warning(this, res.ErrorMessage);
                return;
            }
            RefreshProductAndSelect(null);
        }

        private void RestoreProductFromTrash()
        {
            if (!_productMode || !_canRemove || !_trashShown)
                return;
            ProductRow row = CurrentProductRow();
            if (row == null)
                return;
            if (!ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            ProductDeleteResult res;
            try
            {
                res = _productRepo.RestoreProduct(row.Id, ActorId);
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không khôi phục được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                Msg.Warning(this, res.ErrorMessage);
                return;
            }
            RefreshProductAndSelect(null);
        }
    }
}
