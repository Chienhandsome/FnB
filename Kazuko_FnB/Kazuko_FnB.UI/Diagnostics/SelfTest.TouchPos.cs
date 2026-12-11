using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private sealed class TouchPosFixture
        {
            public string StoreId;
            public string WarehouseId;
            public string UnitId;
            public string Area1Id;
            public string Area2Id;
            public int Area1ColorArgb;
            public int Group1ColorArgb;
            public int ProdNormalColorArgb;
            public string TableEmptyId;
            public string TableEmptyName;
            public string TableInUseId;
            public string TableInUseName;
            public string TableTempId;
            public string TableLockedId;
            public string TableRepairId;
            public string RepairNoticeId;
            public string TableDesktopId;
            public string TableTouchId;
            public string TableArea2Id;
            public string SeedBillInUseId;
            public string SeedBillTempId;
            public string Group1Id;
            public string Group2Id;
            public string ProdNormalId;
            public string ProdLockedId;
            public string ProdOpenId;
            public string ProdTimePriceId;
            public string StockOrderId;
            public readonly List<string> CreatedBillIds = new List<string>();
        }

        private static void TouchPosTests(string db)
        {
            // 1. Tham số --cam-ung được nhận đúng (tiêu chí mốc 1)
            Check("POS Cảm ứng §7 Tham số --cam-ung: nhận đúng khi truyền --cam-ung và bỏ qua khi không có",
                TouchModeRunner.IsTouchArgs(new[] { "--cam-ung" })
                && TouchModeRunner.IsTouchArgs(new[] { "--other", "--cam-ung" })
                && !TouchModeRunner.IsTouchArgs(new string[0])
                && !TouchModeRunner.IsTouchArgs(new[] { "--selftest" })
                && !TouchModeRunner.IsTouchArgs(null));

            var configRepo = new ConfigRepository(db);
            bool oldMulti = SystemConfig.HeThongChayNhieuMayTram;
            bool oldMultiLine = SystemConfig.NhapMotMatHangNhieuLanTrongPhieu;
            bool oldAskQty = SystemConfig.NhapSoLuongKhiChonMatHang;

            var session1 = new UserSession
            {
                UserId = "selftest-touch-1",
                UserName = "touch_user1",
                DisplayName = "Thu ngân cảm ứng",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            var session2 = new UserSession
            {
                UserId = "selftest-touch-2",
                UserName = "touch_user2",
                DisplayName = "Thu ngân 2",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            TouchPosFixture fx = SeedTouchPosFixture(db);
            try
            {
                configRepo.Save(new[]
                {
                    new ConfigChange { Name = "HeThongChayNhieuMayTram", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "NhapMotMatHangNhieuLanTrongPhieu", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "NhapSoLuongKhiChonMatHang", DataType = 3, IntValue = 0 }
                }, "selftest");
                SystemConfig.Reload(db);

                TouchPosScreenFactoryTests(session1, fx);
                TouchPosTableMapAndLockTests(session1, session2, fx);
                TouchPosOrderParityAndRulesTests(db, configRepo, session1, fx);
                TouchPosUiAndLayoutTests(session1, fx);
                TouchPosActionTests(db);
                TouchPosPaymentTests(db);
                TouchPosMoc2Tests(db);
                TouchPosStatsTests(db);
                TouchPosReturnTests(db);
                TouchPosLineNoteTests(db);
                TouchPosBanhRang2Tests(db);
                TouchPosCustomerPointsTests(db);
                TouchPosCustomerDisplayTests(db);
                TouchPosTransferCouponTests(db);
                TouchPosGroupDiscountTests(db);
            }
            finally
            {
                TouchNumpadDialog.PromptOverrideForTest = null;
                TouchOpenItemDialog.PromptOverrideForTest = null;
                CleanupTouchPosFixture(db, fx);
                configRepo.Save(new[]
                {
                    new ConfigChange { Name = "HeThongChayNhieuMayTram", DataType = 3, IntValue = oldMulti ? 30 : 0 },
                    new ConfigChange { Name = "NhapMotMatHangNhieuLanTrongPhieu", DataType = 3, IntValue = oldMultiLine ? 30 : 0 },
                    new ConfigChange { Name = "NhapSoLuongKhiChonMatHang", DataType = 3, IntValue = oldAskQty ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }

        private static TouchPosFixture SeedTouchPosFixture(string db)
        {
            var fx = new TouchPosFixture
            {
                Area1ColorArgb = Color.FromArgb(42, 130, 92).ToArgb(),
                Group1ColorArgb = Color.FromArgb(148, 86, 36).ToArgb(),
                ProdNormalColorArgb = Color.FromArgb(218, 236, 250).ToArgb()
            };
            string tag = DbHelper.NewId().Substring(0, 6);
            DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                fx.StoreId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME"));
                fx.UnitId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME"));

                fx.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 'selftest', @T)",
                    "@I", fx.WarehouseId, "@N", "KHO TOUCH " + tag, "@S", fx.StoreId, "@T", now);

                fx.Area1Id = DbHelper.NewId();
                fx.Area2Id = DbHelper.NewId();
                // Khu vực 1 dùng mức giá 2 (GIABAN2) để kiểm tra giá theo bảng giá khu vực.
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, MAUSAC, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '2', 1, 0, @M, 30, '', '', 'ZZT1', 'selftest', @T)",
                    "@I", fx.Area1Id, "@N", "KV CamUng 1 " + tag, "@W", fx.WarehouseId, "@M", fx.Area1ColorArgb, "@T", now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZT2', 'selftest', @T)",
                    "@I", fx.Area2Id, "@N", "KV CamUng 2 " + tag, "@W", fx.WarehouseId, "@T", now);

                fx.TableEmptyName = "CU-B1-Trong-" + tag;
                fx.TableInUseName = "CU-B2-CoKhach-" + tag;
                fx.TableEmptyId = InsertTestTable(conn, tx, fx.TableEmptyName, fx.Area1Id, 0, now);
                fx.TableInUseId = InsertTestTable(conn, tx, fx.TableInUseName, fx.Area1Id, 0, now);
                fx.TableTempId = InsertTestTable(conn, tx, "CU-B3-TamTinh-" + tag, fx.Area1Id, 0, now);
                fx.TableLockedId = InsertTestTable(conn, tx, "CU-B4-Khoa-" + tag, fx.Area1Id, 0, now);
                fx.TableRepairId = InsertTestTable(conn, tx, "CU-B8-Sua-" + tag, fx.Area1Id, 0, now);
                fx.TableDesktopId = InsertTestTable(conn, tx, "CU-B5-Desktop-" + tag, fx.Area1Id, 0, now);
                fx.TableTouchId = InsertTestTable(conn, tx, "CU-B6-Touch-" + tag, fx.Area1Id, 0, now);
                fx.TableArea2Id = InsertTestTable(conn, tx, "CU-B7-KV2-" + tag, fx.Area2Id, 0, now);

                fx.RepairNoticeId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TSUACHUA (ID, NAME, NGAY, DBANID, NOIDUNG, DASUAXONG, CONSUDUNGDUOC, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @D, @B, 'Bao tri test', 0, 0, 30, 'selftest', @T)",
                    "@I", fx.RepairNoticeId, "@N", "SC-CU-" + tag, "@D", now.Date, "@B", fx.TableRepairId, "@T", now);

                fx.SeedBillInUseId = DbHelper.NewId();
                fx.CreatedBillIds.Add(fx.SeedBillInUseId);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, SOHD, LOAI, STATUS, DATHANHTOAN, NGAY, BATDAU, DBANID, DCUAHANGID, SOLANINTAMTINH, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 1, 0, 30, 0, @D, @B, @T, @S, 0, 'selftest', @B)",
                    "@I", fx.SeedBillInUseId, "@N", "CU-USE-" + tag, "@D", now.Date, "@B", now, "@T", fx.TableInUseId, "@S", fx.StoreId);

                fx.SeedBillTempId = DbHelper.NewId();
                fx.CreatedBillIds.Add(fx.SeedBillTempId);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, SOHD, LOAI, STATUS, DATHANHTOAN, NGAY, BATDAU, DBANID, DCUAHANGID, SOLANINTAMTINH, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 2, 0, 30, 0, @D, @B, @T, @S, 1, 'selftest', @B)",
                    "@I", fx.SeedBillTempId, "@N", "CU-TMP-" + tag, "@D", now.Date, "@B", now, "@T", fx.TableTempId, "@S", fx.StoreId);

                fx.Group1Id = DbHelper.NewId();
                fx.Group2Id = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, MAUSAC, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '1', @M, '', '', 'ZZT1', 30, 'selftest', @T)",
                    "@I", fx.Group1Id, "@N", "Nhom CamUng 1 " + tag, "@M", fx.Group1ColorArgb, "@T", now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '0', '', '', 'ZZT2', 30, 'selftest', @T)",
                    "@I", fx.Group2Id, "@N", "Nhom CamUng 2 " + tag, "@T", now);

                fx.ProdNormalId = InsertTouchProduct(conn, tx, "CU Tra Dao " + tag, fx.Group1Id, fx.UnitId, "0", 30000m, 38000m, 0, 0, fx.ProdNormalColorArgb, now);
                fx.ProdLockedId = InsertTouchProduct(conn, tx, "CU Mon Khoa " + tag, fx.Group1Id, fx.UnitId, "0", 25000m, 25000m, 30, 0, null, now);
                fx.ProdOpenId = InsertTouchProduct(conn, tx, "CU Mon Mo " + tag, fx.Group2Id, fx.UnitId, "3", 10000m, 10000m, 0, 0, null, now);
                fx.ProdTimePriceId = InsertTouchProduct(conn, tx, "CU Thoi Gia " + tag, fx.Group2Id, fx.UnitId, "0", 50000m, 50000m, 0, 30, null, now);

                fx.StockOrderId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, 'selftest', @T)",
                    "@I", fx.StockOrderId, "@N", "TONDAU-CU-" + tag, "@D", now.Date, "@W", fx.WarehouseId, "@S", fx.StoreId, "@T", now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdNormalId, fx.UnitId, fx.WarehouseId, 100m, now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdTimePriceId, fx.UnitId, fx.WarehouseId, 100m, now);
            });
            return fx;
        }

        private static string InsertTouchProduct(
            FirebirdSql.Data.FirebirdClient.FbConnection conn,
            FirebirdSql.Data.FirebirdClient.FbTransaction tx,
            string name, string groupId, string unitId, string typeId,
            decimal p1, decimal p2, int tempLocked, int priceByTime, int? colorArgb, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIABAN2, GIAVON, GIANHAP, TAMKHOA, GIATHEOTHOIGIA, MAUSAC, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, '', @N, @G, @U, @TY, @P1, @P2, 10000, 10000, @L, @PT, @M, 30, 'selftest', @T)",
                "@I", id, "@N", name, "@G", groupId, "@U", unitId, "@TY", typeId,
                "@P1", p1, "@P2", p2, "@L", tempLocked, "@PT", priceByTime, "@M", colorArgb, "@T", now);
            return id;
        }

        private static void TouchPosOrderParityAndRulesTests(
            string db, ConfigRepository configRepo, UserSession session, TouchPosFixture fx)
        {
            var svc = new TableService(session);
            ServiceOpResult openDesktop = svc.OpenTable(fx.TableDesktopId, false);
            ServiceOpResult openTouch = svc.OpenTable(fx.TableTouchId, false);
            if (openDesktop.Ok && openDesktop.Bill != null)
                fx.CreatedBillIds.Add(openDesktop.Bill.Id);
            if (openTouch.Ok && openTouch.Bill != null)
                fx.CreatedBillIds.Add(openTouch.Bill.Id);

            // Đường desktop: ServiceOrderView chọn bàn Desktop và bấm << Thêm 2 lần
            ServiceOrderHeader desktopBill = null;
            using (var host = MakeOffscreenHost())
            {
                host.ClientSize = new Size(1360, 760);
                var view = new ServiceOrderView(session) { Dock = DockStyle.Fill, SuppressPopup = true };
                view.TableMapForTest.StopAutoRefresh();
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    TableTileButton tile = view.TableMapForTest.FindTileForTest(fx.TableDesktopId);
                    tile.PerformClick();
                    Application.DoEvents();
                    view.MenuPickerForTest.SelectProductById(fx.ProdNormalId);
                    view.AddQtyBoxForTest.Value = 1m;
                    view.AddButtonForTest.PerformClick();
                    view.AddButtonForTest.PerformClick();
                    Application.DoEvents();
                    desktopBill = view.CurrentBillForTest;
                }
                finally { host.Close(); }
            }

            // Đường cảm ứng: TouchOrderForm chạm ô món 2 lần qua đúng sự kiện chạm
            ServiceTableInfo touchTable = svc.LoadTables().Find(t => t.Id == fx.TableTouchId);
            using (var orderForm = new TouchOrderForm(session, svc, touchTable, openTouch.Bill))
            {
                orderForm.SuppressPopup = true;
                ShowFormOffscreen(orderForm, new Size(1366, 768));
                try
                {
                    bool dimsOk = orderForm.GroupGridForTest.Columns == 1 && orderForm.GroupGridForTest.Rows == 8
                        && orderForm.ItemGridForTest.Columns == 2 && orderForm.ItemGridForTest.Rows == 8
                        && orderForm.LineGridForTest.Columns == 1 && orderForm.LineGridForTest.Rows == 6
                        && orderForm.LockRenewTimerForTest.Interval == 20000;

                    int grp1Idx = orderForm.FindGroupIndexForTest(fx.Group1Id);
                    orderForm.GroupGridForTest.TapItemByIndexForTest(grp1Idx);
                    Application.DoEvents();

                    int prodIdx = orderForm.FindItemVisibleIndexForTest(fx.ProdNormalId);
                    Color grp1Color = orderForm.GroupGridForTest.GetRenderedBackColorForTest(grp1Idx);
                    Color prodColor = orderForm.ItemGridForTest.GetRenderedBackColorForTest(prodIdx);
                    Check("POS Cảm ứng §7 G11/G3 Lưới nhóm 1x8, món 2x8, dòng 1x6, khóa bàn 20s và màu MAUSAC nhóm/món",
                        dimsOk && grp1Color == Color.FromArgb(fx.Group1ColorArgb)
                        && prodColor == Color.FromArgb(fx.ProdNormalColorArgb));

                    orderForm.ItemGridForTest.TapItemByIndexForTest(prodIdx);
                    orderForm.ItemGridForTest.TapItemByIndexForTest(prodIdx);
                    Application.DoEvents();

                    ServiceOrderHeader touchBill = orderForm.CurrentBillForTest;
                    bool parityOk = desktopBill != null && touchBill != null
                        && desktopBill.Lines.Count == 1 && touchBill.Lines.Count == 1
                        && touchBill.Lines[0].UnitPrice == desktopBill.Lines[0].UnitPrice
                        && touchBill.Lines[0].UnitPrice == 38000m
                        && touchBill.Lines[0].Quantity == desktopBill.Lines[0].Quantity
                        && touchBill.Lines[0].Quantity == 2m
                        && touchBill.Lines[0].Amount == desktopBill.Lines[0].Amount
                        && touchBill.TienHang == desktopBill.TienHang
                        && touchBill.TienGiamGia == desktopBill.TienGiamGia
                        && touchBill.TongCong == desktopBill.TongCong
                        && touchBill.TongCong == 76000m;
                    Check("POS Cảm ứng §7 G3 Chạm ô món ra dòng/đơn giá khu vực/SL cộng dồn/thành tiền/tổng giống hệt desktop",
                        parityOk,
                        "touch=" + (touchBill != null ? touchBill.TongCong.ToString() : "null")
                        + ", desktop=" + (desktopBill != null ? desktopBill.TongCong.ToString() : "null"));

                    // Chạm dòng món tô sáng màu vàng (SelectedLineBack)
                    orderForm.LineGridForTest.TapItemByIndexForTest(0);
                    Application.DoEvents();
                    Color selectedLineColor = orderForm.LineGridForTest.GetRenderedBackColorForTest(0);
                    Check("POS Cảm ứng §7 G3 Chạm dòng món tô sáng vàng",
                        selectedLineColor == TouchPalette.SelectedLineBack && !string.IsNullOrEmpty(orderForm.SelectedLineIdForTest));

                    // N2: Món tạm khóa không được thêm
                    int lockedIdx = orderForm.FindItemVisibleIndexForTest(fx.ProdLockedId);
                    int linesBefore = orderForm.CurrentBillForTest.Lines.Count;
                    orderForm.ItemGridForTest.TapItemByIndexForTest(lockedIdx);
                    Application.DoEvents();
                    Check("POS Cảm ứng §7 N2 Món tạm khóa không được thêm và báo đúng thông báo",
                        orderForm.CurrentBillForTest.Lines.Count == linesBefore
                        && orderForm.LastWarningForTest == ServiceOrderConstants.ProductTempLocked,
                        "warn=" + OneLine(orderForm.LastWarningForTest));

                    // N2: Món mở + món theo thời giá + cấu hình NhapSoLuongKhiChonMatHang, đúng thứ tự hỏi & hủy giữa chừng
                    int grp2Idx = orderForm.FindGroupIndexForTest(fx.Group2Id);
                    orderForm.GroupGridForTest.TapItemByIndexForTest(grp2Idx);
                    Application.DoEvents();

                    TouchOpenItemDialog.PromptOverrideForTest = item => new TouchOpenItemResult
                    {
                        ItemName = "Món mở đặc biệt",
                        UnitPrice = 45000m,
                        UnitId = fx.UnitId
                    };
                    orderForm.ItemGridForTest.TapItemByIndexForTest(orderForm.FindItemVisibleIndexForTest(fx.ProdOpenId));
                    Application.DoEvents();
                    bool openOk = orderForm.CurrentBillForTest.Lines.Exists(
                        l => l.ItemName == "Món mở đặc biệt" && l.UnitPrice == 45000m && l.Quantity == 1m);

                    TouchNumpadDialog.PromptOverrideForTest = req => 62000m;
                    orderForm.ItemGridForTest.TapItemByIndexForTest(orderForm.FindItemVisibleIndexForTest(fx.ProdTimePriceId));
                    Application.DoEvents();
                    bool timeOk = orderForm.CurrentBillForTest.Lines.Exists(
                        l => l.ProductId == fx.ProdTimePriceId && l.UnitPrice == 62000m && l.Quantity == 1m);

                    int writtenAskQty = configRepo.Save(new[]
                    {
                        new ConfigChange { Name = "NhapSoLuongKhiChonMatHang", DataType = 3, IntValue = 30 }
                    }, "selftest");
                    SystemConfig.Reload(db);

                    orderForm.GroupGridForTest.TapItemByIndexForTest(grp1Idx);
                    Application.DoEvents();
                    TouchNumpadDialog.PromptOverrideForTest = req => 3m;
                    orderForm.ItemGridForTest.TapItemByIndexForTest(orderForm.FindItemVisibleIndexForTest(fx.ProdNormalId));
                    Application.DoEvents();
                    ServiceOrderLine normLine = orderForm.CurrentBillForTest.Lines.Find(l => l.ProductId == fx.ProdNormalId);
                    bool askQtyOk = writtenAskQty > 0 && SystemConfig.NhapSoLuongKhiChonMatHang
                        && normLine != null && normLine.Quantity == 5m;

                    Check("POS Cảm ứng §7 N2 Món mở, món theo thời giá và khóa NhapSoLuongKhiChonMatHang hoạt động đúng",
                        openOk && timeOk && askQtyOk,
                        "open=" + openOk + ", time=" + timeOk + ", askQty=" + askQtyOk + ", cfg=" + writtenAskQty);

                    // Kiểm thứ tự hỏi khi bật NhapSoLuongKhiChonMatHang: (a) món mở -> (b) số lượng; (b) số lượng -> (c) thời giá
                    orderForm.GroupGridForTest.TapItemByIndexForTest(grp2Idx);
                    Application.DoEvents();
                    var openSteps = new List<string>();
                    TouchOpenItemDialog.PromptOverrideForTest = item =>
                    {
                        openSteps.Add("open");
                        return new TouchOpenItemResult { ItemName = "Món mở thứ tự", UnitPrice = 20000m, UnitId = fx.UnitId };
                    };
                    TouchNumpadDialog.PromptOverrideForTest = req => { openSteps.Add(req.Title); return 2m; };
                    orderForm.ItemGridForTest.TapItemByIndexForTest(orderForm.FindItemVisibleIndexForTest(fx.ProdOpenId));
                    Application.DoEvents();
                    bool openOrderOk = openSteps.Count == 2 && openSteps[0] == "open" && openSteps[1] == "NHẬP SỐ LƯỢNG"
                        && orderForm.CurrentBillForTest.Lines.Exists(l => l.ItemName == "Món mở thứ tự" && l.Quantity == 2m && l.Amount == 40000m);

                    var timeSteps = new List<string>();
                    TouchNumpadDialog.PromptOverrideForTest = req =>
                    {
                        timeSteps.Add(req.Title);
                        return req.Title == "NHẬP SỐ LƯỢNG" ? 2m : 70000m;
                    };
                    orderForm.ItemGridForTest.TapItemByIndexForTest(orderForm.FindItemVisibleIndexForTest(fx.ProdTimePriceId));
                    Application.DoEvents();
                    bool timeOrderOk = timeSteps.Count == 2 && timeSteps[0] == "NHẬP SỐ LƯỢNG" && timeSteps[1] == "NHẬP ĐƠN GIÁ";

                    // Hủy giữa chừng ở bước 2 không thêm món vào hóa đơn
                    int linesBeforeCancel = orderForm.CurrentBillForTest.Lines.Count;
                    decimal totalBeforeCancel = orderForm.CurrentBillForTest.TongCong;
                    TouchOpenItemDialog.PromptOverrideForTest = item => new TouchOpenItemResult { ItemName = "Bị hủy SL", UnitPrice = 99000m, UnitId = fx.UnitId };
                    TouchNumpadDialog.PromptOverrideForTest = req => null;
                    orderForm.ItemGridForTest.TapItemByIndexForTest(orderForm.FindItemVisibleIndexForTest(fx.ProdOpenId));
                    TouchNumpadDialog.PromptOverrideForTest = req => req.Title == "NHẬP SỐ LƯỢNG" ? (decimal?)3m : null;
                    orderForm.ItemGridForTest.TapItemByIndexForTest(orderForm.FindItemVisibleIndexForTest(fx.ProdTimePriceId));
                    Application.DoEvents();
                    bool cancelMidFlowOk = orderForm.CurrentBillForTest.Lines.Count == linesBeforeCancel
                        && orderForm.CurrentBillForTest.TongCong == totalBeforeCancel;

                    Check("POS Cảm ứng §7 N2 Thứ tự hỏi (món mở->SL, SL->thời giá) đúng và hủy giữa chừng không thêm món",
                        openOrderOk && timeOrderOk && cancelMidFlowOk,
                        "openOrd=" + openOrderOk + ", timeOrd=" + timeOrderOk + ", cancel=" + cancelMidFlowOk);

                    bool wiredOk = true;
                    foreach (TouchButton b in new[]
                    {
                        orderForm.MoveTableButtonForTest, orderForm.MergeTableButtonForTest,
                        orderForm.PayButtonForTest
                    })
                    {
                        b.PerformClick();
                        if (orderForm.LastMessageForTest == TouchModeRunner.FeatureInProgressMessage)
                            wiredOk = false;
                    }
                    Check("POS Cảm ứng §7 G3 Các nút cột trái và Tìm kiếm báo Chức năng đang làm", wiredOk);
                }
                finally
                {
                    TouchNumpadDialog.PromptOverrideForTest = null;
                    TouchOpenItemDialog.PromptOverrideForTest = null;
                    orderForm.Close();
                }
            }

            // Đóng màn G3 phải nhả khóa bàn để tài khoản khác mở được
            var otherSession = new UserSession
            {
                UserId = "selftest-touch-other",
                UserName = "touch_other",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            var otherSvc = new TableService(otherSession);
            ServiceOpResult otherSelect = otherSvc.SelectTable(fx.TableTouchId);
            Check("POS Cảm ứng §7 G3 Đóng màn gọi món nhả khóa bàn để máy khác mở được", otherSelect.Ok);
            otherSvc.UnlockTable(fx.TableTouchId);
        }

        private static void CleanupTouchPosFixture(string db, TouchPosFixture fx)
        {
            if (fx == null)
                return;
            try
            {
                foreach (string bid in fx.CreatedBillIds)
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TINCHEBIEN WHERE TDONHANGID = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", bid);
                }
                if (fx.StockOrderId != null)
                {
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", fx.StockOrderId);
                    BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", fx.StockOrderId);
                }
                foreach (string pid in new[] { fx.ProdNormalId, fx.ProdLockedId, fx.ProdOpenId, fx.ProdTimePriceId })
                    if (pid != null) BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", pid);
                foreach (string gid in new[] { fx.Group1Id, fx.Group2Id })
                    if (gid != null) BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", gid);
                if (fx.RepairNoticeId != null)
                    BookingExec(db, "DELETE FROM TSUACHUA WHERE ID = @I", "@I", fx.RepairNoticeId);
                foreach (string tid in new[] { fx.TableEmptyId, fx.TableInUseId, fx.TableTempId, fx.TableLockedId, fx.TableRepairId, fx.TableDesktopId, fx.TableTouchId, fx.TableArea2Id })
                    if (tid != null) BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", tid);
                foreach (string aid in new[] { fx.Area1Id, fx.Area2Id })
                    if (aid != null) BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", aid);
                if (fx.WarehouseId != null)
                    BookingExec(db, "DELETE FROM DKHOHANG WHERE ID = @I", "@I", fx.WarehouseId);
            }
            catch
            {
            }
        }
    }
}
