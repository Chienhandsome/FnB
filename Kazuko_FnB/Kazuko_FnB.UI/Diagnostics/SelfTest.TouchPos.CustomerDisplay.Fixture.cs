using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.UI.CustomerDisplay;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Lớp giả cây hiển thị giá (IPoleDisplayWriter), nguồn trạng thái thanh toán giả,
    /// dữ liệu mẫu DB và các ca kiểm vòng đời/an toàn lỗi cho Màn hình phụ trên POS cảm ứng.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class FakePoleDisplayWriter : IPoleDisplayWriter
        {
            public readonly List<string> Events = new List<string>();
            public int StopCount;
            public bool ThrowOnWrite;

            public void NotifyItemAdded(string itemName, decimal quantity, decimal unitPrice, decimal amount, decimal billTotal)
            {
                if (ThrowOnWrite)
                    throw new InvalidOperationException("Simulated COM write failure");
                Events.Add(string.Format(
                    "ADD|{0}|{1:0.##}|{2:0.##}|{3:0.##}|{4:0.##}",
                    itemName ?? "", quantity, unitPrice, amount, billTotal));
            }

            public void NotifyBillTotalChanged(decimal billTotal)
            {
                if (ThrowOnWrite)
                    throw new InvalidOperationException("Simulated COM write failure");
                Events.Add(string.Format("TOTAL|{0:0.##}", billTotal));
            }

            public void NotifyPaymentTotal(decimal totalAmount)
            {
                if (ThrowOnWrite)
                    throw new InvalidOperationException("Simulated COM write failure");
                Events.Add(string.Format("PAY|{0:0.##}", totalAmount));
            }

            public void Stop()
            {
                StopCount++;
            }
        }

        private sealed class FakePaymentDisplaySource : ICustomerDisplayPaymentSource
        {
            private PaymentDisplayState _state;

            public FakePaymentDisplaySource(PaymentDisplayState initial)
            {
                _state = initial ?? new PaymentDisplayState();
            }

            public event EventHandler<PaymentDisplayState> DisplayStateChanged;

            public PaymentDisplayState GetCurrentDisplayState()
            {
                return new PaymentDisplayState
                {
                    NetDue = _state.NetDue,
                    OldDebt = _state.OldDebt,
                    TransferAmount = _state.TransferAmount,
                    BankAccountId = _state.BankAccountId
                };
            }

            public void PushState(decimal netDue, decimal oldDebt, decimal transferAmount, string bankAccountId)
            {
                _state = new PaymentDisplayState
                {
                    NetDue = netDue,
                    OldDebt = oldDebt,
                    TransferAmount = transferAmount,
                    BankAccountId = bankAccountId ?? ""
                };
                EventHandler<PaymentDisplayState> h = DisplayStateChanged;
                if (h != null)
                    h(this, GetCurrentDisplayState());
            }
        }

        private sealed class TouchCdFixture
        {
            public string Tag;
            public string StoreId;
            public string UnitId;
            public string WarehouseId;
            public string AreaId;
            public string GroupId;
            public string ProdAId;
            public string ProdBId;
            public string TableTouchPayId;
            public string TableDesktopPoleId;
            public string TableTouchPoleId;
            public string TableDesktopPayId;
            public string TableFaultId;
            public string BankId;
            public string CreatedBankId;
            public string StockOrderId;
            public readonly List<string> CreatedBillIds = new List<string>();
        }

        private static void RunTouchCdLifecycleAndNoWindowTests(
            string db, ConfigRepository cfgRepo, UserSession admin, FakePoleDisplayWriter fakePole)
        {
            // Tiêu chí 4: Tắt CoManHinhPhu hoặc chỉ 1 màn hình -> không mở cửa sổ màn 2;
            // control ẩn trong TouchModeRunner có sẵn handle, Stop() về Chờ và dừng luồng cây giá.
            bool hostOk = false;
            bool noWinWhenOff = false;
            bool noWinWhenOneScreen = false;
            bool stopCleanOk = false;

            using (Control uiHost = TouchModeRunner.CreateCustomerDisplayUiHost())
            {
                hostOk = uiHost != null && !uiHost.Visible && uiHost.IsHandleCreated;

                // 4a. Tắt CoManHinhPhu
                long ver0 = CustomerDisplayHub.Instance.Version;
                TouchModeRunner.StartCustomerDisplaySafe(admin, uiHost);
                WaitForHubState(s => s.Version > ver0, 2000);
                Thread.Sleep(30);
                Application.DoEvents();
                noWinWhenOff = CustomerDisplayScreenManager.Instance.IsStartedForTest
                    && !CustomerDisplayScreenManager.Instance.IsWindowOpenForTest;

                // 4b. Bật CoManHinhPhu nhưng chỉ có 1 màn hình (ScreensProviderForTest)
                cfgRepo.Save(new[] { new ConfigChange { Name = "CoManHinhPhu", DataType = 3, IntValue = 30 } }, "selftest");
                SystemConfig.Reload(db);
                long verBefore = CustomerDisplayHub.Instance.Version;
                CustomerDisplayScreenManager.Instance.RefreshFromConfig(admin);
                WaitForHubState(s => s.Version > verBefore, 2000);
                Thread.Sleep(30);
                Application.DoEvents();
                noWinWhenOneScreen = !CustomerDisplayScreenManager.Instance.IsWindowOpenForTest
                    && CustomerDisplayScreenManager.ResolveTargetScreen(new[] { Screen.PrimaryScreen }, "") == null;

                // 4c. Đăng xuất/thoát -> Stop() đưa hub về Chờ và dừng luồng cây giá
                int stopBefore = fakePole.StopCount;
                TouchModeRunner.StopCustomerDisplaySafe();
                stopCleanOk = !CustomerDisplayScreenManager.Instance.IsStartedForTest
                    && !CustomerDisplayScreenManager.Instance.IsWindowOpenForTest
                    && CustomerDisplayHub.Instance.GetState().Mode == CustomerDisplayMode.Idle
                    && fakePole.StopCount == stopBefore + 1;
            }

            cfgRepo.Save(new[] { new ConfigChange { Name = "CoManHinhPhu", DataType = 3, IntValue = 0 } }, "selftest");
            SystemConfig.Reload(db);

            Check("MHP Cảm ứng (Tiêu chí 4): Tắt CoManHinhPhu hoặc chỉ 1 màn hình không mở cửa sổ màn 2; control ẩn có handle và Stop dừng cây giá",
                hostOk && noWinWhenOff && noWinWhenOneScreen && stopCleanOk,
                "host=" + hostOk + ", off=" + noWinWhenOff + ", 1scr=" + noWinWhenOneScreen + ", stop=" + stopCleanOk);
        }

        private static void RunTouchCdFaultToleranceTests(
            UserSession admin, TouchCdFixture fx, FakePoleDisplayWriter fakePole)
        {
            // Quy tắc §4: Lỗi cây giá không được chặn gọi món hay thanh toán cảm ứng
            var svc = new TableService(admin);
            ServiceOpResult openF = svc.OpenTable(fx.TableFaultId, true);
            if (openF.Ok && openF.Bill != null) fx.CreatedBillIds.Add(openF.Bill.Id);

            bool sellAndPayOk = false;
            fakePole.ThrowOnWrite = true;
            try
            {
                ServiceTableInfo tbl = svc.LoadTables().Find(t => t.Id == fx.TableFaultId);
                using (var form = new TouchOrderForm(admin, svc, tbl, openF.Bill))
                {
                    form.SuppressPopup = true;
                    ShowFormOffscreen(form, new Size(1366, 768));
                    try
                    {
                        form.GroupGridForTest.TapItemByIndexForTest(form.FindGroupIndexForTest(fx.GroupId));
                        Application.DoEvents();
                        form.ItemGridForTest.TapItemByIndexForTest(form.FindItemVisibleIndexForTest(fx.ProdAId));
                        Application.DoEvents();
                        bool addedOk = form.CurrentBillForTest != null && form.CurrentBillForTest.TongCong == 50000m;

                        form.RunPaymentDialogForTest = delegate (TouchPaymentDialog dlg)
                        {
                            ShowFormOffscreen(dlg, new Size(1366, 768));
                            try { dlg.CloseNoPrintButtonForTest.PerformClick(); Application.DoEvents(); }
                            finally { if (!dlg.IsDisposed) dlg.Close(); }
                        };
                        form.PayButtonForTest.PerformClick();
                        Application.DoEvents();
                        sellAndPayOk = addedOk && form.BillPaid;
                    }
                    finally
                    {
                        form.RunPaymentDialogForTest = null;
                        if (!form.IsDisposed) form.Close();
                    }
                }
            }
            finally
            {
                fakePole.ThrowOnWrite = false;
            }

            Check("MHP Cảm ứng (Tiêu chí 4 & an toàn lỗi): Lỗi cây giá không chặn thêm món và thanh toán ở POS cảm ứng",
                sellAndPayOk);
        }

        private static CustomerDisplayState WaitForHubState(Func<CustomerDisplayState, bool> predicate, int timeoutMs)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(Math.Max(100, timeoutMs));
            CustomerDisplayState last = CustomerDisplayHub.Instance.GetState();
            while (DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                last = CustomerDisplayHub.Instance.GetState();
                if (predicate(last))
                    return last;
                Thread.Sleep(15);
            }
            Application.DoEvents();
            return CustomerDisplayHub.Instance.GetState();
        }

        private static TouchCdFixture SeedTouchCdFixture(string db)
        {
            var fx = new TouchCdFixture { Tag = DbHelper.NewId().Substring(0, 6) };
            DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();
            DbHelper.InTransaction(db, (conn, tx) =>
            {
                fx.StoreId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME"));
                fx.UnitId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME"));
                fx.BankId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DTAIKHOANNGANHANG WHERE STATUS = 30 ORDER BY NAME"));
                if (string.IsNullOrEmpty(fx.BankId))
                {
                    fx.BankId = DbHelper.NewId();
                    fx.CreatedBankId = fx.BankId;
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DTAIKHOANNGANHANG (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest', @T)",
                        "@I", fx.BankId, "@N", "TK MHP " + fx.Tag, "@T", now);
                }

                fx.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 'selftest', @T)",
                    "@I", fx.WarehouseId, "@N", "KHO MHP " + fx.Tag, "@S", fx.StoreId, "@T", now);

                fx.AreaId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZCD1', 'selftest', @T)",
                    "@I", fx.AreaId, "@N", "KV MHP " + fx.Tag, "@W", fx.WarehouseId, "@T", now);

                fx.TableTouchPayId = InsertTestTable(conn, tx, "TCD-PAY-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableDesktopPoleId = InsertTestTable(conn, tx, "TCD-DTPOLE-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableTouchPoleId = InsertTestTable(conn, tx, "TCD-TCPOLE-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableDesktopPayId = InsertTestTable(conn, tx, "TCD-DTPAY-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableFaultId = InsertTestTable(conn, tx, "TCD-FAULT-" + fx.Tag, fx.AreaId, 0, now);

                fx.GroupId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '1', '', '', 'ZZCD1', 30, 'selftest', @T)",
                    "@I", fx.GroupId, "@N", "Nhom MHP " + fx.Tag, "@T", now);

                fx.ProdAId = InsertTouchProduct(conn, tx, "MHP Tra Sen " + fx.Tag, fx.GroupId, fx.UnitId, "0", 50000m, 50000m, 0, 0, null, now);
                fx.ProdBId = InsertTouchProduct(conn, tx, "MHP Ca Phe " + fx.Tag, fx.GroupId, fx.UnitId, "0", 30000m, 30000m, 0, 0, null, now);

                fx.StockOrderId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, 'selftest', @T)",
                    "@I", fx.StockOrderId, "@N", "TONDAU-MHP-" + fx.Tag, "@D", now.Date, "@W", fx.WarehouseId, "@S", fx.StoreId, "@T", now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdAId, fx.UnitId, fx.WarehouseId, 100m, now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdBId, fx.UnitId, fx.WarehouseId, 100m, now);
            });
            return fx;
        }

        private static void CleanupTouchCdFixture(string db, TouchCdFixture fx)
        {
            if (fx == null) return;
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
                foreach (string pid in new[] { fx.ProdAId, fx.ProdBId })
                    if (pid != null) BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", pid);
                if (fx.GroupId != null) BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", fx.GroupId);
                foreach (string tid in new[] { fx.TableTouchPayId, fx.TableDesktopPoleId, fx.TableTouchPoleId, fx.TableDesktopPayId, fx.TableFaultId })
                    if (tid != null) BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", tid);
                if (fx.AreaId != null) BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", fx.AreaId);
                if (fx.WarehouseId != null) BookingExec(db, "DELETE FROM DKHOHANG WHERE ID = @I", "@I", fx.WarehouseId);
                if (fx.CreatedBankId != null) BookingExec(db, "DELETE FROM DTAIKHOANNGANHANG WHERE ID = @I", "@I", fx.CreatedBankId);
            }
            catch { }
        }
    }
}
