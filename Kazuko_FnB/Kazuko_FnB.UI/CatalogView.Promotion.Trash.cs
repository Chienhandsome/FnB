using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>Thùng rác đợt khuyến mại trên <see cref="CatalogView"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    internal sealed partial class CatalogView
    {
        private void ReloadPromotionRowsForTrash()
        {
            _promotionRows = _trashShown ? _promotionService.LoadRecycled() : _promotionService.LoadAll();
            _total = _promotionRows.Count;
            BuildPromotionTable();
        }

        private void MovePromotionToTrash(PromotionRow row)
        {
            if (!SuppressPromotionPopupForTest && !ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            PromotionDeleteResult res;
            try
            {
                res = _promotionService.MoveToRecycle(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowPromotionError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowPromotionWarning(res.ErrorMessage);
                return;
            }
            LastPromotionMessageForTest = null;
            Reload();
        }

        private void DeletePromotionPermanently()
        {
            if (!_promotionMode || !_canRemove)
                return;
            PromotionRow row = CurrentPromotionRow();
            if (row == null)
                return;
            if (!CanDeletePermanently)
            {
                ShowPromotionWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressPromotionPopupForTest && !ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            PromotionDeleteResult res;
            try
            {
                res = _promotionService.Delete(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowPromotionError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowPromotionWarning(res.ErrorMessage);
                return;
            }
            LastPromotionMessageForTest = null;
            Reload();
        }

        private void RestorePromotionFromTrash()
        {
            if (!_promotionMode || !_canRemove || !_trashShown)
                return;
            PromotionRow row = CurrentPromotionRow();
            if (row == null)
                return;
            if (!SuppressPromotionPopupForTest && !ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            PromotionDeleteResult res;
            try
            {
                res = _promotionService.Restore(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowPromotionError("Không khôi phục được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowPromotionWarning(res.ErrorMessage);
                return;
            }
            LastPromotionMessageForTest = null;
            Reload();
        }
    }
}
