using System;
using System.Collections.Generic;
using FastReport;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private sealed class TouchStatsFixture
        {
            public string Tag;
            public DateTime Day1;
            public DateTime Day2;
            public string StoreId;
            public string WarehouseId;
            public string UnitId;
            public string AreaId;
            public string Table1Id;
            public string Table2Id;
            public string GroupId;
            public string ProdAId;
            public string ProdBId;
            public string ProdMatId;
            public string CustomerId;

            public string User1Id;
            public string User2Id;

            public string BillU1D1AId;
            public string BillU1D1BId;
            public string BillU2D1Id;
            public string BillU1D2Id;
            public string BillUnpaidId;
            public string BillCancelledId;

            public readonly List<string> CreatedBillIds = new List<string>();
            public readonly List<string> CreatedVoucherIds = new List<string>();
        }

        private static void TouchPosStatsTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            bool oldUsd = SystemConfig.GiaBanLeUsd;
            bool oldPickTemplate = SystemConfig.LuaChonMauKhiIn;
            bool oldPreviewBeforePrint = SystemConfig.HienThiTruocKhiIn;

            TouchStatsFixture fx = SeedTouchStatsFixture(db);
            try
            {
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "GiaBanLeUsd", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "LuaChonMauKhiIn", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "HienThiTruocKhiIn", DataType = 3, IntValue = 0 }
                }, "selftest");
                SystemConfig.Reload(db);

                UserSession u1 = MakeStatsSession(db, fx.User1Id, "tk_u1", "Thu ngân TK 1", true, new FunctionPermissions(true));
                UserSession u2 = MakeStatsSession(db, fx.User2Id, "tk_u2", "Thu ngân TK 2", true, new FunctionPermissions(true));

                var noStatsPerms = new FunctionPermissions(false);
                noStatsPerms.Add(ServiceOrderConstants.FuncXemDonGia, "Xem đơn giá", RoleModes.View);
                UserSession uNoStats = MakeStatsSession(db, fx.User1Id, "tk_nostats", "Không quyền TK", false, noStatsPerms);

                var noPricePerms = new FunctionPermissions(false);
                noPricePerms.Add(ServiceOrderConstants.FuncThongKe, "Thống kê", RoleModes.View);
                UserSession uNoPrice = MakeStatsSession(db, fx.User1Id, "tk_noprice", "Không xem giá TK", false, noPricePerms);

                var noReprintPerms = new FunctionPermissions(false);
                noReprintPerms.Add(ServiceOrderConstants.FuncThongKe, "Thống kê", RoleModes.View);
                noReprintPerms.Add(ServiceOrderConstants.FuncXemDonGia, "Xem đơn giá", RoleModes.View);
                UserSession uNoReprint = MakeStatsSession(db, fx.User1Id, "tk_noreprint", "Không in lại TK", false, noReprintPerms);

                TouchPosStatsCalculatorTests();
                TouchStatsData u1Day1 = TouchPosStatsRepositoryAndServiceTests(u1, u2, fx);
                TouchPosStatsShiftClosingTemplatesTests(db, u1, u1Day1);
                TouchPosStatsUiTests(db, cfgRepo, u1, uNoStats, uNoPrice, uNoReprint, fx);
            }
            finally
            {
                TouchDatePickerDialog.PromptOverrideForTest = null;
                TouchPrintTemplatePickerDialog.PromptOverrideForTest = null;
                TouchReLoginDialog.PromptOverrideForTest = null;
                TouchStatsForm.PromptOverrideForTest = null;

                CleanupTouchStatsFixture(db, fx);

                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "GiaBanLeUsd", DataType = 3, IntValue = oldUsd ? 30 : 0 },
                    new ConfigChange { Name = "LuaChonMauKhiIn", DataType = 3, IntValue = oldPickTemplate ? 30 : 0 },
                    new ConfigChange { Name = "HienThiTruocKhiIn", DataType = 3, IntValue = oldPreviewBeforePrint ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }

        private static UserSession MakeStatsSession(
            string db, string userId, string userName, string displayName, bool isAdmin, FunctionPermissions perms)
        {
            return new UserSession
            {
                UserId = userId,
                UserName = userName,
                DisplayName = displayName,
                RoleText = isAdmin ? "Quản trị viên" : "Nhân viên",
                IsAdmin = isAdmin,
                DatabasePath = db,
                Permissions = perms
            };
        }

        private static void TouchPosStatsCalculatorTests()
        {
            var bills = new List<TouchStatsBillRow>
            {
                new TouchStatsBillRow
                {
                    TienMat = 100000m, ChuyenKhoan = 50000m, The = 40000m,
                    Voucher = 20000m, TheTraTruoc = 30000m, TruTichLuy = 10000m,
                    CongNo = 15000m, TienThanhToan = 250000m
                },
                new TouchStatsBillRow
                {
                    TienMat = 60000m, ChuyenKhoan = 25000m, The = 0m,
                    Voucher = 5000m, TheTraTruoc = 0m, TruTichLuy = 2000m,
                    CongNo = 5000m, TienThanhToan = 92000m
                }
            };
            var cashFlows = new List<TouchStatsCashFlowRow>
            {
                new TouchStatsCashFlowRow { Thu = 80000m, Chi = 0m },
                new TouchStatsCashFlowRow { Thu = 0m, Chi = 35000m }
            };

            TouchStatsSummary s = TouchStatsCalculator.ComputeSummary(bills, cashFlows);
            // TỔNG = TienMat(160k) + The(40k) + ChuyenKhoan(75k) + Thu(80k) - Chi(35k) = 320k
            // (KHÔNG cộng Voucher 25k, TheTraTruoc 30k, TruTichLuy 12k, CongNo 20k)
            bool calcOk = s.TienMat == 160000m
                && s.ChuyenKhoan == 75000m
                && s.The == 40000m
                && s.Voucher == 25000m
                && s.TheTraTruoc == 30000m
                && s.TruTichLuy == 12000m
                && s.CongNo == 20000m
                && s.TienThanhToan == 342000m
                && s.TongThu == 80000m
                && s.TongChi == 35000m
                && s.ThuChi == 45000m
                && s.Tong == 320000m;

            string fN0 = TouchStatsCalculator.FormatMoney(123456m, false);
            string fN2 = TouchStatsCalculator.FormatMoney(123456.5m, true);
            bool fmtOk = fN0 == "123.456" && fN2 == "123.456,50";

            Check("POS Cảm ứng Mốc 2 Thống kê: hàm thuần tính đủ 9 ô tổng (TỔNG không cộng voucher/thẻ TT/tích lũy/nợ) và định dạng n0/n2",
                calcOk && fmtOk,
                "calc=" + calcOk + ", tong=" + s.Tong + ", n0=" + fN0 + ", n2=" + fN2);
        }

        private static TouchStatsData TouchPosStatsRepositoryAndServiceTests(
            UserSession u1, UserSession u2, TouchStatsFixture fx)
        {
            var svc1 = new TouchStatsService(u1);
            var svc2 = new TouchStatsService(u2);

            TouchStatsData d1 = svc1.LoadForCurrentUser(fx.Day1);
            TouchStatsData d2 = svc1.LoadForCurrentUser(fx.Day2);
            TouchStatsData u2d1 = svc2.LoadForCurrentUser(fx.Day1);

            // u1 ngày Day1 chỉ có đúng 2 bill hợp lệ (BillU1D1A + BillU1D1B); không có u2, Day2, chưa TT, đã hủy
            bool u1BillsOk = d1.Bills.Count == 2
                && d1.Bills.Exists(b => b.Id == fx.BillU1D1AId)
                && d1.Bills.Exists(b => b.Id == fx.BillU1D1BId)
                && !d1.Bills.Exists(b => b.Id == fx.BillU2D1Id || b.Id == fx.BillU1D2Id || b.Id == fx.BillUnpaidId || b.Id == fx.BillCancelledId);

            // BillA: TM=100k, CK=50k, THE=30k, VOU=20k, TTT=10k, TTL=5k, CN=15k, TT=215k
            // BillB: TM=80k, CK=20k, THE=0, VOU=0, TTT=0, TTL=0, CN=0, TT=100k
            // ThuChi u1 Day1: Thu=60k, Chi=25k -> ThuChi=35k (bỏ STATUS=0, bỏ u2, bỏ Day2)
            // TỔNG = (100+80) + (30+0) + (50+20) + 60 - 25 = 315k
            TouchStatsSummary s1 = d1.Summary;
            bool u1SumOk = s1.TienMat == 180000m
                && s1.ChuyenKhoan == 70000m
                && s1.The == 30000m
                && s1.Voucher == 20000m
                && s1.TheTraTruoc == 10000m
                && s1.TruTichLuy == 5000m
                && s1.CongNo == 15000m
                && s1.TienThanhToan == 315000m
                && s1.TongThu == 60000m
                && s1.TongChi == 25000m
                && s1.ThuChi == 35000m
                && s1.Tong == 315000m
                && d1.CashFlows.Count == 2;

            // Mặt hàng gộp đúng:
            // BillA: ProdA (SL 2, DG 50k, GG 0%, TT 100k) + ProdB (SL 1, DG 40k, GG 10%, TT 36k) + dòng combo con (bỏ) + xuất vật tư (bỏ)
            // BillB: ProdA (SL 3, DG 50k, GG 0%, TT 150k) -> gộp ProdA thành SL 5, TT 250k; ProdB giữ riêng SL 1, TT 36k
            TouchStatsItemRow itemA = d1.Items.Find(x => x.ItemName == "TK Cà phê " + fx.Tag);
            TouchStatsItemRow itemB = d1.Items.Find(x => x.ItemName == "TK Trà sữa " + fx.Tag);
            bool itemsGroupedOk = d1.Items.Count == 2
                && itemA != null && itemA.Quantity == 5m && itemA.Amount == 250000m && itemA.UnitPrice == 50000m && itemA.DiscountRate == 0m
                && itemB != null && itemB.Quantity == 1m && itemB.Amount == 36000m && itemB.UnitPrice == 40000m && itemB.DiscountRate == 10m;

            // u1 ngày Day2 chỉ có BillU1D2 (TM=70k), u2 ngày Day1 chỉ có BillU2D1 (TM=90k)
            bool otherDayAndUserOk = d2.Bills.Count == 1 && d2.Bills[0].Id == fx.BillU1D2Id && d2.Summary.TienMat == 70000m
                && u2d1.Bills.Count == 1 && u2d1.Bills[0].Id == fx.BillU2D1Id && u2d1.Summary.TienMat == 90000m;

            Check("POS Cảm ứng Mốc 2 Thống kê: truy vấn lọc đúng người dùng/ngày/STATUS=30/DATHANHTOAN=30, gộp mặt hàng và bỏ combo con/xuất vật tư",
                u1BillsOk && u1SumOk && itemsGroupedOk && otherDayAndUserOk,
                "bills=" + u1BillsOk + ", sum=" + u1SumOk + ", items=" + itemsGroupedOk + ", other=" + otherDayAndUserOk);

            return d1;
        }

        private static void TouchPosStatsShiftClosingTemplatesTests(string db, UserSession u1, TouchStatsData data)
        {
            var repo = new PrintTemplateRepository(db);
            List<PrintTemplateRecord> templates = repo.LoadTemplatesForForm(PrintConstants.ShiftClosingReportFormId);
            CompanyPrintInfo company = FormPrintCoordinator.LoadCompanyInfoSafe(db);
            string printedBy = DocumentPrintCoordinator.ResolvePrintedBy(u1);
            DateTime now = new TouchStatsRepository(db).GetServerTimestamp();

            int preparedOk = 0;
            var errors = new List<string>();
            for (int i = 0; i < templates.Count; i++)
            {
                PrintTemplateRecord tpl = templates[i];
                using (PrintJobData job = ShiftClosingReportDataBuilder.Build(data, company, printedBy, now))
                {
                    job.ConfigVisibilityById = repo.LoadConfigVisibilityForTemplate(tpl);
                    Report prepared;
                    string err;
                    if (FastReportEngine.TryPrepare(tpl, job, out prepared, out err))
                    {
                        using (prepared)
                        {
                            if (prepared.PreparedPages != null && prepared.PreparedPages.Count > 0)
                                preparedOk++;
                            else
                                errors.Add((tpl.Name ?? tpl.Id) + ": 0 trang");
                        }
                    }
                    else
                    {
                        errors.Add((tpl.Name ?? tpl.Id) + ": " + OneLine(err));
                    }
                }
            }

            Check("POS Cảm ứng Mốc 2 Thống kê: nạp đủ 4 mẫu Báo cáo kết ca (1f516fe7) và Prepare thành công không lỗi (không gửi máy in)",
                templates.Count >= 4 && preparedOk == templates.Count && errors.Count == 0,
                "found=" + templates.Count + ", prepared=" + preparedOk + ", err=" + OneLine(string.Join("; ", errors.ToArray())));
        }

        private static TouchStatsFixture SeedTouchStatsFixture(string db)
        {
            DateTime now = new TouchStatsRepository(db).GetServerTimestamp();
            var fx = new TouchStatsFixture
            {
                Tag = DbHelper.NewId().Substring(0, 6),
                Day1 = now.Date,
                Day2 = now.Date.AddDays(-1),
                User1Id = "selftest-tk-u1-" + DbHelper.NewId().Substring(0, 6),
                User2Id = "selftest-tk-u2-" + DbHelper.NewId().Substring(0, 6)
            };

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                fx.StoreId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME"));
                fx.UnitId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME"));

                fx.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 'selftest', @T)",
                    "@I", fx.WarehouseId, "@N", "KHO TK " + fx.Tag, "@S", fx.StoreId, "@T", now);

                fx.AreaId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZTK1', 'selftest', @T)",
                    "@I", fx.AreaId, "@N", "KV TK " + fx.Tag, "@W", fx.WarehouseId, "@T", now);

                fx.Table1Id = InsertTestTable(conn, tx, "TK-B1-" + fx.Tag, fx.AreaId, 0, now);
                fx.Table2Id = InsertTestTable(conn, tx, "TK-B2-" + fx.Tag, fx.AreaId, 0, now);

                fx.GroupId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '1', '', '', 'ZZTK1', 30, 'selftest', @T)",
                    "@I", fx.GroupId, "@N", "Nhom TK " + fx.Tag, "@T", now);

                fx.ProdAId = InsertTouchProduct(conn, tx, "TK Cà phê " + fx.Tag, fx.GroupId, fx.UnitId, "0", 50000m, 50000m, 0, 0, null, now);
                fx.ProdBId = InsertTouchProduct(conn, tx, "TK Trà sữa " + fx.Tag, fx.GroupId, fx.UnitId, "0", 40000m, 40000m, 0, 0, null, now);
                fx.ProdMatId = InsertTouchProduct(conn, tx, "TK Đường " + fx.Tag, fx.GroupId, fx.UnitId, "2", 5000m, 5000m, 0, 0, null, now);

                fx.CustomerId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DIACHI, DIENTHOAI, DIEMTICHLUYBANDAU, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @M, @N, '123 Test', '0901234567', 0, 0, 30, 'selftest', @T)",
                    "@I", fx.CustomerId, "@M", "KHTK-" + fx.Tag, "@N", "Khách TK " + fx.Tag, "@T", now);

                // Bill 1: u1, Day1, đã TT, đủ các kênh thanh toán
                fx.BillU1D1AId = InsertStatsBill(conn, tx, fx, "TK-HD01-" + fx.Tag, fx.Day1.AddHours(9), fx.Table1Id, fx.User1Id,
                    30, 30, 3, 230000m, 100000m, 50000m, 30000m, 20000m, 10000m, 5000m, 15000m, 215000m, now);
                InsertStatsLine(conn, tx, fx.BillU1D1AId, fx.ProdAId, "TK Cà phê " + fx.Tag, fx.UnitId, fx.WarehouseId, 2m, 50000m, 0m, 100000m, "", 0, now);
                InsertStatsLine(conn, tx, fx.BillU1D1AId, fx.ProdBId, "TK Trà sữa " + fx.Tag, fx.UnitId, fx.WarehouseId, 1m, 40000m, 10m, 36000m, "", 0, now);
                InsertStatsLine(conn, tx, fx.BillU1D1AId, fx.ProdBId, "TK Combo con " + fx.Tag, fx.UnitId, fx.WarehouseId, 1m, 0m, 0m, 0m, "parent-1", 0, now);
                InsertStatsLine(conn, tx, fx.BillU1D1AId, fx.ProdMatId, "TK Đường " + fx.Tag, fx.UnitId, fx.WarehouseId, 2m, 0m, 0m, 0m, "", 30, now);

                // Bill 2: u1, Day1, đã TT, trùng ProdA để kiểm gộp mặt hàng
                fx.BillU1D1BId = InsertStatsBill(conn, tx, fx, "TK-HD02-" + fx.Tag, fx.Day1.AddHours(11), fx.Table2Id, fx.User1Id,
                    30, 30, 2, 100000m, 80000m, 20000m, 0m, 0m, 0m, 0m, 0m, 100000m, now);
                InsertStatsLine(conn, tx, fx.BillU1D1BId, fx.ProdAId, "TK Cà phê " + fx.Tag, fx.UnitId, fx.WarehouseId, 3m, 50000m, 0m, 150000m, "", 0, now);

                // Bill 3: u2, Day1, đã TT (không được hiện cho u1)
                fx.BillU2D1Id = InsertStatsBill(conn, tx, fx, "TK-HD-U2-" + fx.Tag, fx.Day1.AddHours(10), fx.Table1Id, fx.User2Id,
                    30, 30, 1, 90000m, 90000m, 0m, 0m, 0m, 0m, 0m, 0m, 90000m, now);

                // Bill 4: u1, Day2, đã TT (chỉ hiện khi đổi sang Day2)
                fx.BillU1D2Id = InsertStatsBill(conn, tx, fx, "TK-HD-D2-" + fx.Tag, fx.Day2.AddHours(14), fx.Table2Id, fx.User1Id,
                    30, 30, 4, 70000m, 70000m, 0m, 0m, 0m, 0m, 0m, 0m, 70000m, now);
                InsertStatsLine(conn, tx, fx.BillU1D2Id, fx.ProdBId, "TK Trà sữa " + fx.Tag, fx.UnitId, fx.WarehouseId, 2m, 35000m, 0m, 70000m, "", 0, now);

                // Bill 5: u1, Day1, CHƯA thanh toán (không được hiện)
                fx.BillUnpaidId = InsertStatsBill(conn, tx, fx, "TK-HD-OPEN-" + fx.Tag, fx.Day1.AddHours(12), fx.Table1Id, fx.User1Id,
                    30, 0, 1, 55000m, 55000m, 0m, 0m, 0m, 0m, 0m, 0m, 55000m, now);

                // Bill 6: u1, Day1, ĐÃ HỦY STATUS = 0 (không được hiện)
                fx.BillCancelledId = InsertStatsBill(conn, tx, fx, "TK-HD-HUY-" + fx.Tag, fx.Day1.AddHours(13), fx.Table1Id, fx.User1Id,
                    0, 30, 1, 45000m, 45000m, 0m, 0m, 0m, 0m, 0m, 0m, 45000m, now);

                // Thu chi u1 Day1 (hợp lệ: 60k thu, 25k chi)
                InsertStatsVoucher(conn, tx, fx, "TK-PT01-" + fx.Tag, fx.Day1.AddHours(8), fx.User1Id, 30, 0, "Khách A", "Thu đầu ca", 60000m, 0m, now);
                InsertStatsVoucher(conn, tx, fx, "TK-PC01-" + fx.Tag, fx.Day1.AddHours(10), fx.User1Id, 30, 1, "Chợ", "Mua đá", 0m, 25000m, now);
                // Thu chi loại trừ: STATUS=0, user2, Day2
                InsertStatsVoucher(conn, tx, fx, "TK-PT-DEL-" + fx.Tag, fx.Day1.AddHours(9), fx.User1Id, 0, 0, "Xóa", "Phiếu hủy", 99000m, 0m, now);
                InsertStatsVoucher(conn, tx, fx, "TK-PT-U2-" + fx.Tag, fx.Day1.AddHours(9), fx.User2Id, 30, 0, "U2", "Phiếu U2", 88000m, 0m, now);
                InsertStatsVoucher(conn, tx, fx, "TK-PT-D2-" + fx.Tag, fx.Day2.AddHours(9), fx.User1Id, 30, 0, "D2", "Phiếu D2", 40000m, 0m, now);
            });
            return fx;
        }

        private static string InsertStatsBill(
            FbConnection conn, FbTransaction tx, TouchStatsFixture fx,
            string name, DateTime ngay, string tableId, string payUserId,
            int status, int paidFlag, int guests, decimal tongCong,
            decimal tienMat, decimal ck, decimal the, decimal voucher,
            decimal theTraTruoc, decimal truTichLuy, decimal congNo, decimal tienThanhToan, DateTime now)
        {
            string id = DbHelper.NewId();
            fx.CreatedBillIds.Add(id);
            DbHelper.Exec(conn, tx,
                "INSERT INTO TDONHANG (" +
                "ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, BATDAU, KETTHUC, GIOTHANHTOAN, " +
                "DBANID, DKHACHHANGID, DCUAHANGID, SOKHACH, USERTHANHTOANID, " +
                "TIENHANG, TONGCONG, TIENMAT, CHUYENKHOAN, THE, VOUCHER, THETRATRUOC, TRUTICHLUY, CONGNO, TIENTHANHTOAN, " +
                "USERCREATEDID, TIMECREATED) " +
                "VALUES (" +
                "@I, @N, 0, @ST, @PD, @NG, @BD, @KT, @KT, " +
                "@TB, @KH, @CH, @SK, @UTT, " +
                "@TC, @TC, @TM, @CK, @TH, @VO, @TTT, @TTL, @CN, @TT, " +
                "@UTT, @NOW)",
                "@I", id, "@N", name, "@ST", status, "@PD", paidFlag,
                "@NG", ngay, "@BD", ngay.AddMinutes(-30), "@KT", ngay,
                "@TB", tableId, "@KH", fx.CustomerId, "@CH", fx.StoreId, "@SK", guests, "@UTT", payUserId,
                "@TC", tongCong, "@TM", tienMat, "@CK", ck, "@TH", the, "@VO", voucher,
                "@TTT", theTraTruoc, "@TTL", truTichLuy, "@CN", congNo, "@TT", tienThanhToan, "@NOW", now);
            return id;
        }

        private static void InsertStatsLine(
            FbConnection conn, FbTransaction tx, string billId, string prodId, string itemName,
            string unitId, string warehouseId, decimal qty, decimal price, decimal discRate, decimal amt,
            string comboParentId, int xuatVatTu, DateTime now)
        {
            DbHelper.Exec(conn, tx,
                "INSERT INTO TDONHANGCHITIET (" +
                "ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, DKHOHANGID, " +
                "SLXUAT, SLXUATCHUAQUYDOI, SLNHAP, SLNHAPCHUAQUYDOI, DONGIA, TILEGIAMGIA, THANHTIEN, " +
                "COMBOPARENTID, XUATVATTU, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @B, @P, @N, @U, @W, @Q, @Q, 0, 0, @DG, @GG, @TT, @CP, @XV, 30, 'selftest', @T)",
                "@I", DbHelper.NewId(), "@B", billId, "@P", prodId, "@N", itemName,
                "@U", unitId, "@W", warehouseId, "@Q", qty, "@DG", price, "@GG", discRate, "@TT", amt,
                "@CP", comboParentId ?? "", "@XV", xuatVatTu, "@T", now);
        }

        private static void InsertStatsVoucher(
            FbConnection conn, FbTransaction tx, TouchStatsFixture fx,
            string name, DateTime ngay, string userId, int status, int loai,
            string objName, string desc, decimal thu, decimal chi, DateTime now)
        {
            string id = DbHelper.NewId();
            fx.CreatedVoucherIds.Add(id);
            DbHelper.Exec(conn, tx,
                "INSERT INTO TTHUCHI (ID, NAME, NGAY, LOAI, TENDOITUONG, DIENGIAI, THU, CHI, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @D, @L, @O, @G, @TH, @CH, @S, @U, @T)",
                "@I", id, "@N", name, "@D", ngay, "@L", loai, "@O", objName, "@G", desc,
                "@TH", thu, "@CH", chi, "@S", status, "@U", userId, "@T", now);
        }

        private static void CleanupTouchStatsFixture(string db, TouchStatsFixture fx)
        {
            if (fx == null) return;
            try
            {
                foreach (string vid in fx.CreatedVoucherIds)
                    BookingExec(db, "DELETE FROM TTHUCHI WHERE ID = @I", "@I", vid);
                foreach (string bid in fx.CreatedBillIds)
                {
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", bid);
                }
                if (fx.CustomerId != null)
                    BookingExec(db, "DELETE FROM DKHACHHANG WHERE ID = @I", "@I", fx.CustomerId);
                foreach (string pid in new[] { fx.ProdAId, fx.ProdBId, fx.ProdMatId })
                    if (pid != null) BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", pid);
                if (fx.GroupId != null)
                    BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", fx.GroupId);
                foreach (string tid in new[] { fx.Table1Id, fx.Table2Id })
                    if (tid != null) BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", tid);
                if (fx.AreaId != null)
                    BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", fx.AreaId);
                if (fx.WarehouseId != null)
                    BookingExec(db, "DELETE FROM DKHOHANG WHERE ID = @I", "@I", fx.WarehouseId);
            }
            catch { }
        }
    }
}
