using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Bốn nhóm chức năng cột trái trên menu chính cảm ứng.</summary>
    internal enum TouchMenuGroup
    {
        None = 0,
        System = 1,
        Admin = 2,
        Reports = 3,
        Help = 4
    }

    /// <summary>Kết quả đóng màn menu chính cảm ứng để TouchModeRunner điều phối tiếp.</summary>
    internal enum TouchMainMenuResult
    {
        ExitApplication = 0,
        OpenTableMap = 1,
        Logout = 2
    }

    /// <summary>
    /// Trích lọc cây menu chính cảm ứng từ <see cref="MainMenuBuilder.Build"/> (không viết luật quyền mới)
    /// và tạo chuỗi hiển thị cho thanh tiêu đề / thanh trạng thái dưới.
    /// </summary>
    internal static class TouchMenuCatalog
    {
        // Quản trị trên menu cảm ứng chỉ hiển thị đúng 3 mục này khi MainMenuBuilder có trả về.
        private static readonly string[] AllowedAdminIds =
        {
            "admin.wipe",
            "admin.users",
            "admin.config"
        };

        public static MenuModel Build(UserSession session)
        {
            if (session == null)
                return new MenuModel();
            return MainMenuBuilder.Build(session);
        }

        /// <summary>
        /// Nạp lại quyền từ CSDL sau khi đóng màn chức năng (ví dụ Người dùng và phân quyền),
        /// để MainMenuBuilder.Build phản ánh ngay quyền mới.
        /// </summary>
        public static void RefreshPermissions(UserSession session)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath) || string.IsNullOrEmpty(session.UserId))
                return;
            try
            {
                var repo = new UserRepository(session.DatabasePath);
                if (session.IsAdmin)
                {
                    session.Permissions = repo.GetFunctionPermissions(session.UserId, true);
                }
                else if (!string.IsNullOrEmpty(session.UserName) && repo.FindByUserName(session.UserName).Count == 1)
                {
                    session.Permissions = repo.GetFunctionPermissions(session.UserId, false);
                }
            }
            catch (DataAccessException)
            {
                // Giữ nguyên tập quyền đang có nếu tạm thời không đọc được CSDL.
            }
        }

        public static List<MenuNode> GetGroupItems(MenuModel model, TouchMenuGroup group)
        {
            var result = new List<MenuNode>();
            if (model == null || group == TouchMenuGroup.None)
                return result;

            switch (group)
            {
                case TouchMenuGroup.System:
                    AddNonSeparators(FindRoot(model, "sys", "Hệ thống"), result);
                    break;
                case TouchMenuGroup.Admin:
                    AddAllowedAdminItems(FindRoot(model, null, "Quản trị"), result);
                    break;
                case TouchMenuGroup.Reports:
                    AddNonSeparators(FindRoot(model, "rpt", "Báo cáo"), result);
                    break;
                case TouchMenuGroup.Help:
                    AddNonSeparators(FindRoot(model, "help", "Trợ giúp"), result);
                    break;
            }
            return result;
        }

        public static List<MenuNode> GetNonSeparatorChildren(MenuNode folder)
        {
            var result = new List<MenuNode>();
            AddNonSeparators(folder, result);
            return result;
        }

        public static MenuNode FindNodeById(IList<MenuNode> nodes, string id)
        {
            if (nodes == null || string.IsNullOrEmpty(id))
                return null;
            for (int i = 0; i < nodes.Count; i++)
            {
                MenuNode n = nodes[i];
                if (n == null || n.IsSeparator)
                    continue;
                if (string.Equals(n.Id, id, StringComparison.Ordinal))
                    return n;
                MenuNode child = FindNodeById(n.Children, id);
                if (child != null)
                    return child;
            }
            return null;
        }

        /// <summary>Tìm mục lá "Tồn nhiều kho" trong cây menu đã lọc quyền của MainMenuBuilder.</summary>
        public static MenuNode FindAllWarehousesInventoryNode(MenuModel model)
        {
            if (model == null)
                return null;
            return FindLeafMatching(model.Roots, ScreenFactory.IsAllWarehousesInventoryMenu);
        }

        public static string BuildHeaderTitle(UserSession session)
        {
            string appTitle = "PHẦN MỀM QUẢN LÝ KAZUKO F&B  v" + Application.ProductVersion;
            string shopName = (SystemConfig.CompanyName ?? "").Trim();
            if (shopName.Length == 0 && session != null && session.CurrentStore != null)
                shopName = (session.CurrentStore.Name ?? "").Trim();
            if (shopName.Length == 0)
                return appTitle;
            return shopName + "  —  " + appTitle;
        }

        public static string BuildLicenseStatusText(DateTime installDate)
        {
            return "Đăng ký bản quyền: Dùng thử, còn "
                + TrialRules.DaysLeft(installDate, DateTime.Today)
                + " ngày";
        }

        public static string BuildUserStatusText(UserSession session)
        {
            if (session == null)
                return "Người dùng: —";
            string name = !string.IsNullOrWhiteSpace(session.DisplayName)
                ? session.DisplayName.Trim()
                : (session.UserName ?? "").Trim();
            if (name.Length == 0)
                name = "—";
            return "Người dùng: " + name;
        }

        public static string BuildDatabaseStatusText(UserSession session)
        {
            string dbPath = session != null ? (session.DatabasePath ?? "").Trim() : "";
            if (dbPath.Length == 0)
                return "CSDL: Chưa cấu hình";
            string fileName = Path.GetFileName(dbPath);
            return "CSDL: " + (string.IsNullOrEmpty(fileName) ? dbPath : fileName);
        }

        private static MenuNode FindRoot(MenuModel model, string id, string title)
        {
            for (int i = 0; i < model.Roots.Count; i++)
            {
                MenuNode r = model.Roots[i];
                if (r == null || r.IsSeparator)
                    continue;
                if (!string.IsNullOrEmpty(id) && string.Equals(r.Id, id, StringComparison.Ordinal))
                    return r;
                if (!string.IsNullOrEmpty(title) && string.Equals((r.Title ?? "").Trim(), title, StringComparison.OrdinalIgnoreCase))
                    return r;
            }
            return null;
        }

        private static void AddNonSeparators(MenuNode parent, List<MenuNode> into)
        {
            if (parent == null)
                return;
            for (int i = 0; i < parent.Children.Count; i++)
            {
                MenuNode c = parent.Children[i];
                if (c != null && !c.IsSeparator)
                    into.Add(c);
            }
        }

        private static void AddAllowedAdminItems(MenuNode adminRoot, List<MenuNode> into)
        {
            if (adminRoot == null)
                return;
            for (int i = 0; i < AllowedAdminIds.Length; i++)
            {
                string wantId = AllowedAdminIds[i];
                for (int j = 0; j < adminRoot.Children.Count; j++)
                {
                    MenuNode c = adminRoot.Children[j];
                    if (c != null && !c.IsSeparator && string.Equals(c.Id, wantId, StringComparison.Ordinal))
                    {
                        into.Add(c);
                        break;
                    }
                }
            }
        }

        private static MenuNode FindLeafMatching(IList<MenuNode> nodes, Predicate<MenuNode> match)
        {
            if (nodes == null)
                return null;
            for (int i = 0; i < nodes.Count; i++)
            {
                MenuNode n = nodes[i];
                if (n == null || n.IsSeparator)
                    continue;
                if (n.IsLeaf)
                {
                    if (match(n))
                        return n;
                }
                else
                {
                    MenuNode hit = FindLeafMatching(n.Children, match);
                    if (hit != null)
                        return hit;
                }
            }
            return null;
        }
    }
}
