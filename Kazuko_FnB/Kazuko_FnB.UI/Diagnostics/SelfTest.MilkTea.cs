using System;
using System.Collections.Generic;
using System.IO;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>
        /// Kiểm thử tự động Kivaro Trà Sữa đợt 2A: lớp tính giá/ghi chú/CupKey (tệp này)
        /// và dữ liệu (_TRASUA.FDB), MilkTeaService, sao lưu/phục hồi (SelfTest.MilkTea.Repo.cs).
        /// </summary>
        private static void MilkTeaTests(string db)
        {
            MilkTeaCalculatorTests();
            MilkTeaRepositoryAndServiceTests(db);
            MilkTeaOrderTests(db);
            MilkTeaDialogTests(db);
            MilkTeaLabelTests(db);
            MilkTeaCounterTests(db);
            MilkTeaCounterUiTests(db);
            MilkTeaMergeTests(db);
        }

        /// <summary>
        /// Sao lưu rồi phục hồi CSDL nguồn vào thư mục tạm độc lập để mọi ca trà sữa chạy sạch,
        /// không đụng CSDL gốc hay tệp phụ _TRASUA.FDB thật, và luôn dọn thư mục tạm ở finally.
        /// </summary>
        private static void WithClonedMilkTeaDb(string sourceDb, string label, Action<string, string> run)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "kazuko-mt-" + label + "-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string gbkPath = Path.Combine(tempDir, "source.gbk");
            string clonedDb = Path.Combine(tempDir, "MT_" + label.ToUpperInvariant() + ".FDB");
            UserSession prevSession = AppSession.Current;
            try
            {
                var bakRepo = new DatabaseBackupRepository();
                bakRepo.Backup(sourceDb, gbkPath);
                bakRepo.Restore(gbkPath, clonedDb, overwrite: false);
                run(clonedDb, tempDir);
            }
            finally
            {
                AppSession.Current = prevSession;
                try { SystemConfig.Reload(sourceDb); } catch { }
                try { FbConnection.ClearAllPools(); } catch { }
                try { MilkTeaStore.ResetUpgradeCache(clonedDb); } catch { }
                try
                {
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }
                catch { }
            }
        }

        private static void MilkTeaCalculatorTests()
        {
            var sizeM = new MilkTeaSize { ProductId = "SZ-M", SizeName = "M", Price = 30000m, IsAvailable = true, IsOutOfStock = false };
            var sizeL = new MilkTeaSize { ProductId = "SZ-L", SizeName = "L", Price = 38000m, IsAvailable = true, IsOutOfStock = false };
            var sizeOut = new MilkTeaSize { ProductId = "SZ-OUT", SizeName = "XL", Price = 42000m, IsAvailable = true, IsOutOfStock = true };

            var sugar50 = new MilkTeaOption { Id = "S50", Group = MilkTeaOptionGroupKind.Sugar, Name = "50%" };
            var sugar100 = new MilkTeaOption { Id = "S100", Group = MilkTeaOptionGroupKind.Sugar, Name = "100%" };
            var sugarWord = new MilkTeaOption { Id = "SLESS", Group = MilkTeaOptionGroupKind.Sugar, Name = "Ít đường" };
            var iceLess = new MilkTeaOption { Id = "ILESS", Group = MilkTeaOptionGroupKind.Ice, Name = "Ít đá" };
            var iceNormal = new MilkTeaOption { Id = "INORM", Group = MilkTeaOptionGroupKind.Ice, Name = "Đá thường" };

            var pearl = new MilkTeaTopping { ProductId = "T-PEARL", ProductName = "Trân châu", Price = 5000m, SortOrder = 1, MaxPerCup = 3 };
            var jelly = new MilkTeaTopping { ProductId = "T-JELLY", ProductName = "Thạch dừa", Price = 5000m, SortOrder = 2, MaxPerCup = 2 };
            var pudding = new MilkTeaTopping { ProductId = "T-PUD", ProductName = "Pudding", Price = 7000m, SortOrder = 3, MaxPerCup = 3 };
            var topOut = new MilkTeaTopping { ProductId = "T-OUT", ProductName = "Kem cheese", Price = 8000m, SortOrder = 4, MaxPerCup = 3, IsOutOfStock = true };

            var product = new MilkTeaProduct
            {
                Id = "MT-1",
                Name = "Trà sữa truyền thống",
                UsesSugar = true,
                UsesIce = true,
                Sizes = new List<MilkTeaSize> { sizeM, sizeL, sizeOut },
                ToppingProductIds = new List<string> { "T-PEARL", "T-JELLY", "T-OUT" }
            };
            List<MilkTeaOptionGroup> groups = MilkTeaStore.BuildDefaultOptionGroups();

            // Tiêu chí B1: ly 38,000 + trân châu 5,000 x 2 = 48,000; 3 ly = 144,000.
            var choiceB1 = new MilkTeaCupChoice
            {
                Product = product,
                Size = sizeL,
                SugarOption = sugar50,
                IceOption = iceLess,
                Toppings = new List<MilkTeaToppingChoice>
                {
                    new MilkTeaToppingChoice { Topping = pearl, Quantity = 2 }
                },
                CupCount = 3m
            };
            MilkTeaCupSummary sumB1 = MilkTeaCupCalculator.Evaluate(choiceB1, groups);
            Check("Trà sữa [B1]: ly L 38,000 + trân châu 5,000 x 2 = 48,000, 3 ly = 144,000 (decimal không làm tròn thêm)",
                sumB1.IsValid && sumB1.UnitPrice == 48000m && sumB1.LineTotal == 144000m,
                SingleLine("unit=" + sumB1.UnitPrice + ", line=" + sumB1.LineTotal + ", err=" + (sumB1.ErrorMessage ?? "")));

            // Kiểm lựa chọn: thiếu size, thiếu đường, thiếu đá, size hết, topping hết, quá MaxPerCup, topping không thuộc món, số ly <= 0.
            MilkTeaCupValidationResult vNoSize = MilkTeaCupCalculator.Validate(
                new MilkTeaCupChoice { Product = product, SugarOption = sugar50, IceOption = iceLess, CupCount = 1m }, groups);
            MilkTeaCupValidationResult vNoSugar = MilkTeaCupCalculator.Validate(
                new MilkTeaCupChoice { Product = product, Size = sizeL, IceOption = iceLess, CupCount = 1m }, groups);
            MilkTeaCupValidationResult vNoIce = MilkTeaCupCalculator.Validate(
                new MilkTeaCupChoice { Product = product, Size = sizeL, SugarOption = sugar50, CupCount = 1m }, groups);
            var optionalGroups = new List<MilkTeaOptionGroup>
            {
                new MilkTeaOptionGroup { Group = MilkTeaOptionGroupKind.Sugar, Name = "Đường", IsRequired = false },
                new MilkTeaOptionGroup { Group = MilkTeaOptionGroupKind.Ice, Name = "Đá", IsRequired = false }
            };
            MilkTeaCupValidationResult vOptPass = MilkTeaCupCalculator.Validate(
                new MilkTeaCupChoice { Product = product, Size = sizeL, CupCount = 1m }, optionalGroups);
            MilkTeaCupValidationResult vSizeOut = MilkTeaCupCalculator.Validate(
                new MilkTeaCupChoice { Product = product, Size = sizeOut, SugarOption = sugar50, IceOption = iceLess, CupCount = 1m }, groups);
            MilkTeaCupValidationResult vTopOut = MilkTeaCupCalculator.Validate(
                new MilkTeaCupChoice
                {
                    Product = product, Size = sizeL, SugarOption = sugar50, IceOption = iceLess, CupCount = 1m,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topOut, Quantity = 1 } }
                }, groups);
            MilkTeaCupValidationResult vOverMax = MilkTeaCupCalculator.Validate(
                new MilkTeaCupChoice
                {
                    Product = product, Size = sizeL, SugarOption = sugar50, IceOption = iceLess, CupCount = 1m,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = jelly, Quantity = 3 } }
                }, groups);
            MilkTeaCupValidationResult vNotInProduct = MilkTeaCupCalculator.Validate(
                new MilkTeaCupChoice
                {
                    Product = product, Size = sizeL, SugarOption = sugar50, IceOption = iceLess, CupCount = 1m,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = pudding, Quantity = 1 } }
                }, groups);
            MilkTeaCupValidationResult vZeroCup = MilkTeaCupCalculator.Validate(
                new MilkTeaCupChoice { Product = product, Size = sizeL, SugarOption = sugar50, IceOption = iceLess, CupCount = 0m }, groups);

            Check("Trà sữa [Kiểm lựa chọn]: chặn thiếu size, thiếu đường/đá (trả đúng nhóm thiếu), size/topping Hết, quá MaxPerCup, topping ngoài món, số ly <= 0",
                !vNoSize.IsValid && vNoSize.MissingSize
                && !vNoSugar.IsValid && vNoSugar.MissingGroup == MilkTeaOptionGroupKind.Sugar
                && !vNoIce.IsValid && vNoIce.MissingGroup == MilkTeaOptionGroupKind.Ice
                && vOptPass.IsValid
                && !vSizeOut.IsValid && !vTopOut.IsValid && !vOverMax.IsValid && !vNotInProduct.IsValid && !vZeroCup.IsValid,
                SingleLine("sz=" + vNoSize.MissingSize + ", sug=" + vNoSugar.MissingGroup + ", ice=" + vNoIce.MissingGroup
                    + ", opt=" + vOptPass.IsValid + ", out=" + (!vSizeOut.IsValid && !vTopOut.IsValid)
                    + ", max=" + !vOverMax.IsValid + ", foreign=" + !vNotInProduct.IsValid + ", cup0=" + !vZeroCup.IsValid));

            // BuildNote: định dạng chuẩn, xếp thứ tự topping, mức đường không có chữ số, biên 255/256 ký tự.
            var noteChoiceA = new MilkTeaCupChoice
            {
                Product = product,
                Size = sizeL,
                SugarOption = sugar50,
                IceOption = iceLess,
                Toppings = new List<MilkTeaToppingChoice>
                {
                    new MilkTeaToppingChoice { Topping = jelly, Quantity = 1 },
                    new MilkTeaToppingChoice { Topping = pearl, Quantity = 2 }
                },
                CustomerNote = "ít ngọt"
            };
            MilkTeaNoteResult noteResA = MilkTeaCupCalculator.BuildNote(noteChoiceA);
            var noteWordChoice = new MilkTeaCupChoice
            {
                Product = product, Size = sizeL, SugarOption = sugarWord, IceOption = iceNormal
            };
            MilkTeaNoteResult noteWordRes = MilkTeaCupCalculator.BuildNote(noteWordChoice);

            string prefix = "50% đường, Ít đá, ";
            int remain255 = MilkTeaConstants.MaxNoteLength - prefix.Length;
            MilkTeaNoteResult note255 = MilkTeaCupCalculator.BuildNote(new MilkTeaCupChoice
            {
                Product = product, Size = sizeL, SugarOption = sugar50, IceOption = iceLess,
                CustomerNote = new string('a', remain255)
            });
            MilkTeaNoteResult note256 = MilkTeaCupCalculator.BuildNote(new MilkTeaCupChoice
            {
                Product = product, Size = sizeL, SugarOption = sugar50, IceOption = iceLess,
                CustomerNote = new string('a', remain255 + 1)
            });

            Check("Trà sữa [BuildNote]: đúng định dạng, sắp topping theo SortOrder, không ghi x1, chấp nhận 255 ký tự và từ chối 256 ký tự",
                noteResA.IsValid && noteResA.Note == "50% đường, Ít đá, + Trân châu x2, + Thạch dừa, ít ngọt"
                && noteWordRes.IsValid && noteWordRes.Note == "Ít đường, Đá thường"
                && note255.IsValid && note255.Note != null && note255.Note.Length == 255
                && !note256.IsValid && note256.Note == null && !string.IsNullOrEmpty(note256.ErrorMessage),
                SingleLine("note=" + (noteResA.Note ?? "") + ", len255=" + (note255.Note != null ? note255.Note.Length : -1) + ", reject256=" + !note256.IsValid));

            // Tiêu chí B2 (CupKey): giống nhau khi cùng lựa chọn (dù khác thứ tự topping, thừa khoảng trắng ghi chú); khác một thứ là khác key.
            var keyBase = new MilkTeaCupChoice
            {
                Product = product, Size = sizeL, SugarOption = sugar50, IceOption = iceLess,
                Toppings = new List<MilkTeaToppingChoice>
                {
                    new MilkTeaToppingChoice { Topping = pearl, Quantity = 2 },
                    new MilkTeaToppingChoice { Topping = jelly, Quantity = 1 }
                },
                CustomerNote = "  ít ngọt  "
            };
            var keySame = new MilkTeaCupChoice
            {
                Product = product, Size = sizeL, SugarOption = sugar50, IceOption = iceLess,
                Toppings = new List<MilkTeaToppingChoice>
                {
                    new MilkTeaToppingChoice { Topping = jelly, Quantity = 1 },
                    new MilkTeaToppingChoice { Topping = pearl, Quantity = 2 }
                },
                CustomerNote = "ít ngọt"
            };
            var keyDiffSize = CloneChoice(keyBase); keyDiffSize.Size = sizeM;
            var keyDiffSugar = CloneChoice(keyBase); keyDiffSugar.SugarOption = sugar100;
            var keyDiffIce = CloneChoice(keyBase); keyDiffIce.IceOption = iceNormal;
            var keyDiffTopQty = CloneChoice(keyBase);
            keyDiffTopQty.Toppings = new List<MilkTeaToppingChoice>
            {
                new MilkTeaToppingChoice { Topping = pearl, Quantity = 1 },
                new MilkTeaToppingChoice { Topping = jelly, Quantity = 1 }
            };
            var keyDiffTop = CloneChoice(keyBase);
            keyDiffTop.Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = pearl, Quantity = 2 } };
            var keyDiffNote = CloneChoice(keyBase); keyDiffNote.CustomerNote = "không ống hút";

            string k0 = MilkTeaCupCalculator.BuildCupKey(keyBase);
            Check("Trà sữa [B2 CupKey]: cùng lựa chọn (khác thứ tự topping/khoảng trắng ghi chú) cùng key; khác size/đường/đá/topping/số phần/ghi chú đều khác key",
                k0 == MilkTeaCupCalculator.BuildCupKey(keySame)
                && k0 != MilkTeaCupCalculator.BuildCupKey(keyDiffSize)
                && k0 != MilkTeaCupCalculator.BuildCupKey(keyDiffSugar)
                && k0 != MilkTeaCupCalculator.BuildCupKey(keyDiffIce)
                && k0 != MilkTeaCupCalculator.BuildCupKey(keyDiffTopQty)
                && k0 != MilkTeaCupCalculator.BuildCupKey(keyDiffTop)
                && k0 != MilkTeaCupCalculator.BuildCupKey(keyDiffNote),
                SingleLine("k0=" + k0));
        }

        private static MilkTeaCupChoice CloneChoice(MilkTeaCupChoice src)
        {
            return new MilkTeaCupChoice
            {
                Product = src.Product,
                Size = src.Size,
                SugarOption = src.SugarOption,
                IceOption = src.IceOption,
                Toppings = new List<MilkTeaToppingChoice>(src.Toppings),
                CustomerNote = src.CustomerNote,
                CupCount = src.CupCount
            };
        }

        private static void ConfigureOrderTestConfig(string db)
        {
            var cfg = new ConfigRepository(db);
            cfg.Save(new[]
            {
                new ConfigChange { Name = "LamTronTien", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "ChoPhepNhapGiamGia", DataType = 3, IntValue = 30 },
                new ConfigChange { Name = "CoThueSuat", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "CoPhiDichVu", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "MacDinhGiamGia", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "SuDungMatHangMacDinh", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "NhapMotMatHangNhieuLanTrongPhieu", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "HeThongChayNhieuMayTram", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "SuDungChucNangInXuongBep", DataType = 3, IntValue = 30 },
                new ConfigChange { Name = "InDoUong", DataType = 3, IntValue = 30 },
                new ConfigChange { Name = "InDoAn", DataType = 3, IntValue = 30 },
                new ConfigChange { Name = "KhongDuocGiamDoSauKhiInPhaChe", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "BatBuocNhapNhanVienBanHang", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "BatChucNangKiemSoatOrder", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "TuDongTinhGiaVon", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "GiaMatHangKhiChuyenBan", DataType = 3, IntValue = 1 }
            }, "selftest");
            SystemConfig.Reload(db);
        }

        private static void InsertOrderTestArea(string db, string id, string name, string whId, string priceLevel)
        {
            BookingExec(db,
                "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @W, @P, 30, 'selftest', CURRENT_TIMESTAMP)",
                "@I", id, "@N", name, "@W", whId, "@P", priceLevel);
        }

        private static void InsertOrderTestTable(string db, string id, string name, string areaId)
        {
            BookingExec(db,
                "INSERT INTO DBAN (ID, NAME, DKHUVUCID, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @A, 30, 'selftest', CURRENT_TIMESTAMP)",
                "@I", id, "@N", name, "@A", areaId);
        }

        private static void InsertOrderTestItem(
            string db, string id, string unitId, string groupId, string typeId,
            string code, string name, decimal price1, decimal price2, decimal cost)
        {
            BookingExec(db,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DNHOMMATHANGID, DLOAIMATHANGID, GIABAN, GIABAN2, GIANHAP, GIAVON, STATUS, TAMKHOA, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @C, @N, @U, @G, @T, @P1, @P2, @V, @V, 30, 0, 'selftest', CURRENT_TIMESTAMP)",
                "@I", id, "@C", code, "@N", name, "@U", unitId, "@G", groupId, "@T", typeId, "@P1", price1, "@P2", price2, "@V", cost);
        }

        private static void InsertOrderTestRecipe(string db, string productId, string materialId, decimal qty)
        {
            BookingExec(db,
                "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) " +
                "VALUES (@I, 30, 'selftest', CURRENT_TIMESTAMP, @P, @Q, @M)",
                "@I", DbHelper.NewId(), "@P", productId, "@Q", qty, "@M", materialId);
        }

        private static void InsertOpeningStockLine(
            string db, string orderId, string whId, string unitId, string productId, string name, decimal qty, decimal unitCost)
        {
            BookingExec(db,
                "INSERT INTO TDONHANGCHITIET (ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, DKHOHANGID, " +
                "SLNHAP, SLNHAPCHUAQUYDOI, SLXUAT, SLXUATCHUAQUYDOI, DONGIA, GIAVON, THANHTIEN, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @O, @P, @N, @U, @W, @Q, @Q, 0, 0, @C, @C, @A, 30, 'selftest', CURRENT_TIMESTAMP)",
                "@I", DbHelper.NewId(), "@O", orderId, "@P", productId, "@N", name, "@U", unitId, "@W", whId,
                "@Q", qty, "@C", unitCost, "@A", qty * unitCost);
        }

        private static void InsertKitchenPrintedRow(
            string db, string billId, string itemName, string note, decimal qty, string unitId, decimal unitPrice)
        {
            BookingExec(db,
                "INSERT INTO TINCHEBIEN (ID, TDONHANGID, TENHANG, SOLUONG, NOTE, DDONVITINHID, DLOAIDOID, LANSO, DONGIA, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @B, @N, @Q, @NT, @U, '1', 1, @P, 30, 'selftest', CURRENT_TIMESTAMP)",
                "@I", DbHelper.NewId(), "@B", billId, "@N", itemName, "@Q", qty,
                "@NT", string.IsNullOrEmpty(note) ? null : note, "@U", unitId, "@P", unitPrice);
        }

        private static decimal ReadMaterialExportQty(string db, string billId, string materialId)
        {
            return DbHelper.Read(db, conn =>
                DbHelper.Dec(DbHelper.Scalar(conn, null,
                    "SELECT COALESCE(SUM(COALESCE(SLXUAT, 0)), 0) FROM TDONHANGCHITIET " +
                    "WHERE TDONHANGID = @B AND DMATHANGID = @M AND COALESCE(XUATVATTU, 0) = 30",
                    "@B", billId, "@M", materialId)));
        }
    }
}
