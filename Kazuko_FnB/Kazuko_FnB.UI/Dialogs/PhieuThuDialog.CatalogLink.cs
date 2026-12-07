using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Thanh chân Thêm / Tải / Danh mục cho 6 ô chọn của phiếu thu/chi
    /// (spec docs/specs/combo-chan-them-tai-danh-muc/anh-xa-combo.md). Nút Tải nạp lại đúng như lúc mở hộp.
    /// </summary>
    internal sealed partial class PhieuThuDialog
    {
        private Dictionary<string, string> _lookupTables;

        private void AttachCatalogLinks()
        {
            _employee.CatalogLink = CatalogLinks.Employees(_session, delegate { return LoadLookupItemsOrEmpty("lueDNHANVIENID"); });
            _customer.CatalogLink = CatalogLinks.Customers(_session, delegate { return LoadLookupItemsOrEmpty("lueDKHACHHANGID"); });
            _supplier.CatalogLink = CatalogLinks.Suppliers(_session, delegate { return LoadLookupItemsOrEmpty("lueDNHACUNGCAPID"); });
            _bank.CatalogLink = CatalogLinks.BankAccounts(_session, delegate { return LoadLookupItemsOrEmpty("lueDTAIKHOANNGANHANGID"); });
            _store.CatalogLink = CatalogLinks.Stores(_session, delegate { return LoadLookupItemsOrEmpty("lueDCUAHANGID"); });
            _reason.CatalogLink = CatalogLinks.CashReasons(_session, delegate { return LoadLookupItemsOrEmpty("lueDLYDOTHUCHIID"); });
        }

        private IList<LookupItem> LoadLookupItemsOrEmpty(string editorName)
        {
            return LoadLookupItems(editorName) ?? new List<LookupItem>();
        }

        /// <summary>Danh sách của một ô chọn theo layout; null khi ô không gắn bảng danh mục.</summary>
        private IList<LookupItem> LoadLookupItems(string editorName)
        {
            if (string.Equals(editorName, "lueDLYDOTHUCHIID", StringComparison.OrdinalIgnoreCase))
            {
                return _kind == VoucherKind.Expense
                    ? _repo.LoadExpenseReasons()
                    : _repo.LoadIncomeReasons();
            }
            if (string.Equals(editorName, "lueDCUAHANGID", StringComparison.OrdinalIgnoreCase) && !_session.IsAdmin)
                return _repo.LoadStoresOfUser(_session.UserId);

            FieldMap map = _form.MapOf(editorName);
            string table;
            if (map == null || _lookupTables == null || !_lookupTables.TryGetValue(map.DataField, out table))
                return null;
            return _repo.LoadAll(table);
        }
    }
}
