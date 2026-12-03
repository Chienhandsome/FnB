using System;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hook kiểm thử cho luồng đặt tiền trước (<see cref="PhieuThuDialog"/>) trên <see cref="BookingEditDialog"/>.
    /// Tách riêng partial để không kéo dài thêm <c>BookingEditDialog.cs</c>.
    /// </summary>
    internal sealed partial class BookingEditDialog
    {
        internal FlatButton DepositButtonForTest { get { return _btnDeposit; } }
        internal Label DepositReceiptNoLabelForTest { get { return _lblReceiptNo; } }
        internal Label DepositAmountLabelForTest { get { return _lblDepositAmount; } }
        internal Func<PhieuThuDialog, DialogResult> DepositDialogOpenerForTest { get; set; }

        private DialogResult ShowDepositDialog(PhieuThuDialog dlg)
        {
            if (DepositDialogOpenerForTest != null)
                return DepositDialogOpenerForTest(dlg);
            return dlg.ShowDialog(this);
        }
    }
}
