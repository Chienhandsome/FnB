using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class BookingEditDialog
    {
        internal LookupCombo CustomerComboForTest { get { return _customer; } }
        internal LookupCombo MethodComboForTest { get { return _method; } }
        internal LookupCombo PurposeComboForTest { get { return _purpose; } }

        private void AttachCatalogLinks()
        {
            _customer.CatalogLink = CatalogLinks.Customers(_session, LoadCustomerLookupItems);
            _method.CatalogLink = CatalogLinks.BookingMethods(_session, LoadBookingMethodLookupItems);
            _purpose.CatalogLink = CatalogLinks.BookingPurposes(_session, LoadBookingPurposeLookupItems);
        }

        private IList<LookupItem> LoadCustomerLookupItems()
        {
            return _formRepo.LoadAll("DKHACHHANG");
        }

        private IList<LookupItem> LoadBookingMethodLookupItems()
        {
            return _formRepo.LoadAll(CatalogKeys.BookingMethod);
        }

        private IList<LookupItem> LoadBookingPurposeLookupItems()
        {
            return _formRepo.LoadAll(CatalogKeys.BookingPurpose);
        }
    }
}
