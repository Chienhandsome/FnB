using System;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Làm tươi sơ đồ bàn và bill đang hiển thị trên desktop khi điện thoại/iPad thay đổi bàn qua Order từ xa (nghiep-vu.md §9).
    /// </summary>
    internal sealed partial class ServiceOrderView
    {
        private void AttachRemoteSync()
        {
            RemoteOrderHost.TableChanged += OnRemoteTableChanged;
        }

        private void DetachRemoteSync()
        {
            RemoteOrderHost.TableChanged -= OnRemoteTableChanged;
        }

        private void OnRemoteTableChanged(string tableId)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || Disposing)
                        return;
                    ApplyRemoteTableChanged(tableId);
                });
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void ApplyRemoteTableChanged(string tableId)
        {
            _tableMap.RefreshTablesQuietly();
            if (_currentTable == null || string.IsNullOrEmpty(tableId))
                return;
            if (!string.Equals(_currentTable.Id, tableId, StringComparison.Ordinal))
                return;

            ServiceTableInfo freshTable = _tableMap.FindTable(tableId);
            if (freshTable == null && IsMilkTeaEnabled && TableService.IsCounterArea(_currentTable.AreaId))
                freshTable = _service.LoadCounterTable(tableId);
            if (freshTable != null)
                _currentTable = freshTable;

            ServiceOrderLine selected = SelectedParentLine();
            string keepLineId = selected != null ? selected.Id : null;

            string activeBillId = freshTable != null ? freshTable.ActiveBillId : null;
            _currentBill = !string.IsNullOrEmpty(activeBillId) ? _service.LoadBill(activeBillId) : null;
            RenderCurrentBill(keepLineId);
        }
    }
}
