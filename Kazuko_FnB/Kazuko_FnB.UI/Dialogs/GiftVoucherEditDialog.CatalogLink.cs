using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class GiftVoucherEditDialog
    {
        private void AttachCatalogLinks()
        {
            _group.CatalogLink = CatalogLinks.GiftVoucherGroups(_session, LoadGroupLookupItems);
            _partner.CatalogLink = CatalogLinks.Customers(_session, LoadPartnerLookupItems);
        }

        private IList<LookupItem> LoadPartnerLookupItems()
        {
            return _formRepo.LoadAll("DKHACHHANG");
        }

        private IList<LookupItem> LoadGroupLookupItems()
        {
            return _formRepo.LoadAll(GiftVoucherText.GroupTableName);
        }
    }
}
