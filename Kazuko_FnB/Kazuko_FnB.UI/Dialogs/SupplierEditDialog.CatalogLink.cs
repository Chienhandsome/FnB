using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class SupplierEditDialog
    {
        private void AttachCatalogLinks()
        {
            _group.CatalogLink = CatalogLinks.SupplierGroups(_session, LoadGroupLookupItems);
        }

        private IList<LookupItem> LoadGroupLookupItems()
        {
            return _formRepo.LoadAll(SupplierText.GroupTableName);
        }
    }
}
