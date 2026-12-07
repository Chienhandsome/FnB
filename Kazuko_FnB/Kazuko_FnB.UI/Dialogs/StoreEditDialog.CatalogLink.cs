using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class StoreEditDialog
    {
        private void AttachCatalogLinks()
        {
            _warehouse.CatalogLink = CatalogLinks.Warehouses(_session, LoadWarehouseLookupItems);
        }

        private IList<LookupItem> LoadWarehouseLookupItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = null, Name = "(Không chọn)" } };
            items.AddRange(_service.LoadActiveWarehouses());
            return items;
        }
    }
}
