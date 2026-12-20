using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    // Báo cáo và màn xem: báo cáo SQL / mẫu chỉ chạy lại khi đã bấm Xem.
    internal sealed partial class BusinessResultView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            _reportController.ReloadKeepingUnchanged(ReloadAll);
        }
    }

    internal sealed partial class DailyActivityView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            _reportController.ReloadKeepingUnchanged(ReloadAll);
        }
    }

    internal sealed partial class ItemSalesView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            ReloadAll();
        }
    }

    internal sealed partial class RevenueReportView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            ReloadAll();
        }
    }

    internal sealed partial class OrderControlView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            ReloadData();
        }
    }

    internal sealed partial class CancelledBillView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            ReloadBills();
        }
    }

    internal sealed partial class FundBalanceView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            Reload();
        }
    }

    internal sealed partial class ActivityLogView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            bool was = _loading;
            _loading = true;
            try
            {
                ViewState.KeepCombos(this, LoadAccountDropdown);
            }
            finally
            {
                _loading = was;
            }
            ReloadCurrentMode();
        }
    }

    internal sealed partial class AutoReportView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            if (_loadedResult != null)
                ReloadAll();
            else if (!_accessDenied)
                RefreshLookupFilterLists();
        }
    }

    internal sealed partial class ReportSqlView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            if (_loadedResult != null)
            {
                _reportController.ReloadKeepingUnchanged(ReloadAll);
                return;
            }
            if (_accessDenied)
                return;
            foreach (FilterFieldEntry field in _filterFields)
                if (field.Definition.ControlType == SqlReportParamControl.Lookup)
                    LoadLookupCombo(field, true);
        }
    }
}
