using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Thẻ Truy cập nhanh chưa đủ 4 mục thì mượn mục liên quan ở nhóm khác (Chiến duyệt 13/12/2026).
    /// Chỉ mượn mục người dùng có quyền và đang bật theo cấu hình (lấy từ cây đã lọc), không trùng mục đã có.
    /// </summary>
    public static partial class MainMenuBuilder
    {
        private static readonly Dictionary<string, string[]> QuickBorrowed = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            // Đơn khách đặt trước (nhóm Hoạt động, thẻ Hoạt động chưa có).
            { "Khách hàng", new[] { "Khách đặt hàng" } },
            // Xem các lần thu nợ khách / trả nợ nhà cung cấp (nhóm Quỹ, thẻ Quỹ chưa có).
            { "Công nợ", new[] { "Danh mục phiếu thu", "Danh mục phiếu chi" } },
            // Sửa / hủy hóa đơn đã bán liên quan việc phát hành lại hoặc hủy HĐĐT.
            { "Hóa đơn điện tử", new[] { "Điều chỉnh hóa đơn", "Danh mục hóa đơn hủy" } }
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
                    MenuNode hit = leaves.Find(delegate (MenuNode l)
                    {
                        return string.Equals((l.Title ?? "").Trim(), want, StringComparison.OrdinalIgnoreCase);
                    });
                    if (hit != null && !group.Items.Contains(hit))
                        group.Items.Add(hit);
                }
            }
        }
    }
}
