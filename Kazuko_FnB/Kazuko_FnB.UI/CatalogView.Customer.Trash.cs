using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>Thùng rác khách hàng trên <see cref="CatalogView"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    internal sealed partial class CatalogView
    {
        /// <summary>Nạp lại lưới khách hàng theo nút đang chọn (đang dùng hay thùng rác), giữ cột và bộ lọc.</summary>
        private void ReloadCustomerRowsForTrash()
        {
            _customerRows = _trashShown ? _customerRepo.LoadRecycledCustomers() : _customerRepo.LoadCustomers();
            _total = _customerRows.Count;
            BuildCustomerTable();
        }

        /// <summary>Xóa ở danh sách thường: hỏi rồi đưa vào thùng rác (không chặn vì đang dùng).</summary>
        private void MoveCustomerToTrash(CustomerRow row)
        {
            if (!SuppressCustomerPopupForTest && !Msg.Confirm(this, RecycleText.MoveConfirm(1)))
                return;
            CustomerDeleteResult res;
            try
            {
                res = _customerRepo.MoveCustomerToRecycle(
                    row.Id, ActorId,
                    (name, code) => AuditText.CustomerRecycledEntries(_databasePath, AppSession.Current, row.Id, name, code));
            }
            catch (DataAccessException ex)
            {
                ShowCustomerError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowCustomerWarning(res.ErrorMessage);
                return;
            }
            LastCustomerMessageForTest = null;
            RefreshCustomerAndSelect(null);
        }

        /// <summary>Shift+Delete, hoặc Xóa khi đang ở thùng rác: xóa vĩnh viễn (chặn khi còn tham chiếu).</summary>
        private void DeleteCustomerPermanently()
        {
            if (!_customerMode || !_canRemove)
                return;
            CustomerRow row = CurrentCustomerRow();
            if (row == null)
                return;
            if (!CanDeletePermanently)
            {
                ShowCustomerWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressCustomerPopupForTest && !Msg.Confirm(this, RecycleText.PermanentConfirm(1)))
                return;
            CustomerDeleteResult res;
            try
            {
                res = _customerRepo.DeleteCustomer(
                    row.Id,
                    (name, code) => AuditText.CustomerDeletedEntries(_databasePath, AppSession.Current, row.Id, name, code));
            }
            catch (DataAccessException ex)
            {
                ShowCustomerError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowCustomerWarning(res.ErrorMessage);
                return;
            }
            LastCustomerMessageForTest = null;
            RefreshCustomerAndSelect(null);
        }

        private void RestoreCustomerFromTrash()
        {
            if (!_customerMode || !_canRemove || !_trashShown)
                return;
            CustomerRow row = CurrentCustomerRow();
            if (row == null)
                return;
            if (!SuppressCustomerPopupForTest && !Msg.Confirm(this, RecycleText.RestoreConfirm(1)))
                return;
            CustomerDeleteResult res;
            try
            {
                res = _customerRepo.RestoreCustomer(row.Id, ActorId);
            }
            catch (DataAccessException ex)
            {
                ShowCustomerError("Không khôi phục được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowCustomerWarning(res.ErrorMessage);
                return;
            }
            LastCustomerMessageForTest = null;
            RefreshCustomerAndSelect(null);
        }
    }
}
