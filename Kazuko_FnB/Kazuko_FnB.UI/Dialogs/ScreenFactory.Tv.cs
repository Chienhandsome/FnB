using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Tv;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Mở màn Quản trị ▸ TV quảng cáo (docs/specs/tv-quang-cao/giao-dien.md §1) từ mục menu "admin.tv".</summary>
    internal static partial class ScreenFactory
    {
        private static Control TryCreateTvView(MenuNode node, UserSession session)
        {
            if (string.Equals(node.Id, TvAdminView.MenuId, StringComparison.Ordinal))
                return new TvAdminView(session);
            return null;
        }

        /// <summary>Chỉ cho --render-screen: <c>preview.tv</c> (hỗ trợ <c>preview.tv:tab=1|2|3</c>).</summary>
        private static Form TryCreateTvPreview(string id, UserSession session)
        {
            if (string.Equals(id, "preview.tv", StringComparison.Ordinal))
                return new TvAdminPreviewForm(session);
            return null;
        }
    }
}
