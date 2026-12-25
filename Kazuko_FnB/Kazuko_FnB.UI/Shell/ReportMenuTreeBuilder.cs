using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Dựng cây MenuNode cho menu "Báo cáo" từ bảng SREPORT và lọc quyền theo SREPORTROLE (đợt B0).
    /// </summary>
    internal static class ReportMenuTreeBuilder
    {
        internal static bool? MilkTeaEnabledOverrideForTest { get; set; }

        public static MenuNode Build(UserSession session, FunctionPermissions perms)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return null;

            List<ReportMenuNode> reportRoots;
            HashSet<string> fallbackAllowedReports = null;
            bool isAdmin = session.IsAdmin || (perms != null && perms.IsAdmin);
            try
            {
                var repo = new ReportMenuRepository(session.DatabasePath);
                reportRoots = repo.LoadTree();
                if (!isAdmin && (perms == null || !perms.ReportPermissionsLoaded) && !string.IsNullOrEmpty(session.UserId))
                    fallbackAllowedReports = repo.LoadAllowedReportIdsForUser(session.UserId);
            }
            catch (DataAccessException)
            {
                return null;
            }

            if (reportRoots == null || reportRoots.Count == 0)
                return null;

            Predicate<string> allowsReport;
            if (isAdmin)
                allowsReport = delegate { return true; };
            else if (perms != null && perms.ReportPermissionsLoaded)
                allowsReport = delegate (string reportId) { return perms.AllowsReport(reportId); };
            else if (fallbackAllowedReports != null)
                allowsReport = delegate (string reportId) { return !string.IsNullOrEmpty(reportId) && fallbackAllowedReports.Contains(reportId.Trim()); };
            else
                allowsReport = delegate { return false; };

            var root = new MenuNode { Id = "rpt", Title = "Báo cáo", RawName = "BÁO CÁO" };
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ReportMenuNode group in reportRoots)
            {
                MenuNode built = BuildBranch(group, allowsReport, visited);
                if (built != null)
                    root.Children.Add(built);
            }

            bool isMilkTea = MilkTeaEnabledOverrideForTest ?? MilkTeaService.IsMilkTeaEdition;
            if (isMilkTea && ToppingSalesService.CanView(session, perms))
            {
                root.Children.Add(new MenuNode
                {
                    Id = ToppingSalesConstants.MenuId,
                    ReportId = ToppingSalesConstants.ReportId,
                    Title = ToppingSalesConstants.Title,
                    RawName = ToppingSalesConstants.Title,
                    Action = MenuAction.OpenTab
                });
            }

            return root.Children.Count > 0 ? root : null;
        }

        private static MenuNode BuildBranch(
            ReportMenuNode src,
            Predicate<string> allowsReport,
            HashSet<string> visited)
        {
            if (src == null || string.IsNullOrEmpty(src.Id) || !visited.Add(src.Id))
                return null;

            try
            {
                string name = (src.Name ?? "").Trim();
                if (src.IsFolder)
                {
                    var folder = new MenuNode
                    {
                        Id = src.Id,
                        Title = name,
                        RawName = name,
                        SortOrder = src.SortOrder,
                        ParentId = src.ParentId,
                        Action = MenuAction.OpenTab
                    };
                    foreach (ReportMenuNode child in src.Children)
                    {
                        MenuNode builtChild = BuildBranch(child, allowsReport, visited);
                        if (builtChild != null)
                            folder.Children.Add(builtChild);
                    }
                    return folder.Children.Count > 0 ? folder : null;
                }

                if (!allowsReport(src.Id) || !FeatureMap.AllowsReport(src.Id))
                    return null;

                return new MenuNode
                {
                    Id = src.Id,
                    ReportId = src.Id,
                    Title = name,
                    RawName = name,
                    SortOrder = src.SortOrder,
                    ParentId = src.ParentId,
                    Action = MenuAction.OpenTab
                };
            }
            finally
            {
                visited.Remove(src.Id);
            }
        }
    }
}
