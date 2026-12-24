using System;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần Thùng rác phiếu thu / phiếu chi của <see cref="VoucherListView"/>
    /// (docs/specs/thung-rac-phieu-thu-chi.md §1–§2): chuyển thùng rác, khôi phục và xóa vĩnh viễn.
    /// </summary>
    internal sealed partial class VoucherListView
    {
        internal bool IsTrashView
        {
            get { return _groupTree != null && _groupTree.IsTrashSelected; }
        }

        private void MoveVoucherToTrash()
        {
            if (!_service.CanRemove)
            {
                ShowWarning(VoucherConstants.NoPermission);
                return;
            }
            VoucherRow row = CurrentVoucherRow();
            if (row == null || string.IsNullOrEmpty(row.Id))
                return;

            string linkedErr = VoucherRules.GetLinkedBlockMessage(row);
            if (linkedErr != null)
            {
                ShowWarning(linkedErr);
                return;
            }

            if (!SuppressPopup && !Msg.Confirm(this, RecycleText.MoveConfirm(1)))
                return;

            VoucherDeleteResult res;
            try
            {
                res = _service.MoveToRecycle(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }

            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }
            LastWarningMessageForTest = null;
            ReloadAndSelect(null);
        }

        private void DeleteVoucherPermanently()
        {
            if (!_service.CanRemove)
            {
                ShowWarning(VoucherConstants.NoPermission);
                return;
            }
            VoucherRow row = CurrentVoucherRow();
            if (row == null || string.IsNullOrEmpty(row.Id))
                return;

            if (!_service.CanDeletePermanently)
            {
                ShowWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }

            string linkedErr = VoucherRules.GetLinkedBlockMessage(row);
            if (linkedErr != null)
            {
                ShowWarning(linkedErr);
                return;
            }

            if (!SuppressPopup && !Msg.Confirm(this, RecycleText.PermanentConfirm(1)))
                return;

            VoucherDeleteResult res;
            try
            {
                res = _service.Delete(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }

            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }
            LastWarningMessageForTest = null;
            ReloadAndSelect(null);
        }

        private void RestoreVoucherFromTrash()
        {
            if (!IsTrashView)
                return;
            if (!_service.CanRemove)
            {
                ShowWarning(VoucherConstants.NoPermission);
                return;
            }
            VoucherRow row = CurrentVoucherRow();
            if (row == null || string.IsNullOrEmpty(row.Id))
                return;

            string linkedErr = VoucherRules.GetLinkedBlockMessage(row);
            if (linkedErr != null)
            {
                ShowWarning(linkedErr);
                return;
            }

            if (!SuppressPopup && !Msg.Confirm(this, RecycleText.RestoreConfirm(1)))
                return;

            VoucherDeleteResult res;
            try
            {
                res = _service.Restore(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không khôi phục được dữ liệu: " + UserError.Text(ex));
                return;
            }

            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }
            LastWarningMessageForTest = null;
            ReloadAndSelect(null);
        }

        internal void DispatchKeyDownForTest(Control target, Keys keyData)
        {
            if (target == null)
                return;
            var mi = typeof(Control).GetMethod(
                "OnKeyDown",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (mi != null)
                mi.Invoke(target, new object[] { new KeyEventArgs(keyData) });
        }
    }
}
