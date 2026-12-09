using System;
using System.Collections.Generic;
using System.Diagnostics;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.UI.CustomerDisplay;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Kết nối quầy <see cref="ServiceOrderView"/> với màn hình phụ và cây hiển thị giá cổng COM:
    /// - Thêm/sửa/xóa món, giảm giá chỉ đẩy ra cây hiển thị giá (KHÔNG đẩy bill lên màn hình phụ).
    /// - Bấm Thanh toán / Thanh toán chung gắn <see cref="CustomerDisplayPaymentBinder"/> để quản lý Bill → Cảm ơn / Chờ.
    /// </summary>
    internal sealed partial class ServiceOrderView
    {
        private CustomerDisplayPaymentBinder BindPaymentCustomerDisplay(
            PaymentDialog dlg,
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
            if (!_canViewPrice || _currentBill == null || item == null)
                return;
            try
            {
                string name = !string.IsNullOrWhiteSpace(customName) ? customName.Trim() : (item.Name ?? "");
                decimal price = customPrice.HasValue
                    ? customPrice.Value
                    : OrderCalculator.ResolveAreaPrice(item, _currentBill.PriceLevelId);
                decimal amount = qty * price;
                PoleDisplayWriter.Instance.NotifyItemAdded(name, qty, price, amount, _currentBill.TongCong);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("NotifyPoleDisplayItemAdded failed: " + ex.Message);
            }
        }

        private void NotifyPoleDisplayBillTotal()
        {
            if (!_canViewPrice || _currentBill == null)
                return;
            try
            {
                PoleDisplayWriter.Instance.NotifyBillTotalChanged(_currentBill.TongCong);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("NotifyPoleDisplayBillTotal failed: " + ex.Message);
            }
        }
    }
}
