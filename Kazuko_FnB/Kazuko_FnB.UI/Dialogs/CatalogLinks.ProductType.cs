using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    internal static partial class CatalogLinks
    {
        /// <summary>Loại mặt hàng: app gốc không có menu riêng, mở từ ô Khác của hộp mặt hàng; quyền theo Danh mục mặt hàng (spec loai-mat-hang-khac §2).</summary>
        public static LookupCatalogLink ProductTypes(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return new LookupCatalogLink
            {
                CatalogName = ProductTypeText.Kind,
                CatalogKey = ProductTypeText.TableName,
                LoadItems = loadItems,
                OpenAdd = delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new ProductTypeEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                OpenCatalog = delegate(IWin32Window owner)
                {
                    CatalogHostDialog.ShowForControl(
                        owner,
                        delegate { return new ProductTypeCatalogView(ResolveSession(session)); },
                        ProductTypeText.CatalogTitle,
                        delegate(Control view, ThemeTokens theme)
                        {
                            var typeView = view as ProductTypeCatalogView;
                            if (typeView != null)
                                typeView.ApplyTheme(theme);
                        },
                        ProductTypeText.CatalogSubtitle);
                },
                CanAdd = AppSession.Can(ProductText.FunctionName, RoleModes.Add),
                CanView = AppSession.Can(ProductText.FunctionName, RoleModes.View),
                CanAddEvaluator = delegate { return AppSession.Can(ProductText.FunctionName, RoleModes.Add); },
                CanViewEvaluator = delegate { return AppSession.Can(ProductText.FunctionName, RoleModes.View); }
            };
        }
    }
}
