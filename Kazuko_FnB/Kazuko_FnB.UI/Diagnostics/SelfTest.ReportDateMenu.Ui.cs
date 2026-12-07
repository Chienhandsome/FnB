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
    /// Selftest giao diện menu mốc ngày trên view thật:
    /// MN-3 &amp; MN-5 (<see cref="AutoReportView"/>: nút ▼, không còn ComboBox cũ, đổi theme, menu đầy đủ, Hôm qua, Tất cả tải đủ ngoài tháng)
    /// và MN-4 (<see cref="ReportSqlView"/>: có cặp @FromDate/@ToDate hiện nút ▼ với menu rút gọn; không có cặp thì không hiện nút).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportDateMenu_TestAutoReportView_MN3_MN5(string db)
        {
            UserSession savedSession = AppSession.Current;
            ThemeTokens savedTheme = ThemeManager.Current;
            string oldOrderId = null;
            string todayOrderId = null;
            bool ok = false;
            string detail = "";

            try
            {
                UserSession session = CreateReportB0AdminSession(db);
                AppSession.Current = session;
                var svc = new AutoReportService(db);
                string reportId = svc.FindReportIdByPrefix(AutoReportRegistry.SalesSummaryByDayPrefix);
                DateTime serverDate = svc.GetServerDate().Date;

                // Seed 1 hóa đơn năm 1971 (ngoài tháng hiện tại) và 1 hóa đơn ngày máy chủ để kiểm chọn "Tất cả".
                var oldDate = new DateTime(1971, 5, 15, 10, 0, 0);
                oldOrderId = InsertMinimalPaidOrderForDateMenuTest(db, "MN3-OLD", oldDate, 12345m);
                todayOrderId = InsertMinimalPaidOrderForDateMenuTest(db, "MN3-NOW", serverDate.AddHours(10), 54321m);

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

                    ThemedContextMenu openMenu = null;
                    try
                    {
                        DateRangeMenuButton btn = view.FindDateMenuButtonForTest();
                        bool hasBtn = btn != null && btn.Text == "▼" && btn.Mode == DateRangeMenuMode.Full;
                        bool noPresetCombo = !HasPresetOptionComboInTree(view.TopBarForTest);
                        DateTime realServerDate = view.ContextForTest.ServerDate.Date;

                        // Kiểm thứ tự menu đầy đủ với T = 07/12/2026.
                        view.ContextForTest.ServerDate = new DateTime(2026, 12, 7);
                        btn.PerformClick();
                        Application.DoEvents();
                        openMenu = btn.CurrentMenuForTest;
                        const string expectedFullOrder =
                            "Từ trước ngày hôm nay|---|Hôm nay|Hôm qua|---|Tuần này|Tuần trước|---|" +
                            "Tháng này|Tháng trước|Tháng|---|Quý này|Quý trước|Quý|---|Năm nay|Năm ngoái|---|Tất cả";
                        bool fullOrderOk = DescribeMenuTopLevel(openMenu) == expectedFullOrder;
                        bool monthSubsOk = DescribeSubMenu(openMenu, "Tháng")
                            == "Tháng 1|Tháng 2|Tháng 3|Tháng 4|Tháng 5|Tháng 6|Tháng 7|Tháng 8|Tháng 9|Tháng 10|Tháng 11";
                        bool quarterSubsOk = DescribeSubMenu(openMenu, "Quý") == "Quý 1|Quý 2|Quý 3|Quý 4";
                        if (openMenu != null) openMenu.Close();

                        // Tháng 1 không hiện mục "Tháng ▸".
                        view.ContextForTest.ServerDate = new DateTime(2026, 1, 15);
                        btn.PerformClick();
                        Application.DoEvents();
                        openMenu = btn.CurrentMenuForTest;
                        bool janHidesMonth = FindTopMenuItem(openMenu, "Tháng") == null;
                        if (openMenu != null) openMenu.Close();

                        // Chọn "Tháng 3" và "Quý 2" với T = 07/12/2026 qua mục menu thật.
                        view.ContextForTest.ServerDate = new DateTime(2026, 12, 7);
                        btn.PerformClick();
                        Application.DoEvents();
                        openMenu = btn.CurrentMenuForTest;
                        ToolStripMenuItem m3Item = FindSubMenuItem(openMenu, "Tháng", "Tháng 3");
                        if (m3Item != null) m3Item.PerformClick();
                        Application.DoEvents();
                        DateTime? m3F, m3T;
                        bool m3Ok = view.GetDateRangeForTest(out m3F, out m3T)
                            && m3F == new DateTime(2026, 3, 1) && m3T == new DateTime(2026, 3, 31);

                        btn.PerformClick();
                        Application.DoEvents();
                        openMenu = btn.CurrentMenuForTest;
                        ToolStripMenuItem q2Item = FindSubMenuItem(openMenu, "Quý", "Quý 2");
                        if (q2Item != null) q2Item.PerformClick();
                        Application.DoEvents();
                        DateTime? q2F, q2T;
                        bool q2Ok = view.GetDateRangeForTest(out q2F, out q2T)
                            && q2F == new DateTime(2026, 4, 1) && q2T == new DateTime(2026, 6, 30);

                        // Khôi phục ngày máy chủ thật: kiểm Hôm qua, Từ trước ngày hôm nay, Tất cả.
                        view.ContextForTest.ServerDate = realServerDate;
                        btn.PerformClick();
                        Application.DoEvents();
                        openMenu = btn.CurrentMenuForTest;
                        ToolStripMenuItem yestItem = FindTopMenuItem(openMenu, "Hôm qua");
                        if (yestItem != null) yestItem.PerformClick();
                        Application.DoEvents();
                        DateTime? yF, yT;
                        bool yesterdayOk = view.GetDateRangeForTest(out yF, out yT)
                            && yF == realServerDate.AddDays(-1) && yT == realServerDate.AddDays(-1);

                        btn.PerformClick();
                        Application.DoEvents();
                        openMenu = btn.CurrentMenuForTest;
                        ToolStripMenuItem beforeItem = FindTopMenuItem(openMenu, "Từ trước ngày hôm nay");
                        if (beforeItem != null) beforeItem.PerformClick();
                        Application.DoEvents();
                        DateTime? bF, bT;
                        bool beforeOk = view.GetDateRangeForTest(out bF, out bT)
                            && !bF.HasValue && bT == realServerDate;

                        btn.PerformClick();
                        Application.DoEvents();
                        openMenu = btn.CurrentMenuForTest;
                        ToolStripMenuItem allItem = FindTopMenuItem(openMenu, "Tất cả");
                        if (allItem != null) allItem.PerformClick();
                        Application.DoEvents();
                        DateTime? allF, allT;
                        bool allUiEmpty = view.GetDateRangeForTest(out allF, out allT) && !allF.HasValue && !allT.HasValue;

                        Dictionary<string, AutoReportFilterValue> collected = view.CollectFilterValuesForTest();
                        bool filterNullOk = false;
                        foreach (KeyValuePair<string, AutoReportFilterValue> kv in collected)
                        {
                            if (kv.Value != null && !kv.Value.DateFrom.HasValue && !kv.Value.DateTo.HasValue)
                                filterNullOk = true;
                        }

                        view.LoadButtonForTest.PerformClick();
                        Application.DoEvents();
                        AutoReportResult loaded = view.LoadedResultForTest;
                        bool noDateClauseInSql = loaded != null && loaded.BuiltQuery != null
                            && loaded.BuiltQuery.Sql.IndexOf("@F0", StringComparison.OrdinalIgnoreCase) < 0
                            && loaded.BuiltQuery.Sql.IndexOf("@T0", StringComparison.OrdinalIgnoreCase) < 0;
                        bool hasOldAndTodayRows = loaded != null && loaded.Table != null
                            && TableHasDateRow(loaded.Table, oldDate.Date)
                            && TableHasDateRow(loaded.Table, serverDate);

                        // MN-5: đổi theme cập nhật màu nút ▼ theo ThemeTokens.
                        ThemeTokens alt = PickAlternateThemeForReportB0(savedTheme);
                        ThemeManager.Apply(alt);
                        Application.DoEvents();
                        bool themedBtnOk = btn.FillColor == alt.Primary && btn.TextColor == alt.OnPrimary;
                        ThemeManager.Apply(savedTheme);
                        Application.DoEvents();

                        ok = hasBtn && noPresetCombo && fullOrderOk && monthSubsOk && quarterSubsOk
                            && janHidesMonth && m3Ok && q2Ok && yesterdayOk && beforeOk && allUiEmpty
                            && filterNullOk && noDateClauseInSql && hasOldAndTodayRows && themedBtnOk;
                        detail = "btn=" + hasBtn + ", noCbo=" + noPresetCombo + ", order=" + fullOrderOk
                            + ", mSub=" + monthSubsOk + ", qSub=" + quarterSubsOk + ", janHide=" + janHidesMonth
                            + ", m3=" + m3Ok + ", q2=" + q2Ok + ", yest=" + yesterdayOk + ", before=" + beforeOk
                            + ", allEmpty=" + allUiEmpty + ", fltNull=" + filterNullOk
                            + ", noSqlDate=" + noDateClauseInSql + ", rows=" + hasOldAndTodayRows
                            + ", theme=" + themedBtnOk;
                    }
                    finally
                    {
                        if (openMenu != null && !openMenu.IsDisposed)
                            openMenu.Close();
                        host.Close();
                    }
                }
            }
            finally
            {
                ThemeManager.Apply(savedTheme);
                if (!string.IsNullOrEmpty(oldOrderId))
                    SafeDeleteById(db, "TDONHANG", oldOrderId);
                if (!string.IsNullOrEmpty(todayOrderId))
                    SafeDeleteById(db, "TDONHANG", todayOrderId);
                AppSession.Current = savedSession;
            }

            Check("MN-3 & MN-5 AutoReportView: có nút ▼ (bỏ ComboBox cũ, theo theme), đủ menu đúng thứ tự §2, Hôm qua=T-1, Tất cả để trống & tải đủ ngoài tháng",
                ok,
                SingleLine(detail));
        }

        private static void ReportDateMenu_TestReportSqlView_MN4(string db)
        {
            UserSession savedSession = AppSession.Current;
            bool ok = false;
            string detail = "";

            try
            {
                UserSession session = CreateReportB0AdminSession(db);
                AppSession.Current = session;

                // 1) Báo cáo SQL có cả @FromDate và @ToDate: Báo cáo tồn quỹ (4c7c3a16).
                string tonQuyId = FindReportIdByPrefix(db, SqlReportRegistry.CashFundBalancePrefix);
                bool hasBtn = false;
                bool placedAfterTo = false;
                bool sqlOrderOk = false;
                bool excludesThreeOk = false;
                bool monthSubsOk = false;
                bool lastMonthDecOk = false;
                bool janHidesMonth = false;
                bool lastMonthJanOk = false;

                using (var host = MakeOffscreenHost())
                {
                    var view = new ReportSqlView(session, tonQuyId, "BÁO CÁO TỒN QUỸ")
                    {
                        Dock = DockStyle.Fill,
                        SuppressErrorPopup = true
                    };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();

                    ThemedContextMenu openMenu = null;
                    try
                    {
                        DateRangeMenuButton btn = view.FindDateMenuButtonForTest();
                        var fromBox = view.FindFilterControlForTest("@FromDate") as DateBox;
                        var toBox = view.FindFilterControlForTest("@ToDate") as DateBox;
                        hasBtn = btn != null && btn.Text == "▼" && btn.Mode == DateRangeMenuMode.SqlReport;
                        if (btn != null && toBox != null)
                        {
                            int toIdx = view.TopBarForTest.Controls.GetChildIndex(toBox, false);
                            int btnIdx = view.TopBarForTest.Controls.GetChildIndex(btn, false);
                            placedAfterTo = toIdx >= 0 && btnIdx == toIdx + 1;
                        }

                        if (btn != null && fromBox != null && toBox != null)
                        {
                            view.ServerDateForTest = new DateTime(2026, 12, 7);
                            btn.PerformClick();
                            Application.DoEvents();
                            openMenu = btn.CurrentMenuForTest;

                            const string expectedSqlOrder =
                                "Hôm nay|Hôm qua|---|Tuần này|Tuần trước|---|" +
                                "Tháng này|Tháng trước|Tháng|---|Quý này|Quý trước|---|Năm nay|Năm ngoái";
                            sqlOrderOk = DescribeMenuTopLevel(openMenu) == expectedSqlOrder;
                            excludesThreeOk = FindTopMenuItem(openMenu, "Từ trước ngày hôm nay") == null
                                && FindTopMenuItem(openMenu, "Quý") == null
                                && FindTopMenuItem(openMenu, "Tất cả") == null;
                            monthSubsOk = DescribeSubMenu(openMenu, "Tháng")
                                == "Tháng 1|Tháng 2|Tháng 3|Tháng 4|Tháng 5|Tháng 6|Tháng 7|Tháng 8|Tháng 9|Tháng 10|Tháng 11";

                            ToolStripMenuItem lmDec = FindTopMenuItem(openMenu, "Tháng trước");
                            if (lmDec != null) lmDec.PerformClick();
                            Application.DoEvents();
                            lastMonthDecOk = fromBox.NullableValue == new DateTime(2026, 11, 1)
                                && toBox.NullableValue == new DateTime(2026, 11, 30);

                            // Kiểm T = 15/01/2026: ẩn Tháng ▸, chọn Tháng trước ra 01/12/2025 – 31/12/2025.
                            view.ServerDateForTest = new DateTime(2026, 1, 15);
                            btn.PerformClick();
                            Application.DoEvents();
                            openMenu = btn.CurrentMenuForTest;
                            janHidesMonth = FindTopMenuItem(openMenu, "Tháng") == null;
                            ToolStripMenuItem lmJan = FindTopMenuItem(openMenu, "Tháng trước");
                            if (lmJan != null) lmJan.PerformClick();
                            Application.DoEvents();
                            lastMonthJanOk = fromBox.NullableValue == new DateTime(2025, 12, 1)
                                && toBox.NullableValue == new DateTime(2025, 12, 31);
                        }
                    }
                    finally
                    {
                        if (openMenu != null && !openMenu.IsDisposed)
                            openMenu.Close();
                        host.Close();
                    }
                }

                // 2) Báo cáo SQL chỉ có @ToDate (TONKHO 4b5b6d54) và không có tham số ngày (TH-KH 2fec6d44): không có nút ▼.
                bool tonKhoNoBtn = VerifyReportSqlHasNoDateMenuButton(db, session, SqlReportB4Definitions.InventoryStockPrefix, "TONKHO");
                bool thKhNoBtn = VerifyReportSqlHasNoDateMenuButton(db, session, SqlReportRegistry.CustomerDebtSummaryPrefix, "TH-KH");

                ok = hasBtn && placedAfterTo && sqlOrderOk && excludesThreeOk && monthSubsOk
                    && lastMonthDecOk && janHidesMonth && lastMonthJanOk && tonKhoNoBtn && thKhNoBtn;
                detail = "btn=" + hasBtn + ", afterTo=" + placedAfterTo + ", order=" + sqlOrderOk
                    + ", excl3=" + excludesThreeOk + ", mSub=" + monthSubsOk
                    + ", lmDec=" + lastMonthDecOk + ", janHide=" + janHidesMonth + ", lmJan=" + lastMonthJanOk
                    + ", tonKhoNoBtn=" + tonKhoNoBtn + ", thKhNoBtn=" + thKhNoBtn;
            }
            finally
            {
                AppSession.Current = savedSession;
            }

            Check("MN-4 ReportSqlView: có @FromDate/@ToDate hiện nút ▼ sau Đến ngày, menu bỏ 3 mục loại trừ, chọn Tháng trước điền đúng; thiếu cặp không có nút",
                ok,
                SingleLine(detail));
        }

        private static bool VerifyReportSqlHasNoDateMenuButton(string db, UserSession session, string prefix, string title)
        {
            string rid = FindReportIdByPrefix(db, prefix);
            if (string.IsNullOrEmpty(rid))
                return false;
            using (var host = MakeOffscreenHost())
            {
                var view = new ReportSqlView(session, rid, title)
                {
                    Dock = DockStyle.Fill,
                    SuppressErrorPopup = true
                };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    return view.FindDateMenuButtonForTest() == null;
                }
                finally
                {
                    host.Close();
                }
            }
        }

        private static string InsertMinimalPaidOrderForDateMenuTest(string db, string name, DateTime ngay, decimal tongCong)
        {
            string id = DbHelper.NewId();
            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, NGAY, GIOTHANHTOAN, LOAI, DATHANHTOAN, STATUS, " +
                "TONGCONG, TIENHANG, TIENHANGCHUAGIAM, TIENGIAMGIA, TIENGIAMGIATONG, GIAMGIAMATHANG, " +
                "TIENGIO, PHIDICHVU, TIENTHUE, CONGNO, USERCREATEDID) " +
                "VALUES (@I, @N, @NG, @NG, 0, 30, 30, @TC, @TC, @TC, 0, 0, 0, 0, 0, 0, 0, 'selftest')",
                "@I", id, "@N", name, "@NG", ngay, "@TC", tongCong);
            return id;
        }

        private static bool TableHasDateRow(DataTable table, DateTime targetDate)
        {
            if (table == null || !table.Columns.Contains("NGAY"))
                return false;
            for (int i = 0; i < table.Rows.Count; i++)
            {
                object v = table.Rows[i]["NGAY"];
                if (v is DateTime && ((DateTime)v).Date == targetDate.Date)
                    return true;
            }
            return false;
        }

        private static bool HasPresetOptionComboInTree(Control root)
        {
            if (root == null)
                return false;
            var cbo = root as ComboBox;
            if (cbo != null)
            {
                for (int i = 0; i < cbo.Items.Count; i++)
                {
                    if (cbo.Items[i] is AutoReportDatePresetOption)
                        return true;
                }
            }
            for (int i = 0; i < root.Controls.Count; i++)
            {
                if (HasPresetOptionComboInTree(root.Controls[i]))
                    return true;
            }
            return false;
        }
    }
}
