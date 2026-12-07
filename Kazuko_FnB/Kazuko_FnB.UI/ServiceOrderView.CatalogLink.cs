using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    internal sealed partial class ServiceOrderView
    {
        internal LookupCombo CustomerComboForTest { get { return _cboCustomer; } }

        private void AttachCatalogLinks()
        {
            _cboCustomer.CatalogLink = CatalogLinks.Customers(_session, LoadCustomerLookupItems);
        }

        private IList<LookupItem> LoadCustomerLookupItems()
        {
            var customers = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            foreach (CustomerLookupItem c in _service.LoadCustomers())
                customers.Add(new LookupItem { Id = c.Id, Name = c.Name });
            return customers;
        }
    }
}
