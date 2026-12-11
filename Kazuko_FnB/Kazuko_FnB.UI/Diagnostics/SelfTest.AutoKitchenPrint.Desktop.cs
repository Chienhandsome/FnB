using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        // Tiêu chí 3a: Desktop đang đếm mà đổi bàn, tải lại, thanh toán, chuyển bàn, gộp bàn -> in hóa đơn cũ trước; không đếm thì không in.
        private static void AutoKitchenPrintDesktopFlushTests(string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 30);
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 30);
            SetPrintConfigInt(db, cfgRepo, fx, "ThoiGianTuDongIn", 30);

            var svc = new TableService(admin);
            ServiceOpResult open1 = svc.OpenTable(fx.Table1Id, true, null);
            ServiceOpResult open2 = svc.OpenTable(fx.Table2Id, true, null);
            fx.CreatedBillIds.Add(open1.Bill.Id);
            fx.CreatedBillIds.Add(open2.Bill.Id);
            // Bàn 2 có sẵn món chưa in nhưng không qua thao tác đếm -> kiểm "không đang đếm thì không in".
            svc.AddItem(open2.Bill.Id, fx.Table2Id, fx.ProdDrinkId, 1m, 40000m);

            var store = new MemoryKitchenPrinterStore("FAKE-BEP-AUTO", "FAKE-BAR-AUTO");
            var rec = new ServicePrintOutputRecorder();

            bool switchTableFlushed = false;
            bool idleDidNotPrint = false;
            bool reloadFlushed = false;
            bool payFlushed = false;
            bool moveFlushed = false;
            bool mergeFlushed = false;

            using (var host = MakeOffscreenHost())
            {
                host.ClientSize = new Size(1360, 760);
                var view = new ServiceOrderView(admin) { Dock = DockStyle.Fill, SuppressPopup = true };
                view.TableMapForTest.StopAutoRefresh();
                view.KitchenPrinterStoreForTest = store;
                view.PrintOutputHandlerForTest = rec;
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    // 1. Đổi bàn khi đang đếm -> nhớ ID bill 1 và in bill 1 trước; ở bàn 2 (không đếm) đổi lại bàn 1 không in bill 2.
                    ClickServiceTable(view, fx.Table1Id);
                    AddDesktopItem(view, fx.ProdFoodId);
                    string rememberedBill1 = view.AutoPrintBillIdForTest;
                    ClickServiceTable(view, fx.Table2Id);
                    switchTableFlushed = rememberedBill1 == open1.Bill.Id
                        && rec.PrintCalls.Count == 1
                        && CountKitchenRows(db, open1.Bill.Id) == 1
                        && !view.IsAutoPrintCountingForTest;

                    // Đang ở Bàn 2 (có món chưa in nhưng không đang đếm) -> chuyển về Bàn 1 không được tự in.
                    ClickServiceTable(view, fx.Table1Id);
                    idleDidNotPrint = rec.PrintCalls.Count == 1 && CountKitchenRows(db, open2.Bill.Id) == 0;

                    // 2. Tải lại (ReloadAll) khi đang đếm -> in ngay trước khi tải lại.
                    AddDesktopItem(view, fx.ProdDrinkId);
                    view.ReloadAll();
                    Application.DoEvents();
                    reloadFlushed = rec.PrintCalls.Count == 2 && CountKitchenRows(db, open1.Bill.Id) == 2 && !view.IsAutoPrintCountingForTest;

                    // 3. Bấm Thanh toán khi đang đếm -> in ngay trước hộp thanh toán.
                    AddDesktopItem(view, fx.ProdFoodId);
                    view.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    payFlushed = rec.PrintCalls.Count == 3 && CountKitchenRows(db, open1.Bill.Id) == 3 && !view.IsAutoPrintCountingForTest;

                    // 4. Chuyển bàn (Bàn 1 -> Bàn 3) khi đang đếm -> in trước khi chuyển.
                    AddDesktopItem(view, fx.ProdFoodId);
                    ServiceTableInfo target3 = view.TableMapForTest.FindTable(fx.Table3Id);
                    view.TargetTableOverrideForTest = () => target3;
                    view.MoveTableButtonForTest.PerformClick();
                    Application.DoEvents();
                    moveFlushed = rec.PrintCalls.Count == 4 && CountKitchenRows(db, open1.Bill.Id) == 4 && !view.IsAutoPrintCountingForTest;

                    // 5. Gộp bàn (Bàn 3 -> Bàn 2) khi đang đếm -> in hóa đơn nguồn trước khi gộp.
                    AddDesktopItem(view, fx.ProdFoodId);
                    ServiceTableInfo target2 = view.TableMapForTest.FindTable(fx.Table2Id);
                    view.TargetTableOverrideForTest = () => target2;
                    view.MergeTableButtonForTest.PerformClick();
                    Application.DoEvents();
                    mergeFlushed = rec.PrintCalls.Count == 5 && !view.IsAutoPrintCountingForTest;
                }
                finally
                {
                    view.TargetTableOverrideForTest = null;
                    host.Close();
                }
            }

            Check("Tự in chế biến [Nghiệm thu 3a]: Desktop đang đếm -> đổi bàn, tải lại, thanh toán, chuyển/gộp bàn in bill cũ trước; không đếm không in",
                switchTableFlushed && idleDidNotPrint && reloadFlushed && payFlushed && moveFlushed && mergeFlushed,
                "sw=" + switchTableFlushed + ", idle=" + idleDidNotPrint + ", rel=" + reloadFlushed + ", pay=" + payFlushed + ", mv=" + moveFlushed + ", mg=" + mergeFlushed);

            try { svc.CancelBill(new CancelBillRequest { BillId = open2.Bill.Id, TableId = fx.Table2Id, Reason = "Dọn test 3a" }); } catch { }
        }

        // Tiêu chí 3b: Rời màn Sử dụng dịch vụ trong MainForm (chuyển tab, đăng xuất, đóng app) tự in trước; Dispose dừng timer.
        private static void AutoKitchenPrintDesktopMainFormTests(string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 30);
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 30);
            SetPrintConfigInt(db, cfgRepo, fx, "ThoiGianTuDongIn", 30);

            UserSession savedAppSession = AppSession.Current;
            var svc = new TableService(admin);
            ServiceOpResult open = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(open.Bill.Id);
            var store = new MemoryKitchenPrinterStore("FAKE-BEP-AUTO", "FAKE-BAR-AUTO");
            var rec = new ServicePrintOutputRecorder();

            bool switchTabFlushed = false;
            bool logoutFlushed = false;
            bool closeAppFlushed = false;
            bool disposeStoppedTimer = false;
            try
            {
                using (var main = new MainForm(admin))
                {
                    main.SkipConfirm = true;
                    main.WindowState = FormWindowState.Normal;
                    main.StartPosition = FormStartPosition.Manual;
                    main.ShowInTaskbar = false;
                    main.Location = new Point(-20000, -20000);
                    main.Size = new Size(1360, 760);
                    main.Show();
                    Application.DoEvents();
                    try
                    {
                        ServiceOrderView view = main.OpenServiceOrderTabForTest();
                        Application.DoEvents();
                        view.SuppressPopup = true;
                        view.TableMapForTest.StopAutoRefresh();
                        view.KitchenPrinterStoreForTest = store;
                        view.PrintOutputHandlerForTest = rec;

                        // Chuyển sang tab Trang chủ khi đang đếm -> tự in.
                        ClickServiceTable(view, fx.Table1Id);
                        AddDesktopItem(view, fx.ProdFoodId);
                        main.SelectTabForTest("home");
                        Application.DoEvents();
                        switchTabFlushed = rec.PrintCalls.Count == 1 && CountKitchenRows(db, open.Bill.Id) == 1 && !view.IsAutoPrintCountingForTest;

                        // Quay lại tab SDDV, thêm món rồi Đăng xuất -> tự in trước khi đăng xuất.
                        main.SelectTabForTest(ServiceOrderView.MenuId);
                        Application.DoEvents();
                        AddDesktopItem(view, fx.ProdDrinkId);
                        main.TriggerLogoutForTest();
                        Application.DoEvents();
                        logoutFlushed = main.LogoutRequested && rec.PrintCalls.Count == 2 && CountKitchenRows(db, open.Bill.Id) == 2;
                    }
                    finally { if (!main.IsDisposed) main.Close(); }
                }

                // Đóng app (Close MainForm) khi đang đếm -> tự in trước khi đóng.
                using (var main2 = new MainForm(admin))
                {
                    main2.SkipConfirm = true;
                    main2.WindowState = FormWindowState.Normal;
                    main2.StartPosition = FormStartPosition.Manual;
                    main2.ShowInTaskbar = false;
                    main2.Location = new Point(-20000, -20000);
                    main2.Size = new Size(1360, 760);
                    main2.Show();
                    Application.DoEvents();
                    ServiceOrderView view2 = main2.OpenServiceOrderTabForTest();
                    Application.DoEvents();
                    view2.SuppressPopup = true;
                    view2.TableMapForTest.StopAutoRefresh();
                    view2.KitchenPrinterStoreForTest = store;
                    view2.PrintOutputHandlerForTest = rec;
                    ClickServiceTable(view2, fx.Table1Id);
                    AddDesktopItem(view2, fx.ProdFoodId);
                    main2.Close();
                    Application.DoEvents();
                    closeAppFlushed = rec.PrintCalls.Count == 3 && CountKitchenRows(db, open.Bill.Id) == 3 && !view2.AutoPrintTimerForTest.Enabled;
                }

                // Dispose trực tiếp phải dừng timer.
                using (var disposeHost = MakeOffscreenHost())
                {
                    disposeHost.ClientSize = new Size(1360, 760);
                    var standalone = new ServiceOrderView(admin) { Dock = DockStyle.Fill, SuppressPopup = true };
                    standalone.TableMapForTest.StopAutoRefresh();
                    standalone.KitchenPrinterStoreForTest = store;
                    standalone.PrintOutputHandlerForTest = rec;
                    disposeHost.Controls.Add(standalone);
                    disposeHost.Show();
                    Application.DoEvents();
                    try
                    {
                        ClickServiceTable(standalone, fx.Table1Id);
                        AddDesktopItem(standalone, fx.ProdFoodId);
                        bool wasEnabled = standalone.AutoPrintTimerForTest.Enabled;
                        standalone.Dispose();
                        disposeStoppedTimer = wasEnabled && !standalone.AutoPrintTimerForTest.Enabled;
                    }
                    finally { if (!disposeHost.IsDisposed) disposeHost.Close(); }
                }
            }
            finally
            {
                AppSession.Current = savedAppSession;
            }

            Check("Tự in chế biến [Nghiệm thu 3b]: Rời màn (chuyển tab, đăng xuất, đóng app) tự in trước; Dispose dừng timer",
                switchTabFlushed && logoutFlushed && closeAppFlushed && disposeStoppedTimer,
                "tab=" + switchTabFlushed + ", logout=" + logoutFlushed + ", close=" + closeAppFlushed + ", dispose=" + disposeStoppedTimer);

            try { svc.CancelBill(new CancelBillRequest { BillId = open.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn test 3b" }); } catch { }
        }

        // Tiêu chí 5 (Desktop) & Tiêu chí 6 (Desktop): Lỗi máy in báo 1 lần, không ghi TINCHEBIEN, thanh toán vẫn tiếp tục; bấm Chế biến dừng đếm không in 2 lần.
        private static void AutoKitchenPrintDesktopErrorAndNoDoubleTests(string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 30);
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 30);
            SetPrintConfigInt(db, cfgRepo, fx, "ThoiGianTuDongIn", 2);

            var svc = new TableService(admin);
            ServiceOpResult open = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(open.Bill.Id);

            bool errorReportedOnceAndPayOk = false;
            bool manualStopsNoDouble = false;

            using (var host = MakeOffscreenHost())
            {
                host.ClientSize = new Size(1360, 760);
                var view = new ServiceOrderView(admin) { Dock = DockStyle.Fill, SuppressPopup = true };
                view.TableMapForTest.StopAutoRefresh();
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    // 1. Trạm thiếu máy in (2 trạm đều thiếu) -> bấm Thanh toán: báo cảnh báo đúng 1 lần, 0 dòng TINCHEBIEN, PreparePayment vẫn Ok.
                    var emptyStore = new MemoryKitchenPrinterStore();
                    var failRec = new ServicePrintOutputRecorder();
                    view.KitchenPrinterStoreForTest = emptyStore;
                    view.PrintOutputHandlerForTest = failRec;
                    ClickServiceTable(view, fx.Table1Id);
                    AddDesktopItem(view, fx.ProdFoodId);
                    AddDesktopItem(view, fx.ProdDrinkId);
                    view.ResetAutoPrintErrorStatsForTest();
                    view.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    errorReportedOnceAndPayOk = CountKitchenRows(db, open.Bill.Id) == 0
                        && view.AutoPrintErrorAlertCountForTest == 1
                        && !string.IsNullOrEmpty(view.LastAutoPrintErrorForTest)
                        && view.LastAutoPrintErrorForTest.Contains("Bếp Auto " + fx.Tag)
                        && view.LastAutoPrintErrorForTest.Contains("Bar Auto " + fx.Tag)
                        && view.LastPreparedPaymentForTest != null && view.LastPreparedPaymentForTest.Ok;

                    // 2. Có đủ máy in: thêm món (đang đếm) -> bấm In chế biến bằng tay -> dừng đếm, không in lần 2.
                    var goodStore = new MemoryKitchenPrinterStore("FAKE-BEP-AUTO", "FAKE-BAR-AUTO");
                    var okRec = new ServicePrintOutputRecorder();
                    view.KitchenPrinterStoreForTest = goodStore;
                    view.PrintOutputHandlerForTest = okRec;
                    AddDesktopItem(view, fx.ProdFoodId);
                    bool countingBeforeManual = view.IsAutoPrintCountingForTest && view.AutoPrintTimerForTest.Enabled;
                    view.KitchenPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool stoppedAfterManual = !view.IsAutoPrintCountingForTest && !view.AutoPrintTimerForTest.Enabled && !view.AutoPrintProgressBarForTest.Visible;
                    int callsAfterManual = okRec.PrintCalls.Count;
                    WaitUiMilliseconds(2200);
                    ClickServiceTable(view, fx.Table2Id);
                    manualStopsNoDouble = countingBeforeManual && stoppedAfterManual
                        && callsAfterManual == 2 && okRec.PrintCalls.Count == 2
                        && CountKitchenRows(db, open.Bill.Id) == 2;
                }
                finally { host.Close(); }
            }

            Check("Tự in chế biến [Nghiệm thu 5-Desktop]: Máy in lỗi không ghi TINCHEBIEN, cảnh báo đúng 1 lần nêu trạm lỗi và thanh toán vẫn tiếp tục",
                errorReportedOnceAndPayOk, "ok=" + errorReportedOnceAndPayOk);
            Check("Tự in chế biến [Nghiệm thu 6-Desktop]: Bấm Chế biến khi đang đếm thì dừng đếm và không in hai lần",
                manualStopsNoDouble, "ok=" + manualStopsNoDouble);

            try { svc.CancelBill(new CancelBillRequest { BillId = open.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn test 5-6" }); } catch { }
        }
    }
}
