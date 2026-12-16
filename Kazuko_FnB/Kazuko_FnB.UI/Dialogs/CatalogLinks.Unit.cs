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
        /// <summary>Đơn vị tính: app gốc không có menu riêng, mở từ ô ĐVT; quyền theo Danh mục mặt hàng (spec danh-muc-don-vi-tinh §2, §3).</summary>
        public static LookupCatalogLink Units(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return new LookupCatalogLink
            {
                CatalogName = UnitText.Kind,
                CatalogKey = CatalogKeys.Unit,
                LoadItems = loadItems,
                OpenAdd = delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new UnitEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                OpenEdit = BindEdit(session, EditUnit),
                OpenCatalog = delegate(IWin32Window owner)
                {
                    UnitCatalogView.ShowCatalogDialog(owner, ResolveSession(session));
                },
                CanAdd = AppSession.Can(ProductText.FunctionName, RoleModes.Add),
                CanEdit = AppSession.Can(ProductText.FunctionName, RoleModes.Edit),
                CanView = AppSession.Can(ProductText.FunctionName, RoleModes.View),
                CanAddEvaluator = delegate { return AppSession.Can(ProductText.FunctionName, RoleModes.Add); },
                CanEditEvaluator = delegate { return AppSession.Can(ProductText.FunctionName, RoleModes.Edit); },
                CanViewEvaluator = delegate { return AppSession.Can(ProductText.FunctionName, RoleModes.View); }
            };
        }
    }
}
