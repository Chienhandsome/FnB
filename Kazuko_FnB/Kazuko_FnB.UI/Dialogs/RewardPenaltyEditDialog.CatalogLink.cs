using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class RewardPenaltyEditDialog
    {
        private void AttachCatalogLinks()
        {
            _employee.CatalogLink = CatalogLinks.Employees(_session, LoadEmployeeLookupItems);
        }

        private IList<LookupItem> LoadEmployeeLookupItems()
        {
            return _service.LoadActiveEmployees();
        }
    }
}
