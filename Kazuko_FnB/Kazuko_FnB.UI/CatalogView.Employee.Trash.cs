using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>Thùng rác nhân viên trên <see cref="CatalogView"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    internal sealed partial class CatalogView
    {
        private void ReloadEmployeeRowsForTrash()
        {
            _employeeRows = _trashShown
                ? _employeeService.LoadRecycledEmployees()
                : _employeeService.LoadActiveGridItems();
            _total = _employeeRows.Count;
            BuildEmployeeTable();
        }

        private void MoveEmployeeToTrash(EmployeeRow row)
        {
            if (!SuppressEmployeePopupForTest && !ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            EmployeeDeleteResult res;
            try
            {
                res = _employeeService.MoveToRecycle(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowEmployeeWarning("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowEmployeeWarning(res.ErrorMessage);
                return;
            }
            LastEmployeeMessageForTest = null;
            Reload();
        }

        private void DeleteEmployeePermanently()
        {
            if (!_employeeMode || !_canRemove)
                return;
            EmployeeRow row = CurrentEmployeeRow();
            if (row == null)
                return;
            if (!CanDeletePermanently)
            {
                ShowEmployeeWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressEmployeePopupForTest && !ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            EmployeeDeleteResult res;
            try
            {
                res = _employeeService.Delete(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowEmployeeWarning("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowEmployeeWarning(res.ErrorMessage);
                return;
            }
            LastEmployeeMessageForTest = null;
            Reload();
        }

        private void RestoreEmployeeFromTrash()
        {
            if (!_employeeMode || !_canRemove || !_trashShown)
                return;
            EmployeeRow row = CurrentEmployeeRow();
            if (row == null)
                return;
            if (!SuppressEmployeePopupForTest && !ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            EmployeeDeleteResult res;
            try
            {
                res = _employeeService.Restore(row.Id);
            }
            catch (DataAccessException ex)
            {
                ShowEmployeeWarning("Không khôi phục được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowEmployeeWarning(res.ErrorMessage);
                return;
            }
            LastEmployeeMessageForTest = null;
            Reload();
        }
    }
}
