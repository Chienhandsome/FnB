using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class RoomEditDialog
    {
        internal LookupCombo AreaComboForTest { get { return _area; } }
        internal LookupCombo GroupComboForTest { get { return _group; } }
        internal LookupCombo TypeComboForTest { get { return _type; } }
        internal LookupCombo PriceListComboForTest { get { return _priceList; } }

        private void AttachCatalogLinks()
        {
            _area.CatalogLink = CatalogLinks.Areas(_session, LoadAreaLookupItems);
            _type.CatalogLink = CatalogLinks.RoomTypes(_session, LoadTypeLookupItems);
        }

        private IList<LookupItem> LoadTypeLookupItems()
        {
            _types = _formRepo.LoadAll(CatalogKeys.RoomType);
            return _types;
        }

        private IList<LookupItem> LoadAreaLookupItems()
        {
            _areas = _areaRepo.LoadAll();
            var items = new List<LookupItem>(_areas.Count);
            foreach (AreaRow a in _areas)
                items.Add(new LookupItem { Id = a.Id, Name = a.Name });
            return items;
        }
    }
}
