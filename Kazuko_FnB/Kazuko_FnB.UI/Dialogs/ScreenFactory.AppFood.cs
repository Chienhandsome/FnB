using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Mở màn AppFood (docs/specs/appfood/giao-dien.md §1): một tab "AppFood" từ mục menu "ext.appfood".</summary>
    internal static partial class ScreenFactory
    {
        private static Control TryCreateAppFoodView(MenuNode node, UserSession session)
        {
            if (string.Equals(node.Id, AppFoodUi.MenuId, StringComparison.Ordinal))
                return new AppFoodView(session);
            return null;
        }

        /// <summary>Chỉ cho --render-screen: <c>preview.appfood</c> (màn AppFood) và <c>preview.appfoodorder</c> (hộp Nhập đơn).</summary>
        private static Form TryCreateAppFoodPreview(string id, UserSession session)
        {
            switch (id)
            {
                case "preview.appfood": return new AppFoodPreviewForm(session);
                case "preview.appfoodorder": return AppFoodOrderDialog.CreateForPreview(session);
                default: return null;
            }
        }
    }
}
