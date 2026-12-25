using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>
        /// Kiểm thử tự động Kivaro Trà Sữa đợt 2B trên bản sao lưu + phục hồi CSDL vào thư mục tạm:
        /// B1, B2, B3, B4, B6, B7, C1, C2, C3 theo docs/specs/kivaro-tra-sua/nghiem-thu.md.
        /// </summary>
        private static void MilkTeaOrderTests(string sourceDb)
        {
            WithClonedMilkTeaDb(sourceDb, "orders", (db, tempDir) =>
            {
                ConfigureOrderTestConfig(db);
                string tag = "MTO-" + Guid.NewGuid().ToString("N").Substring(0, 6);
                string storeId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30")));
                string unitId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30")));
                string drinkGroupId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null,
                        "SELECT FIRST 1 ID FROM DNHOMMATHANG WHERE STATUS = 30 AND COALESCE(DLOAIDOID, '1') = '1'")));

                // Kho chặn âm kho (CHOPHEPAMKHO = 0), 2 khu vực (giá 1 và giá 2), 4 bàn.
                string whId = DbHelper.NewId();
                string area1Id = DbHelper.NewId();
                string area2Id = DbHelper.NewId();
                string tb1Id = DbHelper.NewId();
                string tb2Id = DbHelper.NewId();
                string tb3Id = DbHelper.NewId();
                string tb4Id = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, CHOPHEPAMKHO, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 30, @S, 0, 'selftest', CURRENT_TIMESTAMP)",
                    "@I", whId, "@N", "Kho MT " + tag, "@S", storeId);
                InsertOrderTestArea(db, area1Id, "KV1 " + tag, whId, "1");
                InsertOrderTestArea(db, area2Id, "KV2 " + tag, whId, "2");
                InsertOrderTestTable(db, tb1Id, "B1-" + tag, area1Id);
                InsertOrderTestTable(db, tb2Id, "B2-" + tag, area1Id);
                InsertOrderTestTable(db, tb3Id, "B3-" + tag, area1Id);
                InsertOrderTestTable(db, tb4Id, "B4-" + tag, area2Id);

                // Nguyên liệu & mặt hàng: Trà (NL), Bột trân châu (NL), Size M (pha chế), Size L (pha chế),
                // Trân châu (pha chế có định lượng), Thạch dừa (kiêm vật tư trừ thẳng tồn), Combo thường (loại 4), Món thường (loại 0).
                string idTeaMat = DbHelper.NewId();
                string idPearlMat = DbHelper.NewId();
                string idSizeM = DbHelper.NewId();
                string idSizeL = DbHelper.NewId();
                string idTopPearl = DbHelper.NewId();
                string idTopJelly = DbHelper.NewId();
                string idCombo = DbHelper.NewId();
                string idNormal = DbHelper.NewId();

                InsertOrderTestItem(db, idTeaMat, unitId, drinkGroupId, "2", tag + "-TRA", "Trà đen " + tag, 0m, 0m, 12000m);
                InsertOrderTestItem(db, idPearlMat, unitId, drinkGroupId, "2", tag + "-BTC", "Bột trân châu " + tag, 0m, 0m, 1500m);
                InsertOrderTestItem(db, idSizeM, unitId, drinkGroupId, "1", tag + "-M", "Trà sữa M " + tag, 30000m, 34000m, 10000m);
                InsertOrderTestItem(db, idSizeL, unitId, drinkGroupId, "1", tag + "-L", "Trà sữa L " + tag, 38000m, 42000m, 12000m);
                InsertOrderTestItem(db, idTopPearl, unitId, drinkGroupId, "1", tag + "-TC", "Trân châu " + tag, 5000m, 6000m, 1500m);
                InsertOrderTestItem(db, idTopJelly, unitId, drinkGroupId, "0", tag + "-TD", "Thạch dừa " + tag, 5000m, 6000m, 2000m);
                InsertOrderTestItem(db, idCombo, unitId, drinkGroupId, "4", tag + "-CB", "Combo thường " + tag, 45000m, 45000m, 13500m);
                InsertOrderTestItem(db, idNormal, unitId, drinkGroupId, "0", tag + "-NM", "Bánh quy " + tag, 20000m, 20000m, 8000m);

                // Định lượng: Size M = 0.8 Trà; Size L = 1 Trà; Trân châu = 1 Bột TC; Combo = 1 Size L + 1 Thạch dừa.
                InsertOrderTestRecipe(db, idSizeM, idTeaMat, 0.8m);
                InsertOrderTestRecipe(db, idSizeL, idTeaMat, 1m);
                InsertOrderTestRecipe(db, idTopPearl, idPearlMat, 1m);
                InsertOrderTestRecipe(db, idCombo, idSizeL, 1m);
                InsertOrderTestRecipe(db, idCombo, idTopJelly, 1m);

                // Tồn đầu (LOAI = 97) ngày đầu tháng theo giờ máy chủ CSDL: Trà=100 (12,000), Bột TC=100 (1,500), Thạch dừa=3 (2,000), Bánh quy=50 (8,000).
                DateTime serverDate = DbHelper.Read(db, conn => InvoiceNumberRepository.GetServerTimestamp(conn, null)).Date;
                DateTime openDate = new DateTime(serverDate.Year, serverDate.Month, 1);
                string openOrderId = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, @D, @W, @S, 'selftest', CURRENT_TIMESTAMP)",
                    "@I", openOrderId, "@N", "TONDAU-" + tag, "@D", openDate, "@W", whId, "@S", storeId);
                InsertOpeningStockLine(db, openOrderId, whId, unitId, idTeaMat, "Trà đen " + tag, 100m, 12000m);
                InsertOpeningStockLine(db, openOrderId, whId, unitId, idPearlMat, "Bột trân châu " + tag, 100m, 1500m);
                InsertOpeningStockLine(db, openOrderId, whId, unitId, idTopJelly, "Thạch dừa " + tag, 3m, 2000m);
                InsertOpeningStockLine(db, openOrderId, whId, unitId, idNormal, "Bánh quy " + tag, 50m, 8000m);

                // Khai báo món trà sữa vào _TRASUA.FDB của bản sao tạm.
                var admin = new UserSession
                {
                    UserId = "selftest-mto-admin",
                    UserName = "mto_admin",
                    DisplayName = "Admin MTO",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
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
                    UsesSugar = true,
                    UsesIce = true,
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
                MilkTeaOption sugar100 = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Sugar && o.Name == "100%");
                MilkTeaOption iceLess = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.Name == "Ít đá");
                MilkTeaOption iceNorm = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.Name == "Đá thường");

                var ts = new TableService(admin);

                // ---------------- B1: giá ly 48,000 (không tin giá UI), 3 ly = 144,000, giảm 10% bill = 129,600, giá vốn = 15,000.
                ServiceOpResult open1 = ts.OpenTable(tb1Id);
                string bill1Id = open1.Bill.Id;
                var fakePriceSizeL = new MilkTeaSize { ProductId = idSizeL, SizeName = "L", Price = 1m };
                var fakePricePearl = new MilkTeaTopping { ProductId = idTopPearl, ProductName = "Giả", Price = 1m };
                ServiceOpResult addB1 = ts.AddCup(bill1Id, tb1Id, new MilkTeaCupChoice
                {
                    Product = mtProd,
                    Size = fakePriceSizeL,
                    SugarOption = sugar50,
                    IceOption = iceLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = fakePricePearl, Quantity = 2 } },
                    CustomerNote = "ít ngọt",
                    CupCount = 3m
                });
                ServiceOpResult discB1 = ts.UpdateBillFinancials(bill1Id, tb1Id, 10m, 0m, false, 0m, 0m, false, 0m, admin);
                ServiceOrderLine cupB1 = discB1.Bill.Lines.Find(l => !l.IsComboChild && l.ProductId == idSizeL);
                List<ServiceOrderLine> topsB1 = MilkTeaLineRules.ToppingsOf(cupB1, discB1.Bill.Lines);
                bool b1Ok = addB1.Ok && discB1.Ok && cupB1 != null
                    && cupB1.UnitPrice == 48000m && cupB1.Amount == 144000m && cupB1.CostPrice == 15000m
                    && discB1.Bill.TienHang == 144000m && discB1.Bill.TienGiamGia == 14400m && discB1.Bill.TongCong == 129600m
                    && topsB1.Count == 1 && topsB1[0].UnitPrice == 0m && topsB1[0].CostPrice == 0m
                    && topsB1[0].ComboQty == 2m && topsB1[0].Quantity == 6m && string.IsNullOrEmpty(topsB1[0].Note);
                Check("Trà sữa [B1]: ly L 38,000 + Trân châu 5,000x2 = 48,000 (không tin giá UI), 3 ly = 144,000, giảm 10% còn 129,600, vốn 15,000",
                    b1Ok, SingleLine("unit=" + (cupB1 != null ? cupB1.UnitPrice : -1m) + ", total=" + discB1.Bill.TongCong + ", cost=" + (cupB1 != null ? cupB1.CostPrice : -1m)));

                // ---------------- B2: gộp/tách dòng, món thường không gộp vào ly có topping, LoadCupChoice & EditCup.
                ServiceOpResult open2 = ts.OpenTable(tb2Id);
                string bill2Id = open2.Bill.Id;
                var baseChoice = new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szL, SugarOption = sugar50, IceOption = iceLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topPearl, Quantity = 2 } },
                    CustomerNote = "mang về", CupCount = 1m
                };
                ServiceOpResult m1 = ts.AddCup(bill2Id, tb2Id, baseChoice);
                ServiceOpResult m2 = ts.AddCup(bill2Id, tb2Id, baseChoice); // giống hệt -> gộp thành 2 ly
                var diffSugar = new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szL, SugarOption = sugar100, IceOption = iceLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topPearl, Quantity = 2 } },
                    CustomerNote = "mang về", CupCount = 1m
                };
                var diffTopQty = new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szL, SugarOption = sugar50, IceOption = iceLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topPearl, Quantity = 1 } },
                    CustomerNote = "mang về", CupCount = 1m
                };
                ServiceOpResult m3 = ts.AddCup(bill2Id, tb2Id, diffSugar);
                ServiceOpResult m4 = ts.AddCup(bill2Id, tb2Id, diffTopQty);
                ServiceOrderLine m2Cup = m2.Bill.Lines.Find(l => !l.IsComboChild && !l.IsMaterialExport);
                ServiceOpResult mNorm = ts.AddItem(bill2Id, tb2Id, idSizeL, 1m, 48000m, null, null, m2Cup.Note);
                List<ServiceOrderLine> b2Parents = mNorm.Bill.Lines.FindAll(l => !l.IsComboChild && !l.IsMaterialExport);
                ServiceOrderLine mergedCup = b2Parents.Find(l => l.Id == m2Cup.Id);
                List<ServiceOrderLine> mergedChildren = MilkTeaLineRules.ToppingsOf(mergedCup, mNorm.Bill.Lines);
                MilkTeaCupChoice loadedChoice = ts.LoadCupChoice(mergedCup, mNorm.Bill.Lines);
                // Sửa ly giữ Id, ComboId, giảm giá dòng, đổi size/topping/ghi chú.
                ts.ChangeLineDiscount(bill2Id, tb2Id, mergedCup.Id, 10m, 0m, false, admin);
                ServiceOpResult editedRes = ts.EditCup(bill2Id, tb2Id, mergedCup.Id, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szM, SugarOption = sugar100, IceOption = iceNorm,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topPearl, Quantity = 1 } },
                    CustomerNote = "ít bọt", CupCount = 2m
                }, admin);
                ServiceOrderLine editedCup = editedRes.Bill.Lines.Find(l => l.Id == mergedCup.Id);
                List<ServiceOrderLine> editedTops = MilkTeaLineRules.ToppingsOf(editedCup, editedRes.Bill.Lines);
                bool b2Ok = m1.Ok && m2.Ok && m3.Ok && m4.Ok && mNorm.Ok && editedRes.Ok
                    && b2Parents.Count == 4
                    && mergedCup.Quantity == 2m && mergedChildren.Count == 1 && mergedChildren[0].Quantity == 4m
                    && loadedChoice != null && loadedChoice.Size.ProductId == idSizeL
                    && loadedChoice.SugarOption != null && loadedChoice.SugarOption.Name == "50%"
                    && loadedChoice.IceOption != null && loadedChoice.IceOption.Name == "Ít đá"
                    && loadedChoice.Toppings.Count == 1 && loadedChoice.Toppings[0].Quantity == 2
                    && loadedChoice.CustomerNote == "mang về"
                    && editedCup != null && editedCup.ComboId == mergedCup.ComboId && editedCup.DiscountRate == 10m
                    && editedCup.ProductId == idSizeM && editedCup.UnitPrice == 35000m && editedCup.CostPrice == 11500m
                    && editedTops.Count == 1 && editedTops[0].ComboQty == 1m && editedTops[0].Quantity == 2m;
                Check("Trà sữa [B2]: gộp ly giống hệt, tách ly khác đường/topping, món thường không gộp vào ly, LoadCupChoice & EditCup giữ Id/ComboId/CK",
                    b2Ok, SingleLine("parents=" + b2Parents.Count + ", note=" + (loadedChoice != null ? loadedChoice.CustomerNote : "") + ", editPrice=" + (editedCup != null ? editedCup.UnitPrice : -1m)));

                // ---------------- B3: tăng 1 -> 3, giảm -> 2, xóa: topping đi theo đúng.
                ServiceOpResult open3 = ts.OpenTable(tb3Id);
                string bill3Id = open3.Bill.Id;
                ServiceOpResult b3Add = ts.AddCup(bill3Id, tb3Id, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szL, SugarOption = sugar50, IceOption = iceLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topPearl, Quantity = 2 } },
                    CupCount = 1m
                });
                string b3LineId = b3Add.Bill.Lines.Find(l => !l.IsComboChild).Id;
                ServiceOpResult b3Inc = ts.IncreaseLineQty(bill3Id, tb3Id, b3LineId, 2m); // 1 -> 3
                ServiceOrderLine b3Cup3 = b3Inc.Bill.Lines.Find(l => l.Id == b3LineId);
                decimal b3TopAt3 = MilkTeaLineRules.ToppingsOf(b3Cup3, b3Inc.Bill.Lines)[0].Quantity;
                ServiceOpResult b3Red = ts.ReduceLineQty(bill3Id, tb3Id, b3LineId, 1m, false, admin); // 3 -> 2
                ServiceOrderLine b3Cup2 = b3Red.Bill.Lines.Find(l => l.Id == b3LineId);
                decimal b3TopAt2 = MilkTeaLineRules.ToppingsOf(b3Cup2, b3Red.Bill.Lines)[0].Quantity;
                ServiceOpResult b3Del = ts.DeleteLine(bill3Id, tb3Id, b3LineId, "Hủy test", admin);
                Check("Trà sữa [B3]: tăng 1->3, giảm 3->2 và xóa ly cập nhật/xóa đúng số topping con",
                    b3Inc.Ok && b3Red.Ok && b3Del.Ok && b3TopAt3 == 6m && b3TopAt2 == 4m && b3Del.Bill.Lines.Count == 0,
                    SingleLine("at3=" + b3TopAt3 + ", at2=" + b3TopAt2 + ", afterDel=" + b3Del.Bill.Lines.Count));

                // ---------------- B4: chuyển một phần, tách bàn, đổi bàn khác giá khu vực, trả ly (một phần rồi mở lại).
                // Đưa bill1 về 0% giảm để so tiền sạch (3 ly L + 2x Trân châu = 144,000), ghi nhận đã in bếp 3 ly để kiểm TINCHEBIEN.
                ts.UpdateBillFinancials(bill1Id, tb1Id, 0m, 0m, false, 0m, 0m, false, 0m, admin);
                ServiceOrderHeader b1Pre = ts.LoadBill(bill1Id);
                ServiceOrderLine b1Cup = b1Pre.Lines.Find(l => !l.IsComboChild && l.ProductId == idSizeL);
                InsertKitchenPrintedRow(db, bill1Id, b1Cup.ItemName, b1Cup.Note, 3m, unitId, b1Cup.UnitPrice);

                // Chuyển 1/3 ly từ bill1 -> bill3 (đang trống dòng trên tb3).
                TableTransferResult trRes = ts.TransferItem(new TransferItemRequest
                {
                    SourceBillId = bill1Id, SourceTableId = tb1Id, TargetTableId = tb3Id,
                    LineId = b1Cup.Id, TransferQty = 1m
                }, admin);
                ServiceOrderLine trSrcCup = trRes.SourceBill.Lines.Find(l => !l.IsComboChild);
                ServiceOrderLine trDstCup = trRes.TargetBill.Lines.Find(l => !l.IsComboChild);
                decimal trSrcKitchen = DbHelper.Read(db, conn => ServiceOrderRepository.GetPrintedKitchenQtyByNoteIn(conn, null, bill1Id, b1Cup.ItemName, b1Cup.Note));
                decimal trDstKitchen = DbHelper.Read(db, conn => ServiceOrderRepository.GetPrintedKitchenQtyByNoteIn(conn, null, bill3Id, b1Cup.ItemName, b1Cup.Note));
                decimal trChildKitchen = DbHelper.Read(db, conn => ServiceOrderRepository.GetPrintedKitchenQtyIn(conn, null, bill3Id, topPearl.ProductName));

                // Tách 1/2 ly còn lại trên bill1 sang bàn trống tb4 (khu vực 2, giá khu vực khác!).
                TableTransferResult spRes = ts.SplitTable(new SplitTableRequest
                {
                    SourceBillId = bill1Id, SourceTableId = tb1Id, TargetTableId = tb4Id,
                    Lines = new List<SplitLinePick> { new SplitLinePick { LineId = trSrcCup.Id, Quantity = 1m } }
                }, admin);
                ServiceOrderLine spDstCup = spRes.TargetBill.Lines.Find(l => !l.IsComboChild);

                // Đổi bàn bill3 từ KV1 (giá 1: 38k + 5k*2 = 48k) sang bàn trống thuộc KV2 (giá 2: 42k + 6k*2 = 54k)!
                // Giải phóng tb4 bằng cách gộp tb4 về tb1 trước rồi chuyển bill3 sang tb4.
                TableTransferResult mgRes = ts.MergeTable(new MergeTableRequest
                {
                    SourceBillId = spRes.TargetBillId, SourceTableId = tb4Id, TargetTableId = tb1Id
                }, admin);
                TableTransferResult mvRes = ts.MoveTable(new MoveTableRequest
                {
                    SourceBillId = bill3Id, SourceTableId = tb3Id, TargetTableId = tb4Id
                }, admin);
                ServiceOrderLine mvCup = mvRes.TargetBill.Lines.Find(l => !l.IsComboChild);

                // Trả ly trên bill1 (hiện có 2 ly L + Trân châu x2, giá 48,000): trả 1 ly, mở lại phải còn 1 ly được trả.
                ServiceOrderHeader b1ForRet = ts.LoadBill(bill1Id);
                List<ReturnableItemRow> retGroups1 = ReturnItemRules.BuildReturnableGroups(b1ForRet.Lines);
                ReturnableItemRow cupRetGroup = retGroups1.Find(g => g.ProductId == idSizeL);
                bool retNameHasTop = cupRetGroup != null && cupRetGroup.DisplayName.Contains(" + " + topPearl.ProductName + " x2");
                cupRetGroup.ReturnQty = 1m;
                ServiceOpResult retRes = ts.ReturnItems(bill1Id, tb1Id, new List<ReturnableItemRow> { cupRetGroup }, admin);
                ServiceOrderLine negCup = retRes.Bill.Lines.Find(l => !l.IsComboChild && l.Quantity == -1m);
                List<ServiceOrderLine> negTops = MilkTeaLineRules.ToppingsOf(negCup, retRes.Bill.Lines);
                List<ReturnableItemRow> retGroups2 = ReturnItemRules.BuildReturnableGroups(retRes.Bill.Lines);
                ReturnableItemRow cupRetGroupAfter = retGroups2.Find(g => g.ProductId == idSizeL);

                bool b4Ok = trRes.Ok && spRes.Ok && mgRes.Ok && mvRes.Ok && retRes.Ok
                    && trSrcCup.Quantity == 2m && MilkTeaLineRules.ToppingsOf(trSrcCup, trRes.SourceBill.Lines)[0].Quantity == 4m
                    && trDstCup.Quantity == 1m && MilkTeaLineRules.ToppingsOf(trDstCup, trRes.TargetBill.Lines)[0].Quantity == 2m
                    && trSrcKitchen == 2m && trDstKitchen == 1m && trChildKitchen == 0m
                    && spDstCup != null && spDstCup.Quantity == 1m && MilkTeaLineRules.ToppingsOf(spDstCup, spRes.TargetBill.Lines)[0].Quantity == 2m
                    && mvCup != null && mvCup.UnitPrice == 54000m && mvRes.TargetBill.TongCong == 54000m
                    && retNameHasTop && negCup != null && negTops.Count == 1 && negTops[0].Quantity == -2m && negTops[0].ComboQty == 2m
                    && cupRetGroupAfter != null && cupRetGroupAfter.OrderQty == 1m;
                Check("Trà sữa [B4]: chuyển 1 phần (bếp/KDS tính 1 ly), tách bàn, gộp bàn, đổi bàn khác giá khu vực (54,000), trả ly âm cả topping & mở lại còn đúng SL",
                    b4Ok, SingleLine("trK=" + trSrcKitchen + "/" + trDstKitchen + ", mvPrice=" + (mvCup != null ? mvCup.UnitPrice : -1m) + ", remRet=" + (cupRetGroupAfter != null ? cupRetGroupAfter.OrderQty : -1m)));

                // ---------------- B6: lỗi giữa chừng khi thêm ly không để lại ly thiếu topping trong CSDL.
                int linesBeforeB6 = ts.LoadBill(bill3Id).Lines.Count;
                bool b6Threw = false;
                try
                {
                    ts.AddCup(bill3Id, tb4Id, new MilkTeaCupChoice
                    {
                        Product = mtProd, Size = szM, SugarOption = sugar50, IceOption = iceLess,
                        Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topPearl, Quantity = 2 } },
                        CupCount = 1m
                    }, delegate { throw new InvalidOperationException("SimB6Rollback"); });
                }
                catch (InvalidOperationException)
                {
                    b6Threw = true;
                }
                int linesAfterB6 = ts.LoadBill(bill3Id).Lines.Count;
                Check("Trà sữa [B6]: lỗi giữa chừng khi thêm ly rollback sạch, không để lại ly thiếu topping trong CSDL",
                    b6Threw && linesBeforeB6 == linesAfterB6, SingleLine("threw=" + b6Threw + ", before=" + linesBeforeB6 + ", after=" + linesAfterB6));

                // ---------------- B7: ly M 50% đường đã gửi bếp vs ly M 100% đường chưa gửi; user không có quyền xóa sau in bếp.
                var limitedPerms = new FunctionPermissions(false);
                limitedPerms.Add(ServiceOrderConstants.FuncXoaGiamMon, "Xóa giảm món", RoleModes.Edit);
                var limitedUser = new UserSession
                {
                    UserId = "selftest-mto-staff",
                    UserName = "mto_staff",
                    DisplayName = "Staff MTO",
                    IsAdmin = false,
                    DatabasePath = db,
                    Permissions = limitedPerms
                };
                ServiceOpResult b7Add50 = ts.AddCup(bill3Id, tb4Id, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szM, SugarOption = sugar50, IceOption = iceLess, CupCount = 1m
                });
                ServiceOpResult b7Add100 = ts.AddCup(bill3Id, tb4Id, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szM, SugarOption = sugar100, IceOption = iceLess, CupCount = 1m
                });
                ServiceOrderLine line50 = b7Add100.Ok && b7Add100.Bill != null
                    ? b7Add100.Bill.Lines.Find(l => l.ProductId == idSizeM && (l.Note ?? "").Contains("50%"))
                    : null;
                ServiceOrderLine line100 = b7Add100.Ok && b7Add100.Bill != null
                    ? b7Add100.Bill.Lines.Find(l => l.ProductId == idSizeM && (l.Note ?? "").Contains("100%"))
                    : null;
                if (line50 != null)
                    InsertKitchenPrintedRow(db, bill3Id, line50.ItemName, line50.Note, 1m, unitId, line50.UnitPrice);

                ServiceOpResult delPrinted = line50 != null ? ts.DeleteLine(bill3Id, tb4Id, line50.Id, "", limitedUser) : ServiceOpResult.Fail("missing");
                ServiceOpResult editPrintedBlocked = line50 != null
                    ? ts.EditCup(bill3Id, tb4Id, line50.Id, new MilkTeaCupChoice
                    {
                        Product = mtProd, Size = szL, SugarOption = sugar50, IceOption = iceLess, CupCount = 1m
                    }, limitedUser)
                    : ServiceOpResult.Fail("missing");
                ServiceOpResult delUnprinted = line100 != null ? ts.DeleteLine(bill3Id, tb4Id, line100.Id, "", limitedUser) : ServiceOpResult.Fail("missing");
                Check("Trà sữa [B7]: ly M 50% đường đã gửi bếp bị chặn xóa/sửa với tài khoản thiếu quyền; ly M 100% đường chưa gửi xóa được",
                    b7Add50.Ok && b7Add100.Ok && line50 != null && line100 != null
                    && !delPrinted.Ok && !editPrintedBlocked.Ok && delUnprinted.Ok,
                    SingleLine("del50=" + delPrinted.Ok + ", edit50=" + editPrintedBlocked.Ok + ", del100=" + delUnprinted.Ok));

                // ---------------- C2: kho chặn âm, Thạch dừa tồn 3 -> gọi 2 ly x 2 phần bị chặn và báo tên topping; Increase/SetLineQty cũng chặn.
                ServiceOpResult c2Over = ts.AddCup(bill3Id, tb4Id, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szM, SugarOption = sugar100, IceOption = iceNorm,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topJelly, Quantity = 2 } },
                    CupCount = 2m
                });
                ServiceOpResult c2Ok1 = ts.AddCup(bill3Id, tb4Id, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szM, SugarOption = sugar100, IceOption = iceNorm,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topJelly, Quantity = 2 } },
                    CupCount = 1m
                });
                ServiceOrderLine c2Line = c2Ok1.Bill.Lines.Find(l => !l.IsComboChild && l.ProductId == idSizeM && MilkTeaLineRules.IsCupWithToppings(l, c2Ok1.Bill.Lines));
                ServiceOpResult c2IncBlocked = ts.IncreaseLineQty(bill3Id, tb4Id, c2Line.Id, 1m);
                ServiceOpResult c2SetBlocked = ts.SetLineQty(bill3Id, tb4Id, c2Line.Id, 2m, admin);
                Check("Trà sữa [C2]: kho chặn âm, topping tồn 3 -> chặn AddCup/IncreaseLineQty/SetLineQty vượt tồn và câu báo có tên topping",
                    !c2Over.Ok && (c2Over.ErrorMessage ?? "").Contains(topJelly.ProductName)
                    && c2Ok1.Ok
                    && !c2IncBlocked.Ok && (c2IncBlocked.ErrorMessage ?? "").Contains(topJelly.ProductName)
                    && !c2SetBlocked.Ok && (c2SetBlocked.ErrorMessage ?? "").Contains(topJelly.ProductName),
                    SingleLine("addErr=" + (c2Over.ErrorMessage ?? "") + ", incErr=" + (c2IncBlocked.ErrorMessage ?? "")));

                // ---------------- C1 & C3: thanh toán 2 ly L + 2x Trân châu + 1 combo thường + 1 món thường -> kiểm xuất định lượng (C1) và Tính lại giá vốn (C3).
                // Giải phóng tb3 (hiện đang trống) và mở bill mới sạch cho C1 + C3.
                ServiceOpResult openC = ts.OpenTable(tb3Id);
                string billCId = openC.Bill.Id;
                ServiceOpResult addCupC = ts.AddCup(billCId, tb3Id, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = szL, SugarOption = sugar50, IceOption = iceLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topPearl, Quantity = 2 } },
                    CupCount = 2m
                });
                ServiceOpResult addComboC = ts.AddItem(billCId, tb3Id, idCombo, 1m);
                ServiceOpResult addNormalC = ts.AddItem(billCId, tb3Id, idNormal, 1m);
                decimal billCTotal = addNormalC.Bill.TongCong;
                PaymentExecutionResult payC = ts.ExecutePayment(new PaymentRequest
                {
                    PrimaryBillId = billCId, PrimaryTableId = tb3Id, CashTendered = billCTotal
                }, admin);

                // C1: kiểm dòng XUATVATTU = 30 cho Trà đen (2 từ ly L + 1 từ combo = 3) và Bột trân châu (4 từ 2 ly x 2 Trân châu = 4).
                decimal teaExported = ReadMaterialExportQty(db, billCId, idTeaMat);
                decimal pearlExported = ReadMaterialExportQty(db, billCId, idPearlMat);
                Check("Trà sữa [C1]: thanh toán 2 ly L x 2 Trân châu (+1 combo) trừ đúng định lượng Trà (2+1=3) và Bột trân châu (4)",
                    addCupC.Ok && addComboC.Ok && addNormalC.Ok && payC.Ok && teaExported == 3m && pearlExported == 4m,
                    SingleLine("pay=" + payC.Ok + ", tea=" + teaExported + ", pearl=" + pearlExported + ", err=" + (payC.ErrorMessage ?? "")));

                // C3: vốn ly = 15,000; cố tình ghi sai GIAVON rồi chạy CostRecalcService.Run -> ly phải về 15,000, combo thường & món thường đúng luật cũ.
                ServiceOrderLine cupLineC = addNormalC.Bill.Lines.Find(l => !l.IsComboChild && l.ProductId == idSizeL);
                ServiceOrderLine comboLineC = addNormalC.Bill.Lines.Find(l => !l.IsComboChild && l.ProductId == idCombo);
                ServiceOrderLine normalLineC = addNormalC.Bill.Lines.Find(l => !l.IsComboChild && l.ProductId == idNormal);
                decimal cupCostInitial = ReadLineCost(db, cupLineC.Id);
                BookingExec(db, "UPDATE TDONHANGCHITIET SET GIAVON = 1000 WHERE ID IN (@A, @B, @C)",
                    "@A", cupLineC.Id, "@B", comboLineC.Id, "@C", normalLineC.Id);
                CostRecalcResult recalc = new CostRecalcService(admin).Run(null);
                decimal cupCostAfter = ReadLineCost(db, cupLineC.Id);
                decimal comboCostAfter = ReadLineCost(db, comboLineC.Id);
                decimal normalCostAfter = ReadLineCost(db, normalLineC.Id);
                decimal sizeProductCostAfter = DbHelper.Read(db, conn =>
                    DbHelper.Dec(DbHelper.Scalar(conn, null, "SELECT COALESCE(GIAVON, 0) FROM DMATHANG WHERE ID = @I", "@I", idSizeL)));
                // Combo thường = 1 Size L (12,000) + 1 Thạch dừa (2,000) = 14,000; Món thường = 8,000; Size L trên DMATHANG = 12,000.
                Check("Trà sữa [C3]: vốn ly 15,000, Tính lại giá vốn xong ly vẫn 15,000 (size 12,000 + topping 1,500x2), combo thường (14,000) và món thường (8,000) không đổi",
                    recalc.Ok && cupCostInitial == 15000m && cupCostAfter == 15000m
                    && sizeProductCostAfter == 12000m && comboCostAfter == 14000m && normalCostAfter == 8000m,
                    SingleLine("init=" + cupCostInitial + ", after=" + cupCostAfter + ", sizeP=" + sizeProductCostAfter + ", combo=" + comboCostAfter + ", norm=" + normalCostAfter));

                // ---------------- Chặn Combo/ComboOpen trong EditCup và AddCup (giữ nguyên dòng con của combo).
                ServiceOpResult addCombo2 = ts.AddItem(bill2Id, tb2Id, idCombo, 1m);
                ServiceOrderLine combo2Line = addCombo2.Ok && addCombo2.Bill != null
                    ? addCombo2.Bill.Lines.Find(l => !l.IsComboChild && l.ProductId == idCombo)
                    : null;
                int combo2ChildrenBefore = combo2Line != null
                    ? addCombo2.Bill.Lines.FindAll(l => string.Equals(l.ComboParentId, combo2Line.ComboId, StringComparison.Ordinal)).Count
                    : -1;
                ServiceOpResult editComboBlocked = combo2Line != null
                    ? ts.EditCup(bill2Id, tb2Id, combo2Line.Id, new MilkTeaCupChoice
                    {
                        Product = mtProd, Size = szM, SugarOption = sugar50, IceOption = iceLess, CupCount = 1m
                    }, admin)
                    : ServiceOpResult.Fail("missing");
                ServiceOrderHeader bill2After = ts.LoadBill(bill2Id);
                int combo2ChildrenAfter = combo2Line != null && bill2After != null
                    ? bill2After.Lines.FindAll(l => string.Equals(l.ComboParentId, combo2Line.ComboId, StringComparison.Ordinal)).Count
                    : -1;
                var comboSize = new MilkTeaSize { ProductId = idCombo, SizeName = "CB", Price = 45000m, IsAvailable = true };
                ServiceOpResult addComboSizeBlocked = ts.AddCup(bill2Id, tb2Id, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = comboSize, SugarOption = sugar50, IceOption = iceLess, CupCount = 1m
                });
                ServiceOpResult editComboSizeBlocked = ts.EditCup(bill2Id, tb2Id, editedCup.Id, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = comboSize, SugarOption = sugar50, IceOption = iceLess, CupCount = 1m
                }, admin);
                Check("Trà sữa [B-ComboGuard]: EditCup từ chối dòng combo và giữ nguyên số dòng con; AddCup và EditCup từ chối size là combo",
                    addCombo2.Ok && combo2Line != null && combo2ChildrenBefore == 2 && combo2ChildrenAfter == 2
                    && !editComboBlocked.Ok && editComboBlocked.ErrorMessage == "Dòng này là combo, không sửa được bằng hộp chọn ly."
                    && !addComboSizeBlocked.Ok && addComboSizeBlocked.ErrorMessage == "Size không được là combo."
                    && !editComboSizeBlocked.Ok && editComboSizeBlocked.ErrorMessage == "Size không được là combo.",
                    SingleLine("chBefore=" + combo2ChildrenBefore + ", chAfter=" + combo2ChildrenAfter
                        + ", editCombo=" + (editComboBlocked.ErrorMessage ?? "")
                        + ", addSize=" + (addComboSizeBlocked.ErrorMessage ?? "")));
            });
        }
    }
}
