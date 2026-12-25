using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.MilkTea;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>
        /// Kiểm thử giao diện thật cho các sửa lỗi chế độ Bán tại quầy vòng 7 (Desktop + Touch + Hộp thanh toán + Tranh chỗ):
        /// chạy trên bản sao CSDL độc lập (WithClonedMilkTeaDb), tự tạo và tự dọn dữ liệu mẫu.
        /// </summary>
        private static void MilkTeaCounterUiTests(string sourceDb)
        {
            WithClonedMilkTeaDb(sourceDb, "counter-ui", (db, tempDir) =>
            {
                ConfigureOrderTestConfig(db);
                new ConfigRepository(db).Save(new[]
                {
                    new ConfigChange { Name = "ChoPhepInTamTinh", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "ChoPhepThayDoiHoaDonSauKhiInTamTinh", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "SoLanInTamTinhToiDa", DataType = 3, IntValue = 5 },
                    new ConfigChange { Name = "HienThiTruocKhiIn", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "LuaChonMauKhiIn", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "SoLanIn", DataType = 3, IntValue = 1 },
                    new ConfigChange { Name = "InHoaDonTheoKhuVuc", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "InThem1LienTaiQuay", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "SuDungChucNangInXuongBep", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "HeThongChayNhieuMayTram", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "ThoiGianChoPhepHuyBill", DataType = 3, IntValue = 120 }
                }, "selftest");
                SystemConfig.Reload(db);

                string tag = "MTCU-" + Guid.NewGuid().ToString("N").Substring(0, 6);
                string storeId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30")));
                string unitId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30")));
                string drinkGroupId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null,
                        "SELECT FIRST 1 ID FROM DNHOMMATHANG WHERE STATUS = 30 AND COALESCE(DLOAIDOID, '1') = '1'")));

                string whId = DbHelper.NewId();
                string regAreaId = DbHelper.NewId();
                string regTable1Id = DbHelper.NewId();
                string regTable2Id = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, CHOPHEPAMKHO, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 30, @S, 0, 'selftest', CURRENT_TIMESTAMP)",
                    "@I", whId, "@N", "Kho Quay UI " + tag, "@S", storeId);

                InsertOrderTestArea(db, regAreaId, "KV Thuong " + tag, whId, "1");
                InsertOrderTestTable(db, regTable1Id, "BanThuong1-" + tag, regAreaId);
                InsertOrderTestTable(db, regTable2Id, "BanThuong2-" + tag, regAreaId);

                int counterExists = DbHelper.Read(db, conn =>
                    DbHelper.Int(DbHelper.Scalar(conn, null,
                        "SELECT COUNT(*) FROM DKHUVUC WHERE ID = @I", "@I", MilkTeaConstants.CounterAreaId)));
                if (counterExists == 0)
                    InsertOrderTestArea(db, MilkTeaConstants.CounterAreaId, "Tại quầy", whId, "1");
                else
                    BookingExec(db,
                        "UPDATE DKHUVUC SET STATUS = 30, DKHOHANGID = @W, DGIAMATHANGID = '1' WHERE ID = @I",
                        "@W", whId, "@I", MilkTeaConstants.CounterAreaId);

                BookingExec(db, "DELETE FROM DBAN WHERE DKHUVUCID = @A", "@A", MilkTeaConstants.CounterAreaId);
                for (int i = 1; i <= 30; i++)
                    InsertOrderTestTable(db, DbHelper.NewId(), "Quầy " + i.ToString("00", CultureInfo.InvariantCulture), MilkTeaConstants.CounterAreaId);

                string idNormal = DbHelper.NewId();
                InsertOrderTestItem(db, idNormal, unitId, drinkGroupId, "0", tag + "-NM", "Bánh quy UI " + tag, 25000m, 25000m, 10000m);

                DateTime serverDate = DbHelper.Read(db, conn => InvoiceNumberRepository.GetServerTimestamp(conn, null)).Date;
                string openOrderId = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, @D, @W, @S, 'selftest', CURRENT_TIMESTAMP)",
                    "@I", openOrderId, "@N", "TONDAU-" + tag, "@D", new DateTime(serverDate.Year, serverDate.Month, 1), "@W", whId, "@S", storeId);
                InsertOpeningStockLine(db, openOrderId, whId, unitId, idNormal, "Bánh quy UI " + tag, 500m, 10000m);

                var admin = new UserSession
                {
                    UserId = "st-mtcu-a", UserName = "mtcu_admin", DisplayName = "Admin MTCU",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true),
                    CurrentStore = new StoreRecord { Id = storeId, Name = "CH1", DefaultWarehouseId = whId },
                    CurrentWarehouseId = whId
                };
                var userB = new UserSession
                {
                    UserId = "st-mtcu-b", UserName = "mtcu_userb", DisplayName = "Thu ngan B",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true),
                    CurrentStore = admin.CurrentStore, CurrentWarehouseId = whId
                };
                AppSession.Current = admin;

                KitchenStationCache.Invalidate();
                string lblErr;
                new MilkTeaLabelSettingService(db, isMilkTeaEnabled: true).Save(new StationLabelSetting
                {
                    StationId = KitchenStationConstants.DefaultStationId,
                    OutputMode = CupLabelOutputMode.TicketOnly,
                    LabelSize = CupLabelSize.Size50x30,
                    LabelPrinterName = "",
                    ShowPrice = true
                }, KitchenStationConstants.DefaultStationName, out lblErr, admin);

                var tsA = new TableService(admin);
                var tsB = new TableService(userB);
                var prnStore = new MemoryKitchenPrinterStore("MAY-IN-QUAY-UI");
                var printRec = new ServicePrintOutputRecorder();

                List<ServiceTableInfo> regTables = tsA.LoadTables(regAreaId);
                ServiceTableInfo regTable1 = regTables.Find(t => t.Id == regTable1Id);
                ServiceTableInfo regTable2 = regTables.Find(t => t.Id == regTable2Id);

                // ---------------- 4. Hai máy tranh một chỗ thật sự (D6, testHookAfterPickSeats)
                List<ServiceTableInfo> seatsBeforeRace = tsA.LoadTables(MilkTeaConstants.CounterAreaId, includeCounterArea: true);
                string seat0Id = seatsBeforeRace[0].Id;
                string seat1Id = seatsBeforeRace[1].Id;
                ServiceOpResult raceSecond = null;
                ServiceOpResult raceFirst = tsA.OpenCounterOrderWithItem(
                    idNormal, 1m,
                    testHookAfterPickSeats: () => { raceSecond = tsB.OpenCounterOrderWithItem(idNormal, 1m); });
                bool raceOk = raceSecond != null && raceSecond.Ok && raceSecond.Bill != null
                    && raceFirst != null && raceFirst.Ok && raceFirst.Bill != null
                    && raceSecond.Bill.TableId == seat0Id
                    && raceFirst.Bill.TableId == seat1Id
                    && raceFirst.Bill.TableId != raceSecond.Bill.TableId
                    && !string.Equals(raceFirst.Bill.Name, raceSecond.Bill.Name, StringComparison.OrdinalIgnoreCase);
                Check("Trà sữa [Đợt 4 - D6 Tranh chỗ thật sự]: hai TableService cùng chọn chỗ trống đầu, đơn thứ hai lấy chỗ đầu và đơn thứ nhất tự lấy chỗ kế tiếp không báo lỗi",
                    raceOk,
                    SingleLine("s1=" + (raceFirst != null && raceFirst.Bill != null ? raceFirst.Bill.TableName : "")
                        + ", s2=" + (raceSecond != null && raceSecond.Bill != null ? raceSecond.Bill.TableName : "")));

                // Giải phóng 2 đơn tranh chỗ để các ca sau sạch sẽ.
                tsA.CancelBill(new CancelBillRequest { BillId = raceFirst.Bill.Id, TableId = raceFirst.Bill.TableId, Reason = "test" }, admin);
                tsB.CancelBill(new CancelBillRequest { BillId = raceSecond.Bill.Id, TableId = raceSecond.Bill.TableId, Reason = "test" }, userB);

                // ---------------- Desktop ServiceOrderView: các ca 1a..1g trên màn thật
                string paidCounterBillId = null;
                using (var host = new Form { Size = new Size(1360, 760), StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000) })
                using (var view = new ServiceOrderView(admin))
                {
                    view.Dock = DockStyle.Fill;
                    view.TableMapForTest.StopAutoRefresh();
                    view.MilkTeaEnabledOverrideForTest = true;
                    view.SuppressPopup = true;
                    view.PrintOutputHandlerForTest = printRec;
                    view.KitchenPrinterStoreForTest = prnStore;
                    view.DefaultWindowsPrinterForTest = "MAY-IN-QUAY-UI";
                    host.Controls.Add(view);
                    host.Show();
                    view.ReloadAll();
                    Application.DoEvents();

                    int headerHNoBanner = view.HeaderPanelForTest.Height;

                    // ---- 1a: In tạm tính, in bếp xong -> _currentTable không null, thêm món không lỗi, thanh toán được
                    view.CounterNewButtonForTest.PerformClick();
                    Application.DoEvents();
                    int headerHWithBanner = view.HeaderPanelForTest.Height;
                    Control guestsFrame = view.GuestsBoxForTest.Parent;
                    bool case1gBannerOk = view.CounterBannerLabelForTest.Visible
                        && headerHWithBanner == headerHNoBanner + view.CounterBannerLabelForTest.Height
                        && guestsFrame != null && guestsFrame.Bottom <= view.HeaderGridForTest.ClientSize.Height
                        && view.HeaderGridForTest.Bottom <= view.HeaderPanelForTest.Height;

                    view.MenuPickerForTest.SelectProductById(idNormal);
                    view.AddButtonForTest.PerformClick();
                    Application.DoEvents();
                    string bill1aId = view.CurrentBillForTest != null ? view.CurrentBillForTest.Id : null;
                    string seat1aId = view.CurrentTableForTest != null ? view.CurrentTableForTest.Id : null;

                    view.TempPrintButtonForTest.RaiseClick();
                    Application.DoEvents();
                    bool tableAfterTempOk = view.CurrentTableForTest != null && view.CurrentTableForTest.Id == seat1aId
                        && view.IsCounterModeForTest
                        && view.CurrentBillForTest != null && view.CurrentBillForTest.TempPrintCount == 1;

                    view.KitchenPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool tableAfterKitchenOk = view.CurrentTableForTest != null && view.CurrentTableForTest.Id == seat1aId;

                    bool addAfterTempNoEx = true;
                    try
                    {
                        view.MenuPickerForTest.SelectProductById(idNormal);
                        view.AddButtonForTest.PerformClick();
                        Application.DoEvents();
                    }
                    catch { addAfterTempNoEx = false; }
                    bool qtyAfterAddOk = view.CurrentBillForTest != null && view.CurrentBillForTest.TongCong == 50000m;

                    bool payAfterTempOk = false;
                    view.PaymentDialogOverrideForTest = ctx =>
                        tsA.ExecutePayment(new PaymentRequest
                        {
                            PrimaryBillId = ctx.PrimaryBillId,
                            PrimaryTableId = ctx.PrimaryTableId,
                            CashTendered = ctx.TotalBills
                        }, admin);
                    view.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    ServiceOrderHeader bill1aAfterPay = tsA.LoadBill(bill1aId);
                    payAfterTempOk = bill1aAfterPay != null && bill1aAfterPay.PaidFlag == 30
                        && view.IsCounterModeForTest && view.CurrentBillForTest == null && view.BillNoBoxForTest.Text == "Đơn mới";
                    paidCounterBillId = bill1aId;

                    Check("Trà sữa [Đợt 4 - 1a Desktop In tạm tính/In bếp]: giữ _currentTable không null, thêm món không NRE, thanh toán thành công và về Đơn mới",
                        tableAfterTempOk && tableAfterKitchenOk && addAfterTempNoEx && qtyAfterAddOk && payAfterTempOk,
                        SingleLine("tmp=" + tableAfterTempOk + ", kit=" + tableAfterKitchenOk + ", add=" + (addAfterTempNoEx && qtyAfterAddOk) + ", pay=" + payAfterTempOk));

                    // ---- 1b: Mở hóa đơn đã thanh toán từ thống kê khi đang ở chế độ quầy -> tắt _counterMode, chặn thêm món không NRE
                    view.OpenPaidBillFromStatsForTest(paidCounterBillId);
                    Application.DoEvents();
                    bool case1bStateOk = !view.IsCounterModeForTest
                        && view.CurrentTableForTest == null
                        && view.CurrentBillForTest != null && view.CurrentBillForTest.PaidFlag == 30
                        && !view.AddButtonForTest.Enabled
                        && !view.CounterBannerLabelForTest.Visible
                        && view.HeaderPanelForTest.Height == headerHNoBanner;
                    bool case1bAddNoEx = true;
                    try
                    {
                        view.MenuPickerForTest.SelectProductById(idNormal);
                        view.AddButtonForTest.RaiseClick();
                        Application.DoEvents();
                    }
                    catch { case1bAddNoEx = false; }
                    // Nút Thêm đã khóa nên không có câu cảnh báo: kiểm hóa đơn đã trả trong CSDL không đổi.
                    ServiceOrderHeader bill1bAfter = tsA.LoadBill(paidCounterBillId);
                    bool case1bBlocked = bill1bAfter.Lines.Count == bill1aAfterPay.Lines.Count
                        && bill1bAfter.TongCong == bill1aAfterPay.TongCong && bill1bAfter.PaidFlag == 30;

                    Check("Trà sữa [Đợt 4 - 1b & 1g Desktop Mở HĐ đã trả từ Thống kê & Chiều cao banner]: tắt chế độ quầy, trả chiều cao headerPanel, không cho thêm món và không NRE",
                        case1gBannerOk && case1bStateOk && case1bAddNoEx && case1bBlocked,
                        SingleLine("banner=" + case1gBannerOk + ", state=" + case1bStateOk + ", noEx=" + case1bAddNoEx + ", warn=" + (view.LastWarningForTest ?? "")));

                    // ---- 1c: Chuyển & Gộp đơn tại quầy sang bàn thường -> tắt _counterMode, tiêu đề là số phiếu bàn thường, thanh toán xong đi nhánh bàn thường
                    view.CounterNewButtonForTest.PerformClick();
                    view.MenuPickerForTest.SelectProductById(idNormal);
                    view.AddButtonForTest.PerformClick();
                    Application.DoEvents();

                    view.TargetTableOverrideForTest = () => regTable1;
                    view.MoveTableButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool movedToRegOk = view.LastTransferResultForTest != null && view.LastTransferResultForTest.Ok
                        && !view.IsCounterModeForTest
                        && view.CurrentTableForTest != null && view.CurrentTableForTest.Id == regTable1.Id
                        && !view.CounterBannerLabelForTest.Visible
                        && view.CurrentBillForTest != null && view.BillNoBoxForTest.Text == view.CurrentBillForTest.Name;

                    string movedBillId = view.CurrentBillForTest != null ? view.CurrentBillForTest.Id : null;
                    view.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    ServiceOrderHeader movedAfterPay = tsA.LoadBill(movedBillId);
                    bool payMovedRegularBranchOk = movedAfterPay != null && movedAfterPay.PaidFlag == 30
                        && !view.IsCounterModeForTest
                        && view.CurrentTableForTest != null && view.CurrentTableForTest.Id == regTable1.Id;

                    // Gộp đơn tại quầy vào bàn thường regTable2 đang có khách
                    ServiceOpResult openReg2 = tsB.OpenTable(regTable2.Id, true);
                    tsB.AddItem(openReg2.Bill.Id, regTable2.Id, idNormal, 1m);
                    tsB.UnlockTable(regTable2.Id);
                    view.ReloadAll();

                    view.CounterNewButtonForTest.PerformClick();
                    view.MenuPickerForTest.SelectProductById(idNormal);
                    view.AddButtonForTest.PerformClick();
                    Application.DoEvents();
                    ServiceTableInfo freshReg2 = tsA.LoadTables(regAreaId).Find(t => t.Id == regTable2.Id);
                    view.TargetTableOverrideForTest = () => freshReg2;
                    view.MergeTableButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool mergedToRegOk = view.LastTransferResultForTest != null && view.LastTransferResultForTest.Ok
                        && !view.IsCounterModeForTest
                        && view.CurrentTableForTest != null && view.CurrentTableForTest.Id == regTable2.Id
                        && !view.CounterBannerLabelForTest.Visible
                        && view.CurrentBillForTest != null && view.BillNoBoxForTest.Text == view.CurrentBillForTest.Name;
                    string reg2BillId = view.CurrentBillForTest != null ? view.CurrentBillForTest.Id : null;
                    view.TargetTableOverrideForTest = null;

                    Check("Trà sữa [Đợt 4 - 1c Desktop Chuyển/Gộp đơn quầy sang bàn thường]: tắt _counterMode, hiện số phiếu bàn thường, thanh toán xong đi nhánh bàn thường",
                        movedToRegOk && payMovedRegularBranchOk && mergedToRegOk,
                        SingleLine("move=" + movedToRegOk + ", payReg=" + payMovedRegularBranchOk + ", merge=" + mergedToRegOk));

                    // ---- 1d: Đóng hộp thanh toán nhóm không trả -> giữ nguyên đơn quầy đang mở, nạp lại từ CSDL
                    view.CounterNewButtonForTest.PerformClick();
                    view.MenuPickerForTest.SelectProductById(idNormal);
                    view.AddButtonForTest.PerformClick();
                    Application.DoEvents();
                    string bill1dId = view.CurrentBillForTest.Id;
                    string seat1dId = view.CurrentTableForTest.Id;
                    string expectedTitle1d = TableService.FormatCounterOrderTitle(view.CurrentBillForTest.Name);

                    view.GroupPayPickerOverrideForTest = busy => new List<string> { bill1dId, reg2BillId };
                    view.GroupPayDialogOverrideForTest = ctx => null; // đóng hộp không trả
                    view.GroupPayButtonForTest.RaiseClick();
                    Application.DoEvents();
                    view.GroupPayPickerOverrideForTest = null;
                    view.GroupPayDialogOverrideForTest = null;

                    bool case1dOk = view.IsCounterModeForTest
                        && view.CurrentTableForTest != null && view.CurrentTableForTest.Id == seat1dId
                        && view.CurrentBillForTest != null && view.CurrentBillForTest.Id == bill1dId
                        && string.IsNullOrEmpty(view.CurrentBillForTest.GroupGuid)
                        && view.BillNoBoxForTest.Text == expectedTitle1d;
                    Check("Trà sữa [Đợt 4 - 1d Desktop Đóng hộp TT nhóm không trả]: giữ nguyên đơn quầy đang mở, _currentTable không null, gỡ NHOMGUID",
                        case1dOk,
                        SingleLine("mode=" + view.IsCounterModeForTest + ", tbl=" + (view.CurrentTableForTest != null)
                            + ", bill=" + (view.CurrentBillForTest != null ? view.CurrentBillForTest.Id : "null")));

                    // ---- 1e: RemoteOrderHost thông báo đổi đơn quầy -> nạp chỗ bằng LoadCounterTable, không mất _currentBill
                    tsA.AddItem(bill1dId, seat1dId, idNormal, 1m);
                    view.ApplyRemoteTableChangedForTest(seat1dId);
                    Application.DoEvents();
                    bool case1eOk = view.IsCounterModeForTest
                        && view.CurrentTableForTest != null && view.CurrentTableForTest.Id == seat1dId
                        && view.CurrentBillForTest != null && view.CurrentBillForTest.Id == bill1dId
                        && view.CurrentBillForTest.TongCong == 50000m;
                    Check("Trà sữa [Đợt 4 - 1e Desktop Remote sync đơn quầy]: nạp chỗ bằng LoadCounterTable, giữ nguyên và cập nhật _currentBill",
                        case1eOk,
                        SingleLine("tbl=" + (view.CurrentTableForTest != null) + ", tong=" + (view.CurrentBillForTest != null ? view.CurrentBillForTest.TongCong : -1m)));

                    // ---- 1f: Hủy đơn tại quầy -> về Đơn mới & cập nhật nút Đơn đang chờ (n)
                    int waitingBeforeCancel = tsA.LoadCounterOpenOrders().Count;
                    view.CancelReasonOverrideForTest = () => "Khach huy tai quay";
                    view.CancelBillButtonForTest.RaiseClick();
                    Application.DoEvents();
                    view.CancelReasonOverrideForTest = null;
                    string expectedWaitText = "Đơn đang chờ (" + Math.Max(0, waitingBeforeCancel - 1) + ")";
                    bool case1fOk = view.LastTransferResultForTest != null && view.LastTransferResultForTest.Ok
                        && view.IsCounterModeForTest
                        && view.CurrentBillForTest == null
                        && view.BillNoBoxForTest.Text == "Đơn mới"
                        && view.CounterWaitingButtonForTest.Text == expectedWaitText;
                    Check("Trà sữa [Đợt 4 - 1f Desktop Hủy đơn tại quầy]: về Đơn mới và cập nhật đúng số trên nút Đơn đang chờ (n)",
                        case1fOk,
                        SingleLine("billNo=" + view.BillNoBoxForTest.Text + ", waitBtn=" + view.CounterWaitingButtonForTest.Text + ", exp=" + expectedWaitText));

                    view.PaymentDialogOverrideForTest = null;
                    host.Close();
                }

                // Giải phóng regTable2 trước khi chạy Touch
                ServiceTableInfo reg2Clean = tsA.LoadTables(regAreaId).Find(t => t.Id == regTable2Id);
                if (reg2Clean != null && !string.IsNullOrEmpty(reg2Clean.ActiveBillId))
                    tsA.CancelBill(new CancelBillRequest { BillId = reg2Clean.ActiveBillId, TableId = reg2Clean.Id, Reason = "cleanup" }, admin);

                // ---------------- Touch TouchOrderForm: 2a & 2b trên màn thật
                bool case2aOk = false;
                bool case2bSyncOk = false;
                bool case2bLayoutOk = false;
                bool case2cHelperOk = false;
                string detail2a = "";
                string detail2b = "";
                try
                {
                    using (TouchOrderForm tf = TouchOrderForm.CreateCounterOrderForm(admin, tsA, milkTeaEnabledOverride: true))
                    {
                        tf.SuppressPopup = true;
                        tf.WindowState = FormWindowState.Normal;
                        tf.Size = new Size(1366, 768);
                        tf.Location = new Point(-32000, -32000);
                        tf.KitchenPrinterStoreForTest = prnStore;
                        tf.DefaultWindowsPrinterForTest = "MAY-IN-QUAY-UI";
                        tf.PrintOutputHandlerForTest = printRec;
                        tf.Show();
                        Application.DoEvents();

                        int grpIdx = tf.FindGroupIndexForTest(drinkGroupId);
                        if (grpIdx >= 0)
                            tf.GroupGridForTest.TapItemByIndexForTest(grpIdx);
                        int itemIdx = tf.FindItemVisibleIndexForTest(idNormal);
                        tf.ItemGridForTest.TapItemByIndexForTest(itemIdx);
                        Application.DoEvents();

                        // ---- 2b (phần 1): _table null mà _bill là đơn quầy -> RenderBill nạp lại _table
                        string touchBillId = tf.CurrentBillForTest != null ? tf.CurrentBillForTest.Id : null;
                        string touchSeatId = tf.CurrentTableForTest != null ? tf.CurrentTableForTest.Id : null;
                        tf.ClearTableAndRenderForTest();
                        Application.DoEvents();
                        case2bSyncOk = tf.CurrentTableForTest != null && tf.CurrentTableForTest.Id == touchSeatId
                            && tf.IsCurrentOrderCounterForTest;

                        // ---- 2b (phần 2): đổi cỡ nhiều lần + gọi PerformLayout nhiều lần -> dải nút trên không che 4 cột và không cắt đáy
                        tf.Size = new Size(1280, 720);
                        Application.DoEvents();
                        bool lay1 = VerifyTouchCounterLayout(tf);
                        tf.Size = new Size(1366, 710);
                        Application.DoEvents();
                        bool lay2 = VerifyTouchCounterLayout(tf);
                        tf.PerformLayout();
                        tf.PerformLayout();
                        tf.PerformLayout();
                        Application.DoEvents();
                        bool lay3 = VerifyTouchCounterLayout(tf);
                        case2bLayoutOk = lay1 && lay2 && lay3;
                        detail2b = "sync=" + case2bSyncOk + ", l1=" + lay1 + ", l2=" + lay2 + ", l3=" + lay3;

                        // ---- 2a: Chuyển đơn quầy sang bàn thường -> tiêu đề hiện tên bàn, dải nút trên vẫn còn, thanh toán xong về đơn mới (không ép in bếp quầy)
                        ServiceTableInfo targetReg = tsA.LoadTables(regAreaId).Find(t => t.Id == regTable1Id);
                        TouchTablePickerDialog.PromptOverrideForTest = (m, src) => targetReg;
                        tf.MoveTableButtonForTest.PerformClick();
                        Application.DoEvents();
                        TouchTablePickerDialog.PromptOverrideForTest = null;

                        bool afterMoveStateOk = tf.LastTransferResultForTest != null && tf.LastTransferResultForTest.Ok
                            && tf.IsCounterModeForTest
                            && !tf.IsCurrentOrderCounterForTest
                            && tf.CounterTopBarForTest.Visible
                            && tf.TableHeaderLabelForTest.Text.IndexOf(targetReg.Name, StringComparison.Ordinal) >= 0
                            && tf.TableHeaderLabelForTest.Text.IndexOf("Đơn #", StringComparison.Ordinal) < 0;

                        int kitchenErrPrompts = 0;
                        tf.ConfirmPayAfterKitchenErrorOverrideForTest = msg => { kitchenErrPrompts++; return false; };
                        tf.KitchenPrinterStoreForTest = new MemoryKitchenPrinterStore(); // không có máy in: nếu chạy nhánh quầy sẽ hỏi lỗi
                        tf.DefaultWindowsPrinterForTest = "";
                        tf.PaymentDialogOverrideForTest = (ctx, dtConfirm) =>
                            tsA.ExecutePayment(new PaymentRequest
                            {
                                PrimaryBillId = ctx.PrimaryBillId,
                                PrimaryTableId = ctx.PrimaryTableId,
                                CashTendered = ctx.TotalBills,
                                ConfirmDateTransfer = dtConfirm
                            }, admin);
                        tf.PayButtonForTest.PerformClick();
                        Application.DoEvents();
                        ServiceOrderHeader touchAfterPay = tsA.LoadBill(touchBillId);
                        bool afterPayReturnCounterOk = touchAfterPay != null && touchAfterPay.PaidFlag == 30
                            && !tf.IsDisposed
                            && kitchenErrPrompts == 0
                            && tf.IsCounterModeForTest
                            && tf.IsCurrentOrderCounterForTest
                            && tf.CurrentBillForTest == null
                            && tf.BillNoHeaderLabelForTest.Text == "Đơn mới"
                            && tf.CounterTopBarForTest.Visible;
                        case2aOk = afterMoveStateOk && afterPayReturnCounterOk;
                        detail2a = "move=" + afterMoveStateOk + ", payReset=" + afterPayReturnCounterOk + ", kPrompt=" + kitchenErrPrompts;

                        // ---- 2c: kiểm sẵn hàm TryReturnToCounterAfterCancel
                        tf.ItemGridForTest.TapItemByIndexForTest(tf.FindItemVisibleIndexForTest(idNormal));
                        Application.DoEvents();
                        string cancelBillId = tf.CurrentBillForTest.Id;
                        string cancelSeatId = tf.CurrentTableForTest.Id;
                        tsA.CancelBill(new CancelBillRequest { BillId = cancelBillId, TableId = cancelSeatId, Reason = "test" }, admin);
                        bool returned = tf.TryReturnToCounterAfterCancel();
                        case2cHelperOk = returned && tf.BillCancelled && tf.IsCounterModeForTest
                            && tf.CurrentBillForTest == null && tf.BillNoHeaderLabelForTest.Text == "Đơn mới";

                        tf.Close();
                    }
                }
                finally
                {
                    TouchTablePickerDialog.PromptOverrideForTest = null;
                }

                Check("Trà sữa [Đợt 4 - 2a Touch Chuyển đơn quầy sang bàn thường]: hiện tên bàn, giữ dải nút trên, thanh toán không ép nhánh quầy và quay về Đơn mới",
                    case2aOk, SingleLine(detail2a));
                Check("Trà sữa [Đợt 4 - 2b & 2c Touch SyncCounterContext, Bố cục sau đổi cỡ/PerformLayout & TryReturnToCounterAfterCancel]: nạp lại _table, dải nút không che cột, hàm về Đơn mới đúng",
                    case2bSyncOk && case2bLayoutOk && case2cHelperOk, SingleLine(detail2b + ", cancelHelper=" + case2cHelperOk));

                MilkTeaCounterPaySubtitleTests(tsA, tsB, admin, userB, idNormal, regTable1);
            });
        }
    }
}
