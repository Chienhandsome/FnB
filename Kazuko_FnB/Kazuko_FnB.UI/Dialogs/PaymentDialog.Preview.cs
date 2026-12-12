using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class PaymentDialog
    {
        /// <summary>
        /// Hộp Thanh toán với một bill mẫu (125.000đ, Bàn 2) để chụp bằng <c>--render-screen preview.payment</c>.
        /// Bill không có trong CSDL; chỉ dùng để xem giao diện, không bấm thanh toán.
        /// </summary>
        internal static PaymentDialog CreateForPreview(UserSession session)
        {
            var svc = new TableService(session);
            var ctx = new PaymentDialogContext
            {
                Ok = true,
                PrimaryBillId = "preview_bill",
                PrimaryTableId = "preview_table",
                TotalBills = 125000m,
                ServerDate = DateTime.Now,
                Customers = svc.LoadCustomers(),
                BankAccounts = new List<LookupItem>(),
                Employees = svc.LoadEmployees()
            };
            ctx.Bills.Add(new PaymentBillSlice
            {
                BillId = "preview_bill",
                BillName = "Bàn 2",
                TableId = "preview_table",
                TableName = "Bàn 2",
                BatDau = DateTime.Now.AddMinutes(-45),
                OpenDate = DateTime.Now.AddMinutes(-45),
                TongCong = 125000m
            });
            return new PaymentDialog(svc, session, ctx) { SuppressPopup = true };
        }
    }
}
