using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class QuoteEditDialog
    {
        private void AttachCatalogLinks()
        {
            _customer.CatalogLink = CatalogLinks.Customers(_session, LoadCustomerLookupItems);
        }

        private IList<LookupItem> LoadCustomerLookupItems()
        {
            var customers = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            customers.AddRange(_formRepo.LoadAll("DKHACHHANG"));
            return customers;
        }
    }
}
