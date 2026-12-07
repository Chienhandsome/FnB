using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class WarehouseEditDialog
    {
        private void AttachCatalogLinks()
        {
            _store.CatalogLink = CatalogLinks.Stores(_session, LoadStoreLookupItems);
        }

        private IList<LookupItem> LoadStoreLookupItems()
        {
            _stores = _formRepo.LoadAll(StoreText.TableName);
            return _stores;
        }
    }
}
