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
        private sealed class TouchPayFixture
        {
            public string Tag;
            public string StoreId;
            public string UnitId;
            public string WarehouseId;
            public string BankId;
            public string CreatedBankId;
            public string Area1Id;
            public string Area2Id;
            public string TableMoveSrcDtId;
            public string TableMoveDstDtId;
            public string TableMoveSrcTcId;
            public string TableMoveDstTcId;
            public string TableMergeSrcDtId;
            public string TableMergeDstDtId;
            public string TableMergeSrcTcId;
            public string TableMergeDstTcId;
            public string TablePayDtId;
            public string TablePayTcId;
            public string TablePayExtra1Id;
            public string TableOldDate0Id;
            public string TableOldDate1Id;
            public string GroupFoodId;
            public string GroupDrinkId;
            public string ProdFoodId;
            public string ProdDrinkId;
            public string CustomerId;
            public string StockOrderId;
            public readonly List<string> CreatedBillIds = new List<string>();
            public readonly List<string> CreatedCancelIds = new List<string>();
        }

        private static void TouchPosPaymentTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            bool oldMulti = SystemConfig.HeThongChayNhieuMayTram;
            bool oldAllowTempEdit = SystemConfig.ChoPhepThayDoiHoaDonSauKhiInTamTinh;
            int oldMovePrice = SystemConfig.GiaMatHangKhiChuyenBan;
            bool oldLuuVet = SystemConfig.KichHoatLuuVetHoatDong;
            bool oldCard = SystemConfig.CoThanhToanThe;
            bool oldDebt = SystemConfig.ChoPhepKhachNo;
            bool oldMustPrint = SystemConfig.BatBuocInKhiThanhToan;
            bool oldTempPrint = SystemConfig.ChoPhepInTamTinh;
            int oldDateMode = SystemConfig.CachChonNgayGiaoDich;
            bool oldNegStock = (SystemConfig.GetInt("ChoPhepAmKho") != 0);
            bool oldPreview = SystemConfig.HienThiTruocKhiIn;
            bool oldSelectTpl = SystemConfig.LuaChonMauKhiIn;
            int oldCopies = SystemConfig.SoLanIn;
            int oldAreaPrint = SystemConfig.InHoaDonTheoKhuVuc;
            bool oldEmpReq = SystemConfig.BatBuocNhapNhanVienBanHang;
            bool oldOrderCtrl = SystemConfig.BatChucNangKiemSoatOrder;

            var admin = new UserSession
            {
                UserId = "selftest-tp-admin",
                UserName = "tp_admin",
                DisplayName = "Thu ngân P3",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            var limitedPerms = new FunctionPermissions(false);
            limitedPerms.Add(ServiceOrderConstants.FuncXemDonGia, "Xem đơn giá", RoleModes.View);
            var limited = new UserSession
            {
                UserId = "selftest-tp-staff",
                UserName = "tp_staff",
                DisplayName = "Nhân viên hạn quyền P3",
                RoleText = "Phục vụ",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = limitedPerms
            };
            var otherUser = new UserSession
            {
                UserId = "selftest-tp-other",
                UserName = "tp_other",
                DisplayName = "Thu ngân khác P3",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            TouchPayFixture fx = SeedTouchPayFixture(db);
            try
            {
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "HeThongChayNhieuMayTram", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "ChoPhepThayDoiHoaDonSauKhiInTamTinh", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "GiaMatHangKhiChuyenBan", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "KichHoatLuuVetHoatDong", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "CoThanhToanThe", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "ChoPhepKhachNo", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "ChoPhepInTamTinh", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "CachChonNgayGiaoDich", DataType = 3, IntValue = 1 },
                    new ConfigChange { Name = "HienThiTruocKhiIn", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "LuaChonMauKhiIn", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "SoLanIn", DataType = 3, IntValue = 1 },
                    new ConfigChange { Name = "InHoaDonTheoKhuVuc", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "BatBuocNhapNhanVienBanHang", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "BatChucNangKiemSoatOrder", DataType = 3, IntValue = 0 }
                }, "selftest");
                SystemConfig.Reload(db);

                TouchPosPaymentScreenAndPart2FixTests(admin);
                TouchPosMoveMergeParityAndLockTests(db, admin, limited, otherUser, fx);
                TouchPosPaymentParityAndControlsTests(db, admin, limited, otherUser, fx);
                TouchPosPaymentPrintAndOldDateTests(db, cfgRepo, admin, fx);
            }
            finally
            {
                ResetTouchPayTestHooks();
                CleanupTouchPayFixture(db, fx);
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "HeThongChayNhieuMayTram", DataType = 3, IntValue = oldMulti ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepThayDoiHoaDonSauKhiInTamTinh", DataType = 3, IntValue = oldAllowTempEdit ? 30 : 0 },
                    new ConfigChange { Name = "GiaMatHangKhiChuyenBan", DataType = 3, IntValue = oldMovePrice },
                    new ConfigChange { Name = "KichHoatLuuVetHoatDong", DataType = 3, IntValue = oldLuuVet ? 30 : 0 },
                    new ConfigChange { Name = "CoThanhToanThe", DataType = 3, IntValue = oldCard ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepKhachNo", DataType = 3, IntValue = oldDebt ? 30 : 0 },
                    new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = oldMustPrint ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepInTamTinh", DataType = 3, IntValue = oldTempPrint ? 30 : 0 },
                    new ConfigChange { Name = "CachChonNgayGiaoDich", DataType = 3, IntValue = oldDateMode },
                    new ConfigChange { Name = "ChoPhepAmKho", DataType = 3, IntValue = oldNegStock ? 30 : 0 },
                    new ConfigChange { Name = "HienThiTruocKhiIn", DataType = 3, IntValue = oldPreview ? 30 : 0 },
                    new ConfigChange { Name = "LuaChonMauKhiIn", DataType = 3, IntValue = oldSelectTpl ? 30 : 0 },
                    new ConfigChange { Name = "SoLanIn", DataType = 3, IntValue = oldCopies },
                    new ConfigChange { Name = "InHoaDonTheoKhuVuc", DataType = 3, IntValue = oldAreaPrint },
                    new ConfigChange { Name = "BatBuocNhapNhanVienBanHang", DataType = 3, IntValue = oldEmpReq ? 30 : 0 },
                    new ConfigChange { Name = "BatChucNangKiemSoatOrder", DataType = 3, IntValue = oldOrderCtrl ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }

        private static void ResetTouchPayTestHooks()
        {
            ResetTouchActionTestHooks();
            TouchTablePickerDialog.PromptOverrideForTest = null;
            TouchPaymentDialog.PromptOverrideForTest = null;
            TouchOldDateWarningDialog.PromptOverrideForTest = null;
        }

        private static TouchPayFixture SeedTouchPayFixture(string db)
        {
            var fx = new TouchPayFixture { Tag = DbHelper.NewId().Substring(0, 6) };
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
                        "@I", fx.BankId, "@N", "TK TP " + fx.Tag, "@T", now);
                }

                fx.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 'selftest', @T)",
                    "@I", fx.WarehouseId, "@N", "KHO TP " + fx.Tag, "@S", fx.StoreId, "@T", now);

                fx.Area1Id = DbHelper.NewId();
                fx.Area2Id = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZTP1', 'selftest', @T)",
                    "@I", fx.Area1Id, "@N", "KV TP 1 " + fx.Tag, "@W", fx.WarehouseId, "@T", now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '2', 1, 0, 30, '', '', 'ZZTP2', 'selftest', @T)",
                    "@I", fx.Area2Id, "@N", "KV TP 2 " + fx.Tag, "@W", fx.WarehouseId, "@T", now);

                fx.TableMoveSrcDtId = InsertTestTable(conn, tx, "TP-MS-DT-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableMoveDstDtId = InsertTestTable(conn, tx, "TP-MD-DT-" + fx.Tag, fx.Area2Id, 0, now);
                fx.TableMoveSrcTcId = InsertTestTable(conn, tx, "TP-MS-TC-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableMoveDstTcId = InsertTestTable(conn, tx, "TP-MD-TC-" + fx.Tag, fx.Area2Id, 0, now);

                fx.TableMergeSrcDtId = InsertTestTable(conn, tx, "TP-GS-DT-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableMergeDstDtId = InsertTestTable(conn, tx, "TP-GD-DT-" + fx.Tag, fx.Area2Id, 0, now);
                fx.TableMergeSrcTcId = InsertTestTable(conn, tx, "TP-GS-TC-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableMergeDstTcId = InsertTestTable(conn, tx, "TP-GD-TC-" + fx.Tag, fx.Area2Id, 0, now);

                fx.TablePayDtId = InsertTestTable(conn, tx, "TP-PY-DT-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TablePayTcId = InsertTestTable(conn, tx, "TP-PY-TC-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TablePayExtra1Id = InsertTestTable(conn, tx, "TP-PY-E1-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableOldDate0Id = InsertTestTable(conn, tx, "TP-OD-0-" + fx.Tag, fx.Area1Id, 0, now);
                fx.TableOldDate1Id = InsertTestTable(conn, tx, "TP-OD-1-" + fx.Tag, fx.Area1Id, 0, now);

                fx.GroupFoodId = DbHelper.NewId();
                fx.GroupDrinkId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '0', '', '', 'ZZTP1', 30, 'selftest', @T)",
                    "@I", fx.GroupFoodId, "@N", "Nhom TP An " + fx.Tag, "@T", now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '1', '', '', 'ZZTP2', 30, 'selftest', @T)",
                    "@I", fx.GroupDrinkId, "@N", "Nhom TP Uong " + fx.Tag, "@T", now);

                fx.ProdFoodId = InsertTouchProduct(conn, tx, "TP Com Suon " + fx.Tag, fx.GroupFoodId, fx.UnitId, "0", 50000m, 60000m, 0, 0, null, now);
                fx.ProdDrinkId = InsertTouchProduct(conn, tx, "TP Tra Sua " + fx.Tag, fx.GroupDrinkId, fx.UnitId, "0", 30000m, 40000m, 0, 0, null, now);

                fx.CustomerId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DIACHI, DIEMTICHLUYBANDAU, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @M, @N, 'TP Test', 0, 0, 30, 'selftest', @T)",
                    "@I", fx.CustomerId, "@M", "KHTP-" + fx.Tag, "@N", "Khach TP " + fx.Tag, "@T", now);

                fx.StockOrderId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, 'selftest', @T)",
                    "@I", fx.StockOrderId, "@N", "TONDAU-TP-" + fx.Tag, "@D", now.Date, "@W", fx.WarehouseId, "@S", fx.StoreId, "@T", now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdFoodId, fx.UnitId, fx.WarehouseId, 500m, now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdDrinkId, fx.UnitId, fx.WarehouseId, 500m, now);
            });
            return fx;
        }

        private static void TouchPosPaymentScreenAndPart2FixTests(UserSession admin)
        {
            // 1. ScreenFactory: cam-ung-chon-ban, cam-ung-thanh-toan hỗ trợ size=, không cắt chữ 1366x768, không scrollbar
            bool sfOk = false;
            bool sizeOk = false;
            bool noScroll = true;
            string clip = "";
            using (Form fPick = ScreenFactory.Create("cam-ung-chon-ban", admin))
            using (Form fPay = ScreenFactory.Create("cam-ung-thanh-toan", admin))
            {
                sfOk = fPick is TouchTablePickerDialog && fPay is TouchPaymentDialog;
                var pvPick = fPick as IScreenPreview;
                var pvPay = fPay as IScreenPreview;
                if (pvPick != null) pvPick.Preview("size=1366x768");
                if (pvPay != null) pvPay.Preview("size=1366x768");
                sizeOk = fPick != null && fPay != null
                    && fPick.Size == new Size(1366, 768) && fPay.Size == new Size(1366, 768);

                foreach (Form f in new[] { fPick, fPay })
                {
                    if (f == null) continue;
                    ShowFormOffscreen(f, new Size(1366, 768));
                    try
                    {
                        if (HasWindowsScrollBar(f)) noScroll = false;
                        string c = FindClippedControls(f);
                        if (!string.IsNullOrEmpty(c)) clip += f.GetType().Name + ":" + c + "; ";
                    }
                    finally { f.Close(); }
                }
            }
            Check("POS Cảm ứng §7 P3 ScreenFactory đăng ký cam-ung-chon-ban và cam-ung-thanh-toan, hỗ trợ size=, không cắt chữ và không scrollbar ở 1366x768",
                sfOk && sizeOk && noScroll && string.IsNullOrEmpty(clip),
                "sf=" + sfOk + ", sz=" + sizeOk + ", noScroll=" + noScroll + ", clip=" + OneLine(clip));

            // 2. Sửa phần 2 theo ảnh gốc: G4 2 cột dọc + tiêu đề đỏ; G5 1-2-3 trên cùng; G7 tiêu đề đỏ & 4 hàng; QWERTY Đóng trên OpenItem = Hủy bỏ
            bool g4FixOk = false;
            bool g5FixOk = false;
            bool g7FixOk = false;
            bool openCloseCancelOk = false;

            using (var g4 = TouchLineEditDialog.CreateForPreview())
            {
                ShowFormOffscreen(g4, new Size(1366, 768));
                try
                {
                    bool twoCols = g4.PlusButtonForTest(1).Left == g4.PlusButtonForTest(2).Left
                        && g4.PlusButtonForTest(1).Top < g4.PlusButtonForTest(2).Top
                        && g4.PlusButtonForTest(2).Top < g4.PlusButtonForTest(3).Top
                        && g4.PlusButtonForTest(4).Top < g4.PlusOtherButtonForTest.Top
                        && g4.MinusButtonForTest(1).Left == g4.MinusButtonForTest(2).Left
                        && g4.PlusButtonForTest(1).Right < g4.MinusButtonForTest(1).Left;
                    bool titleOk = g4.TitleLabelForTest.Text.StartsWith("ĐIỀU CHỈNH MẶT HÀNG:", StringComparison.Ordinal)
                        && g4.QtyLabelForTest.Text.StartsWith("Số lượng ban đầu:", StringComparison.Ordinal);
                    g4FixOk = twoCols && titleOk && string.IsNullOrEmpty(FindClippedControls(g4));
                }
                finally { g4.Close(); }
            }

            using (var g5 = TouchNumpadDialog.CreateForPreview())
            {
                ShowFormOffscreen(g5, g5.Size);
                try
                {
                    TouchButton k1 = g5.KeyForTest("1"), k2 = g5.KeyForTest("2"), k3 = g5.KeyForTest("3");
                    TouchButton k4 = g5.KeyForTest("4"), k7 = g5.KeyForTest("7"), k0 = g5.KeyForTest("0");
                    TouchButton kDot = g5.KeyForTest("."), k000 = g5.KeyForTest("000");
                    g5FixOk = k1.Top == k2.Top && k2.Top == k3.Top
                        && k1.Left < k2.Left && k2.Left < k3.Left
                        && k1.Top < k4.Top && k4.Top < k7.Top && k7.Top < k0.Top && k0.Top < k000.Top
                        && k0.Top == kDot.Top && kDot.Top == g5.OkButtonForTest.Top
                        && k000.Top == g5.CancelButtonForTest.Top
                        && string.IsNullOrEmpty(FindClippedControls(g5));
                }
                finally { g5.Close(); }
            }

            using (var g7 = TouchGroupDiscountDialog.CreateForPreview())
            {
                ShowFormOffscreen(g7, new Size(1366, 768));
                try
                {
                    g7FixOk = g7.TitleLabelForTest.Text == "GIẢM GIÁ THEO NHÓM HÀNG"
                        && g7.FieldButtonForTest(0).Top < g7.FieldButtonForTest(1).Top
                        && g7.FieldButtonForTest(1).Top < g7.FieldButtonForTest(2).Top
                        && g7.FieldButtonForTest(2).Top < g7.FieldButtonForTest(3).Top
                        && g7.ApplyButtonForTest.Left < g7.CancelButtonForTest.Left
                        && g7.ApplyButtonForTest.Top == g7.CancelButtonForTest.Top
                        && !HasWindowsScrollBar(g7)
                        && string.IsNullOrEmpty(FindClippedControls(g7));
                }
                finally { g7.Close(); }
            }

            using (var openDlg = new TouchOpenItemDialog(new ServiceMenuItem { Name = "Món mở test", SellPrice = 25000m }, null))
            {
                ShowFormOffscreen(openDlg, openDlg.Size);
                try
                {
                    openDlg.KeyboardForTest.FindKeyForTest("Đóng").PerformClick();
                    openCloseCancelOk = openDlg.DialogResult == DialogResult.Cancel && openDlg.Result == null;
                }
                finally { if (!openDlg.IsDisposed) openDlg.Close(); }
            }

            Check("POS Cảm ứng §7 P3 Sửa phần 2 đúng ảnh gốc (G4 2 cột dọc, G5 1-2-3 trên cùng, G7 4 hàng, Đóng QWERTY OpenItem = Hủy bỏ)",
                g4FixOk && g5FixOk && g7FixOk && openCloseCancelOk,
                "g4=" + g4FixOk + ", g5=" + g5FixOk + ", g7=" + g7FixOk + ", openCancel=" + openCloseCancelOk);
        }

        private static ServiceOrderHeader OpenSeededTouchPayBill(TableService svc, TouchPayFixture fx, string tableId, string prodId, decimal qty)
        {
            ServiceOpResult open = svc.OpenTable(tableId, true);
            if (!open.Ok || open.Bill == null)
                throw new InvalidOperationException("OpenTable failed: " + open.ErrorMessage);
            fx.CreatedBillIds.Add(open.Bill.Id);
            ServiceOpResult add = svc.AddItem(open.Bill.Id, tableId, prodId, qty);
            if (!add.Ok || add.Bill == null)
                throw new InvalidOperationException("AddItem failed: " + add.ErrorMessage);
            return add.Bill;
        }

        private static void CleanupTouchPayFixture(string db, TouchPayFixture fx)
        {
            if (fx == null) return;
            try
            {
                foreach (string cid in fx.CreatedCancelIds)
                {
                    BookingExec(db, "DELETE FROM TDONHANGHUYCHITIET WHERE TDONHANGHUYID = @I", "@I", cid);
                    BookingExec(db, "DELETE FROM TDONHANGHUY WHERE ID = @I", "@I", cid);
                }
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
                if (fx.CustomerId != null)
                    BookingExec(db, "DELETE FROM DKHACHHANG WHERE ID = @I", "@I", fx.CustomerId);
                foreach (string pid in new[] { fx.ProdFoodId, fx.ProdDrinkId })
                    if (pid != null) BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", pid);
                foreach (string gid in new[] { fx.GroupFoodId, fx.GroupDrinkId })
                    if (gid != null) BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", gid);
                foreach (string tid in new[]
                {
                    fx.TableMoveSrcDtId, fx.TableMoveDstDtId, fx.TableMoveSrcTcId, fx.TableMoveDstTcId,
                    fx.TableMergeSrcDtId, fx.TableMergeDstDtId, fx.TableMergeSrcTcId, fx.TableMergeDstTcId,
                    fx.TablePayDtId, fx.TablePayTcId, fx.TablePayExtra1Id,
                    fx.TableOldDate0Id, fx.TableOldDate1Id
                })
                    if (tid != null) BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", tid);
                foreach (string aid in new[] { fx.Area1Id, fx.Area2Id })
                    if (aid != null) BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", aid);
                if (fx.WarehouseId != null)
                    BookingExec(db, "DELETE FROM DKHOHANG WHERE ID = @I", "@I", fx.WarehouseId);
                if (fx.CreatedBankId != null)
                    BookingExec(db, "DELETE FROM DTAIKHOANNGANHANG WHERE ID = @I", "@I", fx.CreatedBankId);
            }
            catch { }
        }
    }
}
