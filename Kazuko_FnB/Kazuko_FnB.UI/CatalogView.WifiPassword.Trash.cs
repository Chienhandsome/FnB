using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>Thùng rác mật khẩu wifi trên <see cref="CatalogView"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    internal sealed partial class CatalogView
    {
        private void ReloadWifiPasswordRowsForTrash()
        {
            _wifiPasswordRows = _trashShown ? _wifiPasswordService.LoadRecycled() : _wifiPasswordService.LoadAll();
            _total = _wifiPasswordRows.Count;
            BuildWifiPasswordTable();
        }

        private void MoveWifiPasswordToTrash(WifiPasswordRow row)
        {
            if (!SuppressWifiPopupForTest && !ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            WifiPasswordDeleteResult res;
            try
            {
                res = _wifiPasswordService.MoveToRecycle(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowWifiError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowWifiWarning(res.ErrorMessage);
                return;
            }
            LastWifiMessageForTest = null;
            Reload();
        }

        private void DeleteWifiPasswordPermanently()
        {
            if (!_wifiPasswordMode || !_canRemove)
                return;
            WifiPasswordRow row = CurrentWifiPasswordRow();
            if (row == null)
                return;
            if (!CanDeletePermanently)
            {
                ShowWifiWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressWifiPopupForTest && !ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            WifiPasswordDeleteResult res;
            try
            {
                res = _wifiPasswordService.Delete(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowWifiError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowWifiWarning(res.ErrorMessage);
                return;
            }
            LastWifiMessageForTest = null;
            Reload();
        }

        private void RestoreWifiPasswordFromTrash()
        {
            if (!_wifiPasswordMode || !_canRemove || !_trashShown)
                return;
            WifiPasswordRow row = CurrentWifiPasswordRow();
            if (row == null)
                return;
            if (!SuppressWifiPopupForTest && !ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            WifiPasswordDeleteResult res;
            try
            {
                res = _wifiPasswordService.Restore(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowWifiError("Không khôi phục được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowWifiWarning(res.ErrorMessage);
                return;
            }
            LastWifiMessageForTest = null;
            Reload();
        }
    }
}
