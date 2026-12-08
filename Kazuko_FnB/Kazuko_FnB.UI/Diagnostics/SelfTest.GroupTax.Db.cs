using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Ca kiểm thử có DB cho đợt 2 Trạm chế biến (vòng 2 — Chiến chốt 08/12):
    /// sửa thuế suất nhóm khi đang có bàn mở → PreparePayment, PrepareAndRecordTempPrint, PrepareInvoicePreviewOnly,
    /// ExecutePayment tự tính lại thuế theo thuế suất hiện tại trước khi ValidateInvoice;
    /// bill đã thanh toán không bị đổi; lệch tiền hàng (không phải lệch thuế) vẫn bị ValidateInvoice chặn.
    /// </summary>
    public static partial class SelfTest
    {
        private static void GroupTaxDbTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            int oldRound = SystemConfig.LamTronTien;
            bool oldTax = SystemConfig.CoThueSuat;
            bool oldFee = SystemConfig.CoPhiDichVu;
            bool oldDefaults = SystemConfig.SuDungMatHangMacDinh;
            bool oldNeedEmp = SystemConfig.BatBuocNhapNhanVienBanHang;
            bool oldOrderCtrl = SystemConfig.BatChucNangKiemSoatOrder;
            bool oldMulti = SystemConfig.HeThongChayNhieuMayTram;
            int oldMaxTemp = SystemConfig.SoLanInTamTinhToiDa;

            var createdConfigIds = new List<string>();
            var createdBillIds = new List<string>();
            string tag = DbHelper.NewId().Substring(0, 6);
            DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();

            string storeId = null;
            string unitId = null;
            string warehouseId = DbHelper.NewId();
            string areaId = DbHelper.NewId();
            string tableOpenId = null;
            string tablePaidId = null;
            string groupId = DbHelper.NewId();
            string prodId = null;
            string stockOrderId = DbHelper.NewId();

            var admin = new UserSession
            {
                UserId = "selftest-gtx-1",
                UserName = "gtx_admin",
                DisplayName = "Thu Ngan GTX",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            var svc = new TableService(admin);
            var stationSvc = new KitchenStationService(db);

            try
            {
                SetGroupTaxConfigInt(db, cfgRepo, createdConfigIds, "LamTronTien", 1000);
                SetGroupTaxConfigInt(db, cfgRepo, createdConfigIds, "CoThueSuat", 0);
                SetGroupTaxConfigInt(db, cfgRepo, createdConfigIds, "CoPhiDichVu", 0);
                SetGroupTaxConfigInt(db, cfgRepo, createdConfigIds, "SuDungMatHangMacDinh", 0);
                SetGroupTaxConfigInt(db, cfgRepo, createdConfigIds, "BatBuocNhapNhanVienBanHang", 0);
                SetGroupTaxConfigInt(db, cfgRepo, createdConfigIds, "BatChucNangKiemSoatOrder", 0);
                SetGroupTaxConfigInt(db, cfgRepo, createdConfigIds, "HeThongChayNhieuMayTram", 0);
                SetGroupTaxConfigInt(db, cfgRepo, createdConfigIds, "SoLanInTamTinhToiDa", 0);

                DbHelper.InTransaction(db, (conn, tx) =>
                {
                    storeId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME"));
                    unitId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME"));

                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 'selftest', @T)",
                        "@I", warehouseId, "@N", "KHO GTX " + tag, "@S", storeId, "@T", now);

                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZZG', 'selftest', @T)",
                        "@I", areaId, "@N", "Khu GTX " + tag, "@W", warehouseId, "@T", now);

                    tableOpenId = InsertTestTable(conn, tx, "Ban GTX1 " + tag, areaId, 0, now);
                    tablePaidId = InsertTestTable(conn, tx, "Ban GTX2 " + tag, areaId, 0, now);

                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @N, '', '1', '', '', 'ZZZG', 30, 'selftest', @T)",
                        "@I", groupId, "@N", "Nhom GTX " + tag, "@T", now);

                    prodId = InsertTestProduct(conn, tx, "Tra Sua GTX " + tag, groupId, unitId, "0", 100000m, 100000m, 0, now);

                    DbHelper.Exec(conn, tx,
                        "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, 'selftest', @T)",
                        "@I", stockOrderId, "@N", "TONDAU-GTX-" + tag, "@D", now.Date, "@W", warehouseId, "@S", storeId, "@T", now);
                    InsertOpeningStockLine(conn, tx, stockOrderId, prodId, unitId, warehouseId, 100m, now);
                });

                // 1. Đặt thuế suất nhóm = 8% -> mở 2 bill (1 mở, 1 thanh toán ngay).
                string saveErr8 = stationSvc.SaveGroupSetting(groupId, null, 8m);
                KitchenStationCache.Invalidate();

                ServiceOpResult open1 = svc.OpenTable(tableOpenId, true, null);
                if (open1.Ok && open1.Bill != null)
                    createdBillIds.Add(open1.Bill.Id);
                ServiceOpResult add1 = open1.Ok ? svc.AddItem(open1.Bill.Id, tableOpenId, prodId, 1m, 100000m) : open1;
                ServiceOrderHeader openAt8 = open1.Ok ? svc.LoadBill(open1.Bill.Id) : null;

                ServiceOpResult open2 = svc.OpenTable(tablePaidId, true, null);
                if (open2.Ok && open2.Bill != null)
                    createdBillIds.Add(open2.Bill.Id);
                ServiceOpResult add2 = open2.Ok ? svc.AddItem(open2.Bill.Id, tablePaidId, prodId, 1m, 100000m) : open2;
                PaymentExecutionResult pay2 = open2.Ok && add2.Ok
                    ? svc.ExecutePayment(new PaymentRequest
                    {
                        PrimaryBillId = open2.Bill.Id,
                        PrimaryTableId = tablePaidId,
                        CashTendered = 108000m,
                        PrintAfterClose = false
                    })
                    : PaymentExecutionResult.Fail("open2/add2 fail");

                // 2. Đổi thuế suất nhóm 8% -> 10%, làm mới cache -> PreparePayment bill mở tự cập nhật TIENTHUE = 10.000, không báo lỗi.
                string saveErr10 = stationSvc.SaveGroupSetting(groupId, null, 10m);
                KitchenStationCache.Invalidate();

                PaymentDialogContext prepOpen = open1.Ok ? svc.PreparePayment(open1.Bill.Id, tableOpenId) : new PaymentDialogContext { ErrorMessage = "open1 fail" };
                ServiceOrderHeader openAt10 = open1.Ok ? svc.LoadBill(open1.Bill.Id) : null;

                // 3. Đổi tiếp 10% -> 5%, kiểm PrepareAndRecordTempPrint tự cập nhật về 5.000; đổi lại 10% rồi ExecutePayment thành công.
                stationSvc.SaveGroupSetting(groupId, null, 5m);
                KitchenStationCache.Invalidate();
                TempPrintPrepareResult tempRes = open1.Ok ? svc.PrepareAndRecordTempPrint(open1.Bill.Id, tableOpenId, admin) : TempPrintPrepareResult.Fail("open1 fail");
                ServiceOrderHeader openAt5 = open1.Ok ? svc.LoadBill(open1.Bill.Id) : null;

                stationSvc.SaveGroupSetting(groupId, null, 10m);
                KitchenStationCache.Invalidate();
                PaymentExecutionResult payOpen = open1.Ok
                    ? svc.ExecutePayment(new PaymentRequest
                    {
                        PrimaryBillId = open1.Bill.Id,
                        PrimaryTableId = tableOpenId,
                        CashTendered = 110000m,
                        PrintAfterClose = false
                    })
                    : PaymentExecutionResult.Fail("open1 fail");
                ServiceOrderHeader openAfterPay = open1.Ok ? svc.LoadBill(open1.Bill.Id) : null;

                // 4. Bill đã thanh toán (open2, ở mức 8%) không bị đổi dù gọi PreparePayment / PrepareInvoicePreviewOnly sau khi đổi thuế sang 10%.
                if (open2.Ok)
                {
                    svc.PreparePayment(open2.Bill.Id, tablePaidId);
                    svc.PrepareInvoicePreviewOnly(open2.Bill.Id, admin);
                }
                ServiceOrderHeader paidAfterChange = open2.Ok ? svc.LoadBill(open2.Bill.Id) : null;

                bool okRefresh = saveErr8 == null && saveErr10 == null
                    && open1.Ok && add1.Ok && openAt8 != null && openAt8.TienThue == 8000m && openAt8.TongCong == 108000m
                    && open2.Ok && add2.Ok && pay2.Ok
                    && prepOpen.Ok && prepOpen.TotalBills == 110000m
                    && openAt10 != null && openAt10.TienThue == 10000m && openAt10.TongCong == 110000m
                    && tempRes.Ok && openAt5 != null && openAt5.TienThue == 5000m && openAt5.TongCong == 105000m
                    && payOpen.Ok && openAfterPay != null && openAfterPay.PaidFlag == 30 && openAfterPay.TienThue == 10000m && openAfterPay.TongCong == 110000m
                    && paidAfterChange != null && paidAfterChange.PaidFlag == 30 && paidAfterChange.TienThue == 8000m && paidAfterChange.TongCong == 108000m;

                Check("TCB §7 [DB] Đổi thuế suất nhóm 8%->10%->5%->10%: bill mở tự tính lại khi PreparePayment/In tạm/ExecutePayment; bill đã thanh toán giữ nguyên 8%",
                    okRefresh,
                    "prepOk=" + prepOpen.Ok + ", thue10=" + (openAt10 != null ? openAt10.TienThue : -1m)
                    + ", thue5=" + (openAt5 != null ? openAt5.TienThue : -1m)
                    + ", paidThue=" + (paidAfterChange != null ? paidAfterChange.TienThue : -1m)
                    + ", err=" + SingleLineDetail(prepOpen.ErrorMessage ?? payOpen.ErrorMessage));

                // 5. Lệch tiền hàng (không phải lệch thuế): RefreshOpenBillTaxIn KHÔNG sửa đè, ValidateInvoice vẫn báo lỗi.
                ServiceOpResult open3 = svc.OpenTable(tableOpenId, true, null);
                if (open3.Ok && open3.Bill != null)
                    createdBillIds.Add(open3.Bill.Id);
                ServiceOpResult add3 = open3.Ok ? svc.AddItem(open3.Bill.Id, tableOpenId, prodId, 1m, 100000m) : open3;
                PaymentDialogContext corruptPrep = new PaymentDialogContext { ErrorMessage = "open3 fail" };
                ServiceOrderHeader corruptAfter = null;
                if (open3.Ok && add3.Ok)
                {
                    BookingExec(db, "UPDATE TDONHANG SET TIENHANG = 95000 WHERE ID = @I", "@I", open3.Bill.Id);
                    stationSvc.SaveGroupSetting(groupId, null, 8m);
                    KitchenStationCache.Invalidate();
                    corruptPrep = svc.PreparePayment(open3.Bill.Id, tableOpenId);
                    corruptAfter = svc.LoadBill(open3.Bill.Id);
                }

                bool okCorrupt = open3.Ok && add3.Ok
                    && !corruptPrep.Ok
                    && corruptPrep.ErrorMessage == ServiceOrderConstants.InvoiceDataErrorComponent
                    && corruptAfter != null && corruptAfter.TienHang == 95000m;

                Check("TCB §7 [DB] Bill mở bị lệch TIENHANG (ngoài thuế): RefreshOpenBillTaxIn không tự sửa đè, ValidateInvoice vẫn báo lỗi",
                    okCorrupt,
                    "ok=" + corruptPrep.Ok + ", th=" + (corruptAfter != null ? corruptAfter.TienHang : -1m)
                    + ", err=" + SingleLineDetail(corruptPrep.ErrorMessage));
            }
            finally
            {
                try { stationSvc.SaveGroupSetting(groupId, null, null); } catch { }
                KitchenStationCache.Invalidate();

                for (int i = 0; i < createdBillIds.Count; i++)
                {
                    string id = createdBillIds[i];
                    try { BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", id); } catch { }
                    try { BookingExec(db, "DELETE FROM TINCHEBIEN WHERE TDONHANGID = @I", "@I", id); } catch { }
                    try { BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", id); } catch { }
                    try { BookingExec(db, "DELETE FROM TTHUCHI WHERE TDONHANGID = @I", "@I", id); } catch { }
                    try { BookingExec(db, "UPDATE DBAN SET TDONHANGID = NULL, USEREDITID = NULL WHERE TDONHANGID = @I", "@I", id); } catch { }
                    try { BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", id); } catch { }
                }
                for (int i = 0; i < createdConfigIds.Count; i++)
                {
                    try { BookingExec(db, "DELETE FROM SCONFIG WHERE ID = @I", "@I", createdConfigIds[i]); } catch { }
                }
                try { BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", stockOrderId); } catch { }
                try { BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", stockOrderId); } catch { }
                if (!string.IsNullOrEmpty(tableOpenId) && !string.IsNullOrEmpty(tablePaidId))
                    try { BookingExec(db, "DELETE FROM DBAN WHERE ID IN (@A, @B)", "@A", tableOpenId, "@B", tablePaidId); } catch { }
                try { BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", areaId); } catch { }
                try { BookingExec(db, "DELETE FROM DKHOHANG WHERE ID = @I", "@I", warehouseId); } catch { }
                if (!string.IsNullOrEmpty(prodId))
                    try { BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", prodId); } catch { }
                try { BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", groupId); } catch { }

                try
                {
                    cfgRepo.Save(new[]
                    {
                        new ConfigChange { Name = "LamTronTien", DataType = 3, IntValue = oldRound },
                        new ConfigChange { Name = "CoThueSuat", DataType = 3, IntValue = oldTax ? 30 : 0 },
                        new ConfigChange { Name = "CoPhiDichVu", DataType = 3, IntValue = oldFee ? 30 : 0 },
                        new ConfigChange { Name = "SuDungMatHangMacDinh", DataType = 3, IntValue = oldDefaults ? 30 : 0 },
                        new ConfigChange { Name = "BatBuocNhapNhanVienBanHang", DataType = 3, IntValue = oldNeedEmp ? 30 : 0 },
                        new ConfigChange { Name = "BatChucNangKiemSoatOrder", DataType = 3, IntValue = oldOrderCtrl ? 30 : 0 },
                        new ConfigChange { Name = "HeThongChayNhieuMayTram", DataType = 3, IntValue = oldMulti ? 30 : 0 },
                        new ConfigChange { Name = "SoLanInTamTinhToiDa", DataType = 3, IntValue = oldMaxTemp }
                    }, "selftest");
                }
                catch { }
                SystemConfig.Reload(db);
            }
        }

        private static void SetGroupTaxConfigInt(string db, ConfigRepository cfgRepo, List<string> createdConfigIds, string key, int intValue)
        {
            int updated = cfgRepo.Save(new[] { new ConfigChange { Name = key, DataType = 3, IntValue = intValue } }, "selftest");
            if (updated == 0)
            {
                string id = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO SCONFIG (ID, NAME, DATATYPE, INTVALUE, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 3, @V, 30, 'selftest', @T)",
                    "@I", id, "@N", key, "@V", intValue, "@T", DbHelper.Now());
                createdConfigIds.Add(id);
            }
            SystemConfig.Reload(db);
        }
    }
}
