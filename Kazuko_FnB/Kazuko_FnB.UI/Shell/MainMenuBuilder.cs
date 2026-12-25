using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Ghép menu chính: "Hệ thống" (cố định trong mã, như app gốc) + các nhóm từ SMENU + "Báo cáo" (từ SREPORT) + "Trợ giúp".
    /// Lọc theo quyền người dùng (SGROUPROLE / SREPORTROLE). Dựng luôn thanh công cụ (SMENU.TOOLBAR = 30) và các thẻ "Truy cập nhanh".
    /// </summary>
    public static partial class MainMenuBuilder
    {
        private const int QuickItemsPerGroup = 4;

        public static MenuModel Build(UserSession session)
        {
            var model = new MenuModel();
            FunctionPermissions perms;
            List<MenuNode> dbRoots = new List<MenuNode>();
            Dictionary<string, int> configById = null;
            int? prepaidCardConfigVal = null;

            if (!string.IsNullOrEmpty(session.DatabasePath))
            {
                try
                {
                    var users = new UserRepository(session.DatabasePath);
                    perms = session.Permissions ?? users.GetFunctionPermissions(session.UserId, session.IsAdmin);
                    var menus = new MenuRepository(session.DatabasePath);
                    dbRoots = menus.LoadTree();
                    // Mục không có SMENU.SFUNCTIONID thì lấy quyền từ STABLEDESC (vd. "Khách đặt hàng").
                    menus.FillFunctionIds(dbRoots);
                    configById = menus.LoadConfigIntValuesById();
                    ConfigValue pcCfg;
                    if (new ConfigRepository(session.DatabasePath).LoadValues().TryGetValue(PrepaidCardText.ConfigKey, out pcCfg))
                        prepaidCardConfigVal = pcCfg.IntValue;
                }
                catch (Kazuko_FnB.Data.DataAccessException)
                {
                    // Không đọc được menu: vẫn cho vào app với menu cố định.
                    perms = new FunctionPermissions(session.IsAdmin);
                }
            }
            else
            {
                perms = new FunctionPermissions(session.IsAdmin);
            }

            model.Roots.Add(BuildSystemMenu(perms));
            foreach (MenuNode root in dbRoots)
            {
                MenuNode pruned = Prune(root, perms, configById, prepaidCardConfigVal);
                if (pruned == null || pruned.IsSeparator)
                    continue;
                // Chỉ lược khỏi menu thả xuống; thanh công cụ / Truy cập nhanh vẫn dùng dữ liệu đầy đủ.
                HideFromMenu(pruned);
                if (string.Equals(pruned.Title, "Quản trị", StringComparison.OrdinalIgnoreCase))
                    ArrangeAdminMenu(pruned, perms);
                if (HasRealItem(pruned.Children))
                    model.Roots.Add(pruned);
            }
            MenuNode reportMenu = ReportMenuTreeBuilder.Build(session, perms);
            if (reportMenu != null && HasRealItem(reportMenu.Children))
                model.Roots.Add(reportMenu);
            model.Roots.Add(BuildHelpMenu());

            // Thanh công cụ và thẻ Truy cập nhanh chỉ lấy từ nhóm DB.
            var dbPruned = new List<MenuNode>();
            foreach (MenuNode root in dbRoots)
            {
                MenuNode p = Prune(root, perms, configById, prepaidCardConfigVal);
                if (p != null)
                    dbPruned.Add(p);
            }
            BuildToolbar(model, dbRoots, perms, configById, prepaidCardConfigVal);
            BuildQuickGroups(model, dbPruned);
            ExtraMenu.Add(model, session.IsAdmin);
            FillQuickBorrowed(model, dbPruned); // thẻ chưa đủ 4 mục mượn mục liên quan
            CompleteDefaultToolbar(model);
            return model;
        }

        // ------------------------------------------------------------------ lọc quyền

        /// <summary>
        /// Mục menu có VISIBLECONFIGID chỉ hiện khi cờ SCONFIG tương ứng = 30 (cửa hàng, thẻ trả trước,
        /// voucher, khuyến mại, kiểm soát order, mật khẩu wifi), như app gốc.
        /// </summary>
        private static bool IsVisibleByConfig(MenuNode n, Dictionary<string, int> configById, int? prepaidCardConfigVal)
        {
            if (n == null)
                return true;
            if (DroppedTitles.Contains((n.Title ?? "").Trim()))
                return false;
            if (!FeatureMap.AllowsMenu(n.Id)) // phần chưa có trong gói (docs/specs/ban-theo-goi)
                return false;
            if (!string.IsNullOrEmpty(n.VisibleConfigId) && configById != null)
            {
                int val;
                if (configById.TryGetValue(n.VisibleConfigId, out val))
                    return val == SystemConfig.On;
            }
            if (IsPrepaidCardCatalogMenuNode(n))
                return !prepaidCardConfigVal.HasValue || prepaidCardConfigVal.Value == SystemConfig.On;
            return true;
        }

        // Chức năng bỏ hẳn (Chiến chốt 03/12/2026): không hiện ở menu, thanh công cụ, Truy cập nhanh.
        private static readonly HashSet<string> DroppedTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Thiết kế giao diện màn cảm ứng"
        };

        private static bool IsStoreCatalogMenuNode(MenuNode n)
        {
            if (n == null)
                return false;
            if (string.Equals(n.FunctionId, StoreText.FunctionId, StringComparison.OrdinalIgnoreCase))
                return true;
            return Dialogs.ScreenFactory.IsStoreCatalogMenu(n, null);
        }

        private static bool IsPrepaidCardCatalogMenuNode(MenuNode n)
        {
            if (n == null)
                return false;
            if (string.Equals(n.FunctionId, PrepaidCardText.FunctionId, StringComparison.OrdinalIgnoreCase))
                return true;
            return Dialogs.ScreenFactory.IsPrepaidCardCatalogMenu(n, null);
        }

        private static bool AllowsLeafPermission(MenuNode n, FunctionPermissions perms)
        {
            if (n == null || perms == null)
                return false;
            if (Dialogs.ScreenFactory.IsEmployeeCatalogMenu(n, null))
                return AllowsByIdOrName(perms, n.FunctionId, EmployeeText.FunctionName);
            if (Dialogs.ScreenFactory.IsShiftCatalogMenu(n, null))
                return AllowsByIdOrName(perms, n.FunctionId, ShiftText.FunctionName);
            if (Dialogs.ScreenFactory.IsRewardPenaltyMenu(n, null))
                return AllowsByIdOrName(perms, n.FunctionId, RewardPenaltyText.FunctionName)
                    || AllowsByIdOrName(perms, n.FunctionId, RewardPenaltyText.AltFunctionName);
            if (Dialogs.ScreenFactory.IsSalaryAdvanceMenu(n))
                return AllowsByIdOrName(perms, string.IsNullOrEmpty(n.FunctionId) ? SalaryAdvanceText.FunctionId : n.FunctionId, SalaryAdvanceText.FunctionName);
            if (Dialogs.ScreenFactory.IsPayrollMenu(n))
                return AllowsByIdOrName(perms, n.FunctionId, PayrollText.PayrollFunctionName);
            if (Dialogs.ScreenFactory.IsAttendanceMenu(n))
                return AllowsByIdOrName(perms, string.IsNullOrEmpty(n.FunctionId) ? PayrollText.AttendanceFunctionId : n.FunctionId, PayrollText.AttendanceFunctionName);
            if (Dialogs.ScreenFactory.IsRepairNoticeMenu(n, null))
                return AllowsByIdOrName(perms, n.FunctionId, RepairNoticeText.FunctionName);
            if (Dialogs.ScreenFactory.IsWifiPasswordMenu(n, null))
                return AllowsByIdOrName(perms, n.FunctionId, WifiPasswordText.FunctionName);
            if (Dialogs.ScreenFactory.IsPrepaidCardCatalogMenu(n, null))
                return AllowsByIdOrName(perms, string.IsNullOrEmpty(n.FunctionId) ? PrepaidCardText.FunctionId : n.FunctionId, PrepaidCardText.FunctionName);
            if (Dialogs.ScreenFactory.IsAllWarehousesInventoryMenu(n))
                return AllowsByIdOrName(perms, n.FunctionId, InventoryConstants.FunctionName);
            if (Dialogs.ScreenFactory.IsOrderControlMenu(n))
                return AllowsByIdOrName(perms, string.IsNullOrEmpty(n.FunctionId) ? OrderControlConstants.FunctionId : n.FunctionId, OrderControlConstants.FunctionName);
            return perms.AllowsId(n.FunctionId);
        }

        private static bool AllowsByIdOrName(FunctionPermissions perms, string functionId, string functionName)
        {
            if (perms.IsAdmin)
                return true;
            if (!string.IsNullOrEmpty(functionId) && perms.ModeById(functionId) != RoleModes.Locked)
                return true;
            return perms.ModeByName(functionName) != RoleModes.Locked;
        }

        /// <summary>Bỏ mục ẩn / ẩn theo VISIBLECONFIGID / không đủ quyền; nhóm rỗng cũng bị bỏ; dọn dòng kẻ thừa.</summary>
        private static MenuNode Prune(MenuNode n, FunctionPermissions perms, Dictionary<string, int> configById, int? prepaidCardConfigVal)
        {
            if (n.IsSeparator)
                return n;
            if (n.Hidden || !IsVisibleByConfig(n, configById, prepaidCardConfigVal))
                return null;

            if (n.IsLeaf)
                return AllowsLeafPermission(n, perms) ? n : null;

            var copy = Clone(n);
            foreach (MenuNode c in n.Children)
            {
                MenuNode pc = Prune(c, perms, configById, prepaidCardConfigVal);
                if (pc != null)
                    copy.Children.Add(pc);
            }
            TrimSeparators(copy.Children);
            return HasRealItem(copy.Children) ? copy : null;
        }

        // Mục có trong dữ liệu nhưng không đưa vào menu thả xuống (theo menu mẫu).
        private static readonly HashSet<string> MenuHiddenTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Dịch vụ MTB",
            // Menu Hoạt động của app đích (POS TAP) không có các mục này (Chiến gửi ảnh menu, 2026-11-19).
            "Danh mục bảng giá",
            // App gốc không có mục này trong menu Hoạt động (Chiến chốt 15/12); màn chỉ mở qua nút "Danh mục" ở ô loại phòng.
            "Danh mục loại phòng",
            // App gốc không triển khai chức năng này (menu chết); Chiến chốt 28/11: không làm, ẩn menu.
            "Gửi tin nhắn tới khách hàng"
        };

        private static void HideFromMenu(MenuNode n)
        {
            for (int i = n.Children.Count - 1; i >= 0; i--)
            {
                MenuNode c = n.Children[i];
                if (!c.IsSeparator && c.Title != null && MenuHiddenTitles.Contains(c.Title.Trim()))
                {
                    n.Children.RemoveAt(i);
                    continue;
                }
                HideFromMenu(c);
            }
            TrimSeparators(n.Children);
        }

        /// <summary>
        /// Menu "Quản trị" theo menu mẫu: mục "Dữ liệu ban đầu" lấy từ DB,
        /// số còn lại cố định trong mã như app gốc. Mục DB không có trong mẫu (vd. cấu hình máy in) bị lược.
        /// </summary>
        private static void ArrangeAdminMenu(MenuNode admin, FunctionPermissions perms)
        {
            MenuNode initial = FindChild(admin, "Dữ liệu ban đầu");

            var ordered = new List<MenuNode>();
            AddIfAllowed(ordered, perms, Item("admin.images", "Thư viện ảnh...", "Thư viện ảnh", MenuAction.OpenTab));
            if (initial != null)
                ordered.Add(initial);
            AddIfAllowed(ordered, perms, Item("admin.wipe", "Xóa dữ liệu", "Xóa dữ liệu", MenuAction.OpenTab));
            AddIfAllowed(ordered, perms, Item("admin.users", "Người dùng và phân quyền", "Quản lý người dùng", MenuAction.OpenTab));
            // Cấu hình máy in (hóa đơn theo khu vực + phiếu chế biến theo trạm), cùng quyền với Cấu hình toàn hệ thống.
            AddIfAllowed(ordered, perms, Item("admin.areaprinters", "Cấu hình máy in", "Cấu hình toàn hệ thống", MenuAction.OpenTab));
            // TV quảng cáo (thư viện media, danh sách phát, TV), cùng quyền với Cấu hình toàn hệ thống.
            AddIfAllowed(ordered, perms, Item("admin.tv", "TV quảng cáo", "Cấu hình toàn hệ thống", MenuAction.OpenTab));
            if (perms.IsAdmin && Dialogs.ServerModeDialog.IsAvailable)
                ordered.Add(Item(Dialogs.ServerModeDialog.MenuId, "Máy chủ và máy con", null, MenuAction.OpenTab));
            // Đổi bảng màu chỉ lưu cục bộ theo người dùng Windows (không đụng DB) nên không gắn quyền chức năng.
            ordered.Add(Item("admin.themes", "Giao diện chương trình", null, MenuAction.OpenTab));
            AddIfAllowed(ordered, perms, Item("admin.config", "Cấu hình toàn hệ thống", "Cấu hình toàn hệ thống", MenuAction.OpenTab));

            admin.Children.Clear();
            admin.Children.AddRange(ordered);
        }

        private static void AddIfAllowed(List<MenuNode> into, FunctionPermissions perms, MenuNode n)
        {
            if (perms.AllowsName(n.FunctionName) && FeatureMap.AllowsMenu(n.Id))
                into.Add(n);
        }

        private static MenuNode FindChild(MenuNode parent, string title)
        {
            foreach (MenuNode c in parent.Children)
                if (!c.IsSeparator && c.Title != null && string.Equals(c.Title.Trim(), title, StringComparison.OrdinalIgnoreCase))
                    return c;
            return null;
        }

        private static MenuNode Clone(MenuNode n)
        {
            return new MenuNode
            {
                Id = n.Id,
                Title = n.Title,
                RawName = n.RawName,
                SortOrder = n.SortOrder,
                ParentId = n.ParentId,
                IsSeparator = n.IsSeparator,
                Hidden = n.Hidden,
                FunctionId = n.FunctionId,
                FunctionName = n.FunctionName,
                Shortcut = n.Shortcut,
                InToolbar = n.InToolbar,
                ToolbarIndex = n.ToolbarIndex,
                ToolbarTitle = n.ToolbarTitle,
                Action = n.Action,
                StableDescId = n.StableDescId,
                FormId = n.FormId,
                Operation = n.Operation,
                Loai = n.Loai,
                VisibleConfigId = n.VisibleConfigId,
                ReportId = n.ReportId
            };
        }

        private static bool HasRealItem(List<MenuNode> items)
        {
            foreach (MenuNode i in items)
                if (!i.IsSeparator)
                    return true;
            return false;
        }

        /// <summary>Bỏ dòng kẻ ở đầu, cuối và các dòng kẻ liền nhau.</summary>
        private static void TrimSeparators(List<MenuNode> items)
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                bool bad = items[i].IsSeparator &&
                           (i == 0 || i == items.Count - 1 || items[i - 1].IsSeparator);
                if (bad)
                    items.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ menu cố định

        private static MenuNode Item(string id, string title, string functionName, MenuAction action)
        {
            return new MenuNode { Id = id, Title = title, RawName = title, FunctionName = functionName, Action = action };
        }

        private static MenuNode Sep(string id)
        {
            return new MenuNode { Id = id, Title = "", IsSeparator = true };
        }

        private static MenuNode BuildSystemMenu(FunctionPermissions perms)
        {
            var m = new MenuNode { Id = "sys", Title = "Hệ thống", RawName = "HỆ THỐNG" };
            // Cơ sở dữ liệu... là mục cha có 3 mục con (giống app gốc).
            var db = Item("sys.db", "Cơ sở dữ liệu...", null, MenuAction.OpenTab);
            foreach (MenuNode c in new[]
            {
                Item("sys.db.new", "Tạo mới cơ sở dữ liệu", "Tạo mới cơ sở dữ liệu", MenuAction.OpenTab),
                Item("sys.db.backup", "Sao lưu cơ sở dữ liệu", "Sao lưu cơ sở dữ liệu", MenuAction.OpenTab),
                Item("sys.db.restore", "Phục hồi cơ sở dữ liệu", "Phục hồi cơ sở dữ liệu", MenuAction.OpenTab)
            })
                if (perms.AllowsName(c.FunctionName))
                    db.Children.Add(c);

            var logout = Item("sys.logout", "Đăng xuất khỏi hệ thống", null, MenuAction.Logout);
            logout.Shortcut = (int)(Keys.Control | Keys.Shift | Keys.L);
            var exit = Item("sys.exit", "Thoát khỏi hệ thống", null, MenuAction.Exit);

            var all = new List<MenuNode>
            {
                db,
                Item("sys.password", "Đổi mật khẩu đăng nhập", null, MenuAction.OpenTab),
                Sep("sys.sep1"),
                logout,
                exit
            };
            foreach (MenuNode n in all)
            {
                if (n == db && db.Children.Count == 0)
                    continue;
                if (n.IsSeparator || n == db || perms.AllowsName(n.FunctionName))
                    m.Children.Add(n);
            }
            TrimSeparators(m.Children);
            return m;
        }

        private static MenuNode BuildHelpMenu()
        {
            var m = new MenuNode { Id = "help", Title = "Trợ giúp", RawName = "TRỢ GIÚP" };
            m.Children.Add(Item("help.license", "Đăng ký", null, MenuAction.OpenTab));
            m.Children.Add(Item("help.about", "Thông tin phần mềm", null, MenuAction.OpenTab));
            return m;
        }
    }
}
