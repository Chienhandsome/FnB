using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class RepairNoticeEditDialog
    {
        private void AttachCatalogLinks()
        {
            _employee.CatalogLink = CatalogLinks.Employees(_session, LoadEmployeeLookupItems);
        }

        private IList<LookupItem> LoadEmployeeLookupItems()
        {
            var employees = new List<LookupItem> { new LookupItem { Id = null, Name = "(Không chọn)" } };
            employees.AddRange(_service.LoadActiveEmployees());
            return employees;
        }
    }
}
