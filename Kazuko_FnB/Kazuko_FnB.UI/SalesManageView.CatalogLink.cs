using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    internal sealed partial class SalesManageView
    {
        private void AttachCatalogLinks()
        {
            _cboCustomer.CatalogLink = CatalogLinks.Customers(_session, LoadCustomerLookupItems);
        }

        private IList<LookupItem> LoadCustomerLookupItems()
        {
            _customers = _tableService.LoadCustomers();
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            foreach (CustomerLookupItem c in _customers)
                items.Add(new LookupItem { Id = c.Id, Name = c.Name });
            return items;
        }
    }
}
