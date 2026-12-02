using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest giao diện menu, nút chọn nhanh ngày trên UI, lưới theo CONFIG mẫu, nhóm/tổng, đổi mẫu,
    /// sao chép &amp; đổi theme của đợt B5 (B5-1, B5-5 UI, B5-8).
    /// Phần xem trước/in 24 báo cáo, F5, Xuất Excel và kiểm kiến trúc đặt ở <c>SelfTest.ReportAutoB5.Print.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportAutoB5_TestMenuAndRouting_B5_1(string db)
        {
            int openedAutoCount = 0;
            bool b1StillOpens = false;
            bool b4StillOpens = false;
            bool unimplStillOpens = false;
            string detail = "";

            List<AutoReportEntry> b5Entries = AutoReportRegistry.GetByBatch(5);
            using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
            {
                try
                {
                    ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");

                    for (int i = 0; i < b5Entries.Count; i++)
                    {
                        AutoReportEntry entry = b5Entries[i];
                        ToolStripMenuItem item = FindMenuStripItemByReportPrefix(reportRoot, entry.ReportIdPrefix);
                        if (item == null)
                        {
                            detail += "missing:" + entry.ReportIdPrefix + "; ";
                            continue;
                        }

                        item.PerformClick();
                        Application.DoEvents();

                        Control active = FindActiveTabView(form);
                        var view = active as AutoReportView;
                        if (view != null)
                        {
                            view.SuppressErrorPopup = true;
                            openedAutoCount++;
                        }
                        else
                        {
                            detail += entry.ReportIdPrefix + "->" + (active == null ? "null" : active.GetType().Name) + "; ";
                        }
                    }

                    ToolStripMenuItem b1Item = FindMenuStripItemByReportPrefix(reportRoot, SqlReportRegistry.CustomerDebtPeriodPrefix);
                    if (b1Item != null)
                    {
                        b1Item.PerformClick();
                        Application.DoEvents();
                        b1StillOpens = FindActiveTabView(form) is ReportSqlView;
                    }

                    ToolStripMenuItem b4Item = FindMenuStripItemByReportPrefix(reportRoot, SqlReportB4Definitions.InventoryStockPrefix);
                    if (b4Item != null)
                    {
                        b4Item.PerformClick();
                        Application.DoEvents();
                        b4StillOpens = FindActiveTabView(form) is ReportSqlView;
                    }

                    var leaves = new List<ToolStripMenuItem>();
                    var folders = new List<ToolStripMenuItem>();
                    CollectReportMenuStripItems(reportRoot, leaves, folders);
                    for (int i = 0; i < leaves.Count; i++)
                    {
                        var node = leaves[i].Tag as MenuNode;
                        if (node != null && !string.IsNullOrEmpty(node.ReportId)
                            && !ReportMenuConstants.IsBusinessResultReport(node.ReportId)
                            && !ReportMenuConstants.IsDailyActivityReport(node.ReportId)
                            && !SqlReportRegistry.IsImplemented(node.ReportId)
                            && !AutoReportRegistry.IsImplemented(node.ReportId))
                        {
                            leaves[i].PerformClick();
                            Application.DoEvents();
                            unimplStillOpens = FindActiveTabView(form) is ReportNotImplementedView;
                            break;
                        }
                    }
                }
                finally
                {
                    if (!form.IsDisposed)
                        form.Close();
                }
            }

            Check("B5-1: đủ 24 mục lá bán hàng tự sinh mở AutoReportView; B1–B4 vẫn ReportSqlView; mục chưa làm vẫn ReportNotImplementedView",
                openedAutoCount == 24 && b1StillOpens && b4StillOpens && unimplStillOpens,
                SingleLine("opened=" + openedAutoCount + "/24, b1=" + b1StillOpens + ", b4=" + b4StillOpens
                    + ", notImpl=" + unimplStillOpens + (detail.Length > 0 ? ", " + detail : "")));
        }

        private static bool VerifyDatePresetOnUi(string db, UserSession session, string reportId)
        {
            using (var host = MakeOffscreenHost())
            {
                var view = new AutoReportView(session, reportId, "TỔNG HỢP BÁN HÀNG THEO NGÀY")
                {
                    Dock = DockStyle.Fill,
                    SuppressErrorPopup = true
                };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    DateTime today = view.ContextForTest.ServerDate.Date;
                    DateTime? initF, initT;
                    bool hasInit = view.GetDateRangeForTest(out initF, out initT)
                        && initF.HasValue && initT.HasValue
                        && initF.Value == today.AddDays(-29) && initT.Value == today;

                    view.SelectDatePresetForTest(AutoReportDatePreset.Today);
                    Application.DoEvents();
                    DateTime? todayF, todayT;
                    bool todayOk = view.GetDateRangeForTest(out todayF, out todayT)
                        && todayF == today && todayT == today;

                    view.SelectDatePresetForTest(AutoReportDatePreset.ThisMonth);
                    Application.DoEvents();
                    DateTime? monthF, monthT;
                    bool monthOk = view.GetDateRangeForTest(out monthF, out monthT)
                        && monthF == new DateTime(today.Year, today.Month, 1)
                        && monthT == new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));

                    return hasInit && todayOk && monthOk;
                }
                finally
                {
                    host.Close();
                }
            }
        }

        private static void ReportAutoB5_TestGridTemplateAndGroups_B5_8(
            string db, UserSession session, ReportAutoB5Fixture fx)
        {
            bool groupEngineOk = VerifyGroupingEnginePure();

            string d6Id = FindReportIdByPrefix(db, AutoReportRegistry.SalesReportByDayPrefix);
            bool uiColsOk = false;
            bool switchTplOk = false;
            bool copyAndThemeOk = false;
            string detail = "";
            ThemeTokens savedTheme = ThemeManager.Current;

            try
            {
                using (var host = MakeOffscreenHost())
                {
                    var view = new AutoReportView(session, d6Id, "BÁO CÁO BÁN HÀNG THEO NGÀY")
                    {
                        Dock = DockStyle.Fill,
                        SuppressErrorPopup = true
                    };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        view.SetDateRangeForTest(fx.PeriodFrom, fx.PeriodTo);
                        view.GridButtonForTest.PerformClick();
                        view.LoadButtonForTest.PerformClick();
                        Application.DoEvents();

                        AutoReportResult firstRes = view.LoadedResultForTest;
                        List<string> firstCols = ReadGridColumnSignature(view.GridForTest);
                        uiColsOk = firstRes != null
                            && view.GridForTest.Columns.Count == firstRes.VisibleColumns.Count
                            && view.GridForTest.Columns.Count > 0
                            && VerifyNoHiddenConfigColumnShown(view.GridForTest, firstRes.Template);

                        bool hasMultiTemplates = view.TemplateComboForTest != null && view.TemplateComboForTest.Items.Count > 1;
                        if (hasMultiTemplates)
                        {
                            int curIdx = view.TemplateComboForTest.SelectedIndex;
                            bool anySwitchedOk = false;
                            bool anyDiffCols = false;
                            for (int tIdx = 0; tIdx < view.TemplateComboForTest.Items.Count; tIdx++)
                            {
                                if (tIdx == curIdx)
                                    continue;
                                int beforeLoads = view.LoadCountForTest;
                                view.TemplateComboForTest.SelectedIndex = tIdx;
                                Application.DoEvents();

                                AutoReportResult nextRes = view.LoadedResultForTest;
                                List<string> nextCols = ReadGridColumnSignature(view.GridForTest);
                                bool tplChanged = nextRes != null && nextRes.Template != null
                                    && firstRes != null && firstRes.Template != null
                                    && !string.Equals(nextRes.Template.Id, firstRes.Template.Id, StringComparison.OrdinalIgnoreCase);
                                bool gridMatches = nextRes != null && view.GridForTest.Columns.Count == nextRes.VisibleColumns.Count;
                                if (view.LoadCountForTest > beforeLoads && tplChanged && gridMatches)
                                {
                                    anySwitchedOk = true;
                                    if (!ListsEqual(firstCols, nextCols) || nextRes.DisplayRows.Count != firstRes.DisplayRows.Count)
                                        anyDiffCols = true;
                                }
                                detail = "tplCount=" + view.TemplateComboForTest.Items.Count + ", c1=" + firstCols.Count + ", cNext=" + nextCols.Count;
                            }
                            switchTplOk = anySwitchedOk && anyDiffCols;
                        }
                        else
                        {
                            detail = "tplCount=" + (view.TemplateComboForTest == null ? 0 : view.TemplateComboForTest.Items.Count);
                        }

                        if (view.GridForTest.Rows.Count > 0)
                        {
                            view.GridForTest.SelectAll();
                            string copied = DetailGridMenu.BuildSelectionCopyText(view.GridForTest) ?? "";
                            ThemeTokens alt = PickAlternateThemeForReportB0(savedTheme);
                            ThemeManager.Apply(alt);
                            Application.DoEvents();
                            bool themed = view.BackColor == alt.Background;
                            ThemeManager.Apply(savedTheme);
                            Application.DoEvents();
                            copyAndThemeOk = copied.Length > 0 && themed;
                        }
                    }
                    finally
                    {
                        host.Close();
                    }
                }
            }
            finally
            {
                ThemeManager.Apply(savedTheme);
            }

            Check("B5-8: lưới theo CONFIG mẫu (ẩn NotShow/HIENTHI<>30, thứ tự, tiêu đề, nhóm 1/2, tổng nhóm, tổng cộng), đổi mẫu đổi cột, sao chép & đổi theme",
                groupEngineOk && uiColsOk && switchTplOk && copyAndThemeOk,
                SingleLine("grp=" + groupEngineOk + ", cols=" + uiColsOk + ", switchTpl=" + switchTplOk
                    + ", copyTheme=" + copyAndThemeOk + ", " + detail));
        }

        private static bool VerifyGroupingEnginePure()
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("GRP1", typeof(string));
            dt.Columns.Add("GRP2", typeof(string));
            dt.Columns.Add("ITEM", typeof(string));
            dt.Columns.Add("AMT", typeof(decimal));
            dt.Columns.Add("HIDDEN_COL", typeof(string));
            dt.Columns.Add("NOTSHOW_COL", typeof(string));

            dt.Rows.Add("A", "X", "Mon 1", 100m, "h1", "n1");
            dt.Rows.Add("A", "X", "Mon 2", 50m, "h2", "n2");
            dt.Rows.Add("A", "Y", "Mon 3", 25m, "h3", "n3");
            dt.Rows.Add("B", "Z", "Mon 4", 75m, "h4", "n4");

            var tpl = new AutoReportTemplateInfo { Id = "t1", Name = "Mau 1" };
            tpl.Columns.Add(new AutoReportTemplateColumn { DataField = "GRP1", Caption = "Nhóm 1", HienThi = 0, Nhom1 = 30, Index = 0 });
            tpl.Columns.Add(new AutoReportTemplateColumn { DataField = "GRP2", Caption = "Nhóm 2", HienThi = 0, Nhom2 = 30, Index = 1 });
            tpl.Columns.Add(new AutoReportTemplateColumn { DataField = "AMT", Caption = "Tiền", HienThi = 30, Index = 3, ControlType = "Number", TongNhom1 = 30, TongNhom2 = 30, TongCong = 30 });
            tpl.Columns.Add(new AutoReportTemplateColumn { DataField = "ITEM", Caption = "Mặt hàng", HienThi = 30, Index = 2 });
            tpl.Columns.Add(new AutoReportTemplateColumn { DataField = "HIDDEN_COL", Caption = "Ẩn", HienThi = 0, Index = 4 });
            tpl.Columns.Add(new AutoReportTemplateColumn { DataField = "NOTSHOW_COL", Caption = "NotShow", HienThi = 30, ControlType = "NotShow", Index = 5 });

            List<AutoReportTemplateColumn> vis;
            Dictionary<string, decimal> grand;
            List<AutoReportDisplayRow> rows = AutoReportGroupingEngine.BuildDisplayRows(dt, tpl, false, out vis, out grand);

            bool colsOk = vis.Count == 2 && vis[0].DataField == "ITEM" && vis[1].DataField == "AMT";
            int g1Hdr = 0, g2Hdr = 0, g1Tot = 0, g2Tot = 0, grandRows = 0;
            bool g1ASumOk = false;
            bool g2XSumOk = false;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Kind == AutoReportRowKind.Group1Header) g1Hdr++;
                else if (rows[i].Kind == AutoReportRowKind.Group2Header) g2Hdr++;
                else if (rows[i].Kind == AutoReportRowKind.Group2Total)
                {
                    g2Tot++;
                    if (rows[i].GroupLabel.IndexOf("X", StringComparison.Ordinal) >= 0 && DbHelper.Dec(rows[i].Values[1]) == 150m)
                        g2XSumOk = true;
                }
                else if (rows[i].Kind == AutoReportRowKind.Group1Total)
                {
                    g1Tot++;
                    if (rows[i].GroupLabel.IndexOf("A", StringComparison.Ordinal) >= 0 && DbHelper.Dec(rows[i].Values[1]) == 175m)
                        g1ASumOk = true;
                }
                else if (rows[i].Kind == AutoReportRowKind.GrandTotal)
                    grandRows++;
            }

            decimal totalAmt;
            bool grandOk = grandRows == 1 && grand.TryGetValue("AMT", out totalAmt) && totalAmt == 250m;
            return colsOk && g1Hdr == 2 && g2Hdr == 3 && g2Tot == 3 && g1Tot == 2 && g1ASumOk && g2XSumOk && grandOk;
        }

        private static List<string> ReadGridColumnSignature(DataGridView grid)
        {
            var list = new List<string>(grid.Columns.Count);
            for (int i = 0; i < grid.Columns.Count; i++)
                list.Add(grid.Columns[i].Name + ":" + grid.Columns[i].HeaderText);
            return list;
        }

        private static bool VerifyNoHiddenConfigColumnShown(DataGridView grid, AutoReportTemplateInfo tpl)
        {
            if (tpl == null)
                return true;
            for (int i = 0; i < tpl.Columns.Count; i++)
            {
                AutoReportTemplateColumn c = tpl.Columns[i];
                if (!c.IsVisible && grid.Columns.Contains(c.DataField))
                    return false;
            }
            return true;
        }

        private static bool ListsEqual(List<string> a, List<string> b)
        {
            if (a.Count != b.Count)
                return false;
            for (int i = 0; i < a.Count; i++)
            {
                if (!string.Equals(a[i], b[i], StringComparison.Ordinal))
                    return false;
            }
            return true;
        }
    }
}
