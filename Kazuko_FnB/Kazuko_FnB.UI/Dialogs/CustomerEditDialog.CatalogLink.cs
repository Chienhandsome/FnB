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
            _province.CatalogLink = CatalogLinks.Provinces(_session, LoadProvinceLookupItems);
            _prepaidCard.CatalogLink = CatalogLinks.PrepaidCards(_session, LoadPrepaidCardLookupItems);
        }

        private IList<LookupItem> LoadGroupLookupItems()
        {
            return _service.LoadGroups();
        }

        private IList<LookupItem> LoadEmployeeLookupItems()
        {
            return _service.LoadEmployees();
        }

        // Giữ tỉnh khách đang có dù không còn hiện trong danh mục, để lưu lại không mất giá trị.
        private IList<LookupItem> LoadProvinceLookupItems()
        {
            return _service.LoadProvinces(_row == null ? null : _row.ProvinceId);
        }

        private IList<LookupItem> LoadPrepaidCardLookupItems()
        {
            return _service.LoadPrepaidCards();
        }
    }
}
