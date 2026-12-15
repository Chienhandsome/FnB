using System;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Mở tab HOẠT ĐỘNG > Danh mục loại phòng (DLOAIPHONG, SMENU ZZZ005; docs/specs/danh-muc-loai-phong/).</summary>
    internal static partial class ScreenFactory
    {
        private static Control TryCreateRoomTypeView(MenuNode node, UserSession session)
        {
            return IsRoomTypeMenu(node, session) ? new RoomTypeCatalogView(session) : null;
        }

        /// <summary>Nhận diện theo tên không dấu hoặc theo bảng của STABLEDESC.</summary>
        internal static bool IsRoomTypeMenu(MenuNode node, UserSession session)
        {
            if (node == null || session == null)
                return false;
            if (string.Equals(CatalogRepository.Fold((node.Title ?? "").Trim()), "danh muc loai phong", StringComparison.Ordinal))
                return true;
            if (string.IsNullOrEmpty(node.StableDescId))
                return false;
            try
            {
                return string.Equals(new FormRepository(session.DatabasePath).TableNameOf(node.StableDescId), CatalogKeys.RoomType, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception) { return false; }
        }
    }
}
