using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>Thanh công cụ và các thẻ "Truy cập nhanh" dựng từ cùng cây menu.</summary>
    public static partial class MainMenuBuilder
    {
        // ------------------------------------------------------------------ thanh công cụ

        private static void BuildToolbar(MenuModel model, List<MenuNode> dbRoots, FunctionPermissions perms, Dictionary<string, int> configById, int? prepaidCardConfigVal)
        {
            var found = new List<MenuNode>();
            foreach (MenuNode root in dbRoots)
                CollectToolbar(root, perms, configById, prepaidCardConfigVal, found);
            found.Sort(delegate (MenuNode a, MenuNode b) { return a.ToolbarIndex.CompareTo(b.ToolbarIndex); });

            foreach (MenuNode n in found)
            {
                string full = n.IsSeparator ? "" : DisplayToolbarTitle(n);
                if (!n.IsSeparator && ToolbarHiddenTitles.Contains((n.Title ?? "").Trim()))
                    continue;
                var tb = new MenuNode
                {
                    Id = n.Id,
                    Title = n.IsSeparator ? "" : ShortToolbarTitle(full),
                    FullTitle = full,
                    RawName = n.RawName,
                    IsSeparator = n.IsSeparator,
                    FunctionId = n.FunctionId,
                    Shortcut = n.Shortcut,
                    Action = n.Action,
                    StableDescId = n.StableDescId,
                    FormId = n.FormId,
                    Operation = n.Operation,
                    Loai = n.Loai,
                    VisibleConfigId = n.VisibleConfigId
                };
                model.Toolbar.Add(tb);
            }
            AddExtraToolbarButtons(model, dbRoots, perms, configById, prepaidCardConfigVal);
            TrimSeparators(model.Toolbar);
        }

        // Mục có cờ TOOLBAR trong DB nhưng thanh công cụ của app đích (POS TAP) không hiện
        // (Chiến gửi ảnh thanh công cụ, 2026-11-19). Chỉ lược khỏi thanh công cụ; menu và Truy cập nhanh giữ nguyên.
        private static readonly HashSet<string> ToolbarHiddenTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Dịch vụ MTB",
            "Theo dõi đặt phòng"
        };

        private static string ShortToolbarTitle(string full)
        {
            return ToolbarShortTitles.Get(full);
        }

        // Nút cố định trong mã của app đích, nằm sau các nút lấy từ DB: "|" là dải kẻ ngăn nhóm.
        // "@note", "@report", "@exit" là nút không có mục trong SMENU. Tên khác = mục menu có sẵn (theo phân quyền).
        // "@report" cố định như app gốc, mở tab Báo cáo (docs/specs/tab-bao-cao, đảo T1 của thanh-cong-cu.md).
        private static readonly string[] ExtraToolbar =
        {
            "|",
            "@note", "@report", "@exit"
        };

        private static void AddExtraToolbarButtons(MenuModel model, List<MenuNode> dbRoots, FunctionPermissions perms, Dictionary<string, int> configById, int? prepaidCardConfigVal)
        {
            int sep = 0;
            foreach (string key in ExtraToolbar)
            {
                if (key == "|")
                {
                    model.Toolbar.Add(new MenuNode { Id = "tb.sep." + (sep++), Title = "", IsSeparator = true });
                    continue;
                }
                if (key == "@note")
                {
                    model.Toolbar.Add(new MenuNode { Id = "tb.note", Title = "Ghi chú", FullTitle = "Ghi chú", Action = MenuAction.OpenTab });
                    continue;
                }
                if (key == "@report")
                {
                    model.Toolbar.Add(new MenuNode { Id = ReportBrowserView.MenuId, Title = "Báo cáo", FullTitle = "Báo cáo", Action = MenuAction.OpenTab });
                    continue;
                }
                if (key == "@exit")
                {
                    model.Toolbar.Add(new MenuNode { Id = "tb.exit", Title = "Thoát", FullTitle = "Thoát khỏi hệ thống", Action = MenuAction.Exit });
                    continue;
                }

                MenuNode n = null;
                foreach (MenuNode root in dbRoots)
                {
                    n = FindLeafByTitle(root, key, perms, configById, prepaidCardConfigVal);
                    if (n != null)
                        break;
                }
                if (n == null)
                    continue;
                // Đã có sẵn trên thanh công cụ (do cờ DB) thì không thêm lần nữa.
                bool dup = false;
                foreach (MenuNode e in model.Toolbar)
                    if (e.Id == n.Id)
                        dup = true;
                if (dup)
                    continue;
                model.Toolbar.Add(new MenuNode
                {
                    Id = n.Id,
                    Title = n.Title,
                    FullTitle = n.Title,
                    RawName = n.RawName,
                    FunctionId = n.FunctionId,
                    Shortcut = n.Shortcut,
                    Action = n.Action,
                    StableDescId = n.StableDescId,
                    FormId = n.FormId,
                    Operation = n.Operation,
                    Loai = n.Loai,
                    VisibleConfigId = n.VisibleConfigId
                });
            }
        }

        // Bộ nút mặc định Chiến chốt 11/12/2026: sau các nút lấy từ DB là các nút dưới đây, không có vạch ngăn giữa chúng.
        private static readonly string[] DefaultAfterDb =
        {
            AppFoodUi.MenuId, RemoteOrderUi.MenuId, EInvoiceUi.ListMenuId,
            "Công nợ khách hàng", "Công nợ nhà cung cấp"
        };

        private static void CompleteDefaultToolbar(MenuModel model)
        {
            // Vạch ngăn trước "Ghi chú" mở đầu khối cố định; mọi vạch ngăn đứng trước nó đều bỏ.
            int note = model.Toolbar.FindIndex(n => n.Id == "tb.note");
            int at = note > 0 && model.Toolbar[note - 1].IsSeparator ? note - 1 : Math.Max(note, 0);
            for (int i = at - 1; i >= 0; i--)
                if (model.Toolbar[i].IsSeparator)
                {
                    model.Toolbar.RemoveAt(i);
                    at--;
                }

            foreach (string key in DefaultAfterDb)
            {
                MenuNode leaf = null;
                foreach (MenuNode root in model.Roots) // đã lọc theo quyền và cấu hình
                {
                    leaf = FindLeaf(root, key);
                    if (leaf != null)
                        break;
                }
                if (leaf == null || model.Toolbar.Exists(n => n.Id == leaf.Id))
                    continue;
                model.Toolbar.Insert(at++, new MenuNode
                {
                    Id = leaf.Id,
                    Title = ShortToolbarTitle(leaf.Title),
                    FullTitle = leaf.Title,
                    RawName = leaf.RawName,
                    FunctionId = leaf.FunctionId,
                    Shortcut = leaf.Shortcut,
                    Action = leaf.Action,
                    StableDescId = leaf.StableDescId,
                    FormId = leaf.FormId,
                    Operation = leaf.Operation,
                    Loai = leaf.Loai,
                    VisibleConfigId = leaf.VisibleConfigId
                });
            }
        }

        private static MenuNode FindLeaf(MenuNode n, string idOrTitle)
        {
            if (n.IsSeparator)
                return null;
            if (n.IsLeaf)
                return n.Id == idOrTitle || string.Equals((n.Title ?? "").Trim(), idOrTitle, StringComparison.OrdinalIgnoreCase)
                    ? n : null;
            foreach (MenuNode c in n.Children)
            {
                MenuNode f = FindLeaf(c, idOrTitle);
                if (f != null)
                    return f;
            }
            return null;
        }

        private static MenuNode FindLeafByTitle(MenuNode n, string title, FunctionPermissions perms, Dictionary<string, int> configById, int? prepaidCardConfigVal)
        {
            if (n.Hidden || n.IsSeparator || !IsVisibleByConfig(n, configById, prepaidCardConfigVal))
                return null;
            if (n.IsLeaf)
                return string.Equals((n.Title ?? "").Trim(), title, StringComparison.OrdinalIgnoreCase) && AllowsLeafPermission(n, perms)
                    ? n : null;
            foreach (MenuNode c in n.Children)
            {
                MenuNode f = FindLeafByTitle(c, title, perms, configById, prepaidCardConfigVal);
                if (f != null)
                    return f;
            }
            return null;
        }

        private static string DisplayToolbarTitle(MenuNode n)
        {
            return string.IsNullOrWhiteSpace(n.ToolbarTitle)
                ? n.Title
                : MenuRepository.DisplayText(n.ToolbarTitle);
        }

        private static void CollectToolbar(MenuNode n, FunctionPermissions perms, Dictionary<string, int> configById, int? prepaidCardConfigVal, List<MenuNode> into)
        {
            if (!IsVisibleByConfig(n, configById, prepaidCardConfigVal))
                return;
            if (n.InToolbar && (n.IsSeparator || (n.IsLeaf && AllowsLeafPermission(n, perms))))
                into.Add(n);
            foreach (MenuNode c in n.Children)
                CollectToolbar(c, perms, configById, prepaidCardConfigVal, into);
        }

        // ------------------------------------------------------------------ Truy cập nhanh

        // Mục quan trọng theo nhóm menu gốc của app (tên đúng như trong menu). Quán cà phê/POS: bán hàng, kho, quỹ, công nợ, nhân sự.
        private static readonly Dictionary<string, string[]> QuickPreferred = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "Hoạt động", new[] { "Sử dụng dịch vụ", "Quản lý bán hàng", "Danh mục mặt hàng", "Danh mục bảng giá" } },
            { "Khách hàng", new[] { "Danh mục khách hàng", "Danh mục đợt khuyến mại", "Khách hàng thân thiết", "Danh mục voucher" } },
            { "Kho hàng", new[] { "Tồn kho", "Nhập hàng vào kho", "Kiểm kê kho", "Danh mục nhà cung cấp" } },
            { "Công nợ", new[] { "Công nợ khách hàng", "Công nợ nhà cung cấp" } },
            { "Quỹ", new[] { "Tạo phiếu thu", "Tạo phiếu chi", "Tồn quỹ", "Danh mục lý do thu chi" } },
            { "Nhân sự", new[] { "Danh mục nhân viên", "Chấm công", "Tính lương", "Tạm ứng lương" } },
            { "Quản trị", new[] { "Cấu hình máy in", "Nhập dữ liệu từ hệ thống cũ", "Tồn kho ban đầu" } }
        };

        // Mục không đưa vào "Truy cập nhanh" (vẫn có trong menu thả xuống như trước).
        private static readonly HashSet<string> QuickHiddenTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Gửi tin nhắn tới khách hàng"
        };

        private static void BuildQuickGroups(MenuModel model, List<MenuNode> prunedRoots)
        {
            foreach (MenuNode root in prunedRoots)
            {
                var leaves = new List<MenuNode>();
                Flatten(root, leaves);
                // Ưu tiên mục có trên thanh công cụ (chức năng dùng nhiều), rồi tới thứ tự gốc.
                var ordered = new List<MenuNode>();
                var toolbarFirst = new List<MenuNode>();
                foreach (MenuNode l in leaves)
                    if (l.InToolbar)
                        toolbarFirst.Add(l);
                toolbarFirst.Sort(delegate (MenuNode a, MenuNode b) { return a.ToolbarIndex.CompareTo(b.ToolbarIndex); });
                ordered.AddRange(toolbarFirst);
                foreach (MenuNode l in leaves)
                    if (!l.InToolbar)
                        ordered.Add(l);

                var group = new QuickGroup { Title = root.Title, Glyph = GlyphMap.ForGroup(root.Title) };

                // Mục quan trọng chọn tay cho từng nhóm (theo thứ tự liệt kê); chỉ lấy mục người dùng có quyền.
                string[] preferred;
                if (QuickPreferred.TryGetValue((root.Title ?? "").Trim(), out preferred))
                {
                    foreach (string want in preferred)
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
                // Chưa đủ thì bổ sung theo quy tắc cũ, bỏ qua mục ngoài phạm vi (karaoke/đặt phòng, MTB).
                foreach (MenuNode l in ordered)
                {
                    if (group.Items.Count >= QuickItemsPerGroup)
                        break;
                    if (group.Items.Contains(l) || ToolbarHiddenTitles.Contains((l.Title ?? "").Trim())
                        || QuickHiddenTitles.Contains((l.Title ?? "").Trim()))
                        continue;
                    group.Items.Add(l);
                }
                if (group.Items.Count > 0)
                    model.QuickGroups.Add(group);
            }
        }

        private static void Flatten(MenuNode n, List<MenuNode> into)
        {
            foreach (MenuNode c in n.Children)
            {
                if (c.IsSeparator)
                    continue;
                if (c.IsLeaf)
                    into.Add(c);
                else
                    Flatten(c, into);
            }
        }
    }
}
