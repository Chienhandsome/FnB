using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Mở màn "Từ xa" (docs/specs/order-tu-xa/giao-dien.md §1) từ mục menu "ext.remote".</summary>
    internal static partial class ScreenFactory
    {
        private static Control TryCreateRemoteView(MenuNode node, UserSession session)
        {
            if (string.Equals(node.Id, RemoteOrderUi.MenuId, StringComparison.Ordinal))
                return new RemoteOrderView(session);
            return null;
        }

        /// <summary>Chỉ cho --render-screen: <c>preview.remote</c>.</summary>
        private static Form TryCreateRemotePreview(string id, UserSession session)
        {
            if (string.Equals(id, "preview.remote", StringComparison.Ordinal))
                return new RemoteOrderPreviewForm(session);
            return null;
        }
    }
}
