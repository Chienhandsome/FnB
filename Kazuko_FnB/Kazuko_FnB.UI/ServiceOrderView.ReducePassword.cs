using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Hỏi mật khẩu giảm đồ ở Sử dụng dịch vụ (docs/specs/mat-khau-giam-do).</summary>
    internal sealed partial class ServiceOrderView
    {
        private bool TryObtainReducePassword(string subtitle, out string password)
        {
            return ReducePasswordDialog.TryObtain(this, subtitle, SuppressPopup, ShowWarning, out password);
        }

        // Đặt số lượng nhỏ hơn: quyền trước, mật khẩu sau (nghiep-vu §1).
        private void SetLowerQtyWithPassword(ServiceOrderLine line, decimal newQty)
        {
            UserSession authSession = ResolvePermissionSession(ServiceOrderConstants.FuncXoaGiamMon, "Xóa giảm món");
            if (authSession == null)
                return;
            string password;
            if (!TryObtainReducePassword("Đặt số lượng: " + line.ItemName, out password))
                return;
            ApplyMutationResult(_service.SetLineQty(_currentBill.Id, _currentTable.Id, line.Id, newQty, authSession, password), line.Id, true);
        }
    }
}
