using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class CustomerEditDialog
    {
        private void AttachCatalogLinks()
        {
            _group.CatalogLink = CatalogLinks.CustomerGroups(_session, LoadGroupLookupItems);
            _employee.CatalogLink = CatalogLinks.Employees(_session, LoadEmployeeLookupItems);
            _prepaidCard.CatalogLink = CatalogLinks.PrepaidCards(_session, LoadPrepaidCardLookupItems);
        }

        private IList<LookupItem> LoadGroupLookupItems()
        {
            return _formRepo.LoadAll(CatalogKeys.CustomerGroup);
        }

        private IList<LookupItem> LoadEmployeeLookupItems()
        {
            return _formRepo.LoadAll(EmployeeText.TableName);
        }

        private IList<LookupItem> LoadPrepaidCardLookupItems()
        {
            return _formRepo.LoadAll(PrepaidCardText.TableName);
        }
    }
}
