using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class StockDocumentEditDialog
    {
        private void AttachCatalogLinks()
        {
            _sourceWarehouse.CatalogLink = CatalogLinks.Warehouses(_session, LoadWarehouseLookupItems);
            _destWarehouse.CatalogLink = CatalogLinks.Warehouses(_session, LoadWarehouseLookupItems);
            _supplier.CatalogLink = CatalogLinks.Suppliers(_session, LoadSupplierLookupItems);
            _exportEmployee.CatalogLink = CatalogLinks.Employees(_session, LoadEmployeeLookupItems);
            _importEmployee.CatalogLink = CatalogLinks.Employees(_session, LoadEmployeeLookupItems);
        }

        private IList<LookupItem> LoadWarehouseLookupItems()
        {
            _warehouses = _service.LoadAllowedWarehouses();
            var items = new List<LookupItem>(_warehouses.Count);
            foreach (WarehouseRow w in _warehouses)
                items.Add(new LookupItem { Id = w.Id, Name = w.Name });
            return items;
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
