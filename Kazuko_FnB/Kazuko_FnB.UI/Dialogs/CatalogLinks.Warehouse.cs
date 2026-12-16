using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    internal static partial class CatalogLinks
    {
        /// <summary>Kho hàng: mở cùng hộp gọn <see cref="WarehouseCatalogView"/> như menu KHO HÀNG &gt; Danh mục kho hàng.</summary>
        public static LookupCatalogLink Warehouses(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return new LookupCatalogLink
            {
                CatalogName = WarehouseText.Kind,
                CatalogKey = CatalogKeys.Warehouse,
                LoadItems = loadItems,
                OpenAdd = delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new WarehouseEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                OpenEdit = BindEdit(session, EditWarehouse),
                OpenCatalog = delegate(IWin32Window owner)
                {
                    WarehouseCatalogView.ShowCatalogDialog(owner, ResolveSession(session));
                },
                CanAdd = WarehouseRules.CanCurrent(RoleModes.Add),
                CanEdit = WarehouseRules.CanCurrent(RoleModes.Edit),
                CanView = WarehouseRules.CanCurrent(RoleModes.View),
                CanAddEvaluator = delegate { return WarehouseRules.CanCurrent(RoleModes.Add); },
                CanEditEvaluator = delegate { return WarehouseRules.CanCurrent(RoleModes.Edit); },
                CanViewEvaluator = delegate { return WarehouseRules.CanCurrent(RoleModes.View); }
            };
        }
    }
}
