using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class LoyaltyPointDialog
    {
        private void AttachCatalogLinks()
        {
            _customer.CatalogLink = CatalogLinks.Customers(_session, LoadCustomerLookupItems);
        }

        private IList<LookupItem> LoadCustomerLookupItems()
        {
            var items = new List<LookupItem>();
            List<CustomerLookupItem> list = _service.LoadCustomerLookup();
            foreach (CustomerLookupItem c in list)
            {
                if (c == null || string.IsNullOrEmpty(c.Id))
                    continue;
                string label = string.IsNullOrEmpty(c.Code) ? c.Name : (c.Name + " (" + c.Code + ")");
                items.Add(new LookupItem { Id = c.Id, Name = label });
            }
            return items;
        }
    }
}
