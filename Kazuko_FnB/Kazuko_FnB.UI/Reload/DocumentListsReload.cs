using System;

namespace Kazuko_FnB.UI
{
    // Các màn danh sách phiếu: đọc lại ô lọc (giữ mục đang chọn) rồi nạp lưới.
    internal sealed partial class PurchaseListView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            _loading = true;
            try
            {
                ViewState.KeepCombos(this, LoadFilterLookups);
            }
            finally
            {
                _loading = false;
            }
            Reload();
        }
    }

    internal sealed partial class StockDocumentListView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            _loading = true;
            try
            {
                ViewState.KeepCombos(this, LoadFilterLookups);
            }
            finally
            {
                _loading = false;
            }
            Reload();
        }
    }

    internal sealed partial class StockTakeListView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            _loading = true;
            try
            {
                ViewState.KeepCombos(this, LoadFilterLookups);
            }
            finally
            {
                _loading = false;
            }
            Reload();
        }
    }

    internal sealed partial class SalaryAdvanceListView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            _loading = true;
            try
            {
                ViewState.KeepCombos(this, LoadFilterLookups);
            }
            finally
            {
                _loading = false;
            }
            Reload();
        }
    }

    internal sealed partial class VoucherListView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            _loading = true;
            try
            {
                ViewState.KeepCombos(this, LoadStoreLookup);
            }
            finally
            {
                _loading = false;
            }
            Reload();
        }
    }

    internal sealed partial class QuoteListView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            _loading = true;
            try
            {
                ViewState.KeepCombos(this, LoadCustomerLookup);
            }
            finally
            {
                _loading = false;
            }
            Reload();
        }
    }

    internal sealed partial class BookingListView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            _loading = true;
            try
            {
                ViewState.KeepCombos(this, () => _customer.SetItems(_formRepo.LoadAll("DKHACHHANG")));
            }
            finally
            {
                _loading = false;
            }
            ReloadTree(SelectedFolderId()); // dựng lại cây rồi nạp lưới
        }
    }
}
