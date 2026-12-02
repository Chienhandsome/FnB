using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest nền menu Báo cáo đợt B0 (phần T4–T6):
    /// T4 KQKD mở BusinessResultView, Chi tiết HĐ ngày mở DailyActivityView qua PerformClick thật;
    /// T5 mục lá chưa làm mở ReportNotImplementedView thông báo "Báo cáo này chưa làm" dùng ThemeTokens;
    /// T6 thứ tự 8 nhóm gốc cố định &amp; thứ tự nhóm con/lá theo SORTORDER.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportMenuB0_T4_OpenExistingViews(string db)
        {
            bool foundBoth = false;
            bool kqkdOpenedOk = false;
            bool dailyOpenedOk = false;
            string kqkdType = "null";
            string dailyType = "null";

            using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
            {
                try
                {
                    ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");
                    ToolStripMenuItem kqkdItem = FindMenuStripItemByReportPrefix(reportRoot, ReportMenuConstants.BusinessResultReportIdPrefix);
                    ToolStripMenuItem dailyItem = FindMenuStripItemByReportPrefix(reportRoot, ReportMenuConstants.DailyActivityReportIdPrefix);
                    foundBoth = kqkdItem != null && dailyItem != null;

                    if (kqkdItem != null)
                    {
                        kqkdItem.PerformClick();
                        Application.DoEvents();
                        Control active = FindActiveTabView(form);
                        kqkdType = active == null ? "null" : active.GetType().Name;
                        kqkdOpenedOk = active is BusinessResultView;
                    }
                    if (dailyItem != null)
                    {
                        dailyItem.PerformClick();
                        Application.DoEvents();
                        Control active = FindActiveTabView(form);
                        dailyType = active == null ? "null" : active.GetType().Name;
                        dailyOpenedOk = active is DailyActivityView;
                    }
                }
                finally
                {
                    if (!form.IsDisposed)
                        form.Close();
                }
            }

            Check("Báo cáo B0 (T4): bấm mục KQKD mở tab BusinessResultView; bấm Chi tiết hoạt động trong ngày mở tab DailyActivityView",
                foundBoth && kqkdOpenedOk && dailyOpenedOk,
                SingleLine("found=" + foundBoth + ", kqkdTab=" + kqkdType + ", dailyTab=" + dailyType));
        }

        private static void ReportMenuB0_T5_UnimplementedPanel(string db)
        {
            ThemeTokens savedTheme = ThemeManager.Current;
            ThemeTokens altTheme = PickAlternateThemeForReportB0(savedTheme);
            bool clickedOk = false;
            bool panelTypeOk = false;
            bool messageOk = false;
            bool themeOk = false;
            string tabType = "null";
            string msgText = "";

            try
            {
                using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
                {
                    try
                    {
                        ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");
                        var leaves = new List<ToolStripMenuItem>();
                        var folders = new List<ToolStripMenuItem>();
                        CollectReportMenuStripItems(reportRoot, leaves, folders);

                        ToolStripMenuItem target = null;
                        foreach (ToolStripMenuItem mi in leaves)
                        {
                            var node = mi.Tag as MenuNode;
                            if (node != null && !string.IsNullOrEmpty(node.ReportId)
                                && !ReportMenuConstants.IsBusinessResultReport(node.ReportId)
                                && !ReportMenuConstants.IsDailyActivityReport(node.ReportId)
                                && !SqlReportRegistry.IsImplemented(node.ReportId)
                                && !AutoReportRegistry.IsImplemented(node.ReportId))
                            {
                                target = mi;
                                break;
                            }
                        }

                        if (target != null)
                        {
                            clickedOk = true;
                            target.PerformClick();
                            Application.DoEvents();
                            Control active = FindActiveTabView(form);
                            tabType = active == null ? "null" : active.GetType().Name;
                            var view = active as ReportNotImplementedView;
                            panelTypeOk = view != null && view.Controls.Count > 0;
                            if (view != null)
                            {
                                msgText = view.MessageLabelForTest.Text ?? "";
                                messageOk = view.MessageLabelForTest.Visible
                                    && msgText == ReportMenuConstants.NotImplementedMessage
                                    && msgText.IndexOf("chưa làm", StringComparison.OrdinalIgnoreCase) >= 0
                                    && view.TitleLabelForTest.Text == target.Text;

                                bool initialColors = view.BackColor == savedTheme.Background
                                    && view.CardPanelForTest.BackColor == savedTheme.Surface
                                    && view.TitleLabelForTest.ForeColor == savedTheme.Text
                                    && view.MessageLabelForTest.ForeColor == savedTheme.TextMuted;

                                ThemeManager.Apply(altTheme);
                                Application.DoEvents();
                                bool switchedColors = view.BackColor == altTheme.Background
                                    && view.CardPanelForTest.BackColor == altTheme.Surface
                                    && view.TitleLabelForTest.ForeColor == altTheme.Text
                                    && view.MessageLabelForTest.ForeColor == altTheme.TextMuted;

                                ThemeManager.Apply(savedTheme);
                                Application.DoEvents();
                                themeOk = initialColors && switchedColors;
                            }
                        }
                    }
                    finally
                    {
                        if (!form.IsDisposed)
                            form.Close();
                    }
                }
            }
            finally
            {
                ThemeManager.Apply(savedTheme);
            }

            Check("Báo cáo B0 (T5): mục lá chưa làm mở panel thông báo 'Báo cáo này chưa làm' dùng ThemeTokens, không mở tab trống",
                clickedOk && panelTypeOk && messageOk && themeOk,
                SingleLine("tab=" + tabType + ", msg=" + msgText + ", theme=" + themeOk));
        }

        private static void ReportMenuB0_T6_RootAndSortOrder(string db)
        {
            bool rootOrderOk = false;
            bool dbChildrenOrderOk = true;
            string rootActual = "";
            string orderMismatch = "";

            using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
            {
                try
                {
                    ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");
                    var actualRoots = new List<string>();
                    if (reportRoot != null)
                    {
                        foreach (ToolStripItem sub in reportRoot.DropDownItems)
                        {
                            var mi = sub as ToolStripMenuItem;
                            if (mi != null)
                                actualRoots.Add(mi.Text);
                        }
                    }
                    rootActual = string.Join(" > ", actualRoots.ToArray());
                    rootOrderOk = actualRoots.Count == ReportMenuConstants.RootGroupOrder.Length;
                    if (rootOrderOk)
                    {
                        for (int i = 0; i < ReportMenuConstants.RootGroupOrder.Length; i++)
                        {
                            if (actualRoots[i] != ReportMenuConstants.RootGroupOrder[i])
                            {
                                rootOrderOk = false;
                                break;
                            }
                        }
                    }

                    // Kiểm thứ tự con của từng nhóm gốc và nhóm con khớp ORDER BY SORTORDER, NAME trong DB.
                    var folders = new List<ToolStripMenuItem>();
                    var ignoredLeaves = new List<ToolStripMenuItem>();
                    CollectReportMenuStripItems(reportRoot, ignoredLeaves, folders);
                    foreach (ToolStripMenuItem folder in folders)
                    {
                        var fNode = folder.Tag as MenuNode;
                        if (fNode == null)
                            continue;
                        List<string> expectedIds = DbHelper.Read(db, conn =>
                        {
                            var list = new List<string>();
                            DataTable dt = DbHelper.Table(conn, null,
                                "SELECT ID FROM SREPORT WHERE STATUS = 30 AND PARENTID = @P ORDER BY SORTORDER, NAME",
                                "@P", fNode.Id);
                            foreach (DataRow r in dt.Rows)
                                list.Add((DbHelper.Str(r[0]) ?? "").Trim());
                            return list;
                        });
                        int prevIdx = -1;
                        foreach (ToolStripItem child in folder.DropDownItems)
                        {
                            var cmi = child as ToolStripMenuItem;
                            var cNode = cmi == null ? null : cmi.Tag as MenuNode;
                            if (cNode == null)
                                continue;
                            int idx = expectedIds.FindIndex(x => string.Equals(x, cNode.Id, StringComparison.OrdinalIgnoreCase));
                            if (idx < 0 || idx <= prevIdx)
                            {
                                dbChildrenOrderOk = false;
                                orderMismatch = folder.Text + ":" + cNode.Title;
                                break;
                            }
                            prevIdx = idx;
                        }
                        if (!dbChildrenOrderOk)
                            break;
                    }
                }
                finally
                {
                    if (!form.IsDisposed)
                        form.Close();
                }
            }

            // Tự tạo 2 nhóm con có SORTORDER ngược thứ tự chữ cái (NHÓM Z có SORTORDER nhỏ hơn NHÓM A) để chứng minh sắp theo SORTORDER.
            string tag = DbHelper.NewId().Substring(0, 8).ToUpperInvariant();
            string fundRootId = DbHelper.Read(db, conn =>
                DbHelper.Str(DbHelper.Scalar(conn, null,
                    "SELECT FIRST 1 ID FROM SREPORT WHERE STATUS = 30 AND ITEMTYPE = 1 AND (PARENTID IS NULL OR TRIM(PARENTID) = '') AND NAME = @N",
                    "@N", "BÁO CÁO QUỸ")));
            var cleanup = new List<string>();
            bool customSortOk = false;
            try
            {
                string subZ = InsertTempSReportRow(db, "NHÓM Z THỬ B0 " + tag, fundRootId, "000_01_FIRST", 1, 30);
                string subA = InsertTempSReportRow(db, "NHÓM A THỬ B0 " + tag, fundRootId, "000_02_SECOND", 1, 30);
                string leafZ = InsertTempSReportRow(db, "LÁ Z THỬ B0 " + tag, subZ, "001", 0, 30);
                string leafA = InsertTempSReportRow(db, "LÁ A THỬ B0 " + tag, subA, "001", 0, 30);
                cleanup.Add(leafZ);
                cleanup.Add(leafA);
                cleanup.Add(subZ);
                cleanup.Add(subA);

                using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
                {
                    try
                    {
                        ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");
                        ToolStripMenuItem fundMenu = FindMenuStripItemByNodeId(reportRoot, fundRootId);
                        int idxZ = -1;
                        int idxA = -1;
                        if (fundMenu != null)
                        {
                            for (int i = 0; i < fundMenu.DropDownItems.Count; i++)
                            {
                                var cNode = fundMenu.DropDownItems[i].Tag as MenuNode;
                                if (cNode == null)
                                    continue;
                                if (string.Equals(cNode.Id, subZ, StringComparison.OrdinalIgnoreCase))
                                    idxZ = i;
                                else if (string.Equals(cNode.Id, subA, StringComparison.OrdinalIgnoreCase))
                                    idxA = i;
                            }
                        }
                        customSortOk = idxZ >= 0 && idxA >= 0 && idxZ < idxA;
                    }
                    finally
                    {
                        if (!form.IsDisposed)
                            form.Close();
                    }
                }
            }
            finally
            {
                DeleteTempSReportRows(db, cleanup);
            }

            Check("Báo cáo B0 (T6): thứ tự 8 nhóm gốc đúng app gốc và thứ tự nhóm con/mục lá theo SORTORDER",
                rootOrderOk && dbChildrenOrderOk && customSortOk,
                SingleLine("rootsOk=" + rootOrderOk + ", dbSortOk=" + dbChildrenOrderOk + ", customSortOk=" + customSortOk
                    + (orderMismatch.Length > 0 ? ", mismatch=" + orderMismatch : "") + ", roots=" + rootActual));
        }
    }
}
