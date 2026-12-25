using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.UI.MilkTea;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>
        /// Kiểm thử tự động Kivaro Trà Sữa đợt 4 (Bán tại quầy, Ẩn khu vực Tại quầy, Báo cáo Topping đã bán):
        /// chạy trên bản sao lưu + phục hồi CSDL độc lập (WithClonedMilkTeaDb).
        /// </summary>
        private static void MilkTeaCounterTests(string sourceDb)
        {
            WithClonedMilkTeaDb(sourceDb, "counter", (db, tempDir) =>
            {
                ConfigureOrderTestConfig(db);
                string tag = "MTC-" + Guid.NewGuid().ToString("N").Substring(0, 6);
                string storeId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30")));
                string unitId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30")));
                string drinkGroupId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null,
                        "SELECT FIRST 1 ID FROM DNHOMMATHANG WHERE STATUS = 30 AND COALESCE(DLOAIDOID, '1') = '1'")));

                string whId = DbHelper.NewId();
                string regAreaId = DbHelper.NewId();
                string regTableId = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, CHOPHEPAMKHO, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 30, @S, 0, 'selftest', CURRENT_TIMESTAMP)",
                    "@I", whId, "@N", "Kho Quay " + tag, "@S", storeId);

                // Tạo khu vực thường + 1 bàn thường, và khu vực Tại quầy (CounterAreaId) + 30 chỗ (Quầy 01..Quầy 30).
                InsertOrderTestArea(db, regAreaId, "KV Thuong " + tag, whId, "1");
                InsertOrderTestTable(db, regTableId, "BanThuong-" + tag, regAreaId);

                int counterExists = DbHelper.Read(db, conn =>
                    DbHelper.Int(DbHelper.Scalar(conn, null,
                        "SELECT COUNT(*) FROM DKHUVUC WHERE ID = @I", "@I", MilkTeaConstants.CounterAreaId)));
                if (counterExists == 0)
                {
                    InsertOrderTestArea(db, MilkTeaConstants.CounterAreaId, "Tại quầy", whId, "1");
                }
                else
                {
                    BookingExec(db,
                        "UPDATE DKHUVUC SET STATUS = 30, DKHOHANGID = @W, DGIAMATHANGID = '1' WHERE ID = @I",
                        "@W", whId, "@I", MilkTeaConstants.CounterAreaId);
                }
                BookingExec(db, "DELETE FROM DBAN WHERE DKHUVUCID = @A", "@A", MilkTeaConstants.CounterAreaId);
                for (int i = 1; i <= 30; i++)
                {
                    string seatName = "Quầy " + i.ToString("00", CultureInfo.InvariantCulture);
                    InsertOrderTestTable(db, DbHelper.NewId(), seatName, MilkTeaConstants.CounterAreaId);
                }

                // Mặt hàng: Size M/L, Trân châu, Thạch dừa (tồn 10), Bánh quy (tồn 200), Món tạm khóa, Combo thường (loại 4 có Thạch dừa).
                string idSizeM = DbHelper.NewId();
                string idSizeL = DbHelper.NewId();
                string idTopPearl = DbHelper.NewId();
                string idTopJelly = DbHelper.NewId();
                string idNormal = DbHelper.NewId();
                string idLocked = DbHelper.NewId();
                string idCombo = DbHelper.NewId();

                InsertOrderTestItem(db, idSizeM, unitId, drinkGroupId, "1", tag + "-M", "Trà sữa M " + tag, 30000m, 34000m, 10000m);
                InsertOrderTestItem(db, idSizeL, unitId, drinkGroupId, "1", tag + "-L", "Trà sữa L " + tag, 38000m, 42000m, 12000m);
                InsertOrderTestItem(db, idTopPearl, unitId, drinkGroupId, "1", tag + "-TC", "Trân châu " + tag, 5000m, 6000m, 1500m);
                InsertOrderTestItem(db, idTopJelly, unitId, drinkGroupId, "0", tag + "-TD", "Thạch dừa " + tag, 5000m, 6000m, 2000m);
                InsertOrderTestItem(db, idNormal, unitId, drinkGroupId, "0", tag + "-NM", "Bánh quy " + tag, 20000m, 20000m, 8000m);
                InsertOrderTestItem(db, idLocked, unitId, drinkGroupId, "0", tag + "-LK", "Món khóa " + tag, 15000m, 15000m, 5000m);
                InsertOrderTestItem(db, idCombo, unitId, drinkGroupId, "4", tag + "-CB", "Combo thường " + tag, 45000m, 45000m, 13000m);
                BookingExec(db, "UPDATE DMATHANG SET TAMKHOA = 30 WHERE ID = @I", "@I", idLocked);
                InsertOrderTestRecipe(db, idCombo, idSizeL, 1m);
                InsertOrderTestRecipe(db, idCombo, idTopJelly, 1m);

                DateTime serverDate = DbHelper.Read(db, conn => InvoiceNumberRepository.GetServerTimestamp(conn, null)).Date;
                DateTime openDate = new DateTime(serverDate.Year, serverDate.Month, 1);
                string openOrderId = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, @D, @W, @S, 'selftest', CURRENT_TIMESTAMP)",
                    "@I", openOrderId, "@N", "TONDAU-" + tag, "@D", openDate, "@W", whId, "@S", storeId);
                InsertOpeningStockLine(db, openOrderId, whId, unitId, idTopJelly, "Thạch dừa " + tag, 10m, 2000m);
                InsertOpeningStockLine(db, openOrderId, whId, unitId, idNormal, "Bánh quy " + tag, 200m, 8000m);

                var admin = new UserSession
                {
                    UserId = "st-mtc-admin", UserName = "mtc_admin", DisplayName = "Admin MTC",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true),
                    CurrentStore = new StoreRecord { Id = storeId, Name = "CH1", DefaultWarehouseId = whId },
                    CurrentWarehouseId = whId
                };
                var userB = new UserSession
                {
                    UserId = "st-mtc-userb", UserName = "mtc_userb", DisplayName = "Thu ngan B",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true),
                    CurrentStore = admin.CurrentStore, CurrentWarehouseId = whId
                };
                AppSession.Current = admin;

                var mtSvc = new MilkTeaService(db, isMilkTeaEnabled: true);
                string topErr;
                mtSvc.SaveToppings(new List<MilkTeaTopping>
                {
                    new MilkTeaTopping { ProductId = idTopPearl, MaxPerCup = 3 },
                    new MilkTeaTopping { ProductId = idTopJelly, MaxPerCup = 3 }
                }, out topErr, admin);
                MilkTeaProductSaveResult prodRes = mtSvc.SaveProduct(new MilkTeaProduct
                {
                    Name = "Trà sữa truyền thống " + tag,
                    UsesSugar = true, UsesIce = true,
                    Sizes = new List<MilkTeaSize>
                    {
                        new MilkTeaSize { ProductId = idSizeM, SizeName = "M", IsDefault = true },
                        new MilkTeaSize { ProductId = idSizeL, SizeName = "L" }
                    },
                    ToppingProductIds = new List<string> { idTopPearl, idTopJelly }
                }, admin);

                MilkTeaCatalogSnapshot cat = mtSvc.LoadCatalog(forSale: false);
                MilkTeaProduct mtProd = cat.Products.Find(p => p.Id == prodRes.SavedId);
                MilkTeaSize szM = mtProd.Sizes.Find(s => s.ProductId == idSizeM);
                MilkTeaSize szL = mtProd.Sizes.Find(s => s.ProductId == idSizeL);
                MilkTeaTopping topPearl = cat.Toppings.Find(t => t.ProductId == idTopPearl);
                MilkTeaTopping topJelly = cat.Toppings.Find(t => t.ProductId == idTopJelly);
                MilkTeaOption sugar50 = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Sugar && o.Name == "50%");
                MilkTeaOption iceLess = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.Name == "Ít đá");

                var tsA = new TableService(admin);
                var tsB = new TableService(userB);

                // ---------------- 1. Ẩn khu vực Tại quầy khỏi LoadAreas / LoadTables mặc định (Task 2).
                List<ServiceAreaInfo> publicAreas = tsA.LoadAreas();
                List<ServiceTableInfo> publicTables = tsA.LoadTables();
                List<ServiceAreaInfo> allAreas = tsA.LoadAreas(includeCounterArea: true);
                List<ServiceTableInfo> counterSeats = tsA.LoadTables(MilkTeaConstants.CounterAreaId, includeCounterArea: true);
                bool hideCounterOk = !publicAreas.Exists(a => TableService.IsCounterArea(a.Id))
                    && !publicTables.Exists(t => TableService.IsCounterArea(t.AreaId))
                    && publicAreas.Exists(a => a.Id == regAreaId)
                    && publicTables.Exists(t => t.Id == regTableId)
                    && allAreas.Exists(a => TableService.IsCounterArea(a.Id))
                    && counterSeats.Count == 30;
                Check("Trà sữa [Đợt 4 - Ẩn khu vực Tại quầy]: LoadAreas/LoadTables mặc định ẩn Tại quầy & 30 chỗ; includeCounterArea=true vẫn nạp đủ",
                    hideCounterOk,
                    SingleLine("pubAreas=" + publicAreas.Count + ", pubTables=" + publicTables.Count + ", counterSeats=" + counterSeats.Count));

                // ---------------- 2. D5: vào đơn mới (Desktop + Touch) chưa chọn món -> không tạo TDONHANG, không tăng TSOHOADON.
                int billCountBefore = CountSaleBills(db);
                int seqBefore = ReadMaxInvoiceSeq(db);
                bool desktopEnterOk, touchEnterOk;
                using (var desktopHost = new Form { Size = new Size(1366, 768), StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000) })
                using (var desktopView = new ServiceOrderView(admin))
                {
                    desktopView.Dock = DockStyle.Fill;
                    desktopView.TableMapForTest.StopAutoRefresh();
                    desktopView.MilkTeaEnabledOverrideForTest = true;
                    desktopView.SuppressPopup = true;
                    desktopHost.Controls.Add(desktopView);
                    desktopHost.Show();
                    desktopView.EnterCounterMode();
                    Application.DoEvents();
                    desktopEnterOk = desktopView.IsCounterModeForTest
                        && desktopView.BillNoBoxForTest.Text == "Đơn mới"
                        && desktopView.CounterBannerLabelForTest != null && desktopView.CounterBannerLabelForTest.Visible;
                    desktopHost.Close();
                }

                using (TouchOrderForm touchForm = TouchOrderForm.CreateCounterOrderForm(admin, tsA, milkTeaEnabledOverride: true))
                {
                    touchForm.SuppressPopup = true;
                    touchForm.WindowState = FormWindowState.Normal;
                    touchForm.Size = new Size(1366, 768);
                    touchForm.Location = new Point(-32000, -32000);
                    touchForm.Show();
                    Application.DoEvents();
                    touchEnterOk = touchForm.IsCounterModeForTest
                        && touchForm.CurrentBillForTest == null
                        && touchForm.BillNoHeaderLabelForTest.Text == "Đơn mới"
                        && touchForm.CounterNewButtonForTest != null && touchForm.CounterNewButtonForTest.Height >= 48
                        && touchForm.CounterWaitingButtonForTest != null && touchForm.CounterWaitingButtonForTest.Height >= 48
                        && touchForm.CounterTableMapButtonForTest != null && touchForm.CounterTableMapButtonForTest.Height >= 48;
                    touchForm.Close();
                }

                int billCountAfterD5 = CountSaleBills(db);
                int seqAfterD5 = ReadMaxInvoiceSeq(db);
                Check("Trà sữa [Đợt 4 - D5]: vào đơn mới Desktop & Touch chưa chọn món không sinh TDONHANG và không tăng TSOHOADON; nút cảm ứng cao >= 48px",
                    desktopEnterOk && touchEnterOk && billCountAfterD5 == billCountBefore && seqAfterD5 == seqBefore,
                    SingleLine("desk=" + desktopEnterOk + ", touch=" + touchEnterOk + ", bills=" + billCountBefore + "->" + billCountAfterD5 + ", seq=" + seqBefore + "->" + seqAfterD5));

                // ---------------- 3. Món đầu tiên lỗi -> rollback hoàn toàn (không đơn trống, không tốn số hóa đơn).
                ServiceOpResult errLocked = tsA.OpenCounterOrderWithItem(idLocked, 1m);
                ServiceOpResult errOverStock = tsA.OpenCounterOrderWithItem(new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szM, SugarOption = sugar50, IceOption = iceLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topJelly, Quantity = 2 } },
                    CupCount = 6m // cần 12 Thạch dừa > tồn 10
                });
                int billCountAfterErr = CountSaleBills(db);
                int seqAfterErr = ReadMaxInvoiceSeq(db);
                Check("Trà sữa [Đợt 4 - Rollback món đầu lỗi]: món tạm khóa hoặc ly thiếu tồn không để lại đơn trống và không tăng TSOHOADON",
                    !errLocked.Ok && !errOverStock.Ok && billCountAfterErr == billCountBefore && seqAfterErr == seqBefore,
                    SingleLine("lockedErr=" + (errLocked.ErrorMessage ?? "") + ", stockErr=" + (errOverStock.ErrorMessage ?? "")
                        + ", bills=" + billCountAfterErr + ", seq=" + seqAfterErr));

                // ---------------- 4. D6: 2 người dùng xen kẽ mở 20 đơn (bật đa máy trạm), không trùng chỗ hay trùng số hóa đơn.
                new ConfigRepository(db).Save(new[]
                {
                    new ConfigChange { Name = "HeThongChayNhieuMayTram", DataType = 3, IntValue = 30 }
                }, "selftest");
                SystemConfig.Reload(db);

                var seatIds = new HashSet<string>(StringComparer.Ordinal);
                var billNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var openedBills = new List<ServiceOrderHeader>(20);
                bool all20Ok = true;
                for (int i = 0; i < 20; i++)
                {
                    TableService svc = (i % 2 == 0) ? tsA : tsB;
                    ServiceOpResult r = (i % 2 == 0)
                        ? svc.OpenCounterOrderWithItem(new MilkTeaCupChoice
                        {
                            Product = mtProd, Size = szM, SugarOption = sugar50, IceOption = iceLess,
                            Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topPearl, Quantity = 1 } },
                            CupCount = 1m
                        })
                        : svc.OpenCounterOrderWithItem(idNormal, 1m);
                    if (!r.Ok || r.Bill == null)
                    {
                        all20Ok = false;
                        break;
                    }
                    seatIds.Add(r.Bill.TableId);
                    billNames.Add(r.Bill.Name);
                    openedBills.Add(r.Bill);
                }

                List<CounterOpenOrder> waiting20 = tsA.LoadCounterOpenOrders();
                bool formatMatchOk = waiting20.Count == 20;
                for (int i = 0; i < waiting20.Count && formatMatchOk; i++)
                {
                    if (!string.Equals(waiting20[i].OrderNo, CupLabelBuilder.FormatCounterOrderNumber(waiting20[i].BillName), StringComparison.Ordinal))
                        formatMatchOk = false;
                }
                Check("Trà sữa [Đợt 4 - D6]: 2 phiên xen kẽ mở 20 đơn tại quầy không trùng chỗ, không trùng số HĐ, LoadCounterOpenOrders khớp #NNN với tem ly",
                    all20Ok && seatIds.Count == 20 && billNames.Count == 20 && formatMatchOk,
                    SingleLine("ok=" + all20Ok + ", seats=" + seatIds.Count + ", bills=" + billNames.Count + ", waiting=" + waiting20.Count));

                Check("Trà sữa [Đơn đang chờ]: số ly chỉ đếm ly, 10 đơn một ly và 10 đơn chỉ có món thường ra tổng 10",
                    waiting20.FindAll(o => o.CupCount == 1m).Count == 10 && waiting20.FindAll(o => o.CupCount == 0m).Count == 10,
                    SingleLine("cups=" + string.Join(",", waiting20.ConvertAll(o => o.CupCount.ToString()).ToArray())));

                // ---------------- 5. Đầy 30 chỗ báo đúng câu; thiếu khu vực Tại quầy báo đúng câu.
                bool fillTo30Ok = true;
                for (int i = 0; i < 10; i++)
                {
                    ServiceOpResult r = tsA.OpenCounterOrderWithItem(idNormal, 1m);
                    if (!r.Ok)
                    {
                        fillTo30Ok = false;
                        break;
                    }
                }
                ServiceOpResult full31 = tsB.OpenCounterOrderWithItem(idNormal, 1m);
                string expectedFullMsg = CounterOrderConstants.FullCounterMessage(30);

                BookingExec(db, "UPDATE DKHUVUC SET STATUS = 0 WHERE ID = @I", "@I", MilkTeaConstants.CounterAreaId);
                ServiceOpResult missingAreaRes = tsA.OpenCounterOrderWithItem(idNormal, 1m);
                BookingExec(db, "UPDATE DKHUVUC SET STATUS = 30 WHERE ID = @I", "@I", MilkTeaConstants.CounterAreaId);

                Check("Trà sữa [Đợt 4 - Đầy chỗ & Thiếu khu vực]: đơn thứ 31 báo đúng câu đầy 30 chỗ; thiếu khu vực báo đúng câu",
                    fillTo30Ok && !full31.Ok && full31.ErrorMessage == expectedFullMsg
                    && !missingAreaRes.Ok && missingAreaRes.ErrorMessage == CounterOrderConstants.MissingCounterArea,
                    SingleLine("full=" + (full31.ErrorMessage ?? "") + ", missing=" + (missingAreaRes.ErrorMessage ?? "")));

                // ---------------- 6. Tiêu đề "Đơn #NNN", Màn hình phụ, hỏi lỗi in bếp trước thanh toán (mặc định Không) & tự reset về đơn mới.
                ServiceOrderHeader sampleCounterBill = openedBills[0];
                string expectedOrderTitle = TableService.FormatCounterOrderTitle(sampleCounterBill.Name);
                PaymentDialogContext cdCtx = tsA.PreparePayment(sampleCounterBill.Id, sampleCounterBill.TableId);
                CustomerDisplayBillSnapshot cdSnap = CustomerDisplaySnapshotBuilder.BuildBillSnapshot(
                    cdCtx, new List<ServiceOrderHeader> { sampleCounterBill }, sampleCounterBill.TongCong, 0m, null);
                bool cdTitleOk = cdSnap != null && cdSnap.TableTitle == expectedOrderTitle;

                // Đảm bảo trạm mặc định ở chế độ Ra phiếu nhưng không có máy in -> ép lỗi in bếp trước khi thanh toán.
                KitchenStationCache.Invalidate();
                new MilkTeaLabelSettingService(db, isMilkTeaEnabled: true).Save(new StationLabelSetting
                {
                    StationId = KitchenStationConstants.DefaultStationId,
                    OutputMode = CupLabelOutputMode.TicketOnly,
                    LabelSize = CupLabelSize.Size50x30,
                    LabelPrinterName = "",
                    ShowPrice = true
                }, KitchenStationConstants.DefaultStationName, out topErr, admin);

                string capturedPrompt = null;
                bool blockedWhenNo = false;
                bool paidAndResetWhenYes = false;
                bool touchHeaderTitleOk = false;
                try
                {
                    using (TouchOrderForm tf = TouchOrderForm.CreateCounterOrderForm(admin, tsA, milkTeaEnabledOverride: true))
                    {
                        tf.SuppressPopup = true;
                        tf.WindowState = FormWindowState.Normal;
                        tf.Size = new Size(1366, 768);
                        tf.Location = new Point(-32000, -32000);
                        tf.Show();
                        Application.DoEvents();
                        tf.KitchenPrinterStoreForTest = new MemoryKitchenPrinterStore();
                        tf.DefaultWindowsPrinterForTest = "";
                        TouchCounterWaitingOrdersDialog.PromptOverrideForTest = delegate
                        {
                            return new CounterOpenOrder
                            {
                                BillId = sampleCounterBill.Id,
                                TableId = sampleCounterBill.TableId,
                                BillName = sampleCounterBill.Name,
                                OrderNo = TableService.FormatCounterOrderNo(sampleCounterBill.Name)
                            };
                        };
                        tf.OpenCounterWaitingOrders();
                        touchHeaderTitleOk = tf.TableHeaderLabelForTest.Text == expectedOrderTitle
                            && tf.CounterTitleLabelForTest.Text.IndexOf(expectedOrderTitle, StringComparison.Ordinal) >= 0;

                        int payDialogCalls = 0;
                        tf.PaymentDialogOverrideForTest = (ctx, dtConfirm) =>
                        {
                            payDialogCalls++;
                            return tsA.ExecutePayment(new PaymentRequest
                            {
                                PrimaryBillId = ctx.PrimaryBillId,
                                PrimaryTableId = ctx.PrimaryTableId,
                                CashTendered = ctx.Bills[0].TongCong,
                                ConfirmDateTransfer = dtConfirm
                            }, admin);
                        };
                        tf.ConfirmPayAfterKitchenErrorOverrideForTest = msg => { capturedPrompt = msg; return false; };
                        tf.PayButtonForTest.PerformClick();
                        ServiceOrderHeader afterNo = tsA.LoadBill(sampleCounterBill.Id);
                        blockedWhenNo = payDialogCalls == 0 && afterNo != null && afterNo.PaidFlag == 0;

                        tf.ConfirmPayAfterKitchenErrorOverrideForTest = msg => { capturedPrompt = msg; return true; };
                        tf.PayButtonForTest.PerformClick();
                        ServiceOrderHeader afterYes = tsA.LoadBill(sampleCounterBill.Id);
                        paidAndResetWhenYes = payDialogCalls == 1 && afterYes != null && afterYes.PaidFlag == 30
                            && tf.IsCounterModeForTest && tf.CurrentBillForTest == null
                            && tf.BillNoHeaderLabelForTest.Text == "Đơn mới";
                        tf.Close();
                    }
                }
                finally
                {
                    TouchCounterWaitingOrdersDialog.PromptOverrideForTest = null;
                }

                Check("Trà sữa [Đợt 4 - UI, Màn hình phụ & Thanh toán tại quầy]: hiện 'Đơn #NNN', lỗi in bếp hỏi đúng câu (Không dừng, Có thanh toán & về đơn mới)",
                    cdTitleOk && touchHeaderTitleOk
                    && capturedPrompt == CounterOrderConstants.KitchenErrorBeforePayPrompt
                    && blockedWhenNo && paidAndResetWhenYes,
                    SingleLine("cd=" + (cdSnap != null ? cdSnap.TableTitle : "") + ", touchHdr=" + touchHeaderTitleOk
                        + ", prompt=" + (capturedPrompt ?? "") + ", blockNo=" + blockedWhenNo + ", resetYes=" + paidAndResetWhenYes));

                // ---------------- 7. Task 4: Báo cáo "Topping đã bán" (trả ly, loại combo thường, loại đơn chưa thanh toán, quyền & bản FnB).
                // Mở 1 đơn mới tại quầy: 3 ly L (2x Trân châu + 1x Thạch dừa) + 1 combo thường (có Thạch dừa) -> trả 1 ly -> thanh toán.
                ServiceOpResult rptOpen = tsA.OpenCounterOrderWithItem(new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szL, SugarOption = sugar50, IceOption = iceLess,
                    Toppings = new List<MilkTeaToppingChoice>
                    {
                        new MilkTeaToppingChoice { Topping = topPearl, Quantity = 2 },
                        new MilkTeaToppingChoice { Topping = topJelly, Quantity = 1 }
                    },
                    CupCount = 3m
                });
                string rptBillId = rptOpen.Bill.Id;
                string rptTableId = rptOpen.Bill.TableId;
                ServiceOpResult addComboRes = tsA.AddItem(rptBillId, rptTableId, idCombo, 1m);
                List<ReturnableItemRow> retGroups = ReturnItemRules.BuildReturnableGroups(addComboRes.Bill.Lines);
                ReturnableItemRow cupRetRow = retGroups.Find(g => g.ProductId == idSizeL);
                cupRetRow.ReturnQty = 1m;
                ServiceOpResult retRes = tsA.ReturnItems(rptBillId, rptTableId, new List<ReturnableItemRow> { cupRetRow }, admin);
                PaymentExecutionResult payRpt = tsA.ExecutePayment(new PaymentRequest
                {
                    PrimaryBillId = rptBillId,
                    PrimaryTableId = rptTableId,
                    CashTendered = retRes.Bill.TongCong
                }, admin);

                // Đơn chưa thanh toán khác (openedBills[1] vẫn chưa thanh toán) đã có Trân châu -> KHÔNG được cộng vào báo cáo.
                // Lưu ý sampleCounterBill (đã thanh toán ở mục 6) có 1 ly M + 1 Trân châu => tổng Trân châu phải là 4 + 1 = 5 phần, 2 + 1 = 3 ly;
                // Thạch dừa chỉ có ở rptBillId (2 phần, 2 ly) — combo thường bị loại hoàn toàn!
                var scope = new BillReportScope
                {
                    FromDate = serverDate,
                    ToDate = serverDate,
                    StoreId = "",
                    UserId = admin.UserId,
                    IsAdmin = true
                };
                List<ToppingSalesRow> topRows = new ToppingSalesService(db).LoadReport(scope);
                ToppingSalesRow pearlRow = topRows.Find(r => r.ToppingId == idTopPearl);
                ToppingSalesRow jellyRow = topRows.Find(r => r.ToppingId == idTopJelly);
                bool reportNumbersOk = payRpt.Ok && retRes.Ok && addComboRes.Ok
                    && topRows.Count == 2
                    && pearlRow != null && pearlRow.PortionCount == 5m && pearlRow.CupCount == 3m
                    && jellyRow != null && jellyRow.PortionCount == 2m && jellyRow.CupCount == 2m;

                bool reportViewOk = false;
                using (var rptView = new ToppingSalesReportView(admin, autoLoad: true))
                {
                    rptView.SuppressErrorPopup = true;
                    reportViewOk = rptView.GridForTest.Columns.Count == 3
                        && rptView.GridForTest.Columns[0].HeaderText == "Tên topping"
                        && rptView.GridForTest.Columns[1].HeaderText == "Số phần"
                        && rptView.GridForTest.Columns[2].HeaderText == "Số ly có topping"
                        && rptView.GridForTest.Rows.Count == 2;
                }

                // Kiểm menu Báo cáo: bản FnB ẩn; bản Trà sữa hiện cho người có quyền hàng bán, ẩn với người thiếu quyền.
                bool menuGateOk = false;
                try
                {
                    ReportMenuTreeBuilder.MilkTeaEnabledOverrideForTest = false;
                    MenuNode fnbRptMenu = ReportMenuTreeBuilder.Build(admin, admin.Permissions);
                    bool hiddenOnFnb = fnbRptMenu == null || !fnbRptMenu.Children.Exists(c => c.ReportId == ToppingSalesConstants.ReportId);

                    ReportMenuTreeBuilder.MilkTeaEnabledOverrideForTest = true;
                    MenuNode mtAdminMenu = ReportMenuTreeBuilder.Build(admin, admin.Permissions);
                    bool shownForAdmin = mtAdminMenu != null && mtAdminMenu.Children.Exists(c => c.ReportId == ToppingSalesConstants.ReportId);

                    var noPermUser = new UserSession
                    {
                        UserId = "st-mtc-noperm", UserName = "noperm", DisplayName = "NoPerm",
                        IsAdmin = false, DatabasePath = db, Permissions = new FunctionPermissions(false)
                    };
                    MenuNode mtNoPermMenu = ReportMenuTreeBuilder.Build(noPermUser, noPermUser.Permissions);
                    bool hiddenForNoPerm = mtNoPermMenu == null || !mtNoPermMenu.Children.Exists(c => c.ReportId == ToppingSalesConstants.ReportId);

                    menuGateOk = hiddenOnFnb && shownForAdmin && hiddenForNoPerm;
                }
                finally
                {
                    ReportMenuTreeBuilder.MilkTeaEnabledOverrideForTest = null;
                }

                Check("Trà sữa [Đợt 4 - Báo cáo Topping đã bán]: đúng số phần/số ly sau trả ly, loại combo & đơn chưa thanh toán, lưới 3 cột không tiền, lọc quyền & bản FnB",
                    reportNumbersOk && reportViewOk && menuGateOk,
                    SingleLine("rows=" + topRows.Count
                        + ", pearl=" + (pearlRow != null ? pearlRow.PortionCount + "/" + pearlRow.CupCount : "null")
                        + ", jelly=" + (jellyRow != null ? jellyRow.PortionCount + "/" + jellyRow.CupCount : "null")
                        + ", view=" + reportViewOk + ", menu=" + menuGateOk));

                // ---------------- 8. Đường cũ OpenTable / AddItem / AddCup trên bàn thường giữ nguyên.
                ServiceOpResult regOpen = tsA.OpenTable(regTableId);
                ServiceOpResult regAddNorm = regOpen.Ok ? tsA.AddItem(regOpen.Bill.Id, regTableId, idNormal, 2m) : ServiceOpResult.Fail("open");
                ServiceOpResult regAddCup = regAddNorm.Ok ? tsA.AddCup(regOpen.Bill.Id, regTableId, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szM, SugarOption = sugar50, IceOption = iceLess, CupCount = 1m
                }) : ServiceOpResult.Fail("add");
                Check("Trà sữa [Đợt 4 - Đường cũ không đổi]: OpenTable, AddItem và AddCup trên bàn thường hoạt động bình thường",
                    regOpen.Ok && regAddNorm.Ok && regAddCup.Ok && regAddCup.Bill.TongCong == 70000m,
                    SingleLine("open=" + regOpen.Ok + ", item=" + regAddNorm.Ok + ", cup=" + regAddCup.Ok
                        + ", total=" + (regAddCup.Bill != null ? regAddCup.Bill.TongCong : -1m)));
            });
        }

        private static int CountSaleBills(string db)
        {
            return DbHelper.Read(db, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM TDONHANG WHERE LOAI = 0")));
        }

        private static int ReadMaxInvoiceSeq(string db)
        {
            return DbHelper.Read(db, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COALESCE(MAX(SO), 0) FROM TSOHOADON")));
        }
    }
}
