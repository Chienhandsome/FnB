using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void AutoKitchenPrintTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            ThemeTokens savedTheme = ThemeManager.Current;
            bool oldUseKitchen = SystemConfig.SuDungChucNangInXuongBep;
            bool oldAutoPrint = SystemConfig.TuDongInPhaCheSauKhiGoiMon;
            int oldAutoDelay = SystemConfig.ThoiGianTuDongIn;
            bool oldLogActivity = SystemConfig.GetBool(ActivityConstants.ConfigKey);
            bool oldOneItem = SystemConfig.InMoiDoRa1To;
            bool oldExtraCounter = SystemConfig.InThem1LienTaiQuay;
            bool oldAllowAfterTemp = SystemConfig.ChoPhepThayDoiHoaDonSauKhiInTamTinh;
            bool oldBlockReduce = SystemConfig.KhongDuocGiamDoSauKhiInPhaChe;
            bool oldAskQty = SystemConfig.GetBool("NhapSoLuongKhiChonMatHang");
            bool oldUsePrice2 = SystemConfig.GetBool("SuDungGia2");
            bool oldReducePwd = SystemConfig.NhapMatKhauGiamDo;
            bool oldCancelReason = SystemConfig.NhapLyDoKhiHuyHoaDon;
            int oldDateMode = SystemConfig.CachChonNgayGiaoDich;

            var admin = new UserSession
            {
                UserId = "selftest-autokitchen-1",
                UserName = "autokitchen_admin",
                DisplayName = "Thu Ngan Tu In",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            var stationSvc = new KitchenStationService(db);
            ServicePrintFixture fx = SeedServicePrintFixture(db);
            string stBep = null;
            string stBar = null;
            try
            {
                SetPrintConfigInt(db, cfgRepo, fx, ActivityConstants.ConfigKey, 30);
                SetPrintConfigInt(db, cfgRepo, fx, "InMoiDoRa1To", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "InThem1LienTaiQuay", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "ChoPhepThayDoiHoaDonSauKhiInTamTinh", 30);
                SetPrintConfigInt(db, cfgRepo, fx, "KhongDuocGiamDoSauKhiInPhaChe", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "NhapSoLuongKhiChonMatHang", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "SuDungGia2", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "NhapMatKhauGiamDo", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "NhapLyDoKhiHuyHoaDon", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "CachChonNgayGiaoDich", 0);

                string err;
                stBep = stationSvc.SaveStation(new KitchenStation { Name = "Bếp Auto " + fx.Tag, PrinterName = "FAKE-BEP-AUTO", Copies = 1, Active = true }, out err);
                stBar = stationSvc.SaveStation(new KitchenStation { Name = "Bar Auto " + fx.Tag, PrinterName = "FAKE-BAR-AUTO", Copies = 1, Active = true }, out err);
                stationSvc.SaveGroupSetting(fx.GroupFoodId, stBep, null);
                stationSvc.SaveGroupSetting(fx.GroupDrinkId, stBar, null);
                KitchenStationCache.Invalidate();

                AutoKitchenPrintDisabledTests(db, cfgRepo, admin, fx);
                AutoKitchenPrintDesktopCountdownTests(db, cfgRepo, admin, fx);
                AutoKitchenPrintDesktopFlushTests(db, cfgRepo, admin, fx);
                AutoKitchenPrintDesktopMainFormTests(db, cfgRepo, admin, fx);
                AutoKitchenPrintDesktopErrorAndNoDoubleTests(db, cfgRepo, admin, fx);
                AutoKitchenPrintTouchTests(db, cfgRepo, admin, fx);
            }
            finally
            {
                for (int i = 0; i < fx.CreatedBillIds.Count; i++)
                {
                    try { BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", fx.CreatedBillIds[i]); } catch { }
                    try { BookingExec(db, "DELETE FROM TDONHANGHUYCHITIET WHERE TDONHANGHUYID IN (SELECT ID FROM TDONHANGHUY WHERE TDONHANGID = @I)", "@I", fx.CreatedBillIds[i]); } catch { }
                    try { BookingExec(db, "DELETE FROM TDONHANGHUY WHERE TDONHANGID = @I", "@I", fx.CreatedBillIds[i]); } catch { }
                }
                try { stationSvc.SaveGroupSetting(fx.GroupFoodId, null, null); } catch { }
                try { stationSvc.SaveGroupSetting(fx.GroupDrinkId, null, null); } catch { }
                if (!string.IsNullOrEmpty(stBep)) try { stationSvc.DeleteStation(stBep); } catch { }
                if (!string.IsNullOrEmpty(stBar)) try { stationSvc.DeleteStation(stBar); } catch { }
                KitchenStationCache.Invalidate();

                CleanupServicePrintFixture(db, fx);
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "SuDungChucNangInXuongBep", DataType = 3, IntValue = oldUseKitchen ? 30 : 0 },
                    new ConfigChange { Name = "TuDongInPhaCheSauKhiGoiMon", DataType = 3, IntValue = oldAutoPrint ? 30 : 0 },
                    new ConfigChange { Name = "ThoiGianTuDongIn", DataType = 3, IntValue = oldAutoDelay },
                    new ConfigChange { Name = ActivityConstants.ConfigKey, DataType = 3, IntValue = oldLogActivity ? 30 : 0 },
                    new ConfigChange { Name = "InMoiDoRa1To", DataType = 3, IntValue = oldOneItem ? 30 : 0 },
                    new ConfigChange { Name = "InThem1LienTaiQuay", DataType = 3, IntValue = oldExtraCounter ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepThayDoiHoaDonSauKhiInTamTinh", DataType = 3, IntValue = oldAllowAfterTemp ? 30 : 0 },
                    new ConfigChange { Name = "KhongDuocGiamDoSauKhiInPhaChe", DataType = 3, IntValue = oldBlockReduce ? 30 : 0 },
                    new ConfigChange { Name = "NhapSoLuongKhiChonMatHang", DataType = 3, IntValue = oldAskQty ? 30 : 0 },
                    new ConfigChange { Name = "SuDungGia2", DataType = 3, IntValue = oldUsePrice2 ? 30 : 0 },
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = oldReducePwd ? 30 : 0 },
                    new ConfigChange { Name = "NhapLyDoKhiHuyHoaDon", DataType = 3, IntValue = oldCancelReason ? 30 : 0 },
                    new ConfigChange { Name = "CachChonNgayGiaoDich", DataType = 3, IntValue = oldDateMode }
                }, "selftest");
                SystemConfig.Reload(db);
                ThemeManager.Apply(savedTheme);
            }
        }

        private static void WaitUiMilliseconds(int ms)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms)
            {
                Application.DoEvents();
                Thread.Sleep(25);
            }
            Application.DoEvents();
        }

        private static int CountAutoPrintLogs(string db, string billId)
        {
            return DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM TLUUVET WHERE SODONHANG = @I AND NOTE STARTING WITH 'In pha chế tự động'",
                "@I", billId)));
        }

        private static void ClickServiceTable(ServiceOrderView view, string tableId)
        {
            TableTileButton tile = view.TableMapForTest.FindTileForTest(tableId);
            if (tile != null)
            {
                tile.PerformClick();
                Application.DoEvents();
            }
        }

        private static void AddDesktopItem(ServiceOrderView view, string productId)
        {
            view.MenuPickerForTest.SelectProductById(productId);
            view.AddButtonForTest.PerformClick();
            Application.DoEvents();
        }

        // Tiêu chí 1: Một trong hai thiết lập tắt -> không tự in, không có thanh tiến trình (Desktop + Cảm ứng).
        private static void AutoKitchenPrintDisabledTests(string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx)
        {
            var svc = new TableService(admin);
            ServiceOpResult open = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(open.Bill.Id);
            var store = new MemoryKitchenPrinterStore("FAKE-BEP-AUTO", "FAKE-BAR-AUTO");
            var rec = new ServicePrintOutputRecorder();

            bool case1OffOk = false;
            bool case2OffOk = false;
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
                    ClickServiceTable(view, fx.Table1Id);

                    // 1a. Bật In bếp, tắt TuDongInPhaCheSauKhiGoiMon.
                    SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 30);
                    SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
                    SetPrintConfigInt(db, cfgRepo, fx, "ThoiGianTuDongIn", 1);
                    AddDesktopItem(view, fx.ProdFoodId);
                    bool barHidden1 = !view.AutoPrintProgressBarForTest.Visible && !view.AutoPrintTimerForTest.Enabled;
                    ClickServiceTable(view, fx.Table2Id);
                    case1OffOk = barHidden1 && rec.PrintCalls.Count == 0 && CountKitchenRows(db, open.Bill.Id) == 0;

                    // 1b. Tắt In bếp, bật TuDongInPhaCheSauKhiGoiMon.
                    ClickServiceTable(view, fx.Table1Id);
                    SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 0);
                    SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 30);
                    AddDesktopItem(view, fx.ProdDrinkId);
                    bool barHidden2 = !view.AutoPrintProgressBarForTest.Visible && !view.AutoPrintTimerForTest.Enabled;
                    ClickServiceTable(view, fx.Table2Id);
                    case2OffOk = barHidden2 && rec.PrintCalls.Count == 0 && CountKitchenRows(db, open.Bill.Id) == 0;
                }
                finally { host.Close(); }
            }

            // 1c. Cảm ứng tắt 1 trong 2 thiết lập -> bấm Đóng cửa sổ không tự in.
            ServiceTableInfo tbl1 = svc.LoadTables().Find(t => t.Id == fx.Table1Id);
            SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 30);
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
            using (var touch = new Touch.TouchOrderForm(admin, svc, tbl1, svc.LoadBill(open.Bill.Id)))
            {
                touch.SuppressPopup = true;
                touch.KitchenPrinterStoreForTest = store;
                touch.PrintOutputHandlerForTest = rec;
                ShowFormOffscreen(touch, new Size(1366, 768));
                touch.CloseButtonForTest.PerformClick();
                Application.DoEvents();
            }
            bool touchOffOk = rec.PrintCalls.Count == 0 && CountKitchenRows(db, open.Bill.Id) == 0;

            Check("Tự in chế biến [Nghiệm thu 1]: Tắt 1 trong 2 thiết lập -> không tự in, không hiện thanh tiến trình (Desktop & Cảm ứng)",
                case1OffOk && case2OffOk && touchOffOk,
                "c1=" + case1OffOk + ", c2=" + case2OffOk + ", touch=" + touchOffOk + ", calls=" + rec.PrintCalls.Count);

            svc.CancelBill(new CancelBillRequest { BillId = open.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn test 1" });
        }

        // Tiêu chí 2: Desktop thêm món chờ đủ giây tự in; thêm tiếp lúc đang đếm thì đếm lại và in 1 lần; 0 giây in ngay; tăng/giảm/xóa kích hoạt đếm.
        private static void AutoKitchenPrintDesktopCountdownTests(string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 30);
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 30);
            SetPrintConfigInt(db, cfgRepo, fx, "ThoiGianTuDongIn", 2);

            var svc = new TableService(admin);
            ServiceOpResult open = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(open.Bill.Id);
            var store = new MemoryKitchenPrinterStore("FAKE-BEP-AUTO", "FAKE-BAR-AUTO");
            var rec = new ServicePrintOutputRecorder();

            bool barPlacedAndThemed = false;
            bool shrunkBeforeRestart = false;
            bool restartedAndHeld = false;
            bool printedOnceAfterDelay = false;
            bool mutationsStartTimer = false;
            bool zeroSecImmediate = false;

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
                    ClickServiceTable(view, fx.Table1Id);
                    AddDesktopItem(view, fx.ProdFoodId);

                    // Thanh tiến trình hiện dưới phần tổng tiền và đổi màu theo ThemeTokens.
                    ThemeManager.Apply(BuiltInThemes.Ocean);
                    Application.DoEvents();
                    barPlacedAndThemed = view.AutoPrintProgressBarForTest.Visible
                        && view.AutoPrintTimerForTest.Enabled
                        && view.AutoPrintProgressBarForTest.Top >= view.BottomPanelForTest.Bottom
                        && view.AutoPrintFillColorForTest == BuiltInThemes.Ocean.Primary
                        && view.AutoPrintProgressForTest > 0.7f;

                    // Chờ 1.1s -> thanh tiến trình giảm nhưng chưa in.
                    WaitUiMilliseconds(1100);
                    float midProgress = view.AutoPrintProgressForTest;
                    shrunkBeforeRestart = midProgress < 0.7f && rec.PrintCalls.Count == 0;

                    // Thêm tiếp món 2 trong lúc đang đếm -> đếm lại từ đầu.
                    AddDesktopItem(view, fx.ProdDrinkId);
                    float restartedProgress = view.AutoPrintProgressForTest;

                    // Chờ 1.2s (tổng 2.3s từ món 1 > 2s, nhưng mới 1.2s từ món 2 < 2s) -> chưa in!
                    WaitUiMilliseconds(1200);
                    restartedAndHeld = restartedProgress > 0.8f && rec.PrintCalls.Count == 0;

                    // Chờ thêm 1.1s (đủ 2.3s từ món 2) -> tự in đúng 1 lần cho cả 2 trạm, ghi TINCHEBIEN + TLUUVET.
                    WaitUiMilliseconds(1100);
                    printedOnceAfterDelay = rec.PrintCalls.Count == 2
                        && CountKitchenRows(db, open.Bill.Id) == 2
                        && CountAutoPrintLogs(db, open.Bill.Id) >= 2
                        && !view.AutoPrintTimerForTest.Enabled
                        && !view.AutoPrintProgressBarForTest.Visible;

                    // Tăng (+), giảm (-), xóa món đều bắt đầu đếm; sau đó chuyển sang 0 giây để kiểm in ngay.
                    view.PlusButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool plusStarted = view.IsAutoPrintCountingForTest && view.AutoPrintTimerForTest.Enabled;
                    view.MinusButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool minusStarted = view.IsAutoPrintCountingForTest && view.AutoPrintTimerForTest.Enabled;
                    view.DeleteButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool delStarted = view.IsAutoPrintCountingForTest && view.AutoPrintTimerForTest.Enabled;
                    mutationsStartTimer = plusStarted && minusStarted && delStarted;

                    // Dọn trạng thái đang đếm trước khi test 0 giây.
                    view.FlushAutoKitchenPrintIfPending();
                    int callsBeforeZero = rec.PrintCalls.Count;

                    // ThoiGianTuDongIn = 0 -> in ngay sau mỗi thay đổi, không hiện thanh tiến trình.
                    SetPrintConfigInt(db, cfgRepo, fx, "ThoiGianTuDongIn", 0);
                    AddDesktopItem(view, fx.ProdFoodId);
                    int callsAfterZ1 = rec.PrintCalls.Count;
                    AddDesktopItem(view, fx.ProdDrinkId);
                    int callsAfterZ2 = rec.PrintCalls.Count;
                    zeroSecImmediate = callsAfterZ1 == callsBeforeZero + 1
                        && callsAfterZ2 == callsBeforeZero + 2
                        && !view.AutoPrintTimerForTest.Enabled
                        && !view.AutoPrintProgressBarForTest.Visible;
                }
                finally { host.Close(); }
            }

            Check("Tự in chế biến [Nghiệm thu 2]: Desktop đếm ngược, thanh tiến trình dưới tổng tiền theo theme, thêm tiếp đếm lại in 1 lần và 0 giây in ngay",
                barPlacedAndThemed && shrunkBeforeRestart && restartedAndHeld && printedOnceAfterDelay && mutationsStartTimer && zeroSecImmediate,
                "bar=" + barPlacedAndThemed + ", shrunk=" + shrunkBeforeRestart + ", hold=" + restartedAndHeld + ", once=" + printedOnceAfterDelay + ", mut=" + mutationsStartTimer + ", zero=" + zeroSecImmediate);

            svc.CancelBill(new CancelBillRequest { BillId = open.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn test 2" });
        }
    }
}
