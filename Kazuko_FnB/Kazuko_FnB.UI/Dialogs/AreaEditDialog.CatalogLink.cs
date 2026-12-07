using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class AreaEditDialog
    {
        internal LookupCombo WarehouseComboForTest { get { return _warehouse; } }
        internal LookupCombo IconComboForTest { get { return _icon; } }
        internal LookupCombo TemplateComboForTest { get { return _template; } }

        private void AttachCatalogLinks()
        {
            _warehouse.CatalogLink = CatalogLinks.Warehouses(_session, LoadWarehouseLookupItems);
        }

        private IList<LookupItem> LoadWarehouseLookupItems()
        {
            _warehouses = _formRepo.LoadAll(WarehouseText.TableName);
            return _warehouses;
        }
    }
}
