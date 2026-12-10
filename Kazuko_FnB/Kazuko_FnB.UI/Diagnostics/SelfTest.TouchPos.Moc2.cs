using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private sealed class TouchMoc2Fixture
        {
            public string Tag;
            public string StoreId;
            public string UnitId;
            public string WarehouseId;
            public string Area1Id;
            public string Area2Id;
            public string AreaPermId;

            public string TableTransSrcDtId;
            public string TableTransDstDtId;
            public string TableTransSrcTcId;
            public string TableTransDstTcId;
            public string TableTransEmptyId;

            public string TableOpenA1Id;
            public string TableOpenA2Id;
            public string TableOpenCancelId;
            public string TableOpenPaidId;
            public string TableOpenLockedId;

            public string TablePayDtId;
            public string TablePayTcId;
            public string TablePayLinkedId;

            public string GroupFoodId;
            public string GroupDrinkId;
            public string ProdFoodId;
            public string ProdDrinkId;
            public string ProdComboId;
            public string ProdComboChildId;

            public string CustomerDtId;
            public string CustomerLinkedId;
            public string CardValidDtId;
            public string CardValidDtCode;
            public string CardValidTcId;
            public string CardValidTcCode;
            public string CardLinkedId;
            public string CardLinkedCode;
            public string CardLockedId;
            public string CardLockedCode;
            public string CardExpiredId;
            public string CardExpiredCode;
            public string CardZeroId;
            public string CardZeroCode;

            public string StockOrderId;
            public readonly List<string> CreatedVoucherIds = new List<string>();
            public readonly List<string> CreatedBillIds = new List<string>();
            public readonly List<string> CreatedCancelIds = new List<string>();
        }

        private static void TouchPosMoc2Tests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            bool oldMulti = SystemConfig.HeThongChayNhieuMayTram;
            bool oldAllowTempEdit = SystemConfig.ChoPhepThayDoiHoaDonSauKhiInTamTinh;
            bool oldReducePwd = SystemConfig.NhapMatKhauGiamDo;
            string oldReducePwdVal = SystemConfig.PasswordGiamDo;
            bool oldAreaPerm = SystemConfig.PhanQuyenTruyCapTheoKhuVuc;
            bool oldPrepaid = SystemConfig.SuDungTheTraTruoc;
            bool oldCard = SystemConfig.CoThanhToanThe;
            bool oldDebt = SystemConfig.ChoPhepKhachNo;
            bool oldMustPrint = SystemConfig.BatBuocInKhiThanhToan;
            bool oldEmpReq = SystemConfig.BatBuocNhapNhanVienBanHang;
            bool oldOrderCtrl = SystemConfig.BatChucNangKiemSoatOrder;

            var admin = new UserSession
            {
                UserId = "selftest-m2-admin",
                UserName = "m2_admin",
                DisplayName = "Thu ngân M2",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            var noTransferPerms = new FunctionPermissions(false);
            noTransferPerms.Add(ServiceOrderConstants.FuncXemDonGia, "Xem đơn giá", RoleModes.View);
            var noTransferUser = new UserSession
            {
                UserId = "selftest-m2-staff",
                UserName = "m2_staff",
                DisplayName = "Phục vụ M2",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = noTransferPerms
            };
            var noPriceUser = new UserSession
            {
                UserId = "selftest-m2-noprice",
                UserName = "m2_noprice",
                DisplayName = "Không xem giá M2",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = new FunctionPermissions(false)
            };
            var otherUser = new UserSession
            {
                UserId = "selftest-m2-other",
                UserName = "m2_other",
                DisplayName = "Thu ngân khác M2",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            TouchMoc2Fixture fx = SeedTouchMoc2Fixture(db, noTransferUser.UserId);
            try
            {
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "HeThongChayNhieuMayTram", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "ChoPhepThayDoiHoaDonSauKhiInTamTinh", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "PhanQuyenTruyCapTheoKhuVuc", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "SuDungTheTraTruoc", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "CoThanhToanThe", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "ChoPhepKhachNo", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "BatBuocNhapNhanVienBanHang", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "BatChucNangKiemSoatOrder", DataType = 3, IntValue = 0 }
                }, "selftest");
                SystemConfig.Reload(db);

                TouchPosMoc2ScreenFactoryTests(admin);
                TouchPosMoc2TransferItemTests(db, cfgRepo, admin, noTransferUser, fx);
                TouchPosMoc2OpenBillsTests(db, cfgRepo, admin, noTransferUser, noPriceUser, otherUser, fx);
                TouchPosMoc2PrepaidCardTests(db, cfgRepo, admin, fx);
            }
            finally
            {
                ResetTouchMoc2TestHooks();
                CleanupTouchMoc2Fixture(db, fx);
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "HeThongChayNhieuMayTram", DataType = 3, IntValue = oldMulti ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepThayDoiHoaDonSauKhiInTamTinh", DataType = 3, IntValue = oldAllowTempEdit ? 30 : 0 },
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = oldReducePwd ? 30 : 0 },
                    new ConfigChange { Name = "PasswordGiamDo", DataType = 1, TextValue = oldReducePwdVal ?? "" },
                    new ConfigChange { Name = "PhanQuyenTruyCapTheoKhuVuc", DataType = 3, IntValue = oldAreaPerm ? 30 : 0 },
                    new ConfigChange { Name = "SuDungTheTraTruoc", DataType = 3, IntValue = oldPrepaid ? 30 : 0 },
                    new ConfigChange { Name = "CoThanhToanThe", DataType = 3, IntValue = oldCard ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepKhachNo", DataType = 3, IntValue = oldDebt ? 30 : 0 },
                    new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = oldMustPrint ? 30 : 0 },
                    new ConfigChange { Name = "BatBuocNhapNhanVienBanHang", DataType = 3, IntValue = oldEmpReq ? 30 : 0 },
                    new ConfigChange { Name = "BatChucNangKiemSoatOrder", DataType = 3, IntValue = oldOrderCtrl ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }

        private static void ResetTouchMoc2TestHooks()
        {
            ResetTouchPayTestHooks();
            TouchTransferItemQtyDialog.PromptOverrideForTest = null;
            TouchOpenBillsDialog.PromptOverrideForTest = null;
            TouchPrepaidCardDialog.PromptOverrideForTest = null;
        }

        private static void TouchPosMoc2ScreenFactoryTests(UserSession admin)
        {
            bool typesOk = false;
            bool sizeOk = false;
            bool noScroll = true;
            string clip = "";
            using (Form fOpen = ScreenFactory.Create("cam-ung-dang-mo", admin))
            using (Form fTrans = ScreenFactory.Create("cam-ung-chuyen-hoa-don", admin))
            using (Form fCard = ScreenFactory.Create("cam-ung-the-tra-truoc", admin))
            {
                typesOk = fOpen is TouchOpenBillsDialog
                    && fTrans is TouchTransferItemQtyDialog
                    && fCard is TouchPrepaidCardDialog;

                var pvOpen = fOpen as IScreenPreview;
                var pvTrans = fTrans as IScreenPreview;
                var pvCard = fCard as IScreenPreview;
                if (pvOpen != null) pvOpen.Preview("size=1366x768");
                if (pvTrans != null) pvTrans.Preview("size=640x560");
                if (pvCard != null) pvCard.Preview("size=960x620");
                sizeOk = fOpen != null && fTrans != null && fCard != null
                    && fOpen.Size == new Size(1366, 768)
                    && fTrans.Size == new Size(640, 560)
                    && fCard.Size == new Size(960, 620);

                foreach (Form f in new[] { fOpen, fTrans, fCard })
                {
                    if (f == null) continue;
                    ShowFormOffscreen(f, f.Size);
                    try
                    {
                        if (HasWindowsScrollBar(f)) noScroll = false;
                        string c = FindClippedControls(f);
                        if (!string.IsNullOrEmpty(c)) clip += f.GetType().Name + ":" + c + "; ";
                    }
                    finally { f.Close(); }
                }
            }
            Check("POS Cảm ứng Mốc 2 ScreenFactory đăng ký cam-ung-dang-mo, cam-ung-chuyen-hoa-don, cam-ung-the-tra-truoc hỗ trợ size=, gọn 1366x768, không cắt chữ và không scrollbar",
                typesOk && sizeOk && noScroll && string.IsNullOrEmpty(clip),
                "types=" + typesOk + ", sz=" + sizeOk + ", noScroll=" + noScroll + ", clip=" + OneLine(clip));
        }

        private static ServiceOrderHeader OpenMoc2Bill(TableService svc, TouchMoc2Fixture fx, string tableId, string prodId, decimal qty)
        {
            ServiceOpResult open = svc.OpenTable(tableId, true);
            if (!open.Ok || open.Bill == null)
                throw new InvalidOperationException("OpenTable Moc2 failed: " + open.ErrorMessage);
            fx.CreatedBillIds.Add(open.Bill.Id);
            ServiceOpResult add = svc.AddItem(open.Bill.Id, tableId, prodId, qty);
            if (!add.Ok || add.Bill == null)
                throw new InvalidOperationException("AddItem Moc2 failed: " + add.ErrorMessage);
            return add.Bill;
        }

        private static TouchMoc2Fixture SeedTouchMoc2Fixture(string db, string staffUserId)
        {
            var fx = new TouchMoc2Fixture { Tag = DbHelper.NewId().Substring(0, 6) };
            DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();
            DateTime today = now.Date;

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                fx.StoreId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME"));
                fx.UnitId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME"));

                fx.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 'selftest', @T)",
                    "@I", fx.WarehouseId, "@N", "KHO M2 " + fx.Tag, "@S", fx.StoreId, "@T", now);

                fx.Area1Id = DbHelper.NewId();
                fx.Area2Id = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZM21', 'selftest', @T)",
                    "@I", fx.Area1Id, "@N", "KV M2-1 " + fx.Tag, "@W", fx.WarehouseId, "@T", now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZM22', 'selftest', @T)",
                    "@I", fx.Area2Id, "@N", "KV M2-2 " + fx.Tag, "@W", fx.WarehouseId, "@T", now);

                // Phân quyền khu vực: staffUserId chỉ được thấy Area1Id (không thấy Area2Id)
                fx.AreaPermId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DTKTHEOKHUVUC (ID, NOTE, STATUS, USERCREATEDID, TIMECREATED, DKHUVUCID, SUSERID) VALUES (@I, '', 30, 'selftest', @T, @A, @U)",
                    "@I", fx.AreaPermId, "@T", now, "@A", fx.Area1Id, "@U", staffUserId);

                fx.TableTransSrcDtId = InsertTestTable(conn, tx, "M2-TS-DT-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableTransDstDtId = InsertTestTable(conn, tx, "M2-TD-DT-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableTransSrcTcId = InsertTestTable(conn, tx, "M2-TS-TC-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableTransDstTcId = InsertTestTable(conn, tx, "M2-TD-TC-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableTransEmptyId = InsertTestTable(conn, tx, "M2-TE-" + fx.Tag, fx.Area1Id, 0, now);

                fx.TableOpenA1Id = InsertTestTable(conn, tx, "M2-OA1-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableOpenA2Id = InsertTestTable(conn, tx, "M2-OA2-" + fx.Tag, fx.Area2Id, 0, now);
                fx.TableOpenCancelId = InsertTestTable(conn, tx, "M2-OHUY-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableOpenPaidId = InsertTestTable(conn, tx, "M2-OTT-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableOpenLockedId = InsertTestTable(conn, tx, "M2-OLK-" + fx.Tag, fx.Area1Id, 0, now);

                fx.TablePayDtId = InsertTestTable(conn, tx, "M2-PD-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TablePayTcId = InsertTestTable(conn, tx, "M2-PT-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TablePayLinkedId = InsertTestTable(conn, tx, "M2-PL-" + fx.Tag, fx.Area1Id, 0, now);

                fx.GroupFoodId = DbHelper.NewId();
                fx.GroupDrinkId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '0', '', '', 'ZZM21', 30, 'selftest', @T)",
                    "@I", fx.GroupFoodId, "@N", "Nhom M2 An " + fx.Tag, "@T", now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '1', '', '', 'ZZM22', 30, 'selftest', @T)",
                    "@I", fx.GroupDrinkId, "@N", "Nhom M2 Uong " + fx.Tag, "@T", now);

                fx.ProdFoodId = InsertTouchProduct(conn, tx, "M2 Phở Bò " + fx.Tag, fx.GroupFoodId, fx.UnitId, "0", 50000m, 50000m, 0, 0, null, now);
                fx.ProdDrinkId = InsertTouchProduct(conn, tx, "M2 Trà Đào " + fx.Tag, fx.GroupDrinkId, fx.UnitId, "0", 30000m, 30000m, 0, 0, null, now);
                fx.ProdComboChildId = InsertTouchProduct(conn, tx, "M2 Topping " + fx.Tag, fx.GroupDrinkId, fx.UnitId, "0", 10000m, 10000m, 0, 0, null, now);
                fx.ProdComboId = InsertTouchProduct(conn, tx, "M2 Combo " + fx.Tag, fx.GroupDrinkId, fx.UnitId, ProductRules.TypeCombo, 70000m, 70000m, 0, 0, null, now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest', @T, @P, 1, @M)",
                    "@I", DbHelper.NewId(), "@T", now, "@P", fx.ProdComboId, "@M", fx.ProdComboChildId);

                fx.CardValidDtCode = "M2DT" + fx.Tag;
                fx.CardValidTcCode = "M2TC" + fx.Tag;
                fx.CardLinkedCode = "M2LK" + fx.Tag;
                fx.CardLockedCode = "M2KH" + fx.Tag;
                fx.CardExpiredCode = "M2HH" + fx.Tag;
                fx.CardZeroCode = "M2ZR" + fx.Tag;

                fx.CardValidDtId = InsertMoc2PrepaidCard(conn, tx, fx.CardValidDtCode, false, today.AddDays(30), now);
                fx.CardValidTcId = InsertMoc2PrepaidCard(conn, tx, fx.CardValidTcCode, false, today.AddDays(30), now);
                fx.CardLinkedId = InsertMoc2PrepaidCard(conn, tx, fx.CardLinkedCode, false, today.AddDays(30), now);
                fx.CardLockedId = InsertMoc2PrepaidCard(conn, tx, fx.CardLockedCode, true, today.AddDays(30), now);
                fx.CardExpiredId = InsertMoc2PrepaidCard(conn, tx, fx.CardExpiredCode, false, today.AddDays(-2), now);
                fx.CardZeroId = InsertMoc2PrepaidCard(conn, tx, fx.CardZeroCode, false, today.AddDays(30), now);

                // Nạp 100k, rút CHI 20k -> số dư còn đúng 80k (kiểm spec T1 trừ CHI)
                InsertMoc2CardVoucher(conn, tx, fx, fx.CardValidDtId, "M2-PT-DT-" + fx.Tag, today, 0, 100000m, 0m, now);
                InsertMoc2CardVoucher(conn, tx, fx, fx.CardValidDtId, "M2-PC-DT-" + fx.Tag, today, 1, 0m, 20000m, now);
                InsertMoc2CardVoucher(conn, tx, fx, fx.CardValidTcId, "M2-PT-TC-" + fx.Tag, today, 0, 100000m, 0m, now);
                InsertMoc2CardVoucher(conn, tx, fx, fx.CardValidTcId, "M2-PC-TC-" + fx.Tag, today, 1, 0m, 20000m, now);
                InsertMoc2CardVoucher(conn, tx, fx, fx.CardLinkedId, "M2-PT-LK-" + fx.Tag, today, 0, 90000m, 0m, now);
                InsertMoc2CardVoucher(conn, tx, fx, fx.CardLockedId, "M2-PT-KH-" + fx.Tag, today, 0, 50000m, 0m, now);
                InsertMoc2CardVoucher(conn, tx, fx, fx.CardExpiredId, "M2-PT-HH-" + fx.Tag, today, 0, 50000m, 0m, now);

                fx.CustomerDtId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DIACHI, DTHETRATRUOCID, DIEMTICHLUYBANDAU, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @M, @N, 'M2 DT', @C, 0, 0, 30, 'selftest', @T)",
                    "@I", fx.CustomerDtId, "@M", "KHDT-" + fx.Tag, "@N", "Khách DT M2 " + fx.Tag, "@C", fx.CardValidDtId, "@T", now);

                fx.CustomerLinkedId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DIACHI, DTHETRATRUOCID, DIEMTICHLUYBANDAU, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @M, @N, 'M2 Test', @C, 0, 0, 30, 'selftest', @T)",
                    "@I", fx.CustomerLinkedId, "@M", "KHM2-" + fx.Tag, "@N", "Khách M2 " + fx.Tag, "@C", fx.CardLinkedId, "@T", now);

                fx.StockOrderId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, 'selftest', @T)",
                    "@I", fx.StockOrderId, "@N", "TONDAU-M2-" + fx.Tag, "@D", today, "@W", fx.WarehouseId, "@S", fx.StoreId, "@T", now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdFoodId, fx.UnitId, fx.WarehouseId, 500m, now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdDrinkId, fx.UnitId, fx.WarehouseId, 500m, now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdComboChildId, fx.UnitId, fx.WarehouseId, 500m, now);
            });
            return fx;
        }

        private static string InsertMoc2PrepaidCard(
            FirebirdSql.Data.FirebirdClient.FbConnection conn,
            FirebirdSql.Data.FirebirdClient.FbTransaction tx,
            string code, bool locked, DateTime? expiry, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DTHETRATRUOC (ID, NAME, KHOA, NGAYHETHAN, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @K, @E, 30, 'selftest', @T)",
                "@I", id, "@N", code, "@K", locked ? 30 : 0, "@E", expiry.HasValue ? (object)expiry.Value.Date : null, "@T", now);
            return id;
        }

        private static void InsertMoc2CardVoucher(
            FirebirdSql.Data.FirebirdClient.FbConnection conn,
            FirebirdSql.Data.FirebirdClient.FbTransaction tx,
            TouchMoc2Fixture fx, string cardId, string name, DateTime today, int loai, decimal thu, decimal chi, DateTime now)
        {
            string id = DbHelper.NewId();
            fx.CreatedVoucherIds.Add(id);
            DbHelper.Exec(conn, tx,
                "INSERT INTO TTHUCHI (ID, NAME, NGAY, LOAI, THU, CHI, DTHETRATRUOCID, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @D, @L, @TH, @CH, @C, 30, 'selftest', @T)",
                "@I", id, "@N", name, "@D", today, "@L", loai, "@TH", thu, "@CH", chi, "@C", cardId, "@T", now);
        }

        private static void CleanupTouchMoc2Fixture(string db, TouchMoc2Fixture fx)
        {
            if (fx == null) return;
            try
            {
                foreach (string cid in fx.CreatedCancelIds)
                {
                    BookingExec(db, "DELETE FROM TDONHANGHUYCHITIET WHERE TDONHANGHUYID = @I", "@I", cid);
                    BookingExec(db, "DELETE FROM TDONHANGHUY WHERE ID = @I", "@I", cid);
                }
                foreach (string vid in fx.CreatedVoucherIds)
                    BookingExec(db, "DELETE FROM TTHUCHI WHERE ID = @I", "@I", vid);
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
                foreach (string cid in new[] { fx.CustomerDtId, fx.CustomerLinkedId })
                    if (cid != null) BookingExec(db, "DELETE FROM DKHACHHANG WHERE ID = @I", "@I", cid);
                foreach (string cardId in new[] { fx.CardValidDtId, fx.CardValidTcId, fx.CardLinkedId, fx.CardLockedId, fx.CardExpiredId, fx.CardZeroId })
                    if (cardId != null) BookingExec(db, "DELETE FROM DTHETRATRUOC WHERE ID = @I", "@I", cardId);
                if (fx.ProdComboId != null)
                    BookingExec(db, "DELETE FROM DDINHLUONG WHERE DMATHANGID = @I", "@I", fx.ProdComboId);
                foreach (string pid in new[] { fx.ProdFoodId, fx.ProdDrinkId, fx.ProdComboId, fx.ProdComboChildId })
                    if (pid != null) BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", pid);
                foreach (string gid in new[] { fx.GroupFoodId, fx.GroupDrinkId })
                    if (gid != null) BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", gid);
                if (fx.AreaPermId != null)
                    BookingExec(db, "DELETE FROM DTKTHEOKHUVUC WHERE ID = @I", "@I", fx.AreaPermId);
                foreach (string tid in new[]
                {
                    fx.TableTransSrcDtId, fx.TableTransDstDtId, fx.TableTransSrcTcId, fx.TableTransDstTcId, fx.TableTransEmptyId,
                    fx.TableOpenA1Id, fx.TableOpenA2Id, fx.TableOpenCancelId, fx.TableOpenPaidId, fx.TableOpenLockedId,
                    fx.TablePayDtId, fx.TablePayTcId, fx.TablePayLinkedId
                })
                    if (tid != null) BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", tid);
                foreach (string aid in new[] { fx.Area1Id, fx.Area2Id })
                    if (aid != null) BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", aid);
                if (fx.WarehouseId != null)
                    BookingExec(db, "DELETE FROM DKHOHANG WHERE ID = @I", "@I", fx.WarehouseId);
            }
            catch { }
        }
    }
}
