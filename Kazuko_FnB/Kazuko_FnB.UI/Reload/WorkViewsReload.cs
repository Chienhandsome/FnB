using System;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    internal sealed partial class CatalogView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            Reload();
        }
    }

    internal sealed partial class DebtListView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            ReloadAll();
        }
    }

    internal sealed partial class LoyaltyView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            ReloadAll();
        }
    }

    internal sealed partial class InventoryView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            ReloadAll();
        }
    }

    internal sealed partial class BookingCalendarView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            Reload();
        }
    }

    internal sealed partial class TableMapView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            ReloadAll();
        }
    }

    internal sealed partial class OpeningStockView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            ReloadAll(true); // bỏ phần đang nhập, theo spec
        }
    }

    internal sealed partial class OpeningDebtView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            ReloadAll(true);
        }
    }

    internal sealed partial class PayrollView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            ReloadPeriods(null, true);
        }
    }

    internal sealed partial class SalesManageView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            string billId = _activeBillId;
            _isDirty = false;
            _pendingLogs.Clear();
            LoadLookups();
            ReloadBillList(billId);
            // Hóa đơn có trong danh sách thì ReloadBillList đã mở lại; chỉ mở ở đây khi nó bị lọc khỏi danh sách.
            if (!string.IsNullOrEmpty(billId) && !string.Equals(_activeBillId, billId, StringComparison.Ordinal))
                LoadBillIntoRightPane(billId);
        }
    }

    internal sealed partial class ServiceOrderView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            ReloadAll();
            if (_currentTable == null)
                return;
            if (_currentBill == null)
            {
                OnTableSelected(_currentTable);
                return;
            }
            // Chỉ đọc lại hóa đơn, không "chọn lại bàn" để không tính lại khuyến mãi.
            ServiceOrderHeader fresh = _service.LoadBill(_currentBill.Id);
            _currentBill = fresh != null && fresh.PaidFlag == 0 ? fresh : null;
            RenderCurrentBill();
        }
    }
}
