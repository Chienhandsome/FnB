using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần chọn/bỏ chọn/thêm/sửa khách hàng từ ô KHÁCH HÀNG trên màn gọi món cảm ứng
    /// (khach-hang-tru-diem.md §2, §3, §8.1). Gắn/bỏ khách đi qua TableService.UpdateBillMeta,
    /// giữ nguyên số khách và ghi chú hiện có, không tự áp giảm giá theo nhóm khách.
    /// </summary>
    internal sealed partial class TouchOrderForm
    {
        internal Label CustomerCapLabelForTest { get { return _lblCustomerCap; } }
        internal Label CustomerValLabelForTest { get { return _lblCustomerVal; } }

        internal void TriggerCustomerTapForTest()
        {
            ClearLineSelection();
            DoSelectCustomer();
        }

        private void WireCustomerEvents()
        {
            _lblCustomerCap.Cursor = Cursors.Hand;
            _lblCustomerVal.Cursor = Cursors.Hand;
            _lblCustomerCap.Click += delegate { ClearLineSelection(); DoSelectCustomer(); };
            _lblCustomerVal.Click += delegate { ClearLineSelection(); DoSelectCustomer(); };
        }

        private void DoSelectCustomer()
        {
            if (_bill == null || string.IsNullOrEmpty(_bill.Id) || _table == null)
            {
                ShowWarning(ServiceOrderConstants.SelectTableFirst);
                return;
            }
            if (_bill.PaidFlag != 0)
            {
                ShowWarning(ServiceOrderConstants.BillAlreadyPaid);
                return;
            }

            TouchCustomerPickResult pick = TouchCustomerSearchDialog.Ask(
                this,
                _session,
                _service,
                _bill.CustomerId,
                SuppressPopup);

            if (pick == null)
                return;

            if (pick.Action == TouchCustomerPickAction.Cancel)
            {
                if (pick.CustomerEdited)
                {
                    ServiceOrderHeader refreshed = _service.LoadBill(_bill.Id);
                    if (refreshed != null)
                        _bill = refreshed;
                    RenderBill();
                }
                return;
            }

            string targetCustomerId = pick.Action == TouchCustomerPickAction.Clear
                ? null
                : pick.CustomerId;

            ServiceOpResult res = _service.UpdateBillMeta(
                _bill.Id,
                _table.Id,
                targetCustomerId,
                Math.Max(1, _bill.GuestCount),
                _bill.Note ?? "");
            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }

            _bill = res.Bill;
            RenderBill();
        }
    }
}
