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

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest cho phiếu hddt-kzpos-d (docs/specs/hddt-appfood-kzpos/index.md §3.2–§3.5, AC7–AC10):
    /// Phần 1: AC7 (ánh xạ combo, cột Loại, tách dòng con khi in chế biến qua PrintExternal hook, xóa bền vững)
    /// và AC8 (nhắc lặp âm báo đơn Mới theo chu kỳ lưu theo máy, dừng khi hết đơn Mới, 0 = chỉ báo 1 lần).
    /// </summary>
    public static partial class SelfTest
    {
        private static void HddtKzposDTests(string sourceDb)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "kazuko-hddt-kzpos-d-" + Guid.NewGuid().ToString("N"));
            string localCfgDir = Path.Combine(tempDir, "local-cfg");
            Directory.CreateDirectory(tempDir);
            Directory.CreateDirectory(localCfgDir);

            ThemeTokens oldTheme = ThemeManager.Current;
            string oldLocalDir = AppFoodUi.LocalSettingsDirForTest;
            AppFoodUi.ExternalKitchenPrintHandler oldPrinter = AppFoodUi.ExternalPrinterForTest;
            bool oldSim = AppFoodProviderRegistry.SimulatorEnabled;
            bool oldSilent = Msg.SilentForTest;
            var oldCustomMsg = Msg.CustomOpenHandler;

            try
            {
                AppFoodUi.LocalSettingsDirForTest = localCfgDir;
                AppFoodUi.SoundEnabled = true;
                AppFoodUi.RemindNewOrderSeconds = 0;

                HddtKzposDAc7ComboMappingAndPrintTest(sourceDb, tempDir);
                HddtKzposDAc8NewOrderReminderTest(sourceDb, tempDir, localCfgDir);
                HddtKzposDAc8MainFormPollerSoundTest(sourceDb, tempDir);
                HddtKzposDAc9QuickFilterAndReportTest(sourceDb, tempDir);
                HddtKzposDAc10PlatformCardsAndReceiveStoreTest(sourceDb, tempDir);
                HddtKzposDSchemaUpgrade2To3Test(tempDir);
                HddtKzposDLayoutAndThemesTest(sourceDb, tempDir);
            }
            catch (Exception ex)
            {
                Check("hddt-kzpos-d selftest không văng lỗi", false, SingleLine(ex.Message));
            }
            finally
            {
                AppFoodUi.LocalSettingsDirForTest = oldLocalDir;
                AppFoodUi.ExternalPrinterForTest = oldPrinter;
                AppFoodProviderRegistry.SimulatorEnabled = oldSim;
                DeveloperGate.Lock();
                Msg.SilentForTest = oldSilent;
                Msg.CustomOpenHandler = oldCustomMsg;
                ThemeManager.Apply(oldTheme);
                try
                {
                    FbConnection.ClearAllPools();
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }
                catch
                {
                }
            }
        }

        private static void HddtKzposDAc7ComboMappingAndPrintTest(string sourceDb, string tempDir)
        {
            string tempDb = Path.Combine(tempDir, "MAIN_D_AC7.FDB");
            File.Copy(sourceDb, tempDb, true);

            string grpDrink = "GRP-AFD-DRK";
            string grpFood = "GRP-AFD-FOD";
            string unitCup = "U-AFD-CUP";
            string prodCoffee = "P-AFD-CF";
            string prodCake = "P-AFD-CK";
            string prodCombo = "P-AFD-CB";
            DateTime now = DateTime.Now;

            DbHelper.InTransaction(tempDb, (conn, tx) =>
            {
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, DLOAIDOID, STATUS, USERCREATEDID) VALUES (@I, @N, @L, 30, 'selftest-d')",
                    "@I", grpDrink, "@N", "Nhóm Đồ uống AFD", "@L", "1");
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, DLOAIDOID, STATUS, USERCREATEDID) VALUES (@I, @N, @L, 30, 'selftest-d')",
                    "@I", grpFood, "@N", "Nhóm Đồ ăn AFD", "@L", "0");
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest-d')",
                    "@I", unitCup, "@N", "Phần");

                DbHelper.Exec(conn, tx,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIAVON, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, 'AFD-CF', 'Cà phê sữa AFD', @G, @U, '0', 10000, 35000, 30, 'selftest-d', @T)",
                    "@I", prodCoffee, "@G", grpDrink, "@U", unitCup, "@T", now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIAVON, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, 'AFD-CK', 'Bánh ngọt AFD', @G, @U, '0', 12000, 28000, 30, 'selftest-d', @T)",
                    "@I", prodCake, "@G", grpFood, "@U", unitCup, "@T", now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIAVON, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, 'AFD-CB', 'Combo Sáng AFD', @G, @U, '4', 22000, 55000, 30, 'selftest-d', @T)",
                    "@I", prodCombo, "@G", grpDrink, "@U", unitCup, "@T", now);

                // Thành phần con của Combo Sáng AFD: 2 Cà phê sữa + 1 Bánh ngọt.
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest-d', @T, @P, 2, @V)",
                    "@I", "DL-AFD-1", "@T", now, "@P", prodCombo, "@V", prodCoffee);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest-d', @T, @P, 1, @V)",
                    "@I", "DL-AFD-2", "@T", now.AddSeconds(1), "@P", prodCombo, "@V", prodCake);
            });

            UserSession session = HddtKzposDMakeSession(tempDb, true, null);
            var svc = new AppFoodService(session);

            using (var host = HddtKzposDCreateHost())
            {
                var panel = new AppFoodMappingPanel(session, svc) { Dock = DockStyle.Fill };
                host.Controls.Add(panel);
                host.Show();
                Application.DoEvents();
                try
                {
                    // Tạo ánh xạ tay trước khi có đơn: mã + tên + chọn mặt hàng combo.
                    HddtKzposDSelectComboText(panel.PlatformComboForTest, AppFoodText.Platform(AppFoodPlatform.GrabFood));
                    HddtKzposDSelectProductById(panel.ProductComboForTest, prodCombo);
                    panel.ManualCodeBoxForTest.Text = "GRAB-CB1";
                    panel.ManualNameBoxForTest.Text = "Combo Sáng Grab";
                    Application.DoEvents();
                    panel.AddManualButtonForTest.PerformClick();
                    Application.DoEvents();

                    // Tạo thêm 1 ánh xạ món thường để so sánh cột Loại = "Món".
                    HddtKzposDSelectProductById(panel.ProductComboForTest, prodCoffee);
                    panel.ManualCodeBoxForTest.Text = "GRAB-CF1";
                    panel.ManualNameBoxForTest.Text = "Cà phê Grab";
                    Application.DoEvents();
                    panel.AddManualButtonForTest.PerformClick();
                    Application.DoEvents();

                    DataGridViewRow comboRow = HddtKzposDFindMappingRow(panel.GridForTest, "GRAB-CB1");
                    DataGridViewRow itemRow = HddtKzposDFindMappingRow(panel.GridForTest, "GRAB-CF1");
                    bool kindOk = comboRow != null
                        && Convert.ToString(comboRow.Cells[3].Value) == "Combo"
                        && comboRow.Cells[3].Style.ForeColor == ThemeManager.Current.Primary
                        && itemRow != null
                        && Convert.ToString(itemRow.Cells[3].Value) == "Món";

                    Check("hddt-kzpos-d AC7 (Ánh xạ combo): nút Thêm tay tạo ánh xạ combo trước khi có đơn, cột Loại hiện đúng Combo / Món",
                        kindOk,
                        "cb=" + (comboRow == null ? "null" : Convert.ToString(comboRow.Cells[3].Value))
                        + ", item=" + (itemRow == null ? "null" : Convert.ToString(itemRow.Cells[3].Value)));

                    // Tạo đơn AppFood chứa 2 Combo (GRAB-CB1) + 1 món lẻ (GRAB-CF1), kiểm tự ánh xạ + tách dòng con khi in chế biến.
                    var order = new AppFoodOrder
                    {
                        Platform = AppFoodPlatform.GrabFood,
                        PlatformOrderId = "GF-COMBO-001",
                        CustomerName = "Khách Combo",
                        CollectedTotal = 145000m,
                        Lines = new List<AppFoodOrderLine>
                        {
                            new AppFoodOrderLine { PlatformItemCode = "GRAB-CB1", PlatformItemName = "Combo Sáng Grab", Quantity = 2m, UnitPrice = 55000m, Note = "Ít đá" },
                            new AppFoodOrderLine { PlatformItemCode = "GRAB-CF1", PlatformItemName = "Cà phê Grab", Quantity = 1m, UnitPrice = 35000m }
                        }
                    };
                    AppFoodResult created = svc.CreateOrder(order);
                    AppFoodOrder saved = created.Ok ? svc.GetOrder(created.Order.Id) : null;

                    IList<KitchenPendingItem> capturedItems = null;
                    string capturedTitle = null;
                    AppFoodUi.ExternalPrinterForTest = (Control h, string dbp, UserSession s, string title, string caption, IList<KitchenPendingItem> items, out string msg) =>
                    {
                        capturedTitle = title;
                        capturedItems = items;
                        msg = null;
                        return true;
                    };
                    bool printed = saved != null && AppFoodUi.PrintKitchenTicket(panel, session, svc, saved, false, false, false);
                    AppFoodUi.ExternalPrinterForTest = null;

                    KitchenPendingItem childCoffee = capturedItems == null ? null : capturedItems.FirstOrDefault(x => x.ProductId == prodCoffee && x.ItemName == "Cà phê sữa AFD");
                    KitchenPendingItem childCake = capturedItems == null ? null : capturedItems.FirstOrDefault(x => x.ProductId == prodCake && x.ItemName == "Bánh ngọt AFD");
                    KitchenPendingItem singleCoffee = capturedItems == null ? null : capturedItems.FirstOrDefault(x => x.ProductId == prodCoffee && x.ItemName == "Cà phê Grab");
                    bool noParentCombo = capturedItems != null && !capturedItems.Any(x => x.ProductId == prodCombo);

                    bool printExpandOk = created.Ok && printed && capturedTitle == "GrabFood"
                        && capturedItems != null && capturedItems.Count == 3
                        && noParentCombo
                        && childCoffee != null && childCoffee.Quantity == 4m && childCoffee.GroupId == grpDrink && childCoffee.Note == "Ít đá"
                        && childCake != null && childCake.Quantity == 2m && childCake.GroupId == grpFood && childCake.Note == "Ít đá"
                        && singleCoffee != null && singleCoffee.Quantity == 1m && singleCoffee.GroupId == grpDrink;

                    Check("hddt-kzpos-d AC7 (In chế biến combo): tách dòng con theo DDINHLUONG (2×Combo → 4 Cà phê + 2 Bánh), bỏ dòng combo cha",
                        printExpandOk,
                        "cnt=" + (capturedItems == null ? -1 : capturedItems.Count)
                        + ", cf=" + (childCoffee == null ? -1m : childCoffee.Quantity)
                        + ", ck=" + (childCake == null ? -1m : childCake.Quantity));

                    // Xóa ánh xạ combo qua nút UI thật (xác nhận Có) -> mở lại service & màn mới phải vẫn mất.
                    panel.GridForTest.ClearSelection();
                    comboRow.Selected = true;
                    panel.GridForTest.CurrentCell = comboRow.Cells[0];
                    Application.DoEvents();

                    int confirmCalls = 0;
                    bool prevSilent = Msg.SilentForTest;
                    var prevHandler = Msg.CustomOpenHandler;
                    Msg.SilentForTest = false;
                    Msg.CustomOpenHandler = (owner, text, caption, buttons, icon, def) =>
                    {
                        if (buttons == MessageBoxButtons.YesNo)
                        {
                            confirmCalls++;
                            return DialogResult.Yes;
                        }
                        return DialogResult.OK;
                    };
                    try
                    {
                        panel.DeleteButtonForTest.PerformClick();
                        Application.DoEvents();
                    }
                    finally
                    {
                        Msg.SilentForTest = prevSilent;
                        Msg.CustomOpenHandler = prevHandler;
                    }

                    // Tạo mới service và panel đọc lại từ file _APPFOOD.FDB.
                    var freshSvc = new AppFoodService(session);
                    bool goneInSvc = !freshSvc.ListMappings(AppFoodPlatform.GrabFood).Any(m => m.PlatformItemCode == "GRAB-CB1");
                    using (var panel2 = new AppFoodMappingPanel(session, freshSvc))
                    {
                        DataGridViewRow comboAfterReopen = HddtKzposDFindMappingRow(panel2.GridForTest, "GRAB-CB1");
                        DataGridViewRow itemAfterReopen = HddtKzposDFindMappingRow(panel2.GridForTest, "GRAB-CF1");
                        Check("hddt-kzpos-d AC7 (Xóa ánh xạ bền): hỏi xác nhận, ghi file ngay; mở service và màn mới không còn ánh xạ đã xóa",
                            confirmCalls == 1 && goneInSvc && comboAfterReopen == null && itemAfterReopen != null,
                            "confirm=" + confirmCalls + ", gone=" + goneInSvc);
                    }
                }
                finally
                {
                    host.Close();
                }
            }
        }

        private static void HddtKzposDAc8NewOrderReminderTest(string sourceDb, string tempDir, string localCfgDir)
        {
            // 1. Kiểm luật thuần AppFoodNewOrderReminder.
            var rem = new AppFoodNewOrderReminder();
            DateTime t0 = new DateTime(2026, 12, 15, 10, 0, 0);
            bool p0 = rem.ShouldPlay(0, t0, true, 15);
            bool p1 = rem.ShouldPlay(1, t0.AddSeconds(1), true, 15);
            bool p2 = rem.ShouldPlay(1, t0.AddSeconds(10), true, 15);
            bool p3 = rem.ShouldPlay(1, t0.AddSeconds(16), true, 15);
            bool p4 = rem.ShouldPlay(0, t0.AddSeconds(20), true, 15);
            bool p5 = rem.ShouldPlay(0, t0.AddSeconds(40), true, 15);
            Check("hddt-kzpos-d AC8 (luật thuần): nhắc lại mỗi 15 giây khi còn đơn Mới, dừng khi về 0",
                !p0 && p1 && !p2 && p3 && !p4 && !p5,
                "seq=" + p0 + "/" + p1 + "/" + p2 + "/" + p3 + "/" + p4 + "/" + p5);

            // 2. Kiểm giao diện cấu hình lưu theo máy + màn Đơn hàng phát lặp theo đồng hồ giả lập.
            string tempDb = Path.Combine(tempDir, "MAIN_D_AC8.FDB");
            File.Copy(sourceDb, tempDb, true);
            UserSession session = HddtKzposDMakeSession(tempDb, true, null);
            var svc = new AppFoodService(session);

            AppFoodUi.SoundEnabled = true;
            AppFoodUi.RemindNewOrderSeconds = 0;

            using (var host = HddtKzposDCreateHost())
            {
                var cfg = new AppFoodConfigPanel(session, svc) { Dock = DockStyle.Fill };
                host.Controls.Add(cfg);
                host.Show();
                Application.DoEvents();
                try
                {
                    bool defaultZero = cfg.RemindSecondsBoxForTest.Text == "0" && AppFoodUi.RemindNewOrderSeconds == 0;
                    cfg.RemindSecondsBoxForTest.Text = "15";
                    Application.DoEvents();
                    cfg.SaveButtonForTest.PerformClick();
                    Application.DoEvents();

                    string remindFile = Path.Combine(localCfgDir, "appfood-remind-seconds.txt");
                    bool savedLocal = AppFoodUi.RemindNewOrderSeconds == 15
                        && File.Exists(remindFile)
                        && File.ReadAllText(remindFile).Trim() == "15";

                    Check("hddt-kzpos-d AC8 (lưu theo máy): mặc định 0, đặt 15 giây lưu vào file cục bộ theo máy",
                        defaultZero && savedLocal,
                        "def0=" + defaultZero + ", val=" + AppFoodUi.RemindNewOrderSeconds);
                }
                finally
                {
                    host.Close();
                }
            }

            // Kiểm trên AppFoodOrdersPanel thật với đồng hồ giả lập và bộ đếm phát âm.
            DateTime fakeNow = new DateTime(2026, 12, 15, 11, 0, 0);
            int soundCount = 0;
            using (var host = HddtKzposDCreateHost())
            {
                var ordersPanel = new AppFoodOrdersPanel(session, svc) { Dock = DockStyle.Fill };
                ordersPanel.ClockForTest = () => fakeNow;
                ordersPanel.SoundPlayerForTest = () => soundCount++;
                host.Controls.Add(ordersPanel);
                host.Show();
                Application.DoEvents();
                try
                {
                    ordersPanel.Reload();
                    int afterInit = soundCount; // 0 đơn mới -> 0 lần phát

                    AppFoodResult r1 = svc.CreateOrder(HddtKzposDMakeSampleOrder(AppFoodPlatform.GrabFood, "REM-001", fakeNow, 50000m));
                    fakeNow = fakeNow.AddSeconds(1);
                    ordersPanel.Reload();
                    int afterFirstNew = soundCount; // 1 lần

                    fakeNow = fakeNow.AddSeconds(10);
                    ordersPanel.TickReminderForTest();
                    int after10s = soundCount; // chưa đủ 15s -> vẫn 1

                    fakeNow = fakeNow.AddSeconds(5);
                    ordersPanel.TickReminderForTest();
                    int after15s = soundCount; // đủ 15s -> 2

                    fakeNow = fakeNow.AddSeconds(15);
                    ordersPanel.TickReminderForTest();
                    int after30s = soundCount; // đủ 15s tiếp -> 3

                    // Xác nhận đơn -> hết đơn Mới -> dừng nhắc.
                    svc.ChangeStatus(r1.Order.Id, AppFoodStatus.Accepted, null, null);
                    fakeNow = fakeNow.AddSeconds(20);
                    ordersPanel.TickReminderForTest();
                    int afterHandled = soundCount; // vẫn 3

                    // Đổi về 0 giây -> thêm đơn Mới chỉ báo đúng 1 lần.
                    AppFoodUi.RemindNewOrderSeconds = 0;
                    svc.CreateOrder(HddtKzposDMakeSampleOrder(AppFoodPlatform.GrabFood, "REM-002", fakeNow, 60000m));
                    fakeNow = fakeNow.AddSeconds(1);
                    ordersPanel.Reload();
                    int afterSecondNew = soundCount; // 4

                    fakeNow = fakeNow.AddSeconds(30);
                    ordersPanel.TickReminderForTest();
                    fakeNow = fakeNow.AddSeconds(30);
                    ordersPanel.TickReminderForTest();
                    int afterZeroWait = soundCount; // vẫn 4

                    bool reminderOk = afterInit == 0
                        && afterFirstNew == 1
                        && after10s == 1
                        && after15s == 2
                        && after30s == 3
                        && afterHandled == 3
                        && afterSecondNew == 4
                        && afterZeroWait == 4;

                    Check("hddt-kzpos-d AC8 (AppFoodOrdersPanel thật): nhắc lại 15 giây tăng số lần phát, dừng khi hết đơn Mới, 0 chỉ 1 lần",
                        reminderOk,
                        "counts=" + afterInit + "/" + afterFirstNew + "/" + after10s + "/" + after15s + "/" + after30s + "/" + afterHandled + "/" + afterSecondNew + "/" + afterZeroWait);
                }
                finally
                {
                    host.Close();
                }
            }
        }
    }
}
