using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class StockTakeEditDialog
    {
        private void AttachCatalogLinks()
        {
            _warehouse.CatalogLink = CatalogLinks.Warehouses(_session, LoadWarehouseLookupItems);
        }

        private IList<LookupItem> LoadWarehouseLookupItems()
        {
            _warehouses = _service.LoadAllowedWarehouses();
            var items = new List<LookupItem>(_warehouses.Count);
            foreach (WarehouseRow w in _warehouses)
                items.Add(new LookupItem { Id = w.Id, Name = w.Name });
            return items;
        }
    }
}
