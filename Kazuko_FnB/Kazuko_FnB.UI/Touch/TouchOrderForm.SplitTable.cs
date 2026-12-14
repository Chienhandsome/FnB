using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Nút "Tách bàn" màn cảm ứng (docs/specs/tach-ban.md §2): chọn bàn đích rồi hộp Tách món, cùng service với desktop.</summary>
    internal sealed partial class TouchOrderForm
    {
        private readonly TouchButton _btnSplitTable = new TouchButton { Text = "Tách bàn" };

        internal TouchButton SplitTableButtonForTest { get { return _btnSplitTable; } }

        private void DoSplitTable()
        {
            if (_bill == null || _table == null)
            {
                ShowWarning(ServiceOrderConstants.SelectTableFirst);
                return;
            }
            if (!string.IsNullOrEmpty(_bill.GroupGuid))
            {
                ShowWarning(SplitTableText.GroupBlocked);
                return;
            }
            if (_bill.TempPrintCount > 0 && !SystemConfig.ChoPhepThayDoiHoaDonSauKhiInTamTinh)
            {
                ShowWarning(ServiceTransferConstants.TableTempPrintedBlocked);
                return;
            }
            UserSession authSession = ResolvePermissionSession(ServiceOrderConstants.FuncChuyenMatHang, "Tách bàn");
            if (authSession == null)
                return;
            string password;
            if (!TryObtainReducePassword("Tách bàn: " + _table.Name, out password))
                return;

            ServiceTableInfo target = TouchTablePickerDialog.Ask(
                this, _service, TableTransferMode.SplitTable, _table.Id, _table.Name, SuppressPopup);
            if (target == null || SuppressPopup)
                return;

            List<SplitLinePick> picks;
            using (var dlg = new SplitTableDialog(_bill, _table.Name, target.Name))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;
                picks = dlg.Picks;
            }

            var req = new SplitTableRequest
            {
                SourceBillId = _bill.Id,
                SourceTableId = _table.Id,
                TargetTableId = target.Id,
                ReducePassword = password
            };
            req.Lines.AddRange(picks);
            TableTransferResult res = _service.SplitTable(req, authSession);
            LastTransferResultForTest = res;
            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }

            bool sourceGone = res.SourceBill == null || res.SourceBill.PaidFlag != 0
                || !string.Equals(res.SourceBill.TableId, _table.Id, System.StringComparison.Ordinal);
            if (sourceGone)
            {
                SwitchToTransferredTable(res.TargetTableId ?? target.Id, res.TargetBill);
                return;
            }
            _bill = res.SourceBill;
            _selectedLineId = null;
            RenderBill();
        }
    }
}
