using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class ProductQuickAddDialog
    {
        private void AttachCatalogLinks()
        {
            _cboCommonGroup.CatalogLink = CatalogLinks.ProductGroups(null, LoadGroupLookupItems);
            _cboCommonUnit.CatalogLink = CatalogLinks.Units(null, LoadUnitLookupItems);
            _cboCommonBigUnit.CatalogLink = CatalogLinks.Units(null, LoadUnitLookupItems);
        }

        private IList<LookupItem> LoadUnitLookupItems()
        {
            _snapshot = _repo.LoadSnapshot();
            return _snapshot.ActiveUnits;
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
