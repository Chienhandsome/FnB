using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class EmployeeEditDialog
    {
        private void AttachCatalogLinks()
        {
            _shift.CatalogLink = CatalogLinks.Shifts(_session, LoadShiftLookupItems);
        }

        private IList<LookupItem> LoadShiftLookupItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = null, Name = "(Không chọn)" } };
            items.AddRange(_service.LoadActiveShifts());
            return items;
        }
    }
}
