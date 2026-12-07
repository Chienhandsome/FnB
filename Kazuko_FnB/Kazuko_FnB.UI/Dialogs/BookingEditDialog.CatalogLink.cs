using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class BookingEditDialog
    {
        internal LookupCombo CustomerComboForTest { get { return _customer; } }

        private void AttachCatalogLinks()
        {
            _customer.CatalogLink = CatalogLinks.Customers(_session, LoadCustomerLookupItems);
        }

        private IList<LookupItem> LoadCustomerLookupItems()
        {
            return _formRepo.LoadAll("DKHACHHANG");
        }
    }
}
