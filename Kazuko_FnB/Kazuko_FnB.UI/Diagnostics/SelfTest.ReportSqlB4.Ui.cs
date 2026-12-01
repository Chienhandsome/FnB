using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest giao diện menu B4-1 (kể cả lọc Mẫu 80 rỗng ở TONKHO/XNT),
    /// lookup &amp; bắt buộc Mặt hàng của THEKHO (B4-5 UI) và quyền "Xem giá nhập" cho TONKHO/XNT (B4-7).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportSqlB4_TestUiAndMenu_B4_1(string db)
        {
            int openedSqlCount = 0;
            bool allLabelsMatchParams = true;
            bool tonKhoNoEmptyTpl = false;
            bool xntNoEmptyTpl = false;
            bool b1StillOpens = false;
            bool b2StillOpens = false;
            bool b3StillOpens = false;
            string detail = "";

            List<SqlReportDefinition> b4Defs = SqlReportRegistry.GetByBatch(4);
            using (MainForm form = ShowReportB0MainFormOffscreen(CreateReportB0AdminSession(db)))
            {
                try
                {
                    ToolStripMenuItem reportRoot = FindTopMenuByTitle(form.MainMenuStrip, "Báo cáo");
                    var repo = new SqlReportRepository(db);

                    for (int d = 0; d < b4Defs.Count; d++)
                    {
                        SqlReportDefinition def = b4Defs[d];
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

                        if (def.Code == SqlReportCode.InventoryStock)
                            tonKhoNoEmptyTpl = AreLoadedReportTemplatesNonEmpty(view);
                        else if (def.Code == SqlReportCode.StockInOutSummary)
                            xntNoEmptyTpl = AreLoadedReportTemplatesNonEmpty(view);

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

                    ToolStripMenuItem b1Item = FindMenuStripItemByReportPrefix(reportRoot, SqlReportRegistry.CustomerDebtPeriodPrefix);
                    if (b1Item != null)
                    {
                        b1Item.PerformClick();
                        Application.DoEvents();
                        b1StillOpens = FindActiveTabView(form) is ReportSqlView;
                    }

                    ToolStripMenuItem b2Item = FindMenuStripItemByReportPrefix(reportRoot, SqlReportRegistry.Top20BestSellingItemsPrefix);
                    if (b2Item != null)
                    {
                        b2Item.PerformClick();
                        Application.DoEvents();
                        b2StillOpens = FindActiveTabView(form) is ReportSqlView;
                    }

                    ToolStripMenuItem b3Item = FindMenuStripItemByReportPrefix(reportRoot, SqlReportB3Definitions.SalesDetailByDayPrefix);
                    if (b3Item != null)
                    {
                        b3Item.PerformClick();
                        Application.DoEvents();
                        b3StillOpens = FindActiveTabView(form) is ReportSqlView;
                    }
                }
                finally
                {
                    if (!form.IsDisposed)
                        form.Close();
                }
            }

            Check("B4-1: đủ 7 mục lá kho mở ReportSqlView khớp SREPORT.PARAMS, TONKHO/XNT bỏ Mẫu 80 rỗng, các mục B1–B3 giữ nguyên",
                openedSqlCount == 7 && allLabelsMatchParams && tonKhoNoEmptyTpl && xntNoEmptyTpl
                    && b1StillOpens && b2StillOpens && b3StillOpens,
                SingleLine("opened=" + openedSqlCount + "/7, paramsOk=" + allLabelsMatchParams
                    + ", tonTpl=" + tonKhoNoEmptyTpl + ", xntTpl=" + xntNoEmptyTpl
                    + ", b1=" + b1StillOpens + ", b2=" + b2StillOpens + ", b3=" + b3StillOpens
                    + (detail.Length > 0 ? ", " + detail : "")));
        }

        private static bool AreLoadedReportTemplatesNonEmpty(ReportSqlView view)
        {
            if (view == null || view.TemplateComboForTest == null || view.TemplateComboForTest.Items.Count < 1)
                return false;
            for (int i = 0; i < view.TemplateComboForTest.Items.Count; i++)
            {
                var rec = view.TemplateComboForTest.Items[i] as PrintTemplateRecord;
                if (rec == null || string.IsNullOrWhiteSpace(rec.TemplateXml))
                    return false;
            }
            return true;
        }

        private static bool VerifyStockCardLookupAndRequiredOnUi(
            string db, UserSession session, ReportSqlB4Fixture fx, out string detail)
        {
            detail = "";
            string reportId = FindReportIdByPrefix(db, SqlReportB4Definitions.StockCardPrefix);
            if (string.IsNullOrEmpty(reportId))
            {
                detail = "noId";
                return false;
            }

            using (var host = MakeOffscreenHost())
            {
                var view = new ReportSqlView(session, reportId, "THẺ KHO")
                {
                    Dock = DockStyle.Fill,
                    SuppressErrorPopup = true
                };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    var prodCombo = view.FindFilterControlForTest("@DMATHANGID") as ComboBox;
                    bool hasType0 = false;
                    bool hasType2 = false;
                    bool hasOtherType = false;
                    if (prodCombo != null)
                    {
                        for (int i = 0; i < prodCombo.Items.Count; i++)
                        {
                            var li = prodCombo.Items[i] as SqlReportLookupItem;
                            if (li == null) continue;
                            if (string.Equals(li.Id, fx.ProdTheKhoId, StringComparison.OrdinalIgnoreCase)) hasType0 = true;
                            if (string.Equals(li.Id, fx.ProdMatId, StringComparison.OrdinalIgnoreCase)) hasType2 = true;
                            if (string.Equals(li.Id, fx.ProdOtherTypeId, StringComparison.OrdinalIgnoreCase)) hasOtherType = true;
                        }
                    }

                    // Thiếu mặt hàng (đang ở mục rỗng index 0): bấm Tải dữ liệu -> báo bắt buộc, không chạy truy vấn, không văng.
                    int beforeClick = view.LoadCountForTest;
                    view.LoadButtonForTest.PerformClick();
                    Application.DoEvents();

                    bool requiredBlocked = view.LoadCountForTest == beforeClick
                        && !string.IsNullOrWhiteSpace(view.LastWarningMessageForTest)
                        && string.IsNullOrEmpty(view.LastErrorMessageForTest);

                    detail = "t0=" + hasType0 + ",t2=" + hasType2 + ",other=" + hasOtherType + ",reqBlock=" + requiredBlocked;
                    return hasType0 && hasType2 && !hasOtherType && requiredBlocked;
                }
                finally
                {
                    host.Close();
                }
            }
        }

        private static void ReportSqlB4_TestViewCostPermission_B4_7(
            string db, SqlReportService svc, ReportSqlB4Fixture fx)
        {
            var noCostSession = new UserSession
            {
                UserId = "selftest_b4_nocost",
                UserName = "b4_nocost",
                DisplayName = "B4 Không xem giá nhập",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = new FunctionPermissions(false)
            };

            var permsWithCost = new FunctionPermissions(false);
            permsWithCost.Add(ItemSalesConstants.ViewCostFunctionId, ItemSalesConstants.ViewCostPermissionName, RoleModes.View);
            var withCostSession = new UserSession
            {
                UserId = "selftest_b4_cost",
                UserName = "b4_cost",
                DisplayName = "B4 Có xem giá nhập",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = permsWithCost
            };

            string tonXls = Path.Combine(Path.GetTempPath(), "kazuko_b4_ton_nocost_" + DbHelper.NewId().Substring(0, 8) + ".xls");
            string xntXls = Path.Combine(Path.GetTempPath(), "kazuko_b4_xnt_nocost_" + DbHelper.NewId().Substring(0, 8) + ".xls");

            try
            {
                // 1) TONKHO không có quyền: vẫn chạy, Table0 & DataSet in giữ cột nhưng GIAVON/GIATRIVON = 0, GIABAN/GIATRIBAN giữ nguyên;
                // lưới, Excel và chuỗi sao chép không có cột/giá vốn (15000, 210000).
                string tonNoCostDetail;
                bool tonNoCostOk = VerifyTonKhoNoCostPermission(db, svc, noCostSession, fx, tonXls, out tonNoCostDetail);

                // 2) XNT không có quyền: vẫn chạy, Table0 & DataSet in gán 0 cho GIAVON/GIATRITONDAU/GIATRINHAP/GIATRIXUAT/GIATRITON;
                // lưới, Excel và chuỗi sao chép không có cột/giá trị vốn (12000, 120000, 48000, 72000).
                string xntNoCostDetail;
                bool xntNoCostOk = VerifyXntNoCostPermission(db, svc, noCostSession, fx, xntXls, out xntNoCostDetail);

                // 3) Có quyền "Xem giá nhập": cả TONKHO và XNT có đủ cột và số liệu giá vốn trên lưới và Table0.
                bool grantedOk = VerifyB4WithCostPermission(svc, withCostSession, fx);

                Check("B4-7 quyền Xem giá nhập: không quyền vẫn chạy số lượng nhưng không lộ giá vốn/giá trị vốn ở lưới, DataSet in, Excel, sao chép; có quyền đủ dữ liệu",
                    tonNoCostOk && xntNoCostOk && grantedOk,
                    SingleLine("tonNoCost=" + tonNoCostOk + "(" + tonNoCostDetail + "), xntNoCost=" + xntNoCostOk
                        + "(" + xntNoCostDetail + "), granted=" + grantedOk));
            }
            finally
            {
                SafeDeleteFile(tonXls);
                SafeDeleteFile(xntXls);
            }
        }

        private static bool VerifyTonKhoNoCostPermission(
            string db, SqlReportService svc, UserSession noCostSession, ReportSqlB4Fixture fx,
            string xlsPath, out string detail)
        {
            detail = "";
            bool svcAndPrintOk;
            using (SqlReportResult res = ExecB4ToDate(svc, noCostSession, SqlReportCode.InventoryStock, fx.PeriodTo, fx.WhAId, fx.Group1Id))
            using (PrintJobData job = SqlReportPrintDataBuilder.Build(res, null, null, null, null, "selftest"))
            {
                DataRow rSvc = FindRowByString(res.Table, "MAHANG", fx.ProdTonCode);
                DataTable printDt = job.DataSet != null && job.DataSet.Tables.Count > 0 ? job.DataSet.Tables[0] : null;
                DataRow rPrint = printDt == null ? null : FindRowByString(printDt, "MAHANG", fx.ProdTonCode);

                svcAndPrintOk = !res.AccessDenied && rSvc != null && rPrint != null
                    && DbHelper.Dec(rSvc["TON"]) == 14m
                    && DbHelper.Dec(rSvc["GIAVON"]) == 0m && DbHelper.Dec(rSvc["GIATRIVON"]) == 0m
                    && DbHelper.Dec(rSvc["GIABAN"]) == 25000m && DbHelper.Dec(rSvc["GIATRIBAN"]) == 350000m
                    && DbHelper.Dec(rPrint["GIAVON"]) == 0m && DbHelper.Dec(rPrint["GIATRIVON"]) == 0m
                    && DbHelper.Dec(rPrint["GIABAN"]) == 25000m && DbHelper.Dec(rPrint["GIATRIBAN"]) == 350000m;
            }

            bool uiOk = false;
            string reportId = FindReportIdByPrefix(db, SqlReportB4Definitions.InventoryStockPrefix);
            using (var host = MakeOffscreenHost())
            {
                var view = new ReportSqlView(noCostSession, reportId, "TONKHO")
                {
                    Dock = DockStyle.Fill,
                    SuppressErrorPopup = true
                };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    SetDateControl(view, "@ToDate", fx.PeriodTo);
                    view.SelectLookupByIdForTest("@DKHOHANGID", fx.WhAId);
                    view.SelectLookupByIdForTest("@DNHOMMATHANGID", fx.Group1Id);
                    view.PreviewButtonForTest.PerformClick();
                    view.GridButtonForTest.PerformClick();
                    Application.DoEvents();

                    DataGridView grid = view.GridForTest;
                    bool noCostColsInGrid = !grid.Columns.Contains("GIAVON") && !grid.Columns.Contains("GIATRIVON");
                    bool sellColsVisible = grid.Columns.Contains("GIABAN") && grid.Columns["GIABAN"].Visible
                        && grid.Columns.Contains("GIATRIBAN") && grid.Columns["GIATRIBAN"].Visible;

                    bool copyOk = VerifyGridCopyContainsNoSecrets(grid, "15000", "15.000", "210000", "210.000");

                    var fakeExport = new FakeB1GridExportOutput { TargetPath = xlsPath };
                    view.GridExportOutputForTest = fakeExport;
                    view.ExportExcelButtonForTest.PerformClick();
                    Application.DoEvents();
                    XlsSheetSnapshot snap = File.Exists(xlsPath) ? ReadFirstXlsSheet(xlsPath) : null;
                    bool xlsOk = snap != null && string.IsNullOrEmpty(fakeExport.ErrorMessage)
                        && !XlsSheetContainsSubstring(snap, "Giá vốn")
                        && !XlsSheetContainsSubstring(snap, "Giá trị vốn")
                        && !XlsSheetContainsSubstring(snap, "15000")
                        && !XlsSheetContainsSubstring(snap, "210000")
                        && XlsSheetContainsSubstring(snap, "350000");

                    bool previewOk = view.CurrentReportForTest != null
                        && view.CurrentReportForTest.PreparedPages != null
                        && view.CurrentReportForTest.PreparedPages.Count >= 1;

                    uiOk = !view.IsAccessDeniedForTest && grid.Rows.Count >= 1
                        && noCostColsInGrid && sellColsVisible && copyOk && xlsOk && previewOk;
                    detail = "svc=" + svcAndPrintOk + ",grid=" + noCostColsInGrid + ",sell=" + sellColsVisible
                        + ",copy=" + copyOk + ",xls=" + xlsOk + ",prev=" + previewOk;
                }
                finally
                {
                    host.Close();
                }
            }
            return svcAndPrintOk && uiOk;
        }

        private static bool VerifyXntNoCostPermission(
            string db, SqlReportService svc, UserSession noCostSession, ReportSqlB4Fixture fx,
            string xlsPath, out string detail)
        {
            detail = "";
            bool svcAndPrintOk;
            var req = new SqlReportRequest { Code = SqlReportCode.StockInOutSummary };
            req.ParamValues["@FromDate"] = fx.PeriodFrom;
            req.ParamValues["@ToDate"] = fx.PeriodTo;
            req.ParamValues["@DKHOHANGID"] = fx.WhAId;
            req.ParamValues["@DNHOMHANGID"] = fx.Group1Id;

            using (SqlReportResult res = svc.Execute(req, noCostSession))
            using (PrintJobData job = SqlReportPrintDataBuilder.Build(res, null, null, null, null, "selftest"))
            {
                DataRow rSvc = FindRowByString(res.Table, "MAHANG", fx.ProdXntCode);
                DataTable printDt = job.DataSet != null && job.DataSet.Tables.Count > 0 ? job.DataSet.Tables[0] : null;
                DataRow rPrint = printDt == null ? null : FindRowByString(printDt, "MAHANG", fx.ProdXntCode);

                svcAndPrintOk = !res.AccessDenied && rSvc != null && rPrint != null
                    && DbHelper.Dec(rSvc["TONDAU"]) == 10m && DbHelper.Dec(rSvc["XUAT"]) == 4m && DbHelper.Dec(rSvc["TON"]) == 6m
                    && DbHelper.Dec(rSvc["GIAVON"]) == 0m
                    && DbHelper.Dec(rSvc["GIATRITONDAU"]) == 0m
                    && DbHelper.Dec(rSvc["GIATRINHAP"]) == 0m
                    && DbHelper.Dec(rSvc["GIATRIXUAT"]) == 0m
                    && DbHelper.Dec(rSvc["GIATRITON"]) == 0m
                    && DbHelper.Dec(rPrint["GIAVON"]) == 0m
                    && DbHelper.Dec(rPrint["GIATRITONDAU"]) == 0m
                    && DbHelper.Dec(rPrint["GIATRINHAP"]) == 0m
                    && DbHelper.Dec(rPrint["GIATRIXUAT"]) == 0m
                    && DbHelper.Dec(rPrint["GIATRITON"]) == 0m;
            }

            bool uiOk = false;
            string reportId = FindReportIdByPrefix(db, SqlReportB4Definitions.StockInOutSummaryPrefix);
            using (var host = MakeOffscreenHost())
            {
                var view = new ReportSqlView(noCostSession, reportId, "XNT")
                {
                    Dock = DockStyle.Fill,
                    SuppressErrorPopup = true
                };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    SetDateControl(view, "@FromDate", fx.PeriodFrom);
                    SetDateControl(view, "@ToDate", fx.PeriodTo);
                    view.SelectLookupByIdForTest("@DKHOHANGID", fx.WhAId);
                    view.SelectLookupByIdForTest("@DNHOMHANGID", fx.Group1Id);
                    view.PreviewButtonForTest.PerformClick();
                    view.GridButtonForTest.PerformClick();
                    Application.DoEvents();

                    DataGridView grid = view.GridForTest;
                    bool noCostColsInGrid = !grid.Columns.Contains("GIAVON")
                        && !grid.Columns.Contains("GIATRITONDAU")
                        && !grid.Columns.Contains("GIATRINHAP")
                        && !grid.Columns.Contains("GIATRIXUAT")
                        && !grid.Columns.Contains("GIATRITON");

                    bool copyOk = VerifyGridCopyContainsNoSecrets(grid,
                        "12000", "12.000", "120000", "120.000", "48000", "48.000", "72000", "72.000");

                    var fakeExport = new FakeB1GridExportOutput { TargetPath = xlsPath };
                    view.GridExportOutputForTest = fakeExport;
                    view.ExportExcelButtonForTest.PerformClick();
                    Application.DoEvents();
                    XlsSheetSnapshot snap = File.Exists(xlsPath) ? ReadFirstXlsSheet(xlsPath) : null;
                    bool xlsOk = snap != null && string.IsNullOrEmpty(fakeExport.ErrorMessage)
                        && !XlsSheetContainsSubstring(snap, "Giá vốn")
                        && !XlsSheetContainsSubstring(snap, "Giá trị tồn")
                        && !XlsSheetContainsSubstring(snap, "12000")
                        && !XlsSheetContainsSubstring(snap, "120000")
                        && !XlsSheetContainsSubstring(snap, "48000")
                        && !XlsSheetContainsSubstring(snap, "72000");

                    bool previewOk = view.CurrentReportForTest != null
                        && view.CurrentReportForTest.PreparedPages != null
                        && view.CurrentReportForTest.PreparedPages.Count >= 1;

                    uiOk = !view.IsAccessDeniedForTest && grid.Rows.Count >= 1
                        && noCostColsInGrid && copyOk && xlsOk && previewOk;
                    detail = "svc=" + svcAndPrintOk + ",grid=" + noCostColsInGrid
                        + ",copy=" + copyOk + ",xls=" + xlsOk + ",prev=" + previewOk;
                }
                finally
                {
                    host.Close();
                }
            }
            return svcAndPrintOk && uiOk;
        }

        private static bool VerifyB4WithCostPermission(
            SqlReportService svc, UserSession withCostSession, ReportSqlB4Fixture fx)
        {
            bool tonOk;
            using (SqlReportResult rTon = ExecB4ToDate(svc, withCostSession, SqlReportCode.InventoryStock, fx.PeriodTo, fx.WhAId, fx.Group1Id))
            {
                DataRow r = FindRowByString(rTon.Table, "MAHANG", fx.ProdTonCode);
                bool hasVisibleCostMeta = rTon.Columns.Exists(c => c.ColumnName == "GIAVON" && !c.ExcludeFromGrid && !c.IsHidden);
                tonOk = r != null && DbHelper.Dec(r["GIAVON"]) == 15000m && DbHelper.Dec(r["GIATRIVON"]) == 210000m && hasVisibleCostMeta;
            }

            bool xntOk;
            var req = new SqlReportRequest { Code = SqlReportCode.StockInOutSummary };
            req.ParamValues["@FromDate"] = fx.PeriodFrom;
            req.ParamValues["@ToDate"] = fx.PeriodTo;
            req.ParamValues["@DKHOHANGID"] = fx.WhAId;
            req.ParamValues["@DNHOMHANGID"] = fx.Group1Id;
            using (SqlReportResult rXnt = svc.Execute(req, withCostSession))
            {
                DataRow r = FindRowByString(rXnt.Table, "MAHANG", fx.ProdXntCode);
                bool hasVisibleCostMeta = rXnt.Columns.Exists(c => c.ColumnName == "GIATRITON" && !c.ExcludeFromGrid && !c.IsHidden);
                xntOk = r != null && DbHelper.Dec(r["GIAVON"]) == 12000m && DbHelper.Dec(r["GIATRITON"]) == 72000m && hasVisibleCostMeta;
            }
            return tonOk && xntOk;
        }

        private static bool VerifyGridCopyContainsNoSecrets(DataGridView grid, params string[] forbiddenSubstrings)
        {
            if (grid == null || grid.Rows.Count == 0)
                return false;
            grid.SelectAll();
            string copyText = DetailGridMenu.BuildSelectionCopyText(grid) ?? "";
            DataObject clipObj = grid.GetClipboardContent();
            string clipText = clipObj != null ? (clipObj.GetText() ?? "") : "";
            string combined = copyText + "\t" + clipText;
            for (int i = 0; i < forbiddenSubstrings.Length; i++)
            {
                if (combined.IndexOf(forbiddenSubstrings[i], StringComparison.Ordinal) >= 0)
                    return false;
            }
            return copyText.Length > 0;
        }
    }
}
