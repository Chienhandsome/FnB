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
    /// Selftest giao diện, menu, chú thích màn hình và quyền "Xem giá nhập" đợt B2 (B2-1, B2-3 UI, B2-7).
    /// Phần xem trước/in mẫu LASTTEMPLATEID, gỡ Total trùng tham số, F5, Xuất Excel &amp; kiến trúc đặt ở <c>SelfTest.ReportSqlB2.Print.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportSqlB2_TestUiAndMenu_B2_1(string db)
        {
            int openedSqlCount = 0;
            bool allLabelsMatchParams = true;
            bool otherStillNotImpl = false;
            string detail = "";

            List<SqlReportDefinition> b2Defs = SqlReportRegistry.GetByBatch(2);
            using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
            {
                try
                {
                    ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");
                    var repo = new SqlReportRepository(db);

                    for (int d = 0; d < b2Defs.Count; d++)
                    {
                        SqlReportDefinition def = b2Defs[d];
                        ToolStripMenuItem item = FindMenuStripItemByReportPrefix(reportRoot, def.ReportIdPrefix);
                        if (item == null)
                        {
                            allLabelsMatchParams = false;
                            detail += "missing:" + def.ShortCode + "; ";
                            continue;
                        }

                        item.PerformClick();
                        Application.DoEvents();

                        Control active = FindActiveTabView(form);
                        var view = active as ReportSqlView;
                        if (view == null)
                        {
                            allLabelsMatchParams = false;
                            detail += def.ShortCode + "->" + (active == null ? "null" : active.GetType().Name) + "; ";
                            continue;
                        }
                        view.SuppressErrorPopup = true;
                        openedSqlCount++;

                        SqlReportMetadata expectedMeta = repo.LoadMetadata(view.ReportIdForTest);
                        List<string> actualParams = view.GetFilterParamNamesForTest();
                        List<string> actualLabels = view.GetFilterLabelsForTest();
                        if (actualParams.Count != expectedMeta.Parameters.Count)
                        {
                            allLabelsMatchParams = false;
                            detail += def.ShortCode + ":paramCount=" + actualParams.Count + "/" + expectedMeta.Parameters.Count + "; ";
                            continue;
                        }
                        for (int i = 0; i < expectedMeta.Parameters.Count; i++)
                        {
                            SqlReportParamDefinition ep = expectedMeta.Parameters[i];
                            string expectedLabel = ep.MustInput ? (ep.Label + " *") : ep.Label;
                            if (!string.Equals(actualParams[i], ep.Name, StringComparison.OrdinalIgnoreCase)
                                || !string.Equals(actualLabels[i], expectedLabel, StringComparison.Ordinal))
                            {
                                allLabelsMatchParams = false;
                                detail += def.ShortCode + ":" + actualParams[i] + "!=" + ep.Name + "; ";
                            }
                        }
                    }

                    var leaves = new List<ToolStripMenuItem>();
                    var folders = new List<ToolStripMenuItem>();
                    CollectReportMenuStripItems(reportRoot, leaves, folders);
                    foreach (ToolStripMenuItem mi in leaves)
                    {
                        var node = mi.Tag as MenuNode;
                        if (node != null && !string.IsNullOrEmpty(node.ReportId)
                            && !ReportMenuConstants.IsBusinessResultReport(node.ReportId)
                            && !ReportMenuConstants.IsDailyActivityReport(node.ReportId)
                            && !SqlReportRegistry.IsImplemented(node.ReportId)
                            && !AutoReportRegistry.IsImplemented(node.ReportId))
                        {
                            mi.PerformClick();
                            Application.DoEvents();
                            otherStillNotImpl = FindActiveTabView(form) is ReportNotImplementedView;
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

            Check("Báo cáo B2 (B2-1): đủ 7 mục lá mở ReportSqlView với dải lọc khớp SREPORT.PARAMS; mục khác vẫn ReportNotImplementedView",
                openedSqlCount == 7 && allLabelsMatchParams && otherStillNotImpl,
                SingleLine("opened=" + openedSqlCount + "/7, paramsOk=" + allLabelsMatchParams + ", otherNotImpl=" + otherStillNotImpl + ", " + detail));
        }

        private static bool VerifyGrossProfitScreenNotesOnUi(string db, UserSession session, out string detail)
        {
            const string discountNote = "Dòng GIẢM GIÁ TỔNG BILL ở bản chi tiết gồm cả hóa đơn chưa thanh toán; bản tổng hợp chỉ tính hóa đơn đã thanh toán.";
            const string grandchildNote = "Chọn nhóm cha không bao gồm mặt hàng của nhóm cháu (giống app gốc).";

            SqlReportCode[] codes =
            {
                SqlReportCode.GrossProfitSummaryByCost,
                SqlReportCode.GrossProfitSummaryByBuyPrice,
                SqlReportCode.GrossProfitDetailByCost,
                SqlReportCode.GrossProfitDetailByBuyPrice
            };

            int okCount = 0;
            string bad = "";
            for (int i = 0; i < codes.Length; i++)
            {
                SqlReportDefinition def = SqlReportRegistry.GetByCode(codes[i]);
                string reportId = FindReportIdByPrefix(db, def.ReportIdPrefix);
                if (string.IsNullOrEmpty(reportId))
                {
                    bad += def.ShortCode + ":noId; ";
                    continue;
                }
                using (var host = MakeOffscreenHost())
                {
                    var view = new ReportSqlView(session, reportId, def.DefaultTitle)
                    {
                        Dock = DockStyle.Fill,
                        SuppressErrorPopup = true
                    };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        string text = view.NoteTextForTest ?? "";
                        bool hasDiscount = text.IndexOf(discountNote, StringComparison.Ordinal) >= 0;
                        bool isSummary = codes[i] == SqlReportCode.GrossProfitSummaryByCost
                            || codes[i] == SqlReportCode.GrossProfitSummaryByBuyPrice;
                        bool hasGrand = !isSummary || text.IndexOf(grandchildNote, StringComparison.Ordinal) >= 0;
                        if (view.NoteVisibleForTest && hasDiscount && hasGrand)
                            okCount++;
                        else
                            bad += def.ShortCode + ":vis=" + view.NoteVisibleForTest + ",disc=" + hasDiscount + ",grand=" + hasGrand + "; ";
                    }
                    finally
                    {
                        host.Close();
                    }
                }
            }
            detail = okCount + "/4" + (bad.Length > 0 ? " " + bad : "");
            return okCount == 4;
        }

        private static void ReportSqlB2_TestViewCostPermission_B2_7(
            string db,
            SqlReportService svc,
            ReportSqlB2Fixture fx)
        {
            var noCostSession = new UserSession
            {
                UserId = "selftest_b2_nocost",
                UserName = "b2_nocost",
                DisplayName = "B2 Không xem giá nhập",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = new FunctionPermissions(false)
            };

            var permsWithCost = new FunctionPermissions(false);
            permsWithCost.Add(ItemSalesConstants.ViewCostFunctionId, ItemSalesConstants.ViewCostPermissionName, RoleModes.View);
            var withCostSession = new UserSession
            {
                UserId = "selftest_b2_cost",
                UserName = "b2_cost",
                DisplayName = "B2 Có xem giá nhập",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = permsWithCost
            };

            SqlReportCode[] costCodes =
            {
                SqlReportCode.GrossProfitSummaryByCost,
                SqlReportCode.GrossProfitSummaryByBuyPrice,
                SqlReportCode.GrossProfitDetailByCost,
                SqlReportCode.GrossProfitDetailByBuyPrice
            };

            int deniedOkCount = 0;
            string deniedDetail = "";
            string tempDeniedXls = Path.Combine(Path.GetTempPath(), "kazuko_b2_denied_" + DbHelper.NewId().Substring(0, 8) + ".xls");

            try
            {
                for (int i = 0; i < costCodes.Length; i++)
                {
                    SqlReportDefinition def = SqlReportRegistry.GetByCode(costCodes[i]);
                    string reportId = FindReportIdByPrefix(db, def.ReportIdPrefix);

                    // 1) Kiểm tầng Service & PrintDataBuilder: AccessDenied, Table0 & DataSet in rỗng, không có cột giá vốn.
                    bool svcAndPrintOk;
                    using (SqlReportResult res = ExecB2(svc, noCostSession, def.Code, fx.GrossFrom, fx.GrossTo, "@DNHOMHANGHOAID", ""))
                    using (PrintJobData job = SqlReportPrintDataBuilder.Build(res, null, null, null, null, "selftest"))
                    {
                        DataTable printTable = job.DataSet != null && job.DataSet.Tables.Count > 0 ? job.DataSet.Tables[0] : null;
                        bool noCostCols = !HasCostColumn(res.Table) && !HasCostColumn(printTable);
                        svcAndPrintOk = res.AccessDenied
                            && res.ErrorMessage == SqlReportRegistry.NoViewCostPermissionMessage
                            && res.Table.Rows.Count == 0 && res.Table.Columns.Count == 0
                            && printTable != null && printTable.Rows.Count == 0 && printTable.Columns.Count == 0
                            && noCostCols;
                    }

                    // 2) Kiểm màn ReportSqlView thật: hiện thông báo, không truy vấn, lưới rỗng, chặn In & Xuất Excel.
                    bool uiOk = false;
                    using (var host = MakeOffscreenHost())
                    {
                        var view = new ReportSqlView(noCostSession, reportId, def.DefaultTitle)
                        {
                            Dock = DockStyle.Fill,
                            SuppressErrorPopup = true
                        };
                        host.Controls.Add(view);
                        host.Show();
                        Application.DoEvents();
                        try
                        {
                            var fakeExport = new FakeB1GridExportOutput { TargetPath = tempDeniedXls };
                            view.GridExportOutputForTest = fakeExport;

                            view.LoadButtonForTest.PerformClick();
                            view.PreviewButtonForTest.PerformClick();
                            view.GridButtonForTest.PerformClick();
                            bool printAllowed = view.PrintCurrentReport();
                            bool exportAllowed = view.ExportExcel();
                            Application.DoEvents();

                            uiOk = view.IsAccessDeniedForTest
                                && view.AccessDeniedLabelForTest.Visible
                                && view.AccessDeniedLabelForTest.Text == SqlReportRegistry.NoViewCostPermissionMessage
                                && view.LoadCountForTest == 0
                                && view.LoadedResultForTest == null
                                && view.CurrentReportForTest == null
                                && view.GridForTest.Rows.Count == 0
                                && view.GridForTest.Columns.Count == 0
                                && !printAllowed && !exportAllowed
                                && !File.Exists(tempDeniedXls);
                        }
                        finally
                        {
                            host.Close();
                        }
                    }

                    if (svcAndPrintOk && uiOk)
                        deniedOkCount++;
                    else
                        deniedDetail += def.ShortCode + "(svc=" + svcAndPrintOk + ",ui=" + uiOk + "); ";
                }

                // 3) Có quyền "Xem giá nhập" thì LG-TH-VON tải đủ dữ liệu và xem trước được.
                bool grantedOk = false;
                string vonId = FindReportIdByPrefix(db, SqlReportRegistry.GrossProfitSummaryByCostPrefix);
                using (var host = MakeOffscreenHost())
                {
                    var view = new ReportSqlView(withCostSession, vonId, "LG-TH-VON")
                    {
                        Dock = DockStyle.Fill,
                        SuppressErrorPopup = true
                    };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        SetDateControl(view, "@FromDate", fx.GrossFrom);
                        SetDateControl(view, "@ToDate", fx.GrossTo);
                        view.PreviewButtonForTest.PerformClick();
                        Application.DoEvents();
                        grantedOk = !view.IsAccessDeniedForTest
                            && !view.AccessDeniedLabelForTest.Visible
                            && view.GridForTest.Rows.Count == 4
                            && view.CurrentReportForTest != null
                            && view.CurrentReportForTest.PreparedPages != null
                            && view.CurrentReportForTest.PreparedPages.Count >= 1;
                    }
                    finally
                    {
                        host.Close();
                    }
                }

                // 4) Báo cáo không dùng giá vốn (TOP20) vẫn chạy bình thường với người không có quyền Xem giá nhập.
                bool nonCostAllowedOk;
                using (SqlReportResult top20 = ExecB2(svc, noCostSession, SqlReportCode.Top20BestSellingItems,
                    fx.Top20From, fx.Top20To, "@DNHOMMATHANGID", fx.GroupTop20Id))
                {
                    nonCostAllowedOk = !top20.AccessDenied && top20.Table.Rows.Count == 20;
                }

                Check("Báo cáo B2 (B2-7 quyền Xem giá nhập): không có quyền -> thông báo, lưới/DataSet in/Excel rỗng & không cột giá vốn (4/4); có quyền -> đủ dữ liệu",
                    deniedOkCount == 4 && grantedOk && nonCostAllowedOk,
                    SingleLine("denied=" + deniedOkCount + "/4, granted=" + grantedOk + ", nonCostOk=" + nonCostAllowedOk
                        + (deniedDetail.Length > 0 ? ", " + deniedDetail : "")));
            }
            finally
            {
                if (File.Exists(tempDeniedXls))
                {
                    try { File.Delete(tempDeniedXls); } catch { }
                }
            }
        }

        private static bool HasCostColumn(DataTable dt)
        {
            if (dt == null)
                return false;
            return dt.Columns.Contains("GIANHAP")
                || dt.Columns.Contains("GIAVON")
                || dt.Columns.Contains("GIATRIVON")
                || dt.Columns.Contains("LOINHUAN");
        }
    }
}
