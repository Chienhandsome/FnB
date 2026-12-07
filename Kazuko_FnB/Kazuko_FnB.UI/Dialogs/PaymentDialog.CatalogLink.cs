using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class PaymentDialog
    {
        internal LookupCombo EmployeeComboForTest { get { return _cboEmployee; } }

        private void AttachCatalogLinks()
        {
            _cboCustomer.CatalogLink = CatalogLinks.Customers(_session, LoadCustomerLookupItems);
            _cboEmployee.CatalogLink = CatalogLinks.Employees(_session, LoadEmployeeLookupItems);
        }

        private IList<LookupItem> LoadCustomerLookupItems()
        {
            List<CustomerLookupItem> customers = _service.LoadCustomers();
            _ctx.Customers = customers;
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            foreach (CustomerLookupItem c in customers)
                items.Add(new LookupItem { Id = c.Id, Name = c.Name });
            return items;
        }

        private IList<LookupItem> LoadEmployeeLookupItems()
        {
            List<LookupItem> employees = _service.LoadEmployees();
            _ctx.Employees = employees;
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            items.AddRange(employees);
            return items;
        }
    }
}
