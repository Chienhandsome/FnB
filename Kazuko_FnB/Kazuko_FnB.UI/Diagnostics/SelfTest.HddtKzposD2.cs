using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest cho phiếu hddt-kzpos-d — Phần 2:
    /// AC9 (4 nút lọc nhanh + lọc kết hợp, tab Báo cáo 4 ô + bảng nền tảng + Xuất Excel, không đọc TDONHANG),
    /// AC10 (thẻ nền tảng "Đã bật · &lt;tên tài khoản&gt;" / "Chưa bật" + ON/OFF, Cửa hàng nhận đơn ghi vào đơn giả lập),
    /// nâng schema _APPFOOD.FDB 2→3 giữ dữ liệu cũ, bố cục 1366×768 và 5 bảng màu.
    /// </summary>
    public static partial class SelfTest
    {
        private static void HddtKzposDAc9QuickFilterAndReportTest(string sourceDb, string tempDir)
        {
            string tempDb = Path.Combine(tempDir, "MAIN_D_AC9.FDB");
            File.Copy(sourceDb, tempDb, true);

            string storeA = "ST-AFD-A";
            string storeB = "ST-AFD-B";
            DateTime sampleDay = new DateTime(2003, 7, 12);

            // Chèn 2 cửa hàng + 1 bill mồi vào TDONHANG cùng ngày để chứng minh Báo cáo AppFood KHÔNG đọc TDONHANG.
            DbHelper.InTransaction(tempDb, (conn, tx) =>
            {
                DbHelper.Exec(conn, tx, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest-d')", "@I", storeA, "@N", "Cửa hàng A");
                DbHelper.Exec(conn, tx, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest-d')", "@I", storeB, "@N", "Cửa hàng B");
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, SOHD, LOAI, STATUS, DATHANHTOAN, NGAY, GIOTHANHTOAN, TONGCONG, TIENMAT, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES ('BILL-DECOY-D', 'HD-DECOY', 999, 0, 30, 30, @D, @D, 9999999, 9999999, @S, 'selftest-d', @D)",
                    "@D", sampleDay.AddHours(10), "@S", storeA);
            });

            var stores = new List<StoreRecord>
            {
                new StoreRecord { Id = storeA, Name = "Cửa hàng A" },
                new StoreRecord { Id = storeB, Name = "Cửa hàng B" }
            };
            UserSession adminSession = HddtKzposDMakeSession(tempDb, true, stores);
            UserSession staffSession = HddtKzposDMakeSession(tempDb, false, stores);

            var svc = new AppFoodService(adminSession);
            // 5 đơn mẫu trên 2 nền tảng và 2 cửa hàng (có số lượng thập phân 1,5 để kiểm FormatQty trên lưới):
            // GrabFood (StoreA): Mới (2 món, 80k), Đã nhận (3 món, 120k), Từ chối (1,5 món, 40k)
            // ShopeeFood (StoreB): Hoàn tất (4 món, 150k), Hủy (2 món, 60k)
            svc.CreateOrder(HddtKzposDMakeSampleOrder(AppFoodPlatform.GrabFood, "AF9-NEW", sampleDay.AddHours(9), 80000m, storeA, 2m));
            AppFoodResult oAcc = svc.CreateOrder(HddtKzposDMakeSampleOrder(AppFoodPlatform.GrabFood, "AF9-ACC", sampleDay.AddHours(10), 120000m, storeA, 3m));
            svc.ChangeStatus(oAcc.Order.Id, AppFoodStatus.Accepted, null, null);

            AppFoodResult oRej = svc.CreateOrder(HddtKzposDMakeSampleOrder(AppFoodPlatform.GrabFood, "AF9-REJ", sampleDay.AddHours(11), 40000m, storeA, 1.5m));
            svc.ChangeStatus(oRej.Order.Id, AppFoodStatus.Rejected, "Hết món", "Quán");

            AppFoodResult oComp = svc.CreateOrder(HddtKzposDMakeSampleOrder(AppFoodPlatform.ShopeeFood, "AF9-CMP", sampleDay.AddHours(12), 150000m, storeB, 4m));
            svc.ChangeStatus(oComp.Order.Id, AppFoodStatus.Accepted, null, null);
            svc.ChangeStatus(oComp.Order.Id, AppFoodStatus.Preparing, null, null);
            svc.ChangeStatus(oComp.Order.Id, AppFoodStatus.Ready, null, null);
            svc.ChangeStatus(oComp.Order.Id, AppFoodStatus.Completed, null, null);

            AppFoodResult oCan = svc.CreateOrder(HddtKzposDMakeSampleOrder(AppFoodPlatform.ShopeeFood, "AF9-CAN", sampleDay.AddHours(13), 60000m, storeB, 2m));
            svc.ChangeStatus(oCan.Order.Id, AppFoodStatus.Accepted, null, null);
            svc.ChangeStatus(oCan.Order.Id, AppFoodStatus.Cancelled, "Khách hủy", "Quán");

            // Kiểm quyền thấy tab Báo cáo: nhân viên thường (không phải admin) vẫn thấy tab Báo cáo, không thấy Cấu hình.
            using (var staffView = new AppFoodView(staffSession))
            {
                bool staffTabsOk = staffView.TabsForTest.TabPages.Count == 3
                    && staffView.TabsForTest.TabPages[0].Text == "Đơn hàng"
                    && staffView.TabsForTest.TabPages[1].Text == "Ánh xạ món"
                    && staffView.TabsForTest.TabPages[2].Text == "Báo cáo";
                Check("hddt-kzpos-d AC9 (quyền tab Báo cáo): tài khoản thường thấy 3 tab gồm Báo cáo, ẩn Cấu hình",
                    staffTabsOk,
                    "tabs=" + staffView.TabsForTest.TabPages.Count);
            }

            string xlsPath = Path.Combine(tempDir, "appfood-report-d.xls");
            using (var host = HddtKzposDCreateHost())
            {
                var view = new AppFoodView(adminSession) { Dock = DockStyle.Fill };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    AppFoodOrdersPanel orders = view.OrdersPanelForTest;
                    orders.ToDateBoxForTest.Value = sampleDay;
                    orders.FromDateBoxForTest.Value = sampleDay;
                    Application.DoEvents();

                    // Khi Trạng thái chi tiết đang mặc định "Đang xử lý", bấm "Đã hủy" phải tự đặt về "Tất cả" và hiện đúng 2 đơn hủy.
                    bool defaultActive = orders.StatusComboForTest.SelectedIndex == 0;
                    orders.QuickCancelledButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool autoResetCancelOk = defaultActive
                        && orders.StatusComboForTest.SelectedIndex == 1
                        && orders.GridForTest.Rows.Count == 2;

                    orders.QuickAllButtonForTest.PerformClick();
                    Application.DoEvents();
                    int cntAll = orders.GridForTest.Rows.Count;

                    orders.QuickPendingButtonForTest.PerformClick();
                    Application.DoEvents();
                    int cntPending = orders.GridForTest.Rows.Count;

                    orders.QuickAcceptedButtonForTest.PerformClick();
                    Application.DoEvents();
                    int cntAccepted = orders.GridForTest.Rows.Count;

                    orders.QuickCancelledButtonForTest.PerformClick();
                    Application.DoEvents();
                    int cntCancelled = orders.GridForTest.Rows.Count;

                    // Hai lọc vẫn cùng áp khi không loại trừ nhau hoàn toàn: "Đang xử lý" + "Đã nhận" -> 1 đơn Accepted (loại Completed).
                    HddtKzposDSelectComboText(orders.StatusComboForTest, "Đang xử lý");
                    orders.QuickAcceptedButtonForTest.PerformClick();
                    Application.DoEvents();
                    int cntCombined = orders.GridForTest.Rows.Count;
                    bool keptActiveStatus = orders.StatusComboForTest.SelectedIndex == 0;

                    Check("hddt-kzpos-d AC9 (4 nút lọc nhanh): bấm Đã hủy từ Đang xử lý tự về Tất cả ra 2 đơn; đủ 4 nút và lọc kết hợp đúng",
                        autoResetCancelOk && cntAll == 5 && cntPending == 1 && cntAccepted == 2 && cntCancelled == 2 && cntCombined == 1 && keptActiveStatus,
                        "resetCan=" + autoResetCancelOk + ", all=" + cntAll + ", pend=" + cntPending + ", acc=" + cntAccepted + ", can=" + cntCancelled + ", comb=" + cntCombined);

                    // Chuyển sang tab Báo cáo.
                    view.SelectTab(2);
                    Application.DoEvents();
                    AppFoodReportPanel report = view.ReportPanelForTest;
                    report.ToDateBoxForTest.Value = sampleDay;
                    report.FromDateBoxForTest.Value = sampleDay;
                    Application.DoEvents();

                    bool tilesAllOk = report.TotalOrdersValueLabelForTest.Text == "5"
                        && report.TotalCollectedValueLabelForTest.Text == "350,000"
                        && report.TotalItemsValueLabelForTest.Text == "12.5"
                        && report.CancelledValueLabelForTest.Text == "2 đơn / 3,5 món";

                    bool gridAllOk = report.GridForTest.Rows.Count == 2
                        && Convert.ToString(report.GridForTest.Rows[0].Cells[0].Value) == "GrabFood"
                        && Convert.ToInt32(report.GridForTest.Rows[0].Cells[1].Value) == 3
                        && Convert.ToInt32(report.GridForTest.Rows[0].Cells[2].Value) == 1
                        && Convert.ToString(report.GridForTest.Rows[0].Cells[3].Value) == "6.5"
                        && Convert.ToString(report.GridForTest.Rows[0].Cells[4].Value) == "1.5"
                        && Convert.ToString(report.GridForTest.Rows[0].Cells[5].Value) == "200,000"
                        && Convert.ToString(report.GridForTest.Rows[0].Cells[6].Value) == "33.33%"
                        && report.GridForTest.Rows[0].Cells[6].Style.ForeColor == ThemeManager.Current.Danger
                        && Convert.ToString(report.GridForTest.Rows[1].Cells[0].Value) == "ShopeeFood"
                        && Convert.ToInt32(report.GridForTest.Rows[1].Cells[1].Value) == 2
                        && Convert.ToInt32(report.GridForTest.Rows[1].Cells[2].Value) == 1
                        && Convert.ToString(report.GridForTest.Rows[1].Cells[3].Value) == "6"
                        && Convert.ToString(report.GridForTest.Rows[1].Cells[4].Value) == "2"
                        && Convert.ToString(report.GridForTest.Rows[1].Cells[5].Value) == "150,000"
                        && Convert.ToString(report.GridForTest.Rows[1].Cells[6].Value) == "50%";

                    Check("hddt-kzpos-d AC9 (tab Báo cáo 4 ô & bảng nền tảng): khớp dữ liệu mẫu 2 nền tảng, cột Tổng món/Món hủy định dạng FormatQty, không đọc TDONHANG",
                        tilesAllOk && gridAllOk,
                        "tiles=" + report.TotalOrdersValueLabelForTest.Text + "/" + report.TotalCollectedValueLabelForTest.Text
                        + "/" + report.TotalItemsValueLabelForTest.Text + "/" + report.CancelledValueLabelForTest.Text
                        + ", g0=" + Convert.ToString(report.GridForTest.Rows.Count > 0 ? report.GridForTest.Rows[0].Cells[3].Value : null)
                        + "/" + Convert.ToString(report.GridForTest.Rows.Count > 0 ? report.GridForTest.Rows[0].Cells[4].Value : null));

                    // Lọc theo Cửa hàng B -> chỉ còn 2 đơn ShopeeFood.
                    HddtKzposDSelectStoreRecord(report.StoreComboForTest, storeB);
                    Application.DoEvents();
                    bool storeBOk = report.TotalOrdersValueLabelForTest.Text == "2"
                        && report.TotalCollectedValueLabelForTest.Text == "150,000"
                        && report.TotalItemsValueLabelForTest.Text == "6"
                        && report.CancelledValueLabelForTest.Text == "1 đơn / 2 món"
                        && report.GridForTest.Rows.Count == 1;

                    Check("hddt-kzpos-d AC9 (tab Báo cáo lọc cửa hàng): lọc Cửa hàng B cập nhật đúng 4 ô và bảng",
                        storeBOk,
                        "ord=" + report.TotalOrdersValueLabelForTest.Text + ", rows=" + report.GridForTest.Rows.Count);

                    // Về Tất cả cửa hàng rồi xuất Excel qua biến test.
                    HddtKzposDSelectStoreRecord(report.StoreComboForTest, "");
                    Application.DoEvents();
                    var rec = new GridExportOutputRecorder { NextSavePath = xlsPath, ConfirmOpenResult = false };
                    report.GridExportOutputForTest = rec;
                    report.ExportExcelButtonForTest.PerformClick();
                    Application.DoEvents();

                    XlsSheetSnapshot snap = File.Exists(xlsPath) ? ReadFirstXlsSheet(xlsPath) : null;
                    bool excelOk = rec.PromptSaveCount == 1
                        && snap != null
                        && HeadersMatch(snap, VisibleGridHeaders(report.GridForTest))
                        && snap.RowCount == 3
                        && XlsSheetContainsSubstring(snap, "GrabFood")
                        && XlsSheetContainsSubstring(snap, "ShopeeFood");

                    Check("hddt-kzpos-d AC9 (Xuất Excel tab Báo cáo): ra file .xls hợp lệ đúng 3 dòng (tiêu đề + 2 nền tảng)",
                        excelOk,
                        "prompt=" + rec.PromptSaveCount + ", rows=" + (snap == null ? -1 : snap.RowCount));
                }
                finally
                {
                    view.ReportPanelForTest.GridExportOutputForTest = null;
                    host.Close();
                    SafeDeleteFile(xlsPath);
                }
            }
        }

        private static void HddtKzposDAc10PlatformCardsAndReceiveStoreTest(string sourceDb, string tempDir)
        {
            string tempDb = Path.Combine(tempDir, "MAIN_D_AC10.FDB");
            File.Copy(sourceDb, tempDb, true);

            string storeA = "ST-AF10-A";
            string storeB = "ST-AF10-B";
            var stores = new List<StoreRecord>
            {
                new StoreRecord { Id = storeA, Name = "Cửa hàng A" },
                new StoreRecord { Id = storeB, Name = "Cửa hàng B" }
            };
            UserSession multiSession = HddtKzposDMakeSession(tempDb, true, stores);
            UserSession singleSession = HddtKzposDMakeSession(tempDb, true, new List<StoreRecord> { stores[0] });
            var svc = new AppFoodService(multiSession);

            // Hệ thống 1 cửa hàng: ẩn cả ô chọn Cửa hàng đầu tab và ô Cửa hàng nhận đơn.
            using (var hostSingle = HddtKzposDCreateHost())
            {
                var singleCfg = new AppFoodConfigPanel(singleSession, new AppFoodService(singleSession)) { Dock = DockStyle.Fill };
                hostSingle.Controls.Add(singleCfg);
                hostSingle.Show();
                Application.DoEvents();
                Check("hddt-kzpos-d AC10 (1 cửa hàng): ẩn ô chọn Cửa hàng đầu tab và ô Cửa hàng nhận đơn",
                    !singleCfg.StoreSelectorVisibleForTest && !singleCfg.ReceiveStoreVisibleForTest);
                hostSingle.Close();
            }

            // Hệ thống chia 2 cửa hàng: có ô chọn Cửa hàng ở đầu tab; kết nối dùng chung hiện ô Cửa hàng nhận đơn; kết nối riêng 1 cửa hàng ẩn ô đó và lưu đúng DCUAHANGID.
            using (var host = HddtKzposDCreateHost())
            {
                var cfg = new AppFoodConfigPanel(multiSession, svc) { Dock = DockStyle.Fill };
                host.Controls.Add(cfg);
                host.Show();
                Application.DoEvents();
                try
                {
                    bool multiVisible = cfg.StoreSelectorVisibleForTest
                        && cfg.ReceiveStoreVisibleForTest
                        && cfg.PlatformCardsForTest.Count == 4;

                    // Đang ở "Tất cả (dùng chung)": chọn GrabFood (thẻ 0), đặt tên tài khoản + chọn Cửa hàng nhận đơn = Cửa hàng B -> Lưu.
                    cfg.AccountNameBoxForTest.Text = "Quán A - Grab";
                    bool pickedStoreB = cfg.SelectReceiveStoreForTest(storeB);
                    Application.DoEvents();
                    cfg.SaveButtonForTest.PerformClick();
                    Application.DoEvents();

                    AppFoodPlatformCard grabCard = cfg.PlatformCardsForTest[0];
                    bool grabCardOk = grabCard.StatusLabelForTest.Text == "Đã bật · Quán A - Grab"
                        && grabCard.ToggleButtonForTest.Text == "ON"
                        && grabCard.DotColorForTest == ThemeManager.Current.Success;

                    // Tắt ShopeeFood (thẻ 1) bằng công tắc ON/OFF ngay trên thẻ -> hiện "Chưa bật" và chấm xám.
                    cfg.PlatformCardsForTest[1].ToggleButtonForTest.PerformClick();
                    Application.DoEvents();
                    AppFoodPlatformCard shopeeCard = cfg.PlatformCardsForTest[1];
                    bool shopeeOffOk = shopeeCard.StatusLabelForTest.Text == "Chưa bật"
                        && shopeeCard.ToggleButtonForTest.Text == "OFF"
                        && shopeeCard.DotColorForTest == ThemeManager.Current.TextMuted;

                    Check("hddt-kzpos-d AC10 (thẻ nền tảng): hiện đúng 'Đã bật · <tên tài khoản>' / 'Chưa bật', chấm màu và công tắc ON/OFF",
                        multiVisible && pickedStoreB && grabCardOk && shopeeOffOk,
                        "grab=" + grabCard.StatusLabelForTest.Text + ", shopee=" + shopeeCard.StatusLabelForTest.Text);

                    // Chuyển ô chọn Cửa hàng ở đầu tab sang Cửa hàng B -> ẩn ô Cửa hàng nhận đơn, lưu kết nối riêng ghi đúng DCUAHANGID = storeB.
                    bool switchedToStoreB = cfg.SelectStoreForTest(storeB);
                    Application.DoEvents();
                    bool hiddenOnPerStore = !cfg.ReceiveStoreVisibleForTest;
                    cfg.AccountNameBoxForTest.Text = "Chi nhánh B - Grab";
                    Application.DoEvents();
                    cfg.SaveButtonForTest.PerformClick();
                    Application.DoEvents();

                    bool perStoreCardOk = cfg.PlatformCardsForTest[0].StatusLabelForTest.Text == "Đã bật · Chi nhánh B - Grab";
                    List<AppFoodConnection> savedAll = svc.LoadAllSavedConnections();
                    AppFoodConnection savedStoreB = savedAll.FirstOrDefault(x => x.Platform == AppFoodPlatform.GrabFood && x.StoreId == storeB);
                    AppFoodConnection savedShared = savedAll.FirstOrDefault(x => x.Platform == AppFoodPlatform.GrabFood && string.IsNullOrEmpty(x.StoreId));

                    // Tắt ShopeeFood riêng của Cửa hàng B và kiểm lại kết nối dùng chung không bị ảnh hưởng sai.
                    cfg.SelectStoreForTest("");
                    Application.DoEvents();
                    bool sharedRestoredOk = cfg.ReceiveStoreVisibleForTest
                        && cfg.PlatformCardsForTest[0].StatusLabelForTest.Text == "Đã bật · Quán A - Grab";

                    Check("hddt-kzpos-d AC10 (ô chọn Cửa hàng đầu tab): kết nối riêng ẩn Cửa hàng nhận đơn và lưu đúng DCUAHANGID tách biệt kết nối dùng chung",
                        switchedToStoreB && hiddenOnPerStore && perStoreCardOk && sharedRestoredOk
                        && savedStoreB != null && savedStoreB.AccountName == "Chi nhánh B - Grab" && string.IsNullOrEmpty(savedStoreB.ReceiveStoreId)
                        && savedShared != null && savedShared.AccountName == "Quán A - Grab" && savedShared.ReceiveStoreId == storeB,
                        "bAcc=" + (savedStoreB == null ? "null" : savedStoreB.AccountName)
                        + ", shRecv=" + (savedShared == null ? "null" : savedShared.ReceiveStoreId));
                }
                finally
                {
                    host.Close();
                }
            }

            // Phiên đang đứng ở Cửa hàng A, nhưng GrabFood cấu hình Cửa hàng nhận đơn = Cửa hàng B:
            // 1) CreateSimulated -> đơn mới phải ghi DCUAHANGID = Cửa hàng B.
            DeveloperGate.UnlockForTest(multiSession);
            AppFoodResult simRes = svc.CreateSimulated(AppFoodPlatform.GrabFood);
            AppFoodOrder simSaved = simRes.Ok ? svc.GetOrder(simRes.Order.Id) : null;

            // 2) AppFoodPoller với SimulatedProvider -> đơn polled phải ghi DCUAHANGID = Cửa hàng B.
            AppFoodProviderRegistry.SimulatorEnabled = true;
            AppFoodConnection grabConn = svc.LoadConnections("").First(c => c.Platform == AppFoodPlatform.GrabFood);
            grabConn.MerchantId = "MER-AC10";
            grabConn.Automatic = true;
            grabConn.Enabled = true;
            grabConn.ReceiveStoreId = storeB;
            svc.SaveConnection(grabConn, true);

            using (var poller = new AppFoodPoller())
                poller.RunSingleTickForTest(tempDb, multiSession, new DateTime(2026, 12, 15, 14, 0, 0), true);

            List<AppFoodOrder> grabOrders = svc.ListOrders(new AppFoodFilter
            {
                From = new DateTime(2026, 1, 1),
                To = new DateTime(2027, 1, 1),
                Platform = AppFoodPlatform.GrabFood
            });
            AppFoodOrder polledOrder = grabOrders.FirstOrDefault(o => o.PlatformOrderId.StartsWith("SIM-1-", StringComparison.Ordinal));

            Check("hddt-kzpos-d AC10 (Cửa hàng nhận đơn): đơn mới từ SimulatedProvider (thủ công và polling) ghi đúng Cửa hàng B",
                simRes.Ok && simSaved != null && simSaved.StoreId == storeB
                && polledOrder != null && polledOrder.StoreId == storeB,
                "simStore=" + (simSaved == null ? "null" : simSaved.StoreId)
                + ", pollStore=" + (polledOrder == null ? "null" : polledOrder.StoreId));
        }

        private static void HddtKzposDSchemaUpgrade2To3Test(string tempDir)
        {
            string fakeMain = Path.Combine(tempDir, "UPGRADE_V2.FDB");
            string afPath = AppFoodStore.EnsureCreated(fakeMain);

            // Hạ về đúng trạng thái schema v2 (bỏ cột CUAHANGNHANDONID, đặt PHIENBAN = 2) và chèn sẵn 1 dòng AF_KETNOI + 1 dòng AF_DONHANG.
            using (FbConnection conn = KazukoConnection.Open(afPath))
            {
                using (FbTransaction tx = conn.BeginTransaction())
                {
                    DbHelper.Exec(conn, tx, "ALTER TABLE AF_KETNOI DROP CUAHANGNHANDONID");
                    tx.Commit();
                }
                using (FbTransaction tx = conn.BeginTransaction())
                {
                    DbHelper.Exec(conn, tx, "UPDATE AF_PHIENBAN SET PHIENBAN = 2");
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO AF_KETNOI (ID, NENTANG, DCUAHANGID, BAT, CHEDO, CANHBAOPHUT, TENTAIKHOAN) " +
                        "VALUES ('K-OLD-V2', 1, '', 1, 0, 3, 'Tài khoản cũ V2')");
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO AF_DONHANG (ID, NENTANG, MADONHANG, MANGAN, GIONHAN, TRANGTHAI, TONGTHU, NGUON) " +
                        "VALUES ('O-OLD-V2', 1, 'OLD-V2-001', 'V201', @G, 5, 99000, 1)",
                        "@G", new DateTime(2026, 12, 10, 9, 0, 0));
                    tx.Commit();
                }
            }

            // Chạy EnsureCreated -> phải tự nâng 2 → 3 và giữ nguyên dữ liệu cũ.
            AppFoodStore.EnsureCreated(fakeMain);

            int versionAfter;
            int hasCol;
            string keptAccount;
            decimal keptTotal;
            using (FbConnection conn = KazukoConnection.Open(afPath))
            {
                versionAfter = DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT MAX(PHIENBAN) FROM AF_PHIENBAN"));
                hasCol = DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM RDB$RELATION_FIELDS WHERE RDB$RELATION_NAME = 'AF_KETNOI' AND RDB$FIELD_NAME = 'CUAHANGNHANDONID'"));
                keptAccount = DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT TENTAIKHOAN FROM AF_KETNOI WHERE ID = 'K-OLD-V2'"));
                keptTotal = DbHelper.Dec(DbHelper.Scalar(conn, null, "SELECT TONGTHU FROM AF_DONHANG WHERE ID = 'O-OLD-V2'"));
            }

            Check("hddt-kzpos-d nâng schema _APPFOOD.FDB 2→3: thêm cột CUAHANGNHANDONID và giữ nguyên dữ liệu cũ",
                versionAfter == 3 && hasCol == 1 && keptAccount == "Tài khoản cũ V2" && keptTotal == 99000m,
                "v=" + versionAfter + ", col=" + hasCol + ", acc=" + keptAccount + ", tot=" + keptTotal);
        }

        private static void HddtKzposDLayoutAndThemesTest(string sourceDb, string tempDir)
        {
            string tempDb = Path.Combine(tempDir, "MAIN_D_THEME.FDB");
            File.Copy(sourceDb, tempDb, true);
            var stores = new List<StoreRecord>
            {
                new StoreRecord { Id = "ST-T1", Name = "CH 1" },
                new StoreRecord { Id = "ST-T2", Name = "CH 2" }
            };
            UserSession session = HddtKzposDMakeSession(tempDb, true, stores);

            using (var host = HddtKzposDCreateHost())
            {
                var view = new AppFoodView(session) { Dock = DockStyle.Fill };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    view.SelectTab(2);
                    Application.DoEvents();
                    CardPanel[] reportCards = view.ReportPanelForTest.SummaryCardsForTest;
                    bool layoutOk = !view.AutoScroll
                        && !view.OrdersPanelForTest.AutoScroll
                        && !view.MappingPanelForTest.AutoScroll
                        && !view.ReportPanelForTest.AutoScroll
                        && !view.ConfigPanelForTest.AutoScroll
                        && reportCards.Length == 4
                        && view.ReportPanelForTest.GridForTest.Height > 100;
                    for (int i = 0; layoutOk && i < reportCards.Length; i++)
                    {
                        if (!reportCards[i].Visible || reportCards[i].Width <= 0 || reportCards[i].Height <= 0)
                            layoutOk = false;
                        if (i > 0 && (reportCards[i].Top != reportCards[0].Top || reportCards[i].Left < reportCards[i - 1].Right))
                            layoutOk = false;
                    }

                    bool themesOk = true;
                    foreach (ThemeTokens t in BuiltInThemes.All())
                    {
                        ThemeManager.Apply(t);
                        Application.DoEvents();
                        if (view.ReportPanelForTest.ExportExcelButtonForTest.FillColor != t.RoleExcel
                            || reportCards[0].CardColor != t.Surface
                            || reportCards[1].CardColor != Draw.Mix(t.Surface, t.Primary, 0.08f)
                            || view.OrdersPanelForTest.QuickAllButtonForTest.FillColor != t.Primary
                            || view.ConfigPanelForTest.PlatformCardsForTest[0].DotColorForTest != t.Success)
                        {
                            themesOk = false;
                            break;
                        }
                    }

                    Check("hddt-kzpos-d bố cục & 5 bảng màu: 4 ô báo cáo 1 hàng không chồng, không cuộn dọc cả màn, đúng màu cả 5 theme",
                        layoutOk && themesOk,
                        "layout=" + layoutOk + ", themes=" + themesOk);
                }
                finally
                {
                    host.Close();
                }
            }
        }

        private static bool HddtKzposDSelectStoreRecord(ComboBox combo, string storeId)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var li = combo.Items[i] as LookupItem;
                string itemId = li != null ? li.Id : (combo.Items[i] is StoreRecord ? ((StoreRecord)combo.Items[i]).Id : null);
                if (itemId != null && string.Equals(itemId, storeId ?? "", StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return true;
                }
            }
            return false;
        }
    }
}
