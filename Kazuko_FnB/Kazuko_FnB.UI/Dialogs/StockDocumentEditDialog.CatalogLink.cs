using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class StockDocumentEditDialog
    {
        private void AttachCatalogLinks()
        {
            _supplier.CatalogLink = CatalogLinks.Suppliers(_session, LoadSupplierLookupItems);
            _exportEmployee.CatalogLink = CatalogLinks.Employees(_session, LoadEmployeeLookupItems);
            _importEmployee.CatalogLink = CatalogLinks.Employees(_session, LoadEmployeeLookupItems);
        }

        private IList<LookupItem> LoadSupplierLookupItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            if (_kind == StockDocumentKind.Export)
                items.AddRange(_formRepo.LoadAll(SupplierText.TableName));
            return items;
        }

        private IList<LookupItem> LoadEmployeeLookupItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            items.AddRange(_formRepo.LoadAll(EmployeeText.TableName));
            return items;
        }
    }
}
