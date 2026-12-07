using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class GiftVoucherEditDialog
    {
        private void AttachCatalogLinks()
        {
            _group.CatalogLink = CatalogLinks.GiftVoucherGroups(_session, LoadGroupLookupItems);
        }

        private IList<LookupItem> LoadGroupLookupItems()
        {
            return _formRepo.LoadAll(GiftVoucherText.GroupTableName);
        }
    }
}
