using System;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.CustomerDisplay
{
    /// <summary>
    /// Nguồn trạng thái thanh toán dùng chung cho hộp thanh toán desktop (<see cref="PaymentDialog"/>)
    /// và hộp thanh toán cảm ứng (<see cref="Touch.TouchPaymentDialog"/>) khi gắn <see cref="CustomerDisplayPaymentBinder"/>.
    /// </summary>
    internal interface ICustomerDisplayPaymentSource
    {
        event EventHandler<PaymentDisplayState> DisplayStateChanged;
        PaymentDisplayState GetCurrentDisplayState();
    }
}
