using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Thẻ Truy cập nhanh chưa đủ 4 mục thì mượn mục liên quan ở nhóm khác (Chiến duyệt 13/12/2026).
    /// Chỉ mượn mục người dùng có quyền và đang bật theo cấu hình (lấy từ cây đã lọc và mục menu ngoài), không trùng mục đã có.
    /// </summary>
    public static partial class MainMenuBuilder
    {
        private static readonly Dictionary<string, string[]> QuickBorrowed = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            // Đơn khách đặt trước (nhóm Hoạt động, thẻ Hoạt động chưa có); công nợ khách (Chiến chọn 16/12/2026,
            // trùng thẻ Công nợ là chủ ý).
            { "Khách hàng", new[] { "Khách đặt hàng", "Công nợ khách hàng" } },
            // Xem các lần thu nợ khách / trả nợ nhà cung cấp (nhóm Quỹ, thẻ Quỹ chưa có).
            { "Công nợ", new[] { "Danh mục phiếu thu", "Danh mục phiếu chi" } },
            // Điều chỉnh hóa đơn (liên quan phát hành lại HĐĐT) và mục menu ngoài "Từ xa" (S9, 14/12/2026).
            { "Hóa đơn điện tử", new[] { "Điều chỉnh hóa đơn", RemoteOrderUi.MenuId } }
        };

        private static void FillQuickBorrowed(MenuModel model, List<MenuNode> prunedRoots)
        {
            var leaves = new List<MenuNode>();
            foreach (MenuNode root in prunedRoots)
                Flatten(root, leaves);
            foreach (QuickGroup group in model.QuickGroups)
            {
                string[] wants;
                if (!QuickBorrowed.TryGetValue((group.Title ?? "").Trim(), out wants))
                    continue;
                foreach (string want in wants)
                {
                    if (group.Items.Count >= QuickItemsPerGroup)
                        break;
                    MenuNode hit = FindBorrowedLeaf(leaves, model.Roots, want);
                    if (hit != null && !group.Items.Contains(hit))
                        group.Items.Add(hit);
                }
            }
        }

        private static MenuNode FindBorrowedLeaf(List<MenuNode> dbLeaves, List<MenuNode> menuRoots, string idOrTitle)
        {
            MenuNode hit = dbLeaves.Find(delegate (MenuNode l)
            {
                return l.Id == idOrTitle || string.Equals((l.Title ?? "").Trim(), idOrTitle, StringComparison.OrdinalIgnoreCase);
            });
            if (hit != null || menuRoots == null)
                return hit;
            foreach (MenuNode root in menuRoots)
            {
                hit = FindLeaf(root, idOrTitle);
                if (hit != null)
                    return hit;
            }
            return null;
        }
    }
}
