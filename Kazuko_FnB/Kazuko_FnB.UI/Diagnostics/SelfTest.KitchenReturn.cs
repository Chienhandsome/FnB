using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void KitchenReturnTests(string db)
        {
            KitchenReturnPureRuleTests();

            var cfgRepo = new ConfigRepository(db);
            bool oldUseKitchen = SystemConfig.SuDungChucNangInXuongBep;
            bool oldAutoPrint = SystemConfig.TuDongInPhaCheSauKhiGoiMon;
            int oldAutoDelay = SystemConfig.ThoiGianTuDongIn;
            bool oldCheckItems = SystemConfig.GetBool(SalesManageConstants.ConfigEnableCheckItems);
            bool oldLuuVet = SystemConfig.KichHoatLuuVetHoatDong;
            bool oldMultiLine = SystemConfig.NhapMotMatHangNhieuLanTrongPhieu;
            bool oldReducePwd = SystemConfig.NhapMatKhauGiamDo;
            bool oldBlockReduce = SystemConfig.KhongDuocGiamDoSauKhiInPhaChe;
            bool oldAllowAfterTemp = SystemConfig.ChoPhepThayDoiHoaDonSauKhiInTamTinh;
            bool oldOneItem = SystemConfig.InMoiDoRa1To;
            bool oldExtraCounter = SystemConfig.InThem1LienTaiQuay;
            bool oldInPrice = SystemConfig.InDonGiaTrenMauInBep;
            bool oldDeleteReason = SystemConfig.NhapLyDoKhiXoaMon;
            bool oldCancelReason = SystemConfig.NhapLyDoKhiHuyHoaDon;
            bool oldMustPrint = SystemConfig.BatBuocInKhiThanhToan;
            bool oldEmpReq = SystemConfig.BatBuocNhapNhanVienBanHang;
            bool oldOrderCtrl = SystemConfig.BatChucNangKiemSoatOrder;
            int oldDateMode = SystemConfig.CachChonNgayGiaoDich;
            bool oldMultiClient = SystemConfig.HeThongChayNhieuMayTram;
            bool oldFee = SystemConfig.CoPhiDichVu;
            bool oldTax = SystemConfig.CoThueSuat;

            var admin = new UserSession
            {
                UserId = "selftest-kr-admin",
                UserName = "kr_admin",
                DisplayName = "Thu Ngan Tra Mon",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            var stationSvc = new KitchenStationService(db);
            ServicePrintFixture fx = SeedServicePrintFixture(db);
            string stPaper = null;
            string stScreen = null;
            string stBoth = null;

            try
            {
                SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 30);
                SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "ThoiGianTuDongIn", 0);
                SetPrintConfigInt(db, cfgRepo, fx, SalesManageConstants.ConfigEnableCheckItems, 30);
                SetPrintConfigInt(db, cfgRepo, fx, "KichHoatLuuVetHoatDong", 30);
                SetPrintConfigInt(db, cfgRepo, fx, "NhapMotMatHangNhieuLanTrongPhieu", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "NhapMatKhauGiamDo", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "KhongDuocGiamDoSauKhiInPhaChe", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "ChoPhepThayDoiHoaDonSauKhiInTamTinh", 30);
                SetPrintConfigInt(db, cfgRepo, fx, "InMoiDoRa1To", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "InThem1LienTaiQuay", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "InDonGiaTrenMauInBep", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "NhapLyDoKhiXoaMon", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "NhapLyDoKhiHuyHoaDon", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "BatBuocInKhiThanhToan", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "BatBuocNhapNhanVienBanHang", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "BatChucNangKiemSoatOrder", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "CachChonNgayGiaoDich", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "HeThongChayNhieuMayTram", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "CoPhiDichVu", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "CoThueSuat", 0);

                string err;
                stPaper = stationSvc.SaveStation(new KitchenStation { Name = "Giay KR " + fx.Tag, PrinterName = "FAKE-KR-PAPER", Copies = 1, Active = true, DisplayMode = KitchenDisplayMode.Paper }, out err);
                stScreen = stationSvc.SaveStation(new KitchenStation { Name = "Man KR " + fx.Tag, PrinterName = "", Copies = 1, Active = true, DisplayMode = KitchenDisplayMode.Screen }, out err);
                stBoth = stationSvc.SaveStation(new KitchenStation { Name = "CaHai KR " + fx.Tag, PrinterName = "FAKE-KR-BOTH", Copies = 1, Active = true, DisplayMode = KitchenDisplayMode.PaperAndScreen }, out err);
                stationSvc.SaveGroupSetting(fx.GroupFoodId, stBoth, null);
                stationSvc.SaveGroupSetting(fx.GroupDrinkId, stPaper, null);
                stationSvc.SaveGroupSetting(fx.GroupServiceId, stScreen, null);
                KitchenStationCache.Invalidate();

                KitchenReturn_TestN1AndN10(db, cfgRepo, admin, fx, stBoth, stPaper, stScreen);
                KitchenReturn_TestN2AndN3(db, cfgRepo, admin, fx, stBoth);
                KitchenReturn_TestN4AndN5(db, cfgRepo, admin, fx, stBoth);
                KitchenReturn_TestN6(db, cfgRepo, admin, fx);
                KitchenReturn_TestN8AndMultiNote(db, cfgRepo, admin, fx, stBoth);
                KitchenReturn_TestN11(db, cfgRepo, admin, fx, stScreen);
                KitchenReturn_TestCancelWholeBill(db, cfgRepo, admin, fx);
                KitchenReturnPayAndSpecialTests(db, cfgRepo, admin, fx, stBoth);
            }
            finally
            {
                LicenseGate.Configure(null, null);
                TouchReturnItemsDialog.PromptOverrideForTest = null;
                TouchConfirmDialog.ConfirmOverrideForTest = null;
                CleanupKitchenReturnKdsRows(db, fx.CreatedBillIds);
                for (int i = 0; i < fx.CreatedBillIds.Count; i++)
                {
                    try { BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", fx.CreatedBillIds[i]); } catch { }
                    try { BookingExec(db, "DELETE FROM TDONHANGHUYCHITIET WHERE TDONHANGHUYID IN (SELECT ID FROM TDONHANGHUY WHERE TDONHANGID = @I)", "@I", fx.CreatedBillIds[i]); } catch { }
                    try { BookingExec(db, "DELETE FROM TDONHANGHUY WHERE TDONHANGID = @I", "@I", fx.CreatedBillIds[i]); } catch { }
                }
                try { stationSvc.SaveGroupSetting(fx.GroupFoodId, null, null); } catch { }
                try { stationSvc.SaveGroupSetting(fx.GroupDrinkId, null, null); } catch { }
                try { stationSvc.SaveGroupSetting(fx.GroupServiceId, null, null); } catch { }
                if (!string.IsNullOrEmpty(stPaper)) try { stationSvc.DeleteStation(stPaper); } catch { }
                if (!string.IsNullOrEmpty(stScreen)) try { stationSvc.DeleteStation(stScreen); } catch { }
                if (!string.IsNullOrEmpty(stBoth)) try { stationSvc.DeleteStation(stBoth); } catch { }
                KitchenStationCache.Invalidate();

                CleanupServicePrintFixture(db, fx);
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "SuDungChucNangInXuongBep", DataType = 3, IntValue = oldUseKitchen ? 30 : 0 },
                    new ConfigChange { Name = "TuDongInPhaCheSauKhiGoiMon", DataType = 3, IntValue = oldAutoPrint ? 30 : 0 },
                    new ConfigChange { Name = "ThoiGianTuDongIn", DataType = 3, IntValue = oldAutoDelay },
                    new ConfigChange { Name = SalesManageConstants.ConfigEnableCheckItems, DataType = 3, IntValue = oldCheckItems ? 30 : 0 },
                    new ConfigChange { Name = "KichHoatLuuVetHoatDong", DataType = 3, IntValue = oldLuuVet ? 30 : 0 },
                    new ConfigChange { Name = "NhapMotMatHangNhieuLanTrongPhieu", DataType = 3, IntValue = oldMultiLine ? 30 : 0 },
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = oldReducePwd ? 30 : 0 },
                    new ConfigChange { Name = "KhongDuocGiamDoSauKhiInPhaChe", DataType = 3, IntValue = oldBlockReduce ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepThayDoiHoaDonSauKhiInTamTinh", DataType = 3, IntValue = oldAllowAfterTemp ? 30 : 0 },
                    new ConfigChange { Name = "InMoiDoRa1To", DataType = 3, IntValue = oldOneItem ? 30 : 0 },
                    new ConfigChange { Name = "InThem1LienTaiQuay", DataType = 3, IntValue = oldExtraCounter ? 30 : 0 },
                    new ConfigChange { Name = "InDonGiaTrenMauInBep", DataType = 3, IntValue = oldInPrice ? 30 : 0 },
                    new ConfigChange { Name = "NhapLyDoKhiXoaMon", DataType = 3, IntValue = oldDeleteReason ? 30 : 0 },
                    new ConfigChange { Name = "NhapLyDoKhiHuyHoaDon", DataType = 3, IntValue = oldCancelReason ? 30 : 0 },
                    new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = oldMustPrint ? 30 : 0 },
                    new ConfigChange { Name = "BatBuocNhapNhanVienBanHang", DataType = 3, IntValue = oldEmpReq ? 30 : 0 },
                    new ConfigChange { Name = "BatChucNangKiemSoatOrder", DataType = 3, IntValue = oldOrderCtrl ? 30 : 0 },
                    new ConfigChange { Name = "CachChonNgayGiaoDich", DataType = 3, IntValue = oldDateMode },
                    new ConfigChange { Name = "HeThongChayNhieuMayTram", DataType = 3, IntValue = oldMultiClient ? 30 : 0 },
                    new ConfigChange { Name = "CoPhiDichVu", DataType = 3, IntValue = oldFee ? 30 : 0 },
                    new ConfigChange { Name = "CoThueSuat", DataType = 3, IntValue = oldTax ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }

        private static void CleanupKitchenReturnKdsRows(string db, IList<string> billIds)
        {
            if (billIds == null || billIds.Count == 0 || !KitchenStationStore.Exists(db))
                return;
            string storePath = KitchenStationStore.PathFor(db);
            try
            {
                DbHelper.InTransaction(storePath, (conn, tx) =>
                {
                    for (int i = 0; i < billIds.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(billIds[i]))
                            DbHelper.Exec(conn, tx, "DELETE FROM TR_KDS_MON WHERE TDONHANGID = @I", "@I", billIds[i]);
                    }
                });
            }
            catch
            {
            }
        }

        private static List<KitchenRawLine> LoadTinCheBienForTest(string db, string billId)
        {
            return DbHelper.Read(db, conn => ServicePrintRepository.LoadKitchenPrintedLinesIn(conn, null, billId));
        }

        private static bool ExecuteTouchCheckReturn(
            TouchOrderForm form,
            string productId,
            decimal returnQty,
            string toppingSignature = null)
        {
            bool picked = false;
            TouchReturnItemsDialog.PromptOverrideForTest = (billName, groups) =>
            {
                ReturnableItemRow row = groups.Find(g =>
                    string.Equals(g.ProductId, productId, StringComparison.Ordinal)
                    && (toppingSignature == null || string.Equals(g.ToppingSignature ?? "", toppingSignature, StringComparison.Ordinal)));
                if (row == null)
                    return null;
                ReturnItemRules.ApplyReturnQty(row, returnQty);
                picked = true;
                return new List<ReturnableItemRow> { row };
            };
            try
            {
                form.CheckItemsButtonForTest.PerformClick();
                Application.DoEvents();
            }
            finally
            {
                TouchReturnItemsDialog.PromptOverrideForTest = null;
            }
            return picked;
        }

        // N1 (Ca A đủ 3 loại trạm: Paper, Screen, PaperAndScreen) + N10 (tiền, kho, lưu vết, Note "Trả đồ" trên bill)
        private static void KitchenReturn_TestN1AndN10(
            string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx,
            string stBoth, string stPaper, string stScreen)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
            var svc = new TableService(admin);
            var kdsRepo = new KdsRepository(db);
            var store = new MemoryKitchenPrinterStore("FAKE-KR-PAPER", "FAKE-KR-BOTH");
            var rec = new ServicePrintOutputRecorder();

            ServiceOpResult open = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(open.Bill.Id);
            svc.AddItem(open.Bill.Id, fx.Table1Id, fx.ProdFoodId, 2m, 100000m);    // PaperAndScreen
            svc.AddItem(open.Bill.Id, fx.Table1Id, fx.ProdDrinkId, 2m, 40000m);    // Paper
            svc.AddItem(open.Bill.Id, fx.Table1Id, fx.ProdServiceId, 2m, 10000m);  // Screen

            ServiceTableInfo tbl = svc.LoadTables().Find(t => t.Id == fx.Table1Id);
            bool sentBeforePay = false;
            int callsAfterReturn = 0;
            int callsAfterPay = 0;
            bool n10Ok = false;

            using (var form = new TouchOrderForm(admin, svc, tbl, svc.LoadBill(open.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = rec;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.KitchenButtonForTest.PerformClick();
                    Application.DoEvents();
                    int callsAfterInitialSend = rec.PrintCalls.Count; // 2 (Paper + PaperAndScreen)
                    rec.PrintCalls.Clear();

                    // Trả 1 từng món (đủ 3 loại trạm)
                    ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);
                    ExecuteTouchCheckReturn(form, fx.ProdDrinkId, 1m);
                    ExecuteTouchCheckReturn(form, fx.ProdServiceId, 1m);
                    callsAfterReturn = rec.PrintCalls.Count; // 2 phiếu hủy (Both + Paper); Screen không in giấy

                    // Kiểm phiếu hủy không có chữ "Trả đồ" và có "-1"
                    bool slipsValid = callsAfterReturn == 2
                        && rec.PrintCalls.Exists(c => c.PrinterName == "FAKE-KR-BOTH"
                            && PageTextsContain(c.PageTexts, "-1")
                            && !PageTextsContain(c.PageTexts, ReturnItemRules.ReturnNote))
                        && rec.PrintCalls.Exists(c => c.PrinterName == "FAKE-KR-PAPER"
                            && PageTextsContain(c.PageTexts, "-1")
                            && !PageTextsContain(c.PageTexts, ReturnItemRules.ReturnNote));

                    // Kiểm TR_KDS_MON còn đúng 1 cho cả trạm Both và trạm Screen
                    List<KdsItem> kdsItems = kdsRepo.LoadByOrder(open.Bill.Id, KdsSource.Table);
                    KdsItem kdsFood = kdsItems.Find(x => x.StationId == stBoth);
                    KdsItem kdsSvc = kdsItems.Find(x => x.StationId == stScreen);
                    bool kdsValid = kdsFood != null && kdsFood.Quantity == 1m
                        && kdsSvc != null && kdsSvc.Quantity == 1m;

                    // Kiểm TINCHEBIEN có đủ 3 dòng thô "Trả đồ" -1
                    List<KitchenRawLine> tcb = LoadTinCheBienForTest(db, open.Bill.Id);
                    int returnRowsInTcb = tcb.FindAll(r => r.Quantity == -1m && r.Note == ReturnItemRules.ReturnNote).Count;
                    bool noMorePending = svc.LoadKitchenPendingItems(open.Bill.Id).Count == 0
                        && !svc.HasKitchenCancelPending(open.Bill.Id);

                    // Kiểm N10 trước khi thanh toán: bill vẫn mang Note "Trả đồ", tiền/kho/GIOTRADO/TLUUVET đúng
                    ServiceOrderHeader billNow = svc.LoadBill(open.Bill.Id);
                    bool billHasReturnNote = billNow.Lines.Exists(l => l.ProductId == fx.ProdFoodId && l.Quantity == -1m && l.Note == ReturnItemRules.ReturnNote);
                    bool totalCorrect = billNow.TongCong == 150000m; // 100k + 40k + 10k
                    bool gioTraDo = DbHelper.Read(db, conn => DbHelper.Scalar(conn, null, "SELECT GIOTRADO FROM TDONHANG WHERE ID = @I", "@I", open.Bill.Id) != null);
                    decimal netFoodStockOut = DbHelper.Read(db, conn => DbHelper.Dec(DbHelper.Scalar(conn, null,
                        "SELECT COALESCE(SUM(SLXUAT), 0) FROM TDONHANGCHITIET WHERE TDONHANGID = @I AND DMATHANGID = @P",
                        "@I", open.Bill.Id, "@P", fx.ProdFoodId)));
                    int logTraDo = DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                        "SELECT COUNT(*) FROM TLUUVET WHERE SODONHANG = @I AND PHANLOAI = @K",
                        "@I", open.Bill.Id, "@K", (int)ActivityKind.TraDo)));
                    n10Ok = billHasReturnNote && totalCorrect && gioTraDo && netFoodStockOut == 1m && logTraDo == 3;

                    sentBeforePay = callsAfterInitialSend == 2 && slipsValid && kdsValid && returnRowsInTcb == 3 && noMorePending;

                    // Thanh toán -> không in lại phiếu hủy
                    form.PaymentDialogOverrideForTest = (ctx, dateOk) => svc.ExecutePayment(new PaymentRequest
                    {
                        PrimaryBillId = open.Bill.Id,
                        PrimaryTableId = fx.Table1Id,
                        CashTendered = ctx.TotalBills,
                        PrintAfterClose = false
                    });
                    form.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    callsAfterPay = rec.PrintCalls.Count;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }

            Check("Trả món báo bếp [N1/Ca A]: Tắt tự in, trả 1 ở đủ 3 loại trạm (Giấy/Màn hình/Cả hai) báo hủy ngay không mang chữ Trả đồ, TR_KDS_MON còn 1, TINCHEBIEN khớp, thanh toán không in lại",
                sentBeforePay && callsAfterPay == callsAfterReturn,
                SingleLine("beforePay=" + sentBeforePay + ", callsRet=" + callsAfterReturn + ", callsPay=" + callsAfterPay));
            Check("Trả món báo bếp [N10]: Hóa đơn giữ dòng âm mang Note Trả đồ, tiền, kho, GIOTRADO và lưu vết TraDo đúng",
                n10Ok,
                SingleLine("n10=" + n10Ok));
        }

        // N2 (Ca B, Ca C) + N3 (Ca D: bếp đã Chuẩn bị -> thẻ báo HỦY 1 chờ xác nhận)
        private static void KitchenReturn_TestN2AndN3(
            string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx, string stBoth)
        {
            var svc = new TableService(admin);
            var kdsSvc = new KdsService(db);
            var kdsRepo = new KdsRepository(db);
            var store = new MemoryKitchenPrinterStore("FAKE-KR-PAPER", "FAKE-KR-BOTH");

            // Ca B: tắt tự in -> gửi 2 -> Kiểm đồ trả 1 -> bấm Gửi bếp lại -> thanh toán: đúng 1 phiếu hủy, KDS còn 1
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
            ServiceOpResult openB = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openB.Bill.Id);
            svc.AddItem(openB.Bill.Id, fx.Table1Id, fx.ProdFoodId, 2m, 100000m);
            ServiceTableInfo tbl1 = svc.LoadTables().Find(t => t.Id == fx.Table1Id);
            var recB = new ServicePrintOutputRecorder();
            bool caBOk = false;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openB.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = recB;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.KitchenButtonForTest.PerformClick();
                    Application.DoEvents();
                    recB.PrintCalls.Clear();

                    ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);
                    int afterRet = recB.PrintCalls.Count;
                    // Bấm Gửi bếp lại -> không có gì để gửi thêm
                    form.KitchenButtonForTest.PerformClick();
                    Application.DoEvents();
                    int afterResend = recB.PrintCalls.Count;
                    List<KdsItem> kdsB = kdsRepo.LoadByOrder(openB.Bill.Id, KdsSource.Table);
                    caBOk = afterRet == 1 && afterResend == 1 && kdsB.Count == 1 && kdsB[0].Quantity == 1m;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }
            svc.ExecutePayment(new PaymentRequest { PrimaryBillId = openB.Bill.Id, PrimaryTableId = fx.Table1Id, CashTendered = 100000m });

            // Ca C: bật tự in -> gửi 2 -> Kiểm đồ trả 1 -> thanh toán ngay: đúng 1 phiếu hủy, KDS còn 1
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 30);
            ServiceOpResult openC = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openC.Bill.Id);
            svc.AddItem(openC.Bill.Id, fx.Table1Id, fx.ProdFoodId, 2m, 100000m);
            var recC = new ServicePrintOutputRecorder();
            bool caCOk = false;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openC.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = recC;
                form.PaymentDialogOverrideForTest = (ctx, d) => svc.ExecutePayment(new PaymentRequest
                {
                    PrimaryBillId = openC.Bill.Id,
                    PrimaryTableId = fx.Table1Id,
                    CashTendered = ctx.TotalBills
                });
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.KitchenButtonForTest.PerformClick();
                    Application.DoEvents();
                    recC.PrintCalls.Clear();
                    ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);
                    form.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    List<KdsItem> kdsC = kdsRepo.LoadByOrder(openC.Bill.Id, KdsSource.Table);
                    caCOk = recC.PrintCalls.Count == 1 && form.BillPaid && kdsC.Count == 1 && kdsC[0].Quantity == 1m;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);

            Check("Trả món báo bếp [N2/Ca B, C]: Đúng một phiếu hủy, TR_KDS_MON còn 1, bấm gửi bếp lại không còn gì để gửi",
                caBOk && caCOk,
                SingleLine("caB=" + caBOk + ", caC=" + caCOk));

            // Ca D (N3): Bếp đã bấm Chuẩn bị -> Kiểm đồ trả 1 -> phiếu hủy ra, thẻ TR_KDS_MON báo HỦY 1 chờ xác nhận
            ServiceOpResult openD = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openD.Bill.Id);
            svc.AddItem(openD.Bill.Id, fx.Table1Id, fx.ProdFoodId, 2m, 100000m);
            var recD = new ServicePrintOutputRecorder();
            bool caDOk = false;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openD.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = recD;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.KitchenButtonForTest.PerformClick();
                    Application.DoEvents();
                    List<KdsItem> beforePrep = kdsRepo.LoadByOrder(openD.Bill.Id, KdsSource.Table);
                    bool advanced = beforePrep.Count == 1 && kdsSvc.AdvanceStatus(beforePrep[0].Id, KdsItemStatus.Waiting, "KDS-TEST");
                    recD.PrintCalls.Clear();

                    ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);
                    List<KdsItem> afterRet = kdsRepo.LoadByOrder(openD.Bill.Id, KdsSource.Table);
                    caDOk = advanced
                        && recD.PrintCalls.Count == 1
                        && PageTextsContain(recD.PrintCalls[0].PageTexts, "-1")
                        && afterRet.Count == 1
                        && afterRet[0].StationId == stBoth
                        && afterRet[0].Status == KdsItemStatus.Preparing
                        && afterRet[0].Quantity == 2m
                        && afterRet[0].CancelledQuantity == 1m
                        && afterRet[0].CancelUnconfirmed;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }
            svc.CancelBill(new CancelBillRequest { BillId = openD.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn N3" });

            Check("Trả món báo bếp [N3/Ca D]: Bếp đã Chuẩn bị, trả 1 sinh phiếu hủy và thẻ TR_KDS_MON báo HỦY 1 chờ xác nhận",
                caDOk,
                SingleLine("caD=" + caDOk));
        }
    }
}
