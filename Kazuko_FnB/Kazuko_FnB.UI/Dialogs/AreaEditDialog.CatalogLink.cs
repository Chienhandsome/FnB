using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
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

        /// <summary>Khu vực mới: chọn sẵn biểu tượng "Table" (yeu-cau-14-12-toi.md #8; ô bàn vẽ bằng biểu tượng khu vực).</summary>
        private string DefaultIconIdForNew()
        {
            if (_icons == null)
                return null;
            foreach (AreaIconRow i in _icons)
                if (string.Equals((i.Name ?? "").Trim(), DefaultIcons.TableIconName, StringComparison.OrdinalIgnoreCase))
                    return i.Id;
            return null;
        }

        private IList<LookupItem> LoadWarehouseLookupItems()
        {
            _warehouses = _formRepo.LoadAll(WarehouseText.TableName);
            return _warehouses;
        }
    }
}
