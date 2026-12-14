using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Nút "Tách bàn" (docs/specs/tach-ban.md §2): chọn bàn đích (trống hoặc có khách) rồi chọn SL tách từng dòng.</summary>
    internal sealed partial class ServiceOrderView
    {
        private readonly FlatButton _btnSplitTable = new FlatButton { Text = "Tách bàn" };

        internal FlatButton SplitTableButtonForTest { get { return _btnSplitTable; } }

        private void WireSplitTable()
        {
            _btnSplitTable.Click += delegate { DoSplitTable(); };
        }

        private void DoSplitTable()
        {
            if (_currentBill == null || _currentTable == null)
            {
                ShowWarning(ServiceOrderConstants.SelectTableFirst);
                return;
            }
            if (!string.IsNullOrEmpty(_currentBill.GroupGuid))
            {
                ShowWarning(SplitTableText.GroupBlocked);
                return;
            }
            if (_currentBill.TempPrintCount > 0 && !SystemConfig.ChoPhepThayDoiHoaDonSauKhiInTamTinh)
            {
                ShowWarning(ServiceTransferConstants.TableTempPrintedBlocked);
                return;
            }
            UserSession authSession = ResolvePermissionSession(ServiceOrderConstants.FuncChuyenMatHang, "Tách bàn");
            if (authSession == null)
                return;
            string password;
            if (!TryObtainReducePassword("Tách bàn: " + _currentTable.Name, out password))
                return;
            if (SuppressPopup)
                return;

            ServiceTableInfo target;
            List<ServiceAreaInfo> areas = _service.LoadAreas();
            List<ServiceTableInfo> tables = _service.LoadTables();
            using (var dlg = new MoveMergeTableDialog(TableTransferMode.SplitTable, _currentTable.Id, _currentTable.Name, areas, tables))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK || dlg.SelectedTargetTable == null)
                    return;
                target = dlg.SelectedTargetTable;
            }

            List<SplitLinePick> picks;
            using (var dlg = new SplitTableDialog(_currentBill, _currentTable.Name, target.Name))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;
                picks = dlg.Picks;
            }

            FlushAutoKitchenPrintIfPending();
            var req = new SplitTableRequest
            {
                SourceBillId = _currentBill.Id,
                SourceTableId = _currentTable.Id,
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

            // Tách hết thì bàn gốc về trống: đi theo bàn đích như Chuyển/Gộp bàn; còn món thì ở lại bàn gốc.
            bool sourceGone = res.SourceBill == null || res.SourceBill.PaidFlag != 0
                || !string.Equals(res.SourceBill.TableId, _currentTable.Id, System.StringComparison.Ordinal);
            if (sourceGone)
            {
                RefreshAfterTableSwitch(target.Id, res.TargetBill);
                return;
            }
            _currentBill = res.SourceBill;
            _tableMap.ReloadAll();
            _tableMap.SelectTableVisual(_currentTable.Id);
            RenderCurrentBill();
        }
    }
}
