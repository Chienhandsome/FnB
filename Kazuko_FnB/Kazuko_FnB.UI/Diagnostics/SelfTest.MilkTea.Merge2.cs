using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>
        /// Phần 2 kiểm thử vòng 8:
        /// - F1: Sao lưu &amp; Phục hồi qua DatabaseMaintenanceService kèm _TRASUA.FDB (bản FnB không có _TRASUA thì không thêm lời nhắn) và DeleteFor.
        /// - A6: MilkTeaSampleCatalog tạo đủ 3 món, 6 size, 4 topping và chạy lần 2 không đổi gì.
        /// - Màn cảm ứng: nút IN LẠI TEM ẩn/hiện đúng, FnB bố cục không đổi 1 điểm ảnh, DoOpenLineMoreDialog &amp; DoCancelBill;
        ///   Desktop: ExtraMenu &amp; ScreenFactory chèn "Bán tại quầy" theo quyền "Sử dụng dịch vụ".
        /// </summary>
        private static void MilkTeaMergeBackupSampleAndUiTests(string sourceDb)
        {
            MilkTeaMergeBackupAndSampleTests(sourceDb);
            MilkTeaMergeTouchAndMenuTests(sourceDb);
        }

        private static void MilkTeaMergeBackupAndSampleTests(string sourceDb)
        {
            WithClonedMilkTeaDb(sourceDb, "merge-a6f1", (db, tempDir) =>
            {
                string unitId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30")));
                string groupId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DNHOMMATHANG WHERE STATUS = 30")));

                // ---------------- 1. A6: MilkTeaSampleCatalog (bỏ qua khi FnB hoặc thiếu mặt hàng; đủ 10 mặt hàng thì tạo 3 món, 6 size, 4 topping; chạy lần 2 không đổi gì).
                string fnbSkip = MilkTeaSampleCatalog.TrySeedForNewDatabase(db, isMilkTeaOverride: false);
                bool noFileOnFnb = fnbSkip == null && !MilkTeaStore.Exists(db);

                string missingSkip = MilkTeaSampleCatalog.TrySeedForNewDatabase(db, isMilkTeaOverride: true);
                bool noFileWhenMissingItems = missingSkip == null && !MilkTeaStore.Exists(db);

                string[] sampleIds =
                {
                    MilkTeaSampleCatalog.TraditionalMId, MilkTeaSampleCatalog.TraditionalLId,
                    MilkTeaSampleCatalog.OolongMId, MilkTeaSampleCatalog.OolongLId,
                    MilkTeaSampleCatalog.PeachMId, MilkTeaSampleCatalog.PeachLId,
                    MilkTeaSampleCatalog.BlackPearlId, MilkTeaSampleCatalog.WhitePearlId,
                    MilkTeaSampleCatalog.CoconutJellyId, MilkTeaSampleCatalog.EggPuddingId
                };
                string[] sampleNames =
                {
                    "Trà sữa truyền thống M", "Trà sữa truyền thống L",
                    "Trà sữa ô long M", "Trà sữa ô long L",
                    "Trà đào cam sả M", "Trà đào cam sả L",
                    "Trân châu đen", "Trân châu trắng", "Thạch dừa", "Pudding trứng"
                };
                for (int i = 0; i < sampleIds.Length; i++)
                {
                    int exists = DbHelper.Read(db, conn =>
                        DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM DMATHANG WHERE ID = @I", "@I", sampleIds[i])));
                    if (exists == 0)
                        InsertOrderTestItem(db, sampleIds[i], unitId, groupId, i < 6 ? "1" : "0", "MT-S" + (i + 1), sampleNames[i], i < 6 ? 30000m : 5000m, 30000m, 10000m);
                }

                string seedWarn1 = MilkTeaSampleCatalog.TrySeedForNewDatabase(db, isMilkTeaOverride: true);
                var mtRepo = new MilkTeaRepository(db);
                MilkTeaCatalogSnapshot cat1 = mtRepo.LoadCatalog(forSale: false);
                int totalSizes1 = 0;
                bool productsDetailOk = cat1.Products.Count == 3 && cat1.Toppings.Count == 4;
                for (int i = 0; i < cat1.Products.Count; i++)
                {
                    MilkTeaProduct p = cat1.Products[i];
                    totalSizes1 += p.Sizes.Count;
                    MilkTeaSize szM = p.Sizes.Find(s => s.SizeName == "M");
                    MilkTeaSize szL = p.Sizes.Find(s => s.SizeName == "L");
                    if (p.Sizes.Count != 2 || szM == null || !szM.IsDefault || szL == null || szL.IsDefault
                        || !p.UsesSugar || !p.UsesIce || p.ToppingProductIds.Count != 4)
                        productsDetailOk = false;
                }
                for (int i = 0; i < cat1.Toppings.Count; i++)
                {
                    if (cat1.Toppings[i].MaxPerCup != 3)
                        productsDetailOk = false;
                }

                // Chạy lần 2 phải không đổi gì (cùng ID món, cùng số lượng).
                string firstProductIdBefore = cat1.Products.Count > 0 ? cat1.Products[0].Id : "";
                string seedWarn2 = MilkTeaSampleCatalog.TrySeedForNewDatabase(db, isMilkTeaOverride: true);
                MilkTeaCatalogSnapshot cat2 = mtRepo.LoadCatalog(forSale: false);
                int totalSizes2 = 0;
                for (int i = 0; i < cat2.Products.Count; i++)
                    totalSizes2 += cat2.Products[i].Sizes.Count;
                bool idempotentOk = seedWarn2 == null
                    && cat2.Products.Count == 3 && totalSizes2 == 6 && cat2.Toppings.Count == 4
                    && cat2.Products[0].Id == firstProductIdBefore;

                Check("Trà sữa [A6 Vòng 8 - MilkTeaSampleCatalog]: bỏ qua khi FnB/thiếu hàng, đủ 10 mặt hàng tạo 3 món gốc + 6 size (M mặc định, L) + 4 topping (tối đa 3) và chạy lần 2 không đổi gì",
                    noFileOnFnb && noFileWhenMissingItems && seedWarn1 == null && productsDetailOk && totalSizes1 == 6 && idempotentOk,
                    SingleLine("prods=" + cat1.Products.Count + ", sizes=" + totalSizes1 + ", tops=" + cat1.Toppings.Count + ", idem=" + idempotentOk));

                // ---------------- 2. F1: Sao lưu & phục hồi qua DatabaseMaintenanceService giữ món gốc/size/topping; FnB không có _TRASUA không thêm lời nhắn; DeleteFor xóa _TRASUA.gbk.
                var maint = new DatabaseMaintenanceService();
                string bakPath = Path.Combine(tempDir, "m8-full.gbk");
                string restoredDb = Path.Combine(tempDir, "M8_RESTORED.FDB");
                DatabaseOperationResult bakRes = maint.Backup(db, bakPath);
                string mtBakFile = MilkTeaStore.BackupPathFor(bakPath);
                DatabaseOperationResult restRes = maint.Restore(bakPath, restoredDb, db, allowOverwrite: false);

                MilkTeaCatalogSnapshot restoredCat = new MilkTeaRepository(restoredDb).LoadCatalog(forSale: false);
                int restoredSizes = 0;
                for (int i = 0; i < restoredCat.Products.Count; i++)
                    restoredSizes += restoredCat.Products[i].Sizes.Count;
                bool mtBackupRestoreOk = bakRes.Success && File.Exists(mtBakFile)
                    && restRes.Success && MilkTeaStore.Exists(restoredDb)
                    && restoredCat.Products.Count == 3 && restoredSizes == 6 && restoredCat.Toppings.Count == 4;

                // Kiểm DeleteFor (được AutoBackupService gọi khi dọn bản cũ).
                MilkTeaBackupCompanion.DeleteFor(bakPath);
                bool deleteForOk = !File.Exists(mtBakFile);

                // Kiểm bản FnB (CSDL không có tệp _TRASUA cạnh nó): sao lưu và phục hồi KHÔNG thêm lời nhắn trà sữa nào.
                string fnbDb = Path.Combine(tempDir, "M8_FNB_SRC.FDB");
                string fnbBak = Path.Combine(tempDir, "m8-fnb.gbk");
                string fnbRestored = Path.Combine(tempDir, "M8_FNB_REST.FDB");
                var rawBak = new DatabaseBackupRepository();
                rawBak.Restore(bakPath, fnbDb, overwrite: false);
                DatabaseOperationResult fnbBakRes = maint.Backup(fnbDb, fnbBak);
                DatabaseOperationResult fnbRestRes = maint.Restore(fnbBak, fnbRestored, db, allowOverwrite: false);
                bool fnbSilentOk = fnbBakRes.Success && !File.Exists(MilkTeaStore.BackupPathFor(fnbBak))
                    && (fnbBakRes.Message ?? "").IndexOf("trà sữa", StringComparison.OrdinalIgnoreCase) < 0
                    && fnbRestRes.Success && !MilkTeaStore.Exists(fnbRestored)
                    && (fnbRestRes.Message ?? "").IndexOf("trà sữa", StringComparison.OrdinalIgnoreCase) < 0;

                Check("Trà sữa [F1 Vòng 8 - Sao lưu & Phục hồi DatabaseMaintenanceService]: giữ đủ 3 món/6 size/4 topping, DeleteFor xóa _TRASUA.gbk, bản FnB không thêm lời nhắn",
                    mtBackupRestoreOk && deleteForOk && fnbSilentOk,
                    SingleLine("mtBR=" + mtBackupRestoreOk + ", del=" + deleteForOk + ", fnbSilent=" + fnbSilentOk));
            });
        }

        private static void MilkTeaMergeTouchAndMenuTests(string sourceDb)
        {
            // ---------------- 1. Nút "IN LẠI TEM" trong TouchLineEditDialog: ẩn khi FnB/không phải ly (bố cục không đổi 1px), hiện và bấm được khi bản trà sữa + dòng là ly.
            bool dialogUiOk;
            Rectangle[] defaultBounds;
            Rectangle[] fnbBounds;
            using (var dlgDef = new TouchLineEditDialog("Cà phê sữa", 1m, true))
            {
                dlgDef.StartPosition = FormStartPosition.Manual;
                dlgDef.WindowState = FormWindowState.Normal;
                dlgDef.Size = new Size(1366, 768);
                dlgDef.Location = new Point(-32000, -32000);
                dlgDef.Show();
                Application.DoEvents();
                defaultBounds = SnapshotRightButtonBounds(dlgDef);
                dlgDef.Close();
            }

            bool fnbHidden;
            using (var dlgFnb = new TouchLineEditDialog("Cà phê sữa", 1m, true, canReprintLabel: false))
            {
                dlgFnb.StartPosition = FormStartPosition.Manual;
                dlgFnb.WindowState = FormWindowState.Normal;
                dlgFnb.Size = new Size(1366, 768);
                dlgFnb.Location = new Point(-32000, -32000);
                dlgFnb.Show();
                Application.DoEvents();
                fnbHidden = !dlgFnb.ReprintLabelButtonForTest.Visible;
                fnbBounds = SnapshotRightButtonBounds(dlgFnb);
                dlgFnb.Close();
            }

            bool pixelIdentical = defaultBounds.Length == fnbBounds.Length;
            for (int i = 0; i < defaultBounds.Length && pixelIdentical; i++)
            {
                if (defaultBounds[i] != fnbBounds[i])
                    pixelIdentical = false;
            }

            bool mtShownAndClicks;
            using (var dlgMt = new TouchLineEditDialog("Trà sữa L", 2m, true, canReprintLabel: true))
            {
                dlgMt.StartPosition = FormStartPosition.Manual;
                dlgMt.WindowState = FormWindowState.Normal;
                dlgMt.Size = new Size(1366, 768);
                dlgMt.Location = new Point(-32000, -32000);
                dlgMt.Show();
                Application.DoEvents();
                bool visibleAndSized = dlgMt.ReprintLabelButtonForTest.Visible
                    && dlgMt.ReprintLabelButtonForTest.Text == "IN LẠI TEM"
                    && dlgMt.ReprintLabelButtonForTest.Height >= 48;
                dlgMt.ReprintLabelButtonForTest.PerformClick();
                Application.DoEvents();
                mtShownAndClicks = visibleAndSized
                    && dlgMt.Choice != null
                    && dlgMt.Choice.Action == TouchLineEditAction.ReprintCupLabel;
                if (!dlgMt.IsDisposed)
                    dlgMt.Close();
            }
            dialogUiOk = fnbHidden && pixelIdentical && mtShownAndClicks;

            Check("Trà sữa [Vòng 8 - Nút IN LẠI TEM trên TouchLineEditDialog]: ẩn khi FnB/không phải ly với bố cục không đổi 1 điểm ảnh; hiện đúng và trả ReprintCupLabel khi là ly",
                dialogUiOk,
                SingleLine("fnbHid=" + fnbHidden + ", pxSame=" + pixelIdentical + ", mtClick=" + mtShownAndClicks));

            // ---------------- 2. TouchOrderForm.LineActions (DoOpenLineMoreDialog -> ReprintCupLabel / phân biệt ly vs món thường / FnB) & Desktop ExtraMenu + ScreenFactory.
            WithClonedMilkTeaDb(sourceDb, "merge-ui", (db, tempDir) =>
            {
                ConfigureOrderTestConfig(db);
                new ConfigRepository(db).Save(new[]
                {
                    new ConfigChange { Name = "ThoiGianChoPhepHuyBill", DataType = 3, IntValue = 120 }
                }, "selftest");
                SystemConfig.Reload(db);
                string tag = "M8UI-" + Guid.NewGuid().ToString("N").Substring(0, 5);
                string storeId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30")));
                string unitId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30")));
                string groupId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DNHOMMATHANG WHERE STATUS = 30 AND COALESCE(DLOAIDOID, '1') = '1'")));
                string whId = DbHelper.NewId();
                BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, CHOPHEPAMKHO, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 30, 'selftest', CURRENT_TIMESTAMP)", "@I", whId, "@N", "Kho UI " + tag, "@S", storeId);
                EnsureCounterAreaWithSeats(db, whId, 3);

                string idCup = DbHelper.NewId(), idCake = DbHelper.NewId();
                InsertOrderTestItem(db, idCup, unitId, groupId, "1", tag + "-M", "Trà sữa M " + tag, 30000m, 30000m, 10000m);
                InsertOrderTestItem(db, idCake, unitId, groupId, "0", tag + "-CK", "Bánh " + tag, 20000m, 20000m, 8000m);

                var admin = new UserSession
                {
                    UserId = "st-m8ui-a", UserName = "m8ui_a", DisplayName = "Admin M8UI",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true),
                    CurrentStore = new StoreRecord { Id = storeId, Name = "CH1", DefaultWarehouseId = whId },
                    CurrentWarehouseId = whId
                };
                AppSession.Current = admin;
                KitchenStationCache.Invalidate();

                var stSvc = new KitchenStationService(db);
                string stErr, lblErr;
                string stId = stSvc.SaveStation(new KitchenStation { Name = "Quầy M8UI " + tag, PrinterName = "", Copies = 1, Active = true, DisplayMode = KitchenDisplayMode.Paper }, out stErr);
                stSvc.SaveGroupSetting(groupId, stId, null);
                new MilkTeaLabelSettingService(db, true).Save(new StationLabelSetting
                {
                    StationId = stId, OutputMode = CupLabelOutputMode.LabelOnly, LabelSize = CupLabelSize.Size50x30, LabelPrinterName = "XP-M8UI", ShowPrice = true
                }, "Quầy M8UI " + tag, out lblErr, admin);

                var mtSvc = new MilkTeaService(db, true);
                MilkTeaProductSaveResult pRes = mtSvc.SaveProduct(new MilkTeaProduct
                {
                    Name = "Trà sữa " + tag, UsesSugar = true, UsesIce = true,
                    Sizes = new List<MilkTeaSize> { new MilkTeaSize { ProductId = idCup, SizeName = "M", IsDefault = true } }
                }, admin);
                MilkTeaCatalogSnapshot cat = mtSvc.LoadCatalog(forSale: false);
                MilkTeaProduct mtProd = cat.Products.Find(p => p.Id == pRes.SavedId);
                MilkTeaOption s50 = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Sugar && o.Name == "50%");
                MilkTeaOption iLess = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.Name == "Ít đá");

                var ts = new TableService(admin);
                ServiceOpResult open = ts.OpenCounterOrderWithItem(new MilkTeaCupChoice
                {
                    Product = mtProd, Size = mtProd.Sizes[0], SugarOption = s50, IceOption = iLess, CupCount = 2m
                });
                ts.AddItem(open.Bill.Id, open.Bill.TableId, idCake, 1m);
                ServiceOrderHeader bill = ts.LoadBill(open.Bill.Id);
                ServiceTableInfo seat = ts.LoadCounterTable(open.Bill.TableId);

                bool cupShowsReprintAndPrints = false, cupNoteOpensCupDlg = false, cakeHidesReprint = false, fnbHidesReprint = false, touchCancelReturnsCounter = false;
                var fakeLbl = new FakeCupLabelPrinter();
                try
                {
                    using (var tf = new TouchOrderForm(admin, ts, seat, bill))
                    {
                        tf.MilkTeaEnabledOverrideForTest = true;
                        tf.CupLabelPrinterOverrideForTest = fakeLbl;
                        tf.SuppressPopup = true;
                        tf.WindowState = FormWindowState.Normal;
                        tf.Size = new Size(1366, 768);
                        tf.Location = new Point(-32000, -32000);
                        tf.Show();
                        Application.DoEvents();

                        TouchLineEditDialog.PromptOverrideForTest = _ => new TouchLineEditChoice { Action = TouchLineEditAction.ReprintCupLabel };
                        tf.LineGridForTest.TapItemByIndexForTest(0);
                        tf.LineMoreButtonForTest.PerformClick();
                        cupShowsReprintAndPrints = TouchLineEditDialog.LastCanReprintLabelForTest == true && fakeLbl.PrintedLabels.Count == 2;

                        int cupDlgCalls = 0;
                        TouchMilkTeaCupDialog.PromptOverrideForTest = _ => { cupDlgCalls++; return null; };
                        TouchLineEditDialog.PromptOverrideForTest = _ => new TouchLineEditChoice { Action = TouchLineEditAction.ChangeNote };
                        tf.LineMoreButtonForTest.PerformClick();
                        cupNoteOpensCupDlg = cupDlgCalls == 1;
                        TouchMilkTeaCupDialog.PromptOverrideForTest = null;

                        TouchLineEditDialog.PromptOverrideForTest = _ => new TouchLineEditChoice { Action = TouchLineEditAction.None };
                        tf.LineGridForTest.TapItemByIndexForTest(1);
                        tf.LineMoreButtonForTest.PerformClick();
                        cakeHidesReprint = TouchLineEditDialog.LastCanReprintLabelForTest == false;

                        tf.MilkTeaEnabledOverrideForTest = false;
                        tf.LineGridForTest.TapItemByIndexForTest(0);
                        tf.LineMoreButtonForTest.PerformClick();
                        fnbHidesReprint = TouchLineEditDialog.LastCanReprintLabelForTest == false;

                        // DoCancelBill trên đơn quầy -> quay về Đơn mới thay vì đóng form.
                        tf.MilkTeaEnabledOverrideForTest = true;
                        tf.CancelReasonOverrideForTest = () => "Huy test vong 8";
                        tf.CancelBillButtonForTest.PerformClick();
                        Application.DoEvents();
                        touchCancelReturnsCounter = !tf.IsDisposed && tf.Visible && tf.BillCancelled
                            && tf.CurrentBillForTest == null && tf.BillNoHeaderLabelForTest.Text == "Đơn mới";
                        tf.Close();
                    }
                }
                finally
                {
                    TouchLineEditDialog.PromptOverrideForTest = null;
                    TouchMilkTeaCupDialog.PromptOverrideForTest = null;
                }

                // Kiểm ExtraMenu & ScreenFactory.CreateView: chỉ chèn "Bán tại quầy" khi bản trà sữa & có quyền "Sử dụng dịch vụ".
                bool menuOk = false;
                bool factoryOk = false;
                try
                {
                    ExtraMenu.MilkTeaEnabledOverrideForTest = false;
                    MenuModel mFnb = BuildStubMenuModel(includeServiceOrder: true);
                    ExtraMenu.Add(mFnb, true);
                    bool fnbNoCounterMenu = !mFnb.Roots.Exists(n => n.Id == CounterOrderConstants.CounterMenuId);

                    ExtraMenu.MilkTeaEnabledOverrideForTest = true;
                    MenuModel mMtPerm = BuildStubMenuModel(includeServiceOrder: true);
                    ExtraMenu.Add(mMtPerm, false);
                    bool mtHasCounterMenu = mMtPerm.Roots.Exists(n => n.Id == CounterOrderConstants.CounterMenuId);

                    MenuModel mMtNoPerm = BuildStubMenuModel(includeServiceOrder: false);
                    ExtraMenu.Add(mMtNoPerm, false);
                    bool mtNoPermHidesCounter = !mMtNoPerm.Roots.Exists(n => n.Id == CounterOrderConstants.CounterMenuId);
                    menuOk = fnbNoCounterMenu && mtHasCounterMenu && mtNoPermHidesCounter;

                    ScreenFactory.MilkTeaEnabledOverrideForTest = false;
                    Control fnbView = ScreenFactory.CreateView(ScreenFactory.CreateCounterMenuNode(), admin);
                    ScreenFactory.MilkTeaEnabledOverrideForTest = true;
                    Control mtView = ScreenFactory.CreateView(ScreenFactory.CreateCounterMenuNode(), admin);
                    try
                    {
                        var sov = mtView as ServiceOrderView;
                        if (sov != null)
                            sov.TableMapForTest.StopAutoRefresh();
                        factoryOk = fnbView == null && sov != null;
                    }
                    finally
                    {
                        if (mtView != null)
                            mtView.Dispose();
                    }
                }
                finally
                {
                    ExtraMenu.MilkTeaEnabledOverrideForTest = null;
                    ScreenFactory.MilkTeaEnabledOverrideForTest = null;
                }

                Check("Trà sữa [Vòng 8 - Touch LineActions & Desktop Menu/ScreenFactory]: IN LẠI TEM chỉ bật trên dòng ly bản trà sữa, sửa ghi chú mở hộp ly, hủy đơn quầy về Đơn mới, ExtraMenu lọc theo quyền bán",
                    cupShowsReprintAndPrints && cupNoteOpensCupDlg && cakeHidesReprint && fnbHidesReprint && touchCancelReturnsCounter && menuOk && factoryOk,
                    SingleLine("reprint=" + cupShowsReprintAndPrints + ", cupNote=" + cupNoteOpensCupDlg + ", cake=" + cakeHidesReprint + ", fnb=" + fnbHidesReprint
                        + ", cancel=" + touchCancelReturnsCounter + ", menu=" + menuOk + ", factory=" + factoryOk));
            });
        }

        private static Rectangle[] SnapshotRightButtonBounds(TouchLineEditDialog dlg)
        {
            return new[]
            {
                dlg.PriceButtonForTest.Bounds,
                dlg.TransferButtonForTest.Bounds,
                dlg.SetQtyButtonForTest.Bounds,
                dlg.NoteButtonForTest.Bounds,
                dlg.DiscountButtonForTest.Bounds,
                dlg.CancelButtonForTest.Bounds
            };
        }

        private static MenuModel BuildStubMenuModel(bool includeServiceOrder)
        {
            var model = new MenuModel();
            var ops = new MenuNode { Id = "ops", Title = "Hoạt động", RawName = "HOẠT ĐỘNG" };
            if (includeServiceOrder)
                ops.Children.Add(new MenuNode { Id = ServiceOrderView.MenuId, Title = "Sử dụng dịch vụ", RawName = "Sử dụng dịch vụ", Action = MenuAction.OpenTab });
            model.Roots.Add(ops);
            model.Roots.Add(new MenuNode { Id = "hr", Title = "Nhân sự", RawName = "NHÂN SỰ" });
            return model;
        }
    }
}
