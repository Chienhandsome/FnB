using System;
using System.Collections.Generic;
using System.IO;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void MilkTeaRepositoryAndServiceTests(string sourceDb)
        {
            WithClonedMilkTeaDb(sourceDb, "repo", (db, tempDir) =>
            {
                string tag = "STMT-" + Guid.NewGuid().ToString("N").Substring(0, 6);
                string idSizeM = DbHelper.NewId();
                string idSizeL = DbHelper.NewId();
                string idSizeM2 = DbHelper.NewId();
                string idSizeStopped = DbHelper.NewId();
                string idSizeLocked = DbHelper.NewId();
                string idTopPearl = DbHelper.NewId();
                string idTopJelly = DbHelper.NewId();
                string idTopStopped = DbHelper.NewId();
                string idTopLocked = DbHelper.NewId();
                string idMat = DbHelper.NewId();
                string idRecipe = DbHelper.NewId();
                string unitId = DbHelper.Read(db, conn =>
                    DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30")));

                var adminSession = new UserSession
                {
                    UserId = "selftest-mt-admin",
                    UserName = "mt_admin",
                    DisplayName = "Admin MT",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                var viewOnlyPerms = new FunctionPermissions(false);
                viewOnlyPerms.Add("fn-mh", MilkTeaConstants.FunctionName, RoleModes.View);
                var viewOnlySession = new UserSession
                {
                    UserId = "selftest-mt-view",
                    UserName = "mt_view",
                    DisplayName = "View MT",
                    IsAdmin = false,
                    DatabasePath = db,
                    Permissions = viewOnlyPerms
                };

                // 1. Tiêu chí E1 & đọc khi chưa có tệp phụ: trả rỗng, KHÔNG tạo tệp _TRASUA.FDB.
                string freshDb = Path.Combine(tempDir, "FRESH.FDB");
                var freshRepo = new MilkTeaRepository(freshDb);
                var fnbSvc = new MilkTeaService(freshDb, isMilkTeaEnabled: false);
                bool emptyNoFile = !MilkTeaStore.Exists(freshDb)
                    && freshRepo.LoadProducts().Count == 0
                    && freshRepo.LoadOptionGroups().Count == 0
                    && freshRepo.LoadOptions().Count == 0
                    && freshRepo.LoadToppings().Count == 0
                    && fnbSvc.LoadProducts().Count == 0
                    && fnbSvc.LoadToppings().Count == 0
                    && !MilkTeaStore.Exists(freshDb);
                Check("Trà sữa [E1 / Store]: chưa có tệp phụ hoặc bản FnB đọc trả rỗng và không tạo tệp _TRASUA.FDB",
                    emptyNoFile, SingleLine("exists=" + MilkTeaStore.Exists(freshDb)));

                // 2. Seed mặt hàng mẫu vào bản sao CSDL trong thư mục tạm (TAMKHOA = 30 như app ghi).
                InsertSampleMainItem(db, idMat, unitId, tag + "-NL", "Đường cát " + tag, 1000m, 30, 0);
                InsertSampleMainItem(db, idSizeM, unitId, tag + "-M", "Trà sữa M " + tag, 30000m, 30, 0);
                InsertSampleMainItem(db, idSizeL, unitId, tag + "-L", "Trà sữa L " + tag, 38000m, 30, 0);
                InsertSampleMainItem(db, idSizeM2, unitId, tag + "-M2", "Trà đào M " + tag, 32000m, 30, 0);
                InsertSampleMainItem(db, idSizeStopped, unitId, tag + "-STOP", "Trà ngưng " + tag, 35000m, -30, 0);
                InsertSampleMainItem(db, idSizeLocked, unitId, tag + "-LOCK", "Trà tạm khóa " + tag, 36000m, 30, 30);
                InsertSampleMainItem(db, idTopPearl, unitId, tag + "-TC", "Trân châu " + tag, 5000m, 30, 0);
                InsertSampleMainItem(db, idTopJelly, unitId, tag + "-TD", "Thạch dừa " + tag, 5000m, 30, 0);
                InsertSampleMainItem(db, idTopStopped, unitId, tag + "-TSTOP", "Topping ngưng " + tag, 6000m, -30, 0);
                InsertSampleMainItem(db, idTopLocked, unitId, tag + "-TLOCK", "Topping hết " + tag, 7000m, 30, 30);
                BookingExec(db,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) " +
                    "VALUES (@I, 30, 'selftest', CURRENT_TIMESTAMP, @P, 1, @M)",
                    "@I", idRecipe, "@P", idSizeM, "@M", idMat);

                var svc = new MilkTeaService(db, isMilkTeaEnabled: true);
                var repo = new MilkTeaRepository(db);

                // 3. Lần ghi đầu tạo sẵn đường 0/30/50/70/100% (mặc định 100%) và đá Không đá/Ít đá/Đá thường (mặc định Đá thường), cả 2 bắt buộc.
                string topErr;
                bool savedTops = svc.SaveToppings(new List<MilkTeaTopping>
                {
                    new MilkTeaTopping { ProductId = idTopPearl, MaxPerCup = 3 },
                    new MilkTeaTopping { ProductId = idTopJelly, MaxPerCup = 2 },
                    new MilkTeaTopping { ProductId = idTopStopped, MaxPerCup = 3 },
                    new MilkTeaTopping { ProductId = idTopLocked, MaxPerCup = 3 }
                }, out topErr, adminSession);

                List<MilkTeaOptionGroup> seededGroups = svc.LoadOptionGroups();
                List<MilkTeaOption> seededOpts = svc.LoadOptions();
                List<MilkTeaOption> sugars = seededOpts.FindAll(o => o.Group == MilkTeaOptionGroupKind.Sugar);
                List<MilkTeaOption> ices = seededOpts.FindAll(o => o.Group == MilkTeaOptionGroupKind.Ice);
                bool seedOk = savedTops && MilkTeaStore.Exists(db)
                    && seededGroups.Count == 2
                    && seededGroups.TrueForAll(g => g.IsRequired)
                    && sugars.Count == 5 && sugars.Exists(o => o.Name == "100%" && o.IsDefault)
                    && ices.Count == 3 && ices.Exists(o => o.Name == "Đá thường" && o.IsDefault);
                Check("Trà sữa [Store]: lần ghi đầu tạo tệp phụ và tự tạo 5 mức đường (mặc định 100%), 3 mức đá (mặc định Đá thường), đều bắt buộc",
                    seedOk, SingleLine("sugars=" + sugars.Count + ", ices=" + ices.Count + ", err=" + (topErr ?? "")));

                // 4. Lưu món gốc cùng size và topping trong 1 giao dịch; kiểm nạp trực tiếp tên/giá/trạng thái từ DMATHANG & cảnh báo thiếu định lượng.
                string prod1Name = "Trà sữa gốc " + tag;
                MilkTeaProductSaveResult save1 = svc.SaveProduct(new MilkTeaProduct
                {
                    Name = prod1Name,
                    UsesSugar = true,
                    UsesIce = true,
                    Sizes = new List<MilkTeaSize>
                    {
                        new MilkTeaSize { ProductId = idSizeM, SizeName = "M", IsDefault = true },
                        new MilkTeaSize { ProductId = idSizeL, SizeName = "L" },
                        new MilkTeaSize { ProductId = idSizeStopped, SizeName = "Ngừng" },
                        new MilkTeaSize { ProductId = idSizeLocked, SizeName = "Hết" }
                    },
                    ToppingProductIds = new List<string> { idTopPearl, idTopJelly, idTopStopped, idTopLocked }
                }, adminSession);

                BookingExec(db, "UPDATE DMATHANG SET GIABAN = 39000 WHERE ID = @I", "@I", idSizeL);
                MilkTeaCatalogSnapshot saleCatalog = repo.LoadCatalog(forSale: true);
                MilkTeaProduct sale1 = saleCatalog.Products.Find(p => p.Id == save1.SavedId);
                List<MilkTeaTopping> saleTops = saleCatalog.Toppings;
                MilkTeaSize loadedL = sale1 != null ? sale1.Sizes.Find(s => s.ProductId == idSizeL) : null;
                MilkTeaSize loadedLockedSz = sale1 != null ? sale1.Sizes.Find(s => s.ProductId == idSizeLocked) : null;
                MilkTeaTopping loadedLockedTop = saleTops.Find(t => t.ProductId == idTopLocked);
                bool liveStatusOk = save1.Ok
                    && save1.Warnings.Count >= 1
                    && sale1 != null
                    && loadedL != null && loadedL.Price == 39000m && !loadedL.HasRecipe
                    && sale1.Sizes.Find(s => s.ProductId == idSizeM).HasRecipe
                    && sale1.Sizes.Find(s => s.ProductId == idSizeStopped) == null
                    && loadedLockedSz != null && loadedLockedSz.IsOutOfStock
                    && saleTops.Find(t => t.ProductId == idTopStopped) == null
                    && loadedLockedTop != null && loadedLockedTop.IsOutOfStock;
                Check("Trà sữa [Repository]: nạp tên/giá/trạng thái trực tiếp từ DMATHANG, ẩn STATUS != 30 khi bán, giữ TAMKHOA=1 kèm cờ Hết, báo thiếu định lượng",
                    liveStatusOk, SingleLine("ok=" + save1.Ok + ", warn=" + save1.Warnings.Count + ", priceL=" + (loadedL != null ? loadedL.Price : -1m)));

                // 5. Kiểm quy tắc trước khi lưu ở MilkTeaService + quyền Danh mục mặt hàng.
                MilkTeaProductSaveResult errEmpty = svc.SaveProduct(new MilkTeaProduct { Name = "  ", Sizes = new List<MilkTeaSize> { new MilkTeaSize { ProductId = idSizeM2, SizeName = "M" } } }, adminSession);
                MilkTeaProductSaveResult errDupName = svc.SaveProduct(new MilkTeaProduct { Name = prod1Name, Sizes = new List<MilkTeaSize> { new MilkTeaSize { ProductId = idSizeM2, SizeName = "M" } } }, adminSession);
                MilkTeaProductSaveResult errNoSize = svc.SaveProduct(new MilkTeaProduct { Name = "Món rỗng " + tag }, adminSession);
                MilkTeaProductSaveResult errDupSize = svc.SaveProduct(new MilkTeaProduct
                {
                    Name = "Món trùng size " + tag,
                    Sizes = new List<MilkTeaSize>
                    {
                        new MilkTeaSize { ProductId = idSizeM2, SizeName = "M" },
                        new MilkTeaSize { ProductId = idMat, SizeName = "m" }
                    }
                }, adminSession);
                MilkTeaProductSaveResult errOwned = svc.SaveProduct(new MilkTeaProduct
                {
                    Name = "Món lấy trùng hàng " + tag,
                    Sizes = new List<MilkTeaSize> { new MilkTeaSize { ProductId = idSizeM, SizeName = "M" } }
                }, adminSession);
                MilkTeaProductSaveResult errSizeIsTop = svc.SaveProduct(new MilkTeaProduct
                {
                    Name = "Món lấy topping làm size " + tag,
                    Sizes = new List<MilkTeaSize> { new MilkTeaSize { ProductId = idTopPearl, SizeName = "M" } }
                }, adminSession);
                string topConflictErr;
                bool topIsSizeBlocked = !svc.SaveToppings(new List<MilkTeaTopping>
                {
                    new MilkTeaTopping { ProductId = idTopPearl, MaxPerCup = 3 },
                    new MilkTeaTopping { ProductId = idSizeM, MaxPerCup = 3 }
                }, out topConflictErr, adminSession);
                MilkTeaProductSaveResult errPerm = svc.SaveProduct(new MilkTeaProduct
                {
                    Name = "Không quyền " + tag,
                    Sizes = new List<MilkTeaSize> { new MilkTeaSize { ProductId = idSizeM2, SizeName = "M" } }
                }, viewOnlySession);

                Check("Trà sữa [Service kiểm hợp lệ & quyền]: chặn tên trống, tên trùng, không size, trùng tên size, mặt hàng thuộc món khác (nêu tên món), trùng size/topping hai chiều, chặn khi thiếu quyền",
                    !errEmpty.Ok && !errDupName.Ok && !errNoSize.Ok && !errDupSize.Ok
                    && !errOwned.Ok && (errOwned.ErrorMessage ?? "").Contains(prod1Name)
                    && !errSizeIsTop.Ok && topIsSizeBlocked && (topConflictErr ?? "").Contains(prod1Name)
                    && !errPerm.Ok,
                    SingleLine("ownedErr=" + (errOwned.ErrorMessage ?? "") + ", topErr=" + (topConflictErr ?? "")));

                // 6. Lưu món 2, sắp thứ tự, chép cách khai báo sang món khác, sao lưu/phục hồi tệp phụ (F1), xóa món.
                string prod2Name = "Trà đào " + tag;
                MilkTeaProductSaveResult save2 = svc.SaveProduct(new MilkTeaProduct
                {
                    Name = prod2Name,
                    UsesSugar = false,
                    UsesIce = false,
                    Sizes = new List<MilkTeaSize> { new MilkTeaSize { ProductId = idSizeM2, SizeName = "M", IsDefault = true } },
                    ToppingProductIds = new List<string>()
                }, adminSession);

                string moveErr;
                bool moved = svc.MoveProduct(save2.SavedId, -1, out moveErr, adminSession);
                List<MilkTeaProduct> afterMove = svc.LoadProducts(forSale: false);
                int idx2 = afterMove.FindIndex(p => p.Id == save2.SavedId);
                int idx1 = afterMove.FindIndex(p => p.Id == save1.SavedId);

                string copyErr;
                int copied = svc.CopyConfigToProducts(save1.SavedId, new[] { save2.SavedId }, out copyErr, adminSession);
                MilkTeaProduct reloaded2 = svc.LoadProduct(save2.SavedId);
                bool copyOk = copied == 1 && copyErr == null && reloaded2 != null
                    && reloaded2.UsesSugar && reloaded2.UsesIce
                    && reloaded2.ToppingProductIds.Contains(idTopPearl)
                    && reloaded2.ToppingProductIds.Contains(idTopJelly);

                var bakRepo = new DatabaseBackupRepository();
                string mainBak = Path.Combine(tempDir, "test-mt.gbk");
                string restoredMain = Path.Combine(tempDir, "RESTORED.FDB");
                string bakMsg = MilkTeaBackupCompanion.Backup(bakRepo, db, mainBak);
                string resMsg = MilkTeaBackupCompanion.Restore(bakRepo, mainBak, restoredMain);
                bool backupFileExists = File.Exists(MilkTeaStore.BackupPathFor(mainBak));
                bool restoredExists = MilkTeaStore.Exists(restoredMain);
                int restoredMonCount = 0;
                if (restoredExists)
                {
                    restoredMonCount = DbHelper.Read(MilkTeaStore.PathFor(restoredMain), conn =>
                        DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM TS_MON WHERE ID = @I", "@I", save1.SavedId)));
                }

                int auditCount = DbHelper.Read(db, conn =>
                    DbHelper.Int(DbHelper.Scalar(conn, null,
                        "SELECT COUNT(*) FROM TLUUVET WHERE FUNCTIONNAME = @F AND BAN = @B",
                        "@F", AuditText.FuncMilkTea, "@B", prod1Name)));

                string delErr = svc.DeleteProduct(save2.SavedId, adminSession);
                bool deletedOk = delErr == null && svc.LoadProduct(save2.SavedId) == null;

                Check("Trà sữa [F1 / Service CRUD]: sắp thứ tự, chép cách khai báo, sao lưu/phục hồi _TRASUA.FDB, ghi lưu vết và xóa món hoạt động đúng",
                    save2.Ok && moved && idx2 >= 0 && idx1 >= 0 && idx2 < idx1
                    && copyOk && backupFileExists && restoredExists && restoredMonCount == 1
                    && auditCount > 0 && deletedOk,
                    SingleLine("move=" + moved + ", copy=" + copyOk + ", bak=" + (bakMsg ?? "") + ", res=" + (resMsg ?? "") + ", audit=" + auditCount));
            });
        }

        private static void InsertSampleMainItem(string db, string id, string unitId, string code, string name, decimal price, int status, int tamKhoa)
        {
            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, TAMKHOA, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @C, @N, @U, '0', @P, 0, 0, @S, @T, 'selftest', CURRENT_TIMESTAMP)",
                "@I", id, "@C", code, "@N", name, "@U", unitId, "@P", price, "@S", status, "@T", tamKhoa);
        }
    }
}
