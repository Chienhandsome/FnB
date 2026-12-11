using System.Collections.Generic;
using Kazuko_FnB.Data;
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
            return _formRepo.LoadAll(CatalogKeys.CustomerGroup);
        }

        private IList<LookupItem> LoadEmployeeLookupItems()
        {
            return _formRepo.LoadAll(EmployeeText.TableName);
        }

        // Giữ tỉnh khách đang có dù không còn hiện trong danh mục, để lưu lại không mất giá trị.
        private IList<LookupItem> LoadProvinceLookupItems()
        {
            return new ProvinceRepository(_databasePath).LoadLookup(_row == null ? null : _row.ProvinceId);
        }

        private string DefaultProvinceId()
        {
            try
            {
                return new ProvinceRepository(_databasePath).LoadDefaultId();
            }
            catch (DataAccessException)
            {
                return null;
            }
        }

        private IList<LookupItem> LoadPrepaidCardLookupItems()
        {
            return _formRepo.LoadAll(PrepaidCardText.TableName);
        }
    }
}
