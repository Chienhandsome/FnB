using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Services.ServerMode;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>
        /// Kiểm thử vòng 8 (nối trà sữa vào các tệp dùng chung):
        /// - Giá trị ServerInstaller &amp; AppBrand đúng từng ký tự (A1/A3).
        /// - Phiếu bếp &amp; KDS bỏ dòng con topping, giữ dòng con combo thường; gọi thêm ly chỉ ra phần mới (D1/D2).
        /// - Hóa đơn in: tách InCongGop theo NOTE, TENHANG kèm NOTE, bỏ topping khỏi ComboChild, giữ nguyên tổng tiền,
        ///   DBAN_NAME đơn tại quầy và bản FnB (tham số false) ra y hệt trước (B5/§8).
        /// </summary>
        private static void MilkTeaMergeTests(string sourceDb)
        {
            MilkTeaMergeServerBrandTests();
            MilkTeaMergeKitchenAndInvoiceTests(sourceDb);
            MilkTeaMergeBackupSampleAndUiTests(sourceDb);
        }

        private static void MilkTeaMergeServerBrandTests()
        {
            bool isMt = MilkTeaService.IsMilkTeaEdition;
            string expService = isMt ? "KivaroTraSuaServer" : "KivaroFnBServer";
            string expFirewall = isMt ? "Kivaro Tra Sua - May chu du lieu" : "Kivaro FnB - May chu du lieu";
            string expFolderTail = isMt ? "\\Kivaro Tra Sua Server" : "\\Kivaro FnB Server";
            string expIpc = isMt ? "KIVAROTRASUA" : "KIVAROFNB";
            string expPipe = isMt ? "kivarotrasua" : "kivarofnb";
            string expInstance = isMt ? "KivaroTraSua" : "KivaroFnB";
            string expDisplay = isMt ? "Kivaro Tra Sua - Du lieu" : "Kivaro FnB - Du lieu";
            string expDesc = isMt
                ? "Phuc vu du lieu Kivaro Tra Sua cho cac may trong quan."
                : "Phuc vu du lieu Kivaro FnB cho cac may trong quan.";
            int expPairingPort = isMt ? 3066 : 3065;
            string expProductCode = isMt ? "KIVARO-TRASUA" : "KIVARO-FNB";

            bool ok = ServerInstaller.ServiceName == expService
                && ServerInstaller.FirewallRuleName == expFirewall
                && ServerInstaller.InstallDirectory.EndsWith(expFolderTail, StringComparison.Ordinal)
                && ServerInstaller.IpcName == expIpc
                && ServerInstaller.RemotePipeName == expPipe
                && ServerInstaller.ServiceInstanceName == expInstance
                && ServerInstaller.ServiceDisplayName == expDisplay
                && ServerInstaller.ServiceDescription == expDesc
                && AppBrand.PairingPort == expPairingPort
                && AppBrand.ProductCode == expProductCode
                && ServerInstaller.FirstPort == 3055
                && ServerInstaller.LastPort == 3064;

            Check("Trà sữa [A1/A3 Vòng 8 - ServerInstaller & AppBrand]: tên dịch vụ, tường lửa, thư mục, IPC, pipe, -s, DisplayName, mô tả và cổng ghép khớp từng ký tự",
                ok,
                SingleLine("svc=" + ServerInstaller.ServiceName + ", fw=" + ServerInstaller.FirewallRuleName
                    + ", ipc=" + ServerInstaller.IpcName + ", pipe=" + ServerInstaller.RemotePipeName
                    + ", port=" + AppBrand.PairingPort));
        }

        private static void MilkTeaMergeKitchenAndInvoiceTests(string sourceDb)
        {
            WithClonedMilkTeaDb(sourceDb, "merge-ki", (db, tempDir) =>
            {
                ConfigureOrderTestConfig(db);
                string tag = "M8KI-" + Guid.NewGuid().ToString("N").Substring(0, 6);
                string storeId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30")));
                string unitId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30")));
                string drinkGroupId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null,
                        "SELECT FIRST 1 ID FROM DNHOMMATHANG WHERE STATUS = 30 AND COALESCE(DLOAIDOID, '1') = '1'")));

                string whId = DbHelper.NewId();
                string areaId = DbHelper.NewId();
                string tableId = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, CHOPHEPAMKHO, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 30, @S, 30, 'selftest', CURRENT_TIMESTAMP)",
                    "@I", whId, "@N", "Kho M8 " + tag, "@S", storeId);
                InsertOrderTestArea(db, areaId, "KV M8 " + tag, whId, "1");
                InsertOrderTestTable(db, tableId, "BanM8-" + tag, areaId);

                EnsureCounterAreaWithSeats(db, whId, 3);

                string idSizeL = DbHelper.NewId();
                string idTopPearl = DbHelper.NewId();
                string idCombo = DbHelper.NewId();
                string idComboChild = DbHelper.NewId();

                InsertOrderTestItem(db, idSizeL, unitId, drinkGroupId, "1", tag + "-L", "Trà sữa L " + tag, 38000m, 42000m, 12000m);
                InsertOrderTestItem(db, idTopPearl, unitId, drinkGroupId, "0", tag + "-TC", "Trân châu " + tag, 5000m, 6000m, 1500m);
                InsertOrderTestItem(db, idComboChild, unitId, drinkGroupId, "0", tag + "-CK", "Khoai tây " + tag, 15000m, 15000m, 5000m);
                InsertOrderTestItem(db, idCombo, unitId, drinkGroupId, "4", tag + "-CB", "Combo gà " + tag, 60000m, 60000m, 20000m);
                InsertOrderTestRecipe(db, idCombo, idComboChild, 1m);

                var admin = new UserSession
                {
                    UserId = "st-m8-admin",
                    UserName = "m8_admin",
                    DisplayName = "Admin M8",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true),
                    CurrentStore = new StoreRecord { Id = storeId, Name = "CH1", DefaultWarehouseId = whId },
                    CurrentWarehouseId = whId
                };
                AppSession.Current = admin;
                KitchenStationCache.Invalidate();

                var stSvc = new KitchenStationService(db);
                string stErr;
                string stId = stSvc.SaveStation(new KitchenStation
                {
                    Name = "Quầy M8 " + tag,
                    PrinterName = "PRN-M8",
                    Copies = 1,
                    Active = true,
                    DisplayMode = KitchenDisplayMode.PaperAndScreen
                }, out stErr);
                stSvc.SaveGroupSetting(drinkGroupId, stId, null);

                var mtSvc = new MilkTeaService(db, isMilkTeaEnabled: true);
                string topErr;
                mtSvc.SaveToppings(new List<MilkTeaTopping>
                {
                    new MilkTeaTopping { ProductId = idTopPearl, MaxPerCup = 3 }
                }, out topErr, admin);
                MilkTeaProductSaveResult pRes = mtSvc.SaveProduct(new MilkTeaProduct
                {
                    Name = "Trà sữa M8 " + tag,
                    UsesSugar = true,
                    UsesIce = true,
                    Sizes = new List<MilkTeaSize>
                    {
                        new MilkTeaSize { ProductId = idSizeL, SizeName = "L", IsDefault = true }
                    },
                    ToppingProductIds = new List<string> { idTopPearl }
                }, admin);

                MilkTeaCatalogSnapshot cat = mtSvc.LoadCatalog(forSale: false);
                MilkTeaProduct mtProd = cat.Products.Find(p => p.Id == pRes.SavedId);
                MilkTeaSize szL = mtProd.Sizes[0];
                MilkTeaTopping topPearl = cat.Toppings[0];
                MilkTeaOption s50 = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Sugar && o.Name == "50%");
                MilkTeaOption s100 = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Sugar && o.Name == "100%");
                MilkTeaOption iLess = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.Name == "Ít đá");
                MilkTeaOption iNorm = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.Name == "Đá thường");

                var ts = new TableService(admin);

                // ---------------- 1. D2 & D1: Phiếu bếp & KDS bỏ dòng con topping, giữ dòng con combo thường; gọi thêm ly chỉ ra phần mới.
                ServiceOpResult openReg = ts.OpenTable(tableId);
                string regBillId = openReg.Bill.Id;
                ts.AddCup(regBillId, tableId, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szL, SugarOption = s50, IceOption = iLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topPearl, Quantity = 2 } },
                    CupCount = 2m
                });
                ts.AddItem(regBillId, tableId, idCombo, 1m);

                ts.MilkTeaPrintOverrideForTest = true;
                List<KitchenPendingItem> pendingMt = ts.LoadKitchenPendingItems(regBillId);
                KitchenPrintPlan planMt = ts.BuildKitchenPrintPlan(regBillId, new[] { "PRN-M8" }, "");

                bool mtExcludesTopKeepsCombo = planMt.Ok && planMt.Batches.Count == 1
                    && pendingMt.Count == 2
                    && pendingMt.Exists(x => x.ProductId == idSizeL && x.Quantity == 2m)
                    && pendingMt.Exists(x => x.ProductId == idComboChild && x.Quantity == 1m)
                    && !pendingMt.Exists(x => x.ProductId == idTopPearl)
                    && planMt.Batches[0].Items.Count == 2
                    && !planMt.Batches[0].Items.Exists(x => x.ProductId == idTopPearl);

                ts.MilkTeaPrintOverrideForTest = false;
                List<KitchenPendingItem> pendingFnb = ts.LoadKitchenPendingItems(regBillId);
                bool fnbUnchanged = pendingFnb.Exists(x => x.ProductId == idTopPearl && x.Quantity == 4m);

                ts.MilkTeaPrintOverrideForTest = true;
                var fakePaper = new FakeKitchenPaperOutput();
                var coord = new KitchenPrintCoordinator { MilkTeaLabelsEnabledOverrideForTest = true };
                bool sentOk = coord.ExecuteBatches(null, null, ts, db, admin, planMt, false, fakePaper, null, null);
                int kdsToppingRows = DbHelper.Read(KitchenStationStore.PathFor(db), conn =>
                    DbHelper.Int(DbHelper.Scalar(conn, null,
                        "SELECT COUNT(*) FROM TR_KDS_MON WHERE TDONHANGID = @B AND DMATHANGID = @M",
                        "@B", regBillId, "@M", idTopPearl)));
                int kdsTotalRows = CountKdsRows(db, regBillId);
                int tinRowsAfterSend = CountRowsByColumn(db, "TINCHEBIEN", "TDONHANGID", regBillId);
                List<KitchenPendingItem> pendingAfterSend = ts.LoadKitchenPendingItems(regBillId);

                // Gọi thêm 1 ly giống hệt sau khi đã gửi bếp: chỉ ra đúng 1 ly mới, không ra topping hay combo cũ.
                ts.AddCup(regBillId, tableId, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szL, SugarOption = s50, IceOption = iLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topPearl, Quantity = 2 } },
                    CupCount = 1m
                });
                List<KitchenPendingItem> pendingAfterAdd = ts.LoadKitchenPendingItems(regBillId);
                KitchenPrintPlan planAfterAdd = ts.BuildKitchenPrintPlan(regBillId, new[] { "PRN-M8" }, "");
                bool incrementalOk = sentOk
                    && kdsToppingRows == 0 && kdsTotalRows == 2 && tinRowsAfterSend == 2
                    && pendingAfterSend.Count == 0
                    && pendingAfterAdd.Count == 1
                    && pendingAfterAdd[0].ProductId == idSizeL && pendingAfterAdd[0].Quantity == 1m
                    && planAfterAdd.Ok && planAfterAdd.Batches.Count == 1
                    && planAfterAdd.Batches[0].Items.Count == 1
                    && planAfterAdd.Batches[0].Items[0].Quantity == 1m;

                Check("Trà sữa [D2 Vòng 8 - Phiếu bếp & KDS]: bản trà sữa bỏ dòng con topping nhưng giữ dòng con combo thường; bản FnB giữ như cũ",
                    mtExcludesTopKeepsCombo && fnbUnchanged && kdsToppingRows == 0 && kdsTotalRows == 2,
                    SingleLine("mtCnt=" + pendingMt.Count + ", fnbHasTop=" + fnbUnchanged + ", kdsTop=" + kdsToppingRows + ", kdsTot=" + kdsTotalRows));

                Check("Trà sữa [D1/D2 Vòng 8 - Gửi bếp thêm ly]: không lệch TINCHEBIEN, gọi thêm 1 ly sau khi đã gửi chỉ ra đúng 1 ly mới",
                    incrementalOk,
                    SingleLine("sent=" + sentOk + ", afterSend=" + pendingAfterSend.Count + ", afterAdd=" + pendingAfterAdd.Count
                        + ", qty=" + (pendingAfterAdd.Count > 0 ? pendingAfterAdd[0].Quantity : -1m)));

                // ---------------- 2. B5 / §8: Hóa đơn in (hai ly cùng tên cùng giá khác NOTE -> 2 dòng InCongGop, TENHANG có NOTE, không topping ở ComboChild, tổng tiền giữ nguyên, DBAN_NAME đơn quầy, FnB giữ y cũ).
                ServiceOpResult openCounter = ts.OpenCounterOrderWithItem(new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szL, SugarOption = s50, IceOption = iLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topPearl, Quantity = 2 } },
                    CupCount = 1m
                });
                string ctrBillId = openCounter.Bill.Id;
                string ctrTableId = openCounter.Bill.TableId;
                ts.AddCup(ctrBillId, ctrTableId, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szL, SugarOption = s100, IceOption = iNorm,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topPearl, Quantity = 2 } },
                    CupCount = 1m
                });
                ts.AddItem(ctrBillId, ctrTableId, idCombo, 1m);

                ts.MilkTeaPrintOverrideForTest = true;
                ServiceInvoicePrintDocument docMt = ts.LoadInvoiceForPrint(ctrBillId);
                ServiceInvoicePrintDocument docRegMt = ts.LoadInvoiceForPrint(regBillId);
                ts.MilkTeaPrintOverrideForTest = false;
                ServiceInvoicePrintDocument docFnb = ts.LoadInvoiceForPrint(ctrBillId);

                decimal expectedTienHang = 48000m + 48000m + 60000m;
                string expectedCounterTitle = TableService.FormatCounterOrderTitle(docMt.BillName);

                bool mtInvoiceOk;
                bool fnbInvoiceOk;
                bool dbanCounterOk;
                using (PrintJobData jobMt = SalesInvoicePrintDataBuilder.Build(docMt, new CompanyPrintInfo(), new InvoicePrintBuildOptions { IsMilkTea = true }))
                using (PrintJobData jobRegMt = SalesInvoicePrintDataBuilder.Build(docRegMt, new CompanyPrintInfo(), new InvoicePrintBuildOptions { IsMilkTea = true }))
                using (PrintJobData jobFnb = SalesInvoicePrintDataBuilder.Build(docFnb, new CompanyPrintInfo(), new InvoicePrintBuildOptions { IsMilkTea = false }))
                {
                    DataTable mtTable0 = jobMt.DataSet.Tables["Table0"];
                    DataTable mtChild = jobMt.DataSet.Tables["ComboChild"];
                    DataTable mtGop = jobMt.DataSet.Tables["InCongGop"];

                    int mtCupGopRows = 0;
                    bool mtGopHas50 = false, mtGopHas100 = false;
                    decimal mtGopSum = 0m;
                    foreach (DataRow r in mtGop.Rows)
                    {
                        string ten = Convert.ToString(r["TENHANG"] ?? "");
                        mtGopSum += Convert.ToDecimal(r["THANHTIEN"]);
                        if (ten.IndexOf("Trà sữa L " + tag, StringComparison.Ordinal) >= 0)
                        {
                            mtCupGopRows++;
                            if (ten.Contains(Environment.NewLine) && ten.Contains("50% đường") && ten.Contains("Trân châu"))
                                mtGopHas50 = true;
                            if (ten.Contains(Environment.NewLine) && ten.Contains("100% đường") && ten.Contains("Trân châu"))
                                mtGopHas100 = true;
                        }
                    }

                    bool mtTable0HasNote = false;
                    decimal mtTable0Sum = 0m;
                    foreach (DataRow r in mtTable0.Rows)
                    {
                        mtTable0Sum += Convert.ToDecimal(r["THANHTIEN"]);
                        string ten = Convert.ToString(r["TENHANG"] ?? "");
                        if (ten.Contains(Environment.NewLine) && ten.Contains("50% đường"))
                            mtTable0HasNote = true;
                    }

                    bool mtChildHasComboOnly = mtChild.Rows.Count == 1
                        && string.Equals(Convert.ToString(mtChild.Rows[0]["DMATHANGID"]), idComboChild, StringComparison.Ordinal);

                    mtInvoiceOk = mtCupGopRows == 2 && mtGopHas50 && mtGopHas100
                        && mtTable0HasNote && mtChildHasComboOnly
                        && mtGopSum == expectedTienHang && mtTable0Sum == expectedTienHang
                        && Convert.ToDecimal(jobMt.Parameters["TONGCONG"]) == expectedTienHang;

                    dbanCounterOk = string.Equals(Convert.ToString(jobMt.Parameters["DBAN_NAME"]), expectedCounterTitle, StringComparison.Ordinal)
                        && string.Equals(Convert.ToString(jobRegMt.Parameters["DBAN_NAME"]), "BanM8-" + tag, StringComparison.Ordinal)
                        && string.Equals(Convert.ToString(jobFnb.Parameters["DBAN_NAME"]), docFnb.TableName, StringComparison.Ordinal);

                    DataTable fnbTable0 = jobFnb.DataSet.Tables["Table0"];
                    DataTable fnbChild = jobFnb.DataSet.Tables["ComboChild"];
                    DataTable fnbGop = jobFnb.DataSet.Tables["InCongGop"];
                    int fnbCupGopRows = 0;
                    decimal fnbCupGopQty = 0m;
                    bool fnbNoNewlineInName = true;
                    foreach (DataRow r in fnbGop.Rows)
                    {
                        string ten = Convert.ToString(r["TENHANG"] ?? "");
                        if (ten.Contains(Environment.NewLine))
                            fnbNoNewlineInName = false;
                        if (ten == "Trà sữa L " + tag)
                        {
                            fnbCupGopRows++;
                            fnbCupGopQty += Convert.ToDecimal(r["SOLUONG"]);
                        }
                    }
                    foreach (DataRow r in fnbTable0.Rows)
                    {
                        if (Convert.ToString(r["TENHANG"] ?? "").Contains(Environment.NewLine))
                            fnbNoNewlineInName = false;
                    }
                    fnbInvoiceOk = fnbCupGopRows == 1 && fnbCupGopQty == 2m
                        && fnbNoNewlineInName
                        && fnbChild.Rows.Count == 3; // 2 dòng topping + 1 dòng con combo như cũ
                }

                Check("Trà sữa [B5/§8 Vòng 8 - Hóa đơn in]: hai ly cùng giá khác NOTE tách 2 dòng InCongGop, TENHANG có NOTE, bỏ topping khỏi ComboChild, tổng tiền giữ nguyên và bản FnB giữ y cũ",
                    mtInvoiceOk && fnbInvoiceOk,
                    SingleLine("mt=" + mtInvoiceOk + ", fnb=" + fnbInvoiceOk));

                Check("Trà sữa [§8 Vòng 8 - DBAN_NAME đơn quầy]: đơn tại quầy bản trà sữa hiện 'Đơn #NNN', bàn thường giữ tên bàn, bản FnB giữ tên bàn gốc",
                    dbanCounterOk,
                    SingleLine("expectedCounter=" + expectedCounterTitle + ", rawTable=" + docFnb.TableName));
            });
        }

        private static void EnsureCounterAreaWithSeats(string db, string whId, int seatCount)
        {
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
            for (int i = 1; i <= seatCount; i++)
                InsertOrderTestTable(db, DbHelper.NewId(), "Quầy " + i.ToString("00", CultureInfo.InvariantCulture), MilkTeaConstants.CounterAreaId);
        }
    }
}
