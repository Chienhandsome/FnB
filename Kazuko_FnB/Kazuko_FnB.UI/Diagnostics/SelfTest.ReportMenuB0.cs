using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest nền menu Báo cáo đợt B0 (docs/specs/bao-cao/dot-giao.md &amp; index.md):
    /// T1 đếm lá khớp SQL SREPORT + giữ chữ hoa + nhóm con không mở tab;
    /// T2 ẩn dòng STATUS = 0 (tự tạo &amp; dọn);
    /// T3 lọc quyền SREPORTROLE MODE = 30 qua LoginService/FunctionPermissions, ẩn mục &amp; nhóm rỗng.
    /// Các ca T4–T6 nằm ở <c>SelfTest.ReportMenuB0.Ui.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportMenuB0Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            try
            {
                ReportMenuB0_T1_LeafCountAndNestedFolders(db);
                ReportMenuB0_T2_StatusZeroHidden(db);
                ReportMenuB0_T3_RolePermissionFilter(db);
                ReportMenuB0_T4_OpenExistingViews(db);
                ReportMenuB0_T5_UnimplementedPanel(db);
                ReportMenuB0_T6_RootAndSortOrder(db);
            }
            finally
            {
                AppSession.Current = savedSession;
            }
        }

        private static void ReportMenuB0_T1_LeafCountAndNestedFolders(string db)
        {
            int dbLeafCount = CountActiveRootGroupLeavesSql(db);
            Dictionary<string, string> dbNamesById = DbHelper.Read(db, conn =>
            {
                var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                DataTable dt = DbHelper.Table(conn, null, "SELECT ID, NAME FROM SREPORT WHERE STATUS = 30");
                foreach (DataRow r in dt.Rows)
                    map[(DbHelper.Str(r[0]) ?? "").Trim()] = (DbHelper.Str(r[1]) ?? "").Trim();
                return map;
            });

            bool countMatch = false;
            bool exactUpperNames = false;
            bool hasMultiLevelSubgroup = false;
            bool folderClickOpensNoTab = false;
            int uiLeafCount = 0;
            int uiFolderCount = 0;

            using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
            {
                try
                {
                    ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");
                    var leaves = new List<ToolStripMenuItem>();
                    var folders = new List<ToolStripMenuItem>();
                    CollectReportMenuStripItems(reportRoot, leaves, folders);
                    uiLeafCount = leaves.Count;
                    uiFolderCount = folders.Count;
                    countMatch = reportRoot != null && dbLeafCount > 0 && uiLeafCount == dbLeafCount;

                    exactUpperNames = leaves.Count > 0 && folders.Count > 0;
                    foreach (ToolStripMenuItem mi in leaves)
                    {
                        var node = mi.Tag as MenuNode;
                        string dbName;
                        if (node == null || !dbNamesById.TryGetValue(node.Id ?? "", out dbName) || mi.Text != dbName)
                            exactUpperNames = false;
                    }
                    foreach (ToolStripMenuItem mi in folders)
                    {
                        var node = mi.Tag as MenuNode;
                        string dbName;
                        if (node == null || !dbNamesById.TryGetValue(node.Id ?? "", out dbName) || mi.Text != dbName)
                            exactUpperNames = false;
                    }

                    // Kiểm nhánh nhiều tầng (THEO KHU VỰC nằm dưới BÁO CÁO BÁN HÀNG) và bấm nhóm con không mở tab.
                    ToolStripMenuItem salesGroup = null;
                    ToolStripMenuItem areaSubGroup = null;
                    if (reportRoot != null)
                    {
                        foreach (ToolStripItem sub in reportRoot.DropDownItems)
                        {
                            var mi = sub as ToolStripMenuItem;
                            if (mi != null && mi.Text == "BÁO CÁO BÁN HÀNG")
                            {
                                salesGroup = mi;
                                foreach (ToolStripItem child in mi.DropDownItems)
                                {
                                    var cmi = child as ToolStripMenuItem;
                                    if (cmi != null && cmi.Text == "THEO KHU VỰC" && cmi.DropDownItems.Count > 0)
                                        areaSubGroup = cmi;
                                }
                            }
                        }
                    }
                    hasMultiLevelSubgroup = salesGroup != null && areaSubGroup != null;

                    Panel host = FindMainFormContentHost(form);
                    int beforeViews = host == null ? -1 : host.Controls.Count;
                    Control beforeActive = FindActiveTabView(form);
                    if (salesGroup != null)
                    {
                        salesGroup.PerformClick();
                        Application.DoEvents();
                    }
                    if (areaSubGroup != null)
                    {
                        areaSubGroup.PerformClick();
                        Application.DoEvents();
                    }
                    int afterViews = host == null ? -1 : host.Controls.Count;
                    Control afterActive = FindActiveTabView(form);
                    folderClickOpensNoTab = beforeViews > 0 && afterViews == beforeViews
                        && ReferenceEquals(beforeActive, afterActive) && afterActive is QuickAccessView;
                }
                finally
                {
                    if (!form.IsDisposed)
                        form.Close();
                }
            }

            Check("Báo cáo B0 (T1): số mục lá cây menu Báo cáo khớp SQL SREPORT (ITEMTYPE 0, STATUS 30, thuộc nhóm gốc), giữ chữ hoa, nhóm con không mở tab",
                countMatch && exactUpperNames && hasMultiLevelSubgroup && folderClickOpensNoTab,
                SingleLine("uiLeaves=" + uiLeafCount + ", sqlLeaves=" + dbLeafCount + ", folders=" + uiFolderCount
                    + ", names=" + exactUpperNames + ", multiLevel=" + hasMultiLevelSubgroup + ", folderNoTab=" + folderClickOpensNoTab));
        }

        private static void ReportMenuB0_T2_StatusZeroHidden(string db)
        {
            string tag = DbHelper.NewId().Substring(0, 8).ToUpperInvariant();
            string rootId = DbHelper.Read(db, conn =>
                DbHelper.Str(DbHelper.Scalar(conn, null,
                    "SELECT FIRST 1 ID FROM SREPORT WHERE STATUS = 30 AND ITEMTYPE = 1 AND (PARENTID IS NULL OR TRIM(PARENTID) = '') ORDER BY SORTORDER, NAME")));
            string tempInactiveId = null;
            string tempInactiveName = "BÁO CÁO TẮT THỬ B0 " + tag;
            var cleanup = new List<string>();

            try
            {
                tempInactiveId = InsertTempSReportRow(db, tempInactiveName, rootId, "000_T2", 0, 0);
                cleanup.Add(tempInactiveId);

                HashSet<string> allStatusZeroIds = DbHelper.Read(db, conn =>
                {
                    var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    DataTable dt = DbHelper.Table(conn, null, "SELECT ID FROM SREPORT WHERE STATUS = 0");
                    foreach (DataRow r in dt.Rows)
                        set.Add((DbHelper.Str(r[0]) ?? "").Trim());
                    return set;
                });

                bool tempHiddenInUi = false;
                bool allStatusZeroHidden = false;
                int visibleCount = 0;

                using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
                {
                    try
                    {
                        ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");
                        var leaves = new List<ToolStripMenuItem>();
                        var folders = new List<ToolStripMenuItem>();
                        CollectReportMenuStripItems(reportRoot, leaves, folders);
                        visibleCount = leaves.Count;

                        tempHiddenInUi = reportRoot != null
                            && FindMenuStripItemByNodeId(reportRoot, tempInactiveId) == null;
                        allStatusZeroHidden = reportRoot != null;
                        foreach (ToolStripMenuItem mi in leaves)
                        {
                            var node = mi.Tag as MenuNode;
                            if (mi.Text == tempInactiveName || (node != null && allStatusZeroIds.Contains(node.Id ?? "")))
                            {
                                tempHiddenInUi = false;
                                allStatusZeroHidden = false;
                            }
                        }
                        foreach (ToolStripMenuItem mi in folders)
                        {
                            var node = mi.Tag as MenuNode;
                            if (node != null && allStatusZeroIds.Contains(node.Id ?? ""))
                                allStatusZeroHidden = false;
                        }
                    }
                    finally
                    {
                        if (!form.IsDisposed)
                            form.Close();
                    }
                }

                Check("Báo cáo B0 (T2): dòng SREPORT có STATUS = 0 không xuất hiện trong menu Báo cáo",
                    allStatusZeroIds.Contains(tempInactiveId) && tempHiddenInUi && allStatusZeroHidden,
                    SingleLine("status0Rows=" + allStatusZeroIds.Count + ", visibleLeaves=" + visibleCount
                        + ", tempHidden=" + tempHiddenInUi + ", allHidden=" + allStatusZeroHidden));
            }
            finally
            {
                DeleteTempSReportRows(db, cleanup);
            }
        }

        private static void ReportMenuB0_T3_RolePermissionFilter(string db)
        {
            var groups = new GroupRepository(db);
            var users = new UserAdminRepository(db);
            var roles = new RoleRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string gid = null;
            string uid = null;

            try
            {
                List<ReportMenuNode> tree = new ReportMenuRepository(db).LoadTree();
                ReportMenuNode groupY = tree.Count > 0 ? tree[0] : null;
                ReportMenuNode groupX = tree.Count > 1 ? tree[tree.Count - 1] : null;
                ReportMenuNode leafY = FindFirstReportLeaf(groupY);
                ReportMenuNode leafX = FindFirstReportLeaf(groupX);
                if (groupY == null || groupX == null || leafY == null || leafX == null)
                {
                    Check("Báo cáo B0 (T3): người không có SREPORTROLE MODE = 30 cho mục X không thấy mục X và ẩn nhóm rỗng",
                        false, "missing-sample-reports");
                    return;
                }

                gid = groups.Save(new GroupRow { Name = "NHOM BAO CAO B0 " + tag }, "selftest");
                string userName = "b0.role." + tag;
                uid = users.Save(new UserRow
                {
                    Name = "USER BAO CAO B0 " + tag,
                    UserName = userName,
                    Password = "p1",
                    GroupId = gid
                }, new string[0], "selftest");

                // Cấp quyền Đăng nhập để đi qua LoginService thật (nạp FunctionPermissions + SREPORTROLE).
                roles.SaveModes(gid, new Dictionary<string, int> { { LoginService.LoginFunctionId, RoleModes.View } }, "selftest");
                // Chỉ cấp MODE = 30 cho leafY; tạo thêm dòng MODE = 0 cho leafX để kiểm đúng điều kiện MODE = 30.
                roles.SetReportsAllowed(gid, new[] { leafY.Id }, true, "selftest");
                BookingExec(db,
                    "INSERT INTO SREPORTROLE (ID, STATUS, MODE, USERCREATEDID, TIMECREATED, SGROUPUSERID, SREPORTID) " +
                    "VALUES (@I, 30, 0, 'selftest', @T, @G, @R)",
                    "@I", DbHelper.NewId(), "@T", DbHelper.Now(), "@G", gid, "@R", leafX.Id);

                LoginResult login1 = new LoginService().Login(db, userName, "p1");
                bool partialOk = false;
                string partialDetail = "";
                if (login1.Success)
                {
                    using (MainForm form = ShowReportB0MainFormOffscreen(login1.Session))
                    {
                        try
                        {
                            ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");
                            var leaves = new List<ToolStripMenuItem>();
                            var folders = new List<ToolStripMenuItem>();
                            CollectReportMenuStripItems(reportRoot, leaves, folders);
                            bool hasY = FindMenuStripItemByNodeId(reportRoot, leafY.Id) != null;
                            bool hidesX = FindMenuStripItemByNodeId(reportRoot, leafX.Id) == null;
                            bool hidesEmptyGroupX = FindMenuStripItemByNodeId(reportRoot, groupX.Id) == null;
                            bool onlyOneRootGroup = reportRoot != null && reportRoot.DropDownItems.Count == 1;
                            partialOk = hasY && hidesX && hidesEmptyGroupX && onlyOneRootGroup && leaves.Count == 1;
                            partialDetail = "hasY=" + hasY + ", hidesX=" + hidesX + ", hidesEmptyGrp=" + hidesEmptyGroupX
                                + ", roots=" + (reportRoot == null ? 0 : reportRoot.DropDownItems.Count) + ", leaves=" + leaves.Count;
                        }
                        finally
                        {
                            if (!form.IsDisposed)
                                form.Close();
                        }
                    }
                }

                // Thu hồi quyền leafY → người dùng không còn báo cáo nào → menu Báo cáo rỗng phải ẩn.
                roles.SetReportsAllowed(gid, new[] { leafY.Id }, false, "selftest");
                LoginResult login2 = new LoginService().Login(db, userName, "p1");
                bool emptyHiddenOk = false;
                if (login2.Success)
                {
                    using (MainForm form = ShowReportB0MainFormOffscreen(login2.Session))
                    {
                        try
                        {
                            emptyHiddenOk = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo") == null;
                        }
                        finally
                        {
                            if (!form.IsDisposed)
                                form.Close();
                        }
                    }
                }

                Check("Báo cáo B0 (T3): người không có SREPORTROLE MODE = 30 cho mục X không thấy mục X và ẩn nhóm rỗng",
                    login1.Success && login2.Success && partialOk && emptyHiddenOk,
                    SingleLine("login1=" + login1.Success + ", " + partialDetail + ", emptyHidden=" + emptyHiddenOk));
            }
            finally
            {
                if (uid != null)
                {
                    try { users.Delete(uid); } catch { }
                }
                if (gid != null)
                {
                    try { groups.Delete(gid); } catch { }
                }
            }
        }

        private static ReportMenuNode FindFirstReportLeaf(ReportMenuNode node)
        {
            if (node == null)
                return null;
            if (!node.IsFolder)
                return node;
            foreach (ReportMenuNode c in node.Children)
            {
                ReportMenuNode found = FindFirstReportLeaf(c);
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
