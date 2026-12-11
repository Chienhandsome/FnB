using System;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.CustomerDisplay;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Nguồn trạng thái hiển thị của hộp thanh toán cảm ứng <see cref="TouchPaymentDialog"/>
    /// để gắn dùng chung <see cref="CustomerDisplayPaymentBinder"/> như hộp thanh toán desktop.
    /// Lấy đúng giá trị hộp cảm ứng đang tính (không tính lại bằng công thức riêng).
    /// </summary>
    internal sealed partial class TouchPaymentDialog : ICustomerDisplayPaymentSource
    {
        public event EventHandler<PaymentDisplayState> DisplayStateChanged;

        public PaymentDisplayState GetCurrentDisplayState()
        {
            return new PaymentDisplayState
            {
                NetDue = CurrentNetDue(),
                OldDebt = _ctx.InitialCustomerState != null ? _ctx.InitialCustomerState.OldDebt : 0m,
                // Hộp thanh toán cảm ứng hiện chưa có ô Chuyển khoản riêng (PaymentRequest.Transfer luôn = 0m, chỉ có Thẻ ATM/Visa).
                TransferAmount = 0m,
                BankAccountId = SystemConfig.CoThanhToanThe ? (_selectedAccountId ?? "") : ""
            };
        }

        private void RaiseDisplayStateChanged()
        {
            EventHandler<PaymentDisplayState> h = DisplayStateChanged;
            if (h != null)
            {
                try { h(this, GetCurrentDisplayState()); }
                catch { }
            }
        }
    }
}
