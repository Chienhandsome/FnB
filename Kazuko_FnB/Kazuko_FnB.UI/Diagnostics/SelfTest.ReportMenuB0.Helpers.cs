using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static UserSession CreateReportB0AdminSession(string db)
        {
            return new UserSession
            {
                UserId = "selftest_rpt_b0_admin",
                UserName = "admin",
                DisplayName = "Quản trị",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
        }

        private static MainForm ShowReportB0MainFormOffscreen(UserSession session)
        {
            var form = new MainForm(session);
            form.SkipConfirm = true;
            form.WindowState = FormWindowState.Normal;
            form.StartPosition = FormStartPosition.Manual;
            form.ShowInTaskbar = false;
            form.Location = new Point(-20000, -20000);
            form.Size = new Size(1200, 720);
            form.Show();
            Application.DoEvents();
            return form;
        }

        private static ToolStripMenuItem FindTopMenuByTitle(MenuStrip strip, string title)
        {
            if (strip == null)
                return null;
            foreach (ToolStripItem item in strip.Items)
            {
                var mi = item as ToolStripMenuItem;
                if (mi != null && string.Equals((mi.Text ?? "").Trim(), title, StringComparison.OrdinalIgnoreCase))
                    return mi;
            }
            return null;
        }

        private static void CollectReportMenuStripItems(
            ToolStripMenuItem parent,
            List<ToolStripMenuItem> leaves,
            List<ToolStripMenuItem> folders)
        {
            if (parent == null)
                return;
            foreach (ToolStripItem sub in parent.DropDownItems)
            {
                var mi = sub as ToolStripMenuItem;
                if (mi == null)
                    continue;
                if (mi.DropDownItems.Count == 0)
                {
                    leaves.Add(mi);
                }
                else
                {
                    folders.Add(mi);
                    CollectReportMenuStripItems(mi, leaves, folders);
                }
            }
        }

        private static ToolStripMenuItem FindMenuStripItemByReportPrefix(ToolStripMenuItem root, string prefix)
        {
            if (root == null)
                return null;
            foreach (ToolStripItem sub in root.DropDownItems)
            {
                var mi = sub as ToolStripMenuItem;
                if (mi == null)
                    continue;
                var node = mi.Tag as MenuNode;
                if (mi.DropDownItems.Count == 0 && node != null && !string.IsNullOrEmpty(node.ReportId)
                    && node.ReportId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return mi;
                }
                ToolStripMenuItem nested = FindMenuStripItemByReportPrefix(mi, prefix);
                if (nested != null)
                    return nested;
            }
            return null;
        }

        private static ToolStripMenuItem FindMenuStripItemByNodeId(ToolStripMenuItem root, string nodeId)
        {
            if (root == null)
                return null;
            foreach (ToolStripItem sub in root.DropDownItems)
            {
                var mi = sub as ToolStripMenuItem;
                if (mi == null)
                    continue;
                var node = mi.Tag as MenuNode;
                if (node != null && string.Equals(node.Id, nodeId, StringComparison.OrdinalIgnoreCase))
                    return mi;
                ToolStripMenuItem nested = FindMenuStripItemByNodeId(mi, nodeId);
                if (nested != null)
                    return nested;
            }
            return null;
        }

        private static Panel FindMainFormContentHost(MainForm form)
        {
            if (form == null)
                return null;
            foreach (Control c in form.Controls)
            {
                if (c.GetType() == typeof(Panel))
                    return (Panel)c;
            }
            return null;
        }

        private static Control FindActiveTabView(MainForm form)
        {
            Panel host = FindMainFormContentHost(form);
            if (host == null)
                return null;
            foreach (Control c in host.Controls)
            {
                if (c.Visible)
                    return c;
            }
            return null;
        }

        private static int CountActiveRootGroupLeavesSql(string db)
        {
            const string sql =
                "WITH RECURSIVE TREE (ID, PARENTID, ITEMTYPE) AS (" +
                "  SELECT ID, PARENTID, ITEMTYPE FROM SREPORT " +
                "  WHERE STATUS = 30 AND ITEMTYPE = 1 AND (PARENTID IS NULL OR TRIM(PARENTID) = '') " +
                "  UNION ALL " +
                "  SELECT C.ID, C.PARENTID, C.ITEMTYPE FROM SREPORT C " +
                "  INNER JOIN TREE P ON C.PARENTID = P.ID " +
                "  WHERE C.STATUS = 30" +
                ") " +
                "SELECT COUNT(*) FROM TREE WHERE ITEMTYPE = 0";
            return DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null, sql)));
        }

        private static string InsertTempSReportRow(
            string db,
            string name,
            string parentId,
            string sortOrder,
            int itemType,
            int status)
        {
            string id = DbHelper.NewId();
            DbHelper.InTransaction(db, (conn, tx) =>
            {
                var existingCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                DataTable colDt = DbHelper.Table(conn, tx,
                    "SELECT TRIM(RDB$FIELD_NAME) FROM RDB$RELATION_FIELDS WHERE RDB$RELATION_NAME = 'SREPORT'");
                foreach (DataRow r in colDt.Rows)
                    existingCols.Add((DbHelper.Str(r[0]) ?? "").Trim());

                var colNames = new List<string> { "ID", "NAME", "PARENTID", "SORTORDER", "ITEMTYPE", "STATUS" };
                var paramNames = new List<string> { "@ID", "@NAME", "@PARENTID", "@SORTORDER", "@ITEMTYPE", "@STATUS" };
                var args = new List<object>
                {
                    "@ID", id,
                    "@NAME", name,
                    "@PARENTID", parentId ?? "",
                    "@SORTORDER", sortOrder ?? "",
                    "@ITEMTYPE", itemType,
                    "@STATUS", status
                };

                if (existingCols.Contains("USERCREATEDID"))
                {
                    colNames.Add("USERCREATEDID");
                    paramNames.Add("@UC");
                    args.Add("@UC");
                    args.Add("selftest");
                }
                if (existingCols.Contains("TIMECREATED"))
                {
                    colNames.Add("TIMECREATED");
                    paramNames.Add("@TC");
                    args.Add("@TC");
                    args.Add(DbHelper.Now());
                }
                if (existingCols.Contains("PARENTDIR"))
                {
                    colNames.Add("PARENTDIR");
                    paramNames.Add("@PD");
                    args.Add("@PD");
                    args.Add("");
                }
                if (existingCols.Contains("AUTOID"))
                {
                    int autoId = DbHelper.Int(DbHelper.Scalar(conn, tx, "SELECT COALESCE(MAX(AUTOID), 0) FROM SREPORT")) + 1;
                    colNames.Add("AUTOID");
                    paramNames.Add("@AUTO");
                    args.Add("@AUTO");
                    args.Add(autoId);
                }
                if (existingCols.Contains("SQLMODE"))
                {
                    colNames.Add("SQLMODE");
                    paramNames.Add("@SM");
                    args.Add("@SM");
                    args.Add(0);
                }
                if (existingCols.Contains("VIEWINREPORTMG"))
                {
                    colNames.Add("VIEWINREPORTMG");
                    paramNames.Add("@VR");
                    args.Add("@VR");
                    args.Add(30);
                }

                string sql = "INSERT INTO SREPORT (" + string.Join(", ", colNames.ToArray()) + ") VALUES (" +
                    string.Join(", ", paramNames.ToArray()) + ")";
                DbHelper.Exec(conn, tx, sql, args.ToArray());
            });
            return id;
        }

        private static void DeleteTempSReportRows(string db, IEnumerable<string> ids)
        {
            if (ids == null)
                return;
            foreach (string id in ids)
            {
                if (string.IsNullOrEmpty(id))
                    continue;
                try
                {
                    BookingExec(db, "DELETE FROM SREPORTROLE WHERE SREPORTID = @I", "@I", id);
                    BookingExec(db, "DELETE FROM SREPORT WHERE ID = @I", "@I", id);
                }
                catch { }
            }
        }

        private static ThemeTokens PickAlternateThemeForReportB0(ThemeTokens current)
        {
            foreach (ThemeTokens t in BuiltInThemes.All())
            {
                if (t.Background != current.Background && t.Text != current.Text)
                    return t;
            }
            return ReferenceEquals(current, BuiltInThemes.Ocean) ? BuiltInThemes.Matcha : BuiltInThemes.Ocean;
        }
    }
}
