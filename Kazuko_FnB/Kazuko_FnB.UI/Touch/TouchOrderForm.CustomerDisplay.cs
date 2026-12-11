using System;
using System.Collections.Generic;
using System.Diagnostics;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.UI.CustomerDisplay;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Kết nối màn gọi món cảm ứng <see cref="TouchOrderForm"/> với màn hình phụ và cây hiển thị giá cổng COM:
    /// - Thêm/sửa/xóa món, giảm giá chỉ đẩy ra cây hiển thị giá (KHÔNG đẩy bill lên màn hình phụ).
    /// - Bấm Thanh toán gắn <see cref="CustomerDisplayPaymentBinder"/> dùng chung với desktop để quản lý Bill → Cảm ơn / Chờ.
    /// Mọi lỗi bị nuốt và ghi Trace, không bao giờ chặn bán hàng.
    /// </summary>
    internal sealed partial class TouchOrderForm
    {
        private CustomerDisplayPaymentBinder BindPaymentCustomerDisplay(
            TouchPaymentDialog dlg,
            PaymentDialogContext ctx,
            ServiceOrderHeader currentBill)
        {
            var preloaded = new List<ServiceOrderHeader>();
            if (currentBill != null)
                preloaded.Add(currentBill);
            return CustomerDisplayPaymentBinder.Bind(dlg, ctx, preloaded, _service, _session.DatabasePath);
        }

        private void NotifyPoleDisplayItemAdded(
            ServiceMenuItem item,
            decimal qty,
            decimal? customPrice,
            string customName)
        {
            if (!_canViewPrice || _bill == null || item == null)
                return;
            try
            {
                string name = !string.IsNullOrWhiteSpace(customName) ? customName.Trim() : (item.Name ?? "");
                decimal price = customPrice.HasValue
                    ? customPrice.Value
                    : OrderCalculator.ResolveAreaPrice(item, _bill.PriceLevelId);
                decimal amount = qty * price;
                PoleDisplayWriter.Current.NotifyItemAdded(name, qty, price, amount, _bill.TongCong);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("TouchOrderForm.NotifyPoleDisplayItemAdded failed: " + ex.Message);
            }
        }

        private void NotifyPoleDisplayBillTotal()
        {
            if (!_canViewPrice || _bill == null)
                return;
            try
            {
                PoleDisplayWriter.Current.NotifyBillTotalChanged(_bill.TongCong);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("TouchOrderForm.NotifyPoleDisplayBillTotal failed: " + ex.Message);
            }
        }
    }
}
