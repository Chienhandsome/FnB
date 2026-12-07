using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class WifiPasswordEditDialog
    {
        private void AttachCatalogLinks()
        {
            _group.CatalogLink = CatalogLinks.WifiGroups(_session, LoadGroupLookupItems);
        }

        private IList<LookupItem> LoadGroupLookupItems()
        {
            var groups = new List<LookupItem> { new LookupItem { Id = null, Name = "(Không chọn)" } };
            foreach (WifiGroupRow g in _groupService.LoadAll())
                groups.Add(new LookupItem { Id = g.Id, Name = g.Name ?? "" });
            return groups;
        }
    }
}
