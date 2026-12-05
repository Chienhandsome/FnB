using System;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>Hóa đơn điện tử trong Quản lý bán hàng (docs/specs/hoa-don-dien-tu/giao-dien.md §5, nghiep-vu.md §6).</summary>
    internal sealed partial class SalesManageView
    {
        private void DoIssueEInvoice()
        {
            PaidBillListItem item = SelectedListBill();
            if (item == null)
            {
                ShowWarning(SalesManageConstants.SelectBillFirst);
                return;
            }
            if (SuppressPopup)
                return;
            EInvoiceIssueDialog.ShowFor(FindForm() ?? (System.Windows.Forms.IWin32Window)this, _session, item.Id);
        }

        /// <summary>
        /// Bill đã có HĐĐT Đã tạo/Thành công: cảnh báo trước khi sửa/hủy (không chặn). Trả false nếu người dùng thôi.
        /// Không có file HĐĐT hoặc không đọc được thì cho qua (không làm hỏng luồng bán hàng).
        /// </summary>
        private bool ConfirmEInvoiceChange(string billId)
        {
            EInvoiceRecord rec;
            try
            {
                rec = EInvoiceService.FindHoldingRecord(_session.DatabasePath, billId);
            }
            catch (Exception)
            {
                return true;
            }
            if (rec == null || (rec.Status != EInvoiceStatus.Created && rec.Status != EInvoiceStatus.Succeeded))
                return true;
            string number = string.IsNullOrEmpty(rec.InvoiceNumber) ? "(chưa cấp số)" : rec.Symbol + " số " + rec.InvoiceNumber;
            return Msg.Confirm(this, "Bill đã xuất hóa đơn điện tử " + number + "; sửa bill không tự sửa hóa đơn điện tử. "
                + "Phải lập hóa đơn điều chỉnh/thay thế trên trang nhà cung cấp." + Environment.NewLine + Environment.NewLine
                + "Tiếp tục?");
        }
    }
}
