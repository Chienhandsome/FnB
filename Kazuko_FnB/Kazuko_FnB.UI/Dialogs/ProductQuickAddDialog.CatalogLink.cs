using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class ProductQuickAddDialog
    {
        private void AttachCatalogLinks()
        {
            _cboCommonGroup.CatalogLink = CatalogLinks.ProductGroups(null, LoadGroupLookupItems);
        }

        private IList<LookupItem> LoadGroupLookupItems()
        {
            _snapshot = _repo.LoadSnapshot();
            var items = new List<LookupItem>(_snapshot.ActiveGroups.Count);
            foreach (ProductGroupRow g in _snapshot.ActiveGroups)
                items.Add(new LookupItem { Id = g.Id, Name = g.Name });
            return items;
        }
    }
}
