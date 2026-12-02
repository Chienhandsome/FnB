using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest menu &amp; routing 28 báo cáo kho tự sinh (B6-1) và quyền "Xem giá nhập" D4 (B6-7):
    /// người không có quyền thì cột tiền về 0 ở Services và bị ẩn khỏi lưới, DataSet in, Excel, chuỗi sao chép;
    /// cột số lượng vẫn hiện; Kiểm kê và 24 báo cáo B5 không áp; người có quyền thấy đủ.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportAutoB6_TestMenuAndRouting_B6_1(string db)
        {
            int openedB6Count = 0;
            bool b1Ok = false;
            bool b4Ok = false;
            bool b5Ok = false;
            bool unimplOk = false;
            string detail = "";

            List<AutoReportEntry> b6Entries = AutoReportRegistry.GetByBatch(6);
            using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
            {
                try
                {
                    ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");

                    for (int i = 0; i < b6Entries.Count; i++)
                    {
                        AutoReportEntry entry = b6Entries[i];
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
                            openedB6Count++;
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
                        b1Ok = FindActiveTabView(form) is ReportSqlView;
                    }

                    ToolStripMenuItem b4Item = FindMenuStripItemByReportPrefix(reportRoot, SqlReportB4Definitions.InventoryStockPrefix);
                    if (b4Item != null)
                    {
                        b4Item.PerformClick();
                        Application.DoEvents();
                        b4Ok = FindActiveTabView(form) is ReportSqlView;
                    }

                    ToolStripMenuItem b5Item = FindMenuStripItemByReportPrefix(reportRoot, AutoReportRegistry.SalesSummaryByDayPrefix);
                    if (b5Item != null)
                    {
                        b5Item.PerformClick();
                        Application.DoEvents();
                        b5Ok = FindActiveTabView(form) is AutoReportView;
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
                            unimplOk = FindActiveTabView(form) is ReportNotImplementedView;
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

            Check("B6-1: đủ 28 mục lá kho tự sinh mở AutoReportView; B1–B5 giữ nguyên; mục B7 chưa làm vẫn ReportNotImplementedView",
                openedB6Count == 28 && b1Ok && b4Ok && b5Ok && unimplOk,
                SingleLine("opened=" + openedB6Count + "/28, b1=" + b1Ok + ", b4=" + b4Ok
                    + ", b5=" + b5Ok + ", notImpl=" + unimplOk + (detail.Length > 0 ? ", " + detail : "")));
        }

        private static void ReportAutoB6_TestD4CostVisibility_B6_7(
            string db, AutoReportService svc, ReportAutoB6Fixture fx)
        {
            string pnItemId = svc.FindReportIdByPrefix(AutoReportRegistry.StockPurchaseItemByDayPrefix);
            string pnListId = svc.FindReportIdByPrefix(AutoReportRegistry.StockPurchaseListByDayPrefix);
            string pxItemId = svc.FindReportIdByPrefix(AutoReportRegistry.StockOtherOutItemByDayPrefix);
            string ckListId = svc.FindReportIdByPrefix(AutoReportRegistry.StockTransferListByDayPrefix);
            string xbDayId = svc.FindReportIdByPrefix(AutoReportRegistry.StockSalesOutByDayPrefix);
            string kkItemId = svc.FindReportIdByPrefix(AutoReportRegistry.StockTakeItemSummaryByDayPrefix);
            string b5SalesId = svc.FindReportIdByPrefix(AutoReportRegistry.SalesSummaryByDayPrefix);

            string[] allowedIds = { pnItemId, pnListId, pxItemId, ckListId, xbDayId, kkItemId, b5SalesId };
            UserSession noCostSession = CreateB6UserSession(db, "b6_nocost", false, allowedIds);
            UserSession withCostSession = CreateB6UserSession(db, "b6_cost", true, allowedIds);

            string pnXls = Path.Combine(Path.GetTempPath(), "kazuko_b6_d4_pn_" + DbHelper.NewId().Substring(0, 8) + ".xls");
            string xbXls = Path.Combine(Path.GetTempPath(), "kazuko_b6_d4_xb_" + DbHelper.NewId().Substring(0, 8) + ".xls");

            try
            {
                // 1) Nhập hàng (e91fe369): không có quyền -> DONGIA/THANHTIEN = 0 ở Table0, ẩn khỏi lưới/DataSet in/Excel/sao chép; cột số lượng=10 vẫn hiện!
                string pnDetail;
                bool pnNoCostOk = VerifyB6NoCostEndToEnd(
                    svc, noCostSession, pnItemId, fx.Day10, fx.Day10, pnXls,
                    new[] { "SLNHAPCHUAQUYDOI", "SLNHAP" }, 10m,
                    new[] { "DONGIA", "THANHTIEN" },
                    new[] { "45000", "45.000", "230000", "230.000" },
                    out pnDetail);

                // 2) Xuất bán hàng (2e7fc029): không có quyền -> THANHTIEN/GIAVON = 0 và ẩn; cột số lượng=9 vẫn hiện!
                string xbDetail;
                bool xbNoCostOk = VerifyB6NoCostEndToEnd(
                    svc, noCostSession, xbDayId, fx.Day10, fx.Day10, xbXls,
                    new[] { "SLXUATCHUAQUYDOI", "SLXUAT" }, 9m,
                    new[] { "THANHTIEN", "GIAVON" },
                    new[] { "75000", "75.000", "103000", "103.000", "28000", "28.000" },
                    out xbDetail);

                // 3) Xuất khác (d578658d) & Chuyển kho (658e1891) & Danh sách nhập (6f05434d): không có quyền -> tiền về 0 & ẩn khỏi VisibleColumns.
                bool pxNoCostOk = VerifyB6ServiceCostHidden(svc, noCostSession, pxItemId, fx.Day10, fx.Day10,
                    new[] { "THANHTIEN", "DONGIA" }, new[] { "SLXUATCHUAQUYDOI", "SLXUAT" }, 5m);
                bool ckNoCostOk = VerifyB6ServiceCostHidden(svc, noCostSession, ckListId, fx.Day10, fx.Day10,
                    new[] { "TONGCONG", "TIENHANG" }, null, 0m);
                bool pnListNoCostOk = VerifyB6ServiceCostHidden(svc, noCostSession, pnListId, fx.Day10, fx.Day10,
                    new[] { "TONGCONG", "TIENHANG", "TIENTHUE", "PHIVANCHUYEN" }, null, 0m);

                // 4) Có quyền "Xem giá nhập": cả 4 nhóm hiện đủ cột tiền & số thật.
                bool grantedOk = VerifyB6ServiceCostVisible(svc, withCostSession, pnItemId, fx.Day10, fx.Day10, "THANHTIEN", 230000m)
                    && VerifyB6ServiceCostVisible(svc, withCostSession, xbDayId, fx.Day10, fx.Day10, "THANHTIEN", 103000m)
                    && VerifyB6ServiceCostVisible(svc, withCostSession, pxItemId, fx.Day10, fx.Day10, "THANHTIEN", 78000m)
                    && VerifyB6ServiceCostVisible(svc, withCostSession, ckListId, fx.Day10, fx.Day10, "TONGCONG", 130000m);

                // 5) Kiểm kê (ea30a0cb) và B5 (e618e79e) KHÔNG áp D4 kể cả với noCostSession.
                bool kkUnaffected = !AutoReportCostPolicy.ShouldHideMoneyColumns(kkItemId, noCostSession);
                bool b5Unaffected = !AutoReportCostPolicy.ShouldHideMoneyColumns(b5SalesId, noCostSession);
                AutoReportContext ctxB5 = svc.LoadContext(b5SalesId);
                using (AutoReportResult rB5 = svc.Execute(ctxB5, ctxB5.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxB5, fx.Day10, fx.Day10), "e618e79e", noCostSession))
                {
                    b5Unaffected = b5Unaffected && rB5.HiddenMoneyColumns.Count == 0
                        && rB5.VisibleColumns.Exists(c => string.Equals(c.DataField, "TONGCONG", StringComparison.OrdinalIgnoreCase));
                }

                Check("B6-7 D4 quyền Xem giá nhập: không quyền gán 0 & ẩn cột tiền ở Services/lưới/DataSet in/Excel/sao chép (còn SL); Kiểm kê & B5 không áp; có quyền đủ",
                    pnNoCostOk && xbNoCostOk && pxNoCostOk && ckNoCostOk && pnListNoCostOk
                        && grantedOk && kkUnaffected && b5Unaffected,
                    SingleLine("pn=" + pnNoCostOk + "(" + pnDetail + "), xb=" + xbNoCostOk + "(" + xbDetail
                        + "), px=" + pxNoCostOk + ", ck=" + ckNoCostOk + ", pnList=" + pnListNoCostOk
                        + ", granted=" + grantedOk + ", kk=" + kkUnaffected + ", b5=" + b5Unaffected));
            }
            finally
            {
                SafeDeleteFile(pnXls);
                SafeDeleteFile(xbXls);
            }
        }

        private static UserSession CreateB6UserSession(string db, string userName, bool grantViewCost, string[] allowedReportIds)
        {
            var perms = new FunctionPermissions(false);
            if (grantViewCost)
                perms.Add(ItemSalesConstants.ViewCostFunctionId, ItemSalesConstants.ViewCostPermissionName, RoleModes.View);
            if (allowedReportIds != null)
            {
                for (int i = 0; i < allowedReportIds.Length; i++)
                {
                    if (!string.IsNullOrEmpty(allowedReportIds[i]))
                        perms.AddReport(allowedReportIds[i]);
                }
            }
            return new UserSession
            {
                UserId = "selftest_" + userName,
                UserName = userName,
                DisplayName = userName,
                IsAdmin = false,
                DatabasePath = db,
                Permissions = perms
            };
        }

        private static bool VerifyB6NoCostEndToEnd(
            AutoReportService svc, UserSession noCostSession, string reportId,
            DateTime from, DateTime to, string xlsPath,
            string[] qtyColCandidates, decimal expectedQtySum,
            string[] hiddenMoneyCols, string[] forbiddenSecrets, out string detail)
        {
            detail = "";
            bool svcOk = VerifyB6ServiceCostHidden(svc, noCostSession, reportId, from, to, hiddenMoneyCols, qtyColCandidates, expectedQtySum);

            bool uiOk = false;
            using (var host = MakeOffscreenHost())
            {
                var view = new AutoReportView(noCostSession, reportId, "D4-Test")
                {
                    Dock = DockStyle.Fill,
                    SuppressErrorPopup = true
                };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    view.SetDateRangeForTest(from, to);
                    view.PreviewButtonForTest.PerformClick();
                    view.GridButtonForTest.PerformClick();
                    Application.DoEvents();

                    DataGridView grid = view.GridForTest;
                    bool gridHiddenOk = true;
                    for (int i = 0; i < hiddenMoneyCols.Length; i++)
                    {
                        if (grid.Columns.Contains(hiddenMoneyCols[i]))
                            gridHiddenOk = false;
                    }
                    bool qtyVisibleInGrid = false;
                    for (int i = 0; i < qtyColCandidates.Length; i++)
                    {
                        if (grid.Columns.Contains(qtyColCandidates[i]) && grid.Columns[qtyColCandidates[i]].Visible)
                        {
                            qtyVisibleInGrid = true;
                            break;
                        }
                    }
                    bool copyOk = VerifyGridCopyContainsNoSecrets(grid, forbiddenSecrets);

                    // Kiểm tra DataSet in & chữ trang đã dựng không chứa giá trị tiền bí mật.
                    bool printDsOk = view.CurrentPrintJobForTest != null
                        && view.CurrentPrintJobForTest.DataSet != null
                        && view.CurrentPrintJobForTest.DataSet.Tables.Count > 0
                        && !DataTableContainsAnySecret(view.CurrentPrintJobForTest.DataSet.Tables[0], forbiddenSecrets);
                    bool previewPagesOk = view.CurrentReportForTest != null
                        && view.CurrentReportForTest.PreparedPages != null
                        && view.CurrentReportForTest.PreparedPages.Count >= 1
                        && !PreparedReportContainsAnySecret(view.CurrentReportForTest, forbiddenSecrets);

                    var fakeExport = new FakeB1GridExportOutput { TargetPath = xlsPath };
                    view.GridExportOutputForTest = fakeExport;
                    view.ExportExcelButtonForTest.PerformClick();
                    Application.DoEvents();
                    XlsSheetSnapshot snap = File.Exists(xlsPath) ? ReadFirstXlsSheet(xlsPath) : null;
                    bool xlsOk = snap != null && string.IsNullOrEmpty(fakeExport.ErrorMessage);
                    for (int i = 0; xlsOk && i < forbiddenSecrets.Length; i++)
                    {
                        if (XlsSheetContainsSubstring(snap, forbiddenSecrets[i]))
                            xlsOk = false;
                    }

                    uiOk = !view.IsAccessDeniedForTest && grid.Rows.Count >= 1
                        && gridHiddenOk && qtyVisibleInGrid && copyOk && printDsOk && previewPagesOk && xlsOk;
                    detail = "svc=" + svcOk + ",grid=" + gridHiddenOk + ",qty=" + qtyVisibleInGrid
                        + ",copy=" + copyOk + ",ds=" + printDsOk + ",prev=" + previewPagesOk + ",xls=" + xlsOk;
                }
                finally
                {
                    host.Close();
                }
            }
            return svcOk && uiOk;
        }

        private static bool VerifyB6ServiceCostHidden(
            AutoReportService svc, UserSession noCostSession, string reportId,
            DateTime from, DateTime to, string[] moneyCols, string[] qtyColCandidates, decimal expectedQty)
        {
            AutoReportContext ctx = svc.LoadContext(reportId);
            using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate, BuildDateOnlyFilters(ctx, from, to), "d4-hide", noCostSession))
            {
                if (res.AccessDenied || res.Table == null || res.Table.Rows.Count == 0 || res.HiddenMoneyColumns.Count == 0)
                    return false;
                for (int i = 0; i < moneyCols.Length; i++)
                {
                    string col = moneyCols[i];
                    if (res.Table.Columns.Contains(col) && SumColumn(res.Table, col) != 0m)
                        return false;
                    if (res.VisibleColumns.Exists(c => string.Equals(c.DataField, col, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(c.OriginalDataField, col, StringComparison.OrdinalIgnoreCase)))
                    {
                        return false;
                    }
                }
                if (qtyColCandidates != null && qtyColCandidates.Length > 0)
                {
                    bool matchedQty = false;
                    for (int i = 0; i < qtyColCandidates.Length; i++)
                    {
                        string qCol = qtyColCandidates[i];
                        if (res.Table.Columns.Contains(qCol)
                            && SumColumn(res.Table, qCol) == expectedQty
                            && res.VisibleColumns.Exists(c => string.Equals(c.DataField, qCol, StringComparison.OrdinalIgnoreCase)))
                        {
                            matchedQty = true;
                            break;
                        }
                    }
                    if (!matchedQty)
                        return false;
                }
                return true;
            }
        }

        private static bool VerifyB6ServiceCostVisible(
            AutoReportService svc, UserSession withCostSession, string reportId,
            DateTime from, DateTime to, string moneyCol, decimal expectedSum)
        {
            AutoReportContext ctx = svc.LoadContext(reportId);
            using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate, BuildDateOnlyFilters(ctx, from, to), "d4-show", withCostSession))
            {
                return !res.AccessDenied
                    && res.Table != null
                    && res.HiddenMoneyColumns.Count == 0
                    && res.VisibleColumns.Exists(c => string.Equals(c.DataField, moneyCol, StringComparison.OrdinalIgnoreCase))
                    && SumColumn(res.Table, moneyCol) == expectedSum;
            }
        }

        private static bool DataTableContainsAnySecret(DataTable dt, string[] secrets)
        {
            if (dt == null || secrets == null)
                return false;
            for (int r = 0; r < dt.Rows.Count; r++)
            {
                for (int c = 0; c < dt.Columns.Count; c++)
                {
                    string val = DbHelper.Str(dt.Rows[r][c]) ?? "";
                    for (int s = 0; s < secrets.Length; s++)
                    {
                        if (val.IndexOf(secrets[s], StringComparison.Ordinal) >= 0)
                            return true;
                    }
                }
            }
            return false;
        }

        private static bool PreparedReportContainsAnySecret(FastReport.Report prepared, string[] secrets)
        {
            if (prepared == null || secrets == null)
                return false;
            List<KeyValuePair<string, string>> texts = FastReportEngine.ExtractPreparedPageTexts(prepared);
            for (int i = 0; i < texts.Count; i++)
            {
                string val = texts[i].Value ?? "";
                for (int s = 0; s < secrets.Length; s++)
                {
                    if (val.IndexOf(secrets[s], StringComparison.Ordinal) >= 0)
                        return true;
                }
            }
            return false;
        }
    }
}
