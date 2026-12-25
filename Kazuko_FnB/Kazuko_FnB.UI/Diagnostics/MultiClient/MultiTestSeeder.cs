#if DEBUG
using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    internal sealed class SeededBillInfo
    {
        public string BillId { get; set; }
        public string TableId { get; set; }
        public decimal TongCong { get; set; }
    }

    internal static class MultiTestSeeder
    {
        private const string ActorId = "multitest-seed";

        /// <summary>
        /// Đặt tường minh toàn bộ khóa SCONFIG ảnh hưởng tới kết quả ca thử, rồi nạp lại SystemConfig.
        /// Không dựa vào giá trị đang có sẵn trong CSDL.
        /// </summary>
        public static void ApplyCaseConfig(
            string db,
            InvoiceCycleMode cycleMode,
            bool enableVoucher,
            bool enablePrepaidCard,
            bool enablePoints,
            decimal pointRate = 1000m)
        {
            var changes = new List<KeyValuePair<string, Tuple<int, decimal>>>
            {
                Cfg("SoHoaDonQuayVongTheo", (int)cycleMode, 0m),
                Cfg("ChoPhepAmKho", 0, 0m),
                Cfg("ChoPhepKhachNo", 0, 0m),
                Cfg("CoThanhToanVoucher", enableVoucher ? 30 : 0, 0m),
                Cfg("LuaChonVoucherTuDanhSach", enableVoucher ? 30 : 0, 0m),
                Cfg("SuDungTheTraTruoc", enablePrepaidCard ? 30 : 0, 0m),
                Cfg("CoThanhToanThe", 0, 0m),
                Cfg("CoThanhToanChuyenKhoan", 0, 0m),
                Cfg("SuDungDiemTichLuyDeThanhToan", enablePoints ? 30 : 0, 0m),
                Cfg("CachTinhDiem", 1, 0m),
                Cfg("DoanhSoTuongUngVoi1Diem", 0, 0m),
                Cfg("QuyDoi1DiemSangTien", (int)pointRate, pointRate),
                Cfg("TuDongNangCapThanhVienKhiDatHanMuc", 0, 0m),
                Cfg("LamTronTien", 1000, 1000m),
                Cfg("BatBuocInKhiThanhToan", 0, 0m),
                Cfg("BatBuocNhapNhanVienBanHang", 0, 0m),
                Cfg("BatChucNangKiemSoatOrder", 0, 0m),
                Cfg("HeThongChayNhieuMayTram", 0, 0m),
                Cfg("CachChonNgayGiaoDich", 1, 0m),
                Cfg("CoThueSuat", 0, 0m),
                Cfg("MacDinhThueSuat", 0, 0m),
                Cfg("CoPhiDichVu", 0, 0m),
                Cfg("MacDinhPhiDichVu", 0, 0m),
                Cfg("MacDinhGiamGia", 0, 0m),
                Cfg("SuDungMatHangMacDinh", 0, 0m),
                Cfg("KichHoatKhuyenMaiTuDong", 0, 0m),
                Cfg("KichHoatLuuVetHoatDong", 0, 0m),
                Cfg("SuDungChucNangTamUngTrongDonHang", 0, 0m),
                Cfg("TuDongTinhGiaVon", 0, 0m),
                Cfg("BatBuocChonNhaCungCapTrongNhapKho", 0, 0m),
                Cfg("PhanQuyenTruyCapTheoKhuVuc", 0, 0m),
                Cfg("NhapMotMatHangNhieuLanTrongPhieu", 0, 0m),
                Cfg("TuDongDoiGioVaoVeTruoc", 0, 0m)
            };

            var cfgRepo = new ConfigRepository(db);
            DateTime now = DbHelper.Now();

            foreach (KeyValuePair<string, Tuple<int, decimal>> kv in changes)
            {
                int updated = cfgRepo.Save(new[]
                {
                    new ConfigChange
                    {
                        Name = kv.Key,
                        DataType = 3,
                        IntValue = kv.Value.Item1,
                        DecimalValue = kv.Value.Item2
                    }
                }, ActorId);

                if (updated == 0)
                {
                    DbHelper.InTransaction(db, (conn, tx) =>
                    {
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO SCONFIG (ID, NAME, DATATYPE, INTVALUE, DECIMALVALUE, STATUS, USERCREATEDID, TIMECREATED) " +
                            "VALUES (@I, @N, 3, @IV, @DV, 30, @U, @T)",
                            "@I", DbHelper.NewId(),
                            "@N", kv.Key,
                            "@IV", kv.Value.Item1,
                            "@DV", kv.Value.Item2,
                            "@U", ActorId,
                            "@T", now);
                    });
                }
            }

            // Tắt các đợt khuyến mại có sẵn trên bản chép để không làm lệch tổng tiền bill mẫu.
            DbHelper.InTransaction(db, (conn, tx) =>
            {
                DbHelper.Exec(conn, tx,
                    "UPDATE DDOTKHUYENMAI SET NGUNGAPDUNG = 30 WHERE COALESCE(NGUNGAPDUNG, 0) = 0");
            });

            SystemConfig.Reload(db);
        }

        public static void SetConfigInt(string db, string key, int intValue, decimal decimalValue = 0m)
        {
            var cfgRepo = new ConfigRepository(db);
            int updated = cfgRepo.Save(new[]
            {
                new ConfigChange
                {
                    Name = key,
                    DataType = 3,
                    IntValue = intValue,
                    DecimalValue = decimalValue
                }
            }, ActorId);

            if (updated == 0)
            {
                DateTime now = DbHelper.Now();
                DbHelper.InTransaction(db, (conn, tx) =>
                {
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO SCONFIG (ID, NAME, DATATYPE, INTVALUE, DECIMALVALUE, STATUS, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @N, 3, @IV, @DV, 30, @U, @T)",
                        "@I", DbHelper.NewId(),
                        "@N", key,
                        "@IV", intValue,
                        "@DV", decimalValue,
                        "@U", ActorId,
                        "@T", now);
                });
            }

            SystemConfig.Reload(db);
        }

        public static void ResolveOrCreateStore(FbConnection conn, FbTransaction tx, DateTime now, out string storeId, out string storeName)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT FIRST 1 ID, NAME FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME");
            if (dt.Rows.Count > 0)
            {
                storeId = DbHelper.Str(dt.Rows[0]["ID"]);
                storeName = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "Cửa hàng";
                return;
            }
            storeId = DbHelper.NewId();
            storeName = "CH MultiTest";
            DbHelper.Exec(conn, tx,
                "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @U, @T)",
                "@I", storeId, "@N", storeName, "@U", ActorId, "@T", now);
        }

        public static void ResolveOrCreateUnit(FbConnection conn, FbTransaction tx, DateTime now, out string unitId, out string unitName)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT FIRST 1 ID, NAME FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME");
            if (dt.Rows.Count > 0)
            {
                unitId = DbHelper.Str(dt.Rows[0]["ID"]);
                unitName = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "ĐVT";
                return;
            }
            unitId = DbHelper.NewId();
            unitName = "Lon";
            DbHelper.Exec(conn, tx,
                "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @U, @T)",
                "@I", unitId, "@N", unitName, "@U", ActorId, "@T", now);
        }

        public static string InsertWarehouse(FbConnection conn, FbTransaction tx, string name, string storeId, bool allowNegativeStock, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, CHOPHEPAMKHO, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, 30, @S, @A, @U, @T)",
                "@I", id,
                "@N", name,
                "@S", storeId,
                "@A", allowNegativeStock ? 30 : 0,
                "@U", ActorId,
                "@T", now);
            return id;
        }

        public static string InsertArea(FbConnection conn, FbTransaction tx, string name, string warehouseId, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZZM', @U, @T)",
                "@I", id,
                "@N", name,
                "@W", warehouseId,
                "@U", ActorId,
                "@T", now);
            return id;
        }

        public static string InsertTable(FbConnection conn, FbTransaction tx, string name, string areaId, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DBAN (ID, NAME, DKHUVUCID, CACHTINHGIO, DONGIA, TIENMOBAN, TRANGTHAI, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @A, 0, 0, 0, 0, 30, @U, @T)",
                "@I", id,
                "@N", name,
                "@A", areaId,
                "@U", ActorId,
                "@T", now);
            return id;
        }

        public static string InsertProductGroup(FbConnection conn, FbTransaction tx, string name, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, '', '1', '', '', 'ZZZM', 30, @U, @T)",
                "@I", id,
                "@N", name,
                "@U", ActorId,
                "@T", now);
            return id;
        }

        public static string InsertProduct(
            FbConnection conn,
            FbTransaction tx,
            string name,
            string groupId,
            string unitId,
            string typeId,
            decimal sellPrice,
            decimal buyPrice,
            DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIABAN2, GIAVON, GIANHAP, TAMKHOA, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, '', @N, @G, @U, @TY, @P, @P, @B, @B, 0, 30, @AC, @T)",
                "@I", id,
                "@N", name,
                "@G", groupId,
                "@U", unitId,
                "@TY", typeId,
                "@P", sellPrice,
                "@B", buyPrice,
                "@AC", ActorId,
                "@T", now);
            return id;
        }

        public static void InsertRecipe(FbConnection conn, FbTransaction tx, string productId, string materialId, decimal quantity, DateTime now)
        {
            DbHelper.Exec(conn, tx,
                "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) " +
                "VALUES (@I, 30, @U, @T, @P, @Q, @M)",
                "@I", DbHelper.NewId(),
                "@U", ActorId,
                "@T", now,
                "@P", productId,
                "@Q", quantity,
                "@M", materialId);
        }

        public static string InsertOpeningStock(
            FbConnection conn,
            FbTransaction tx,
            string orderName,
            string warehouseId,
            string storeId,
            string productId,
            string unitId,
            decimal quantity,
            DateTime now)
        {
            string orderId = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, @U, @T)",
                "@I", orderId,
                "@N", orderName,
                "@D", now.Date,
                "@W", warehouseId,
                "@S", storeId,
                "@U", ActorId,
                "@T", now);

            DbHelper.Exec(conn, tx,
                "INSERT INTO TDONHANGCHITIET (ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, DKHOHANGID, SLNHAP, SLNHAPCHUAQUYDOI, SLXUAT, SLXUATCHUAQUYDOI, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @O, @P, 'Ton dau MultiTest', @UN, @W, @Q, @Q, 0, 0, 30, @U, @T)",
                "@I", DbHelper.NewId(),
                "@O", orderId,
                "@P", productId,
                "@UN", unitId,
                "@W", warehouseId,
                "@Q", quantity,
                "@U", ActorId,
                "@T", now);

            return orderId;
        }

        public static string InsertCustomer(FbConnection conn, FbTransaction tx, string code, string name, int initialPoints, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DIACHI, DIEMTICHLUYBANDAU, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @M, @N, 'MultiTest', @P, 0, 30, @U, @T)",
                "@I", id,
                "@M", code,
                "@N", name,
                "@P", initialPoints,
                "@U", ActorId,
                "@T", now);
            return id;
        }

        public static string InsertVoucher(FbConnection conn, FbTransaction tx, string code, decimal value, DateTime expiryDate, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DVOUCHER (ID, NAME, GIATRI, NGAYPHATHANH, HANSUDUNG, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @V, @ISS, @EXP, 30, @U, @T)",
                "@I", id,
                "@N", code,
                "@V", value,
                "@ISS", now.Date.AddDays(-1),
                "@EXP", expiryDate.Date,
                "@U", ActorId,
                "@T", now);
            return id;
        }

        public static string InsertPrepaidCardWithBalance(
            FbConnection conn,
            FbTransaction tx,
            string code,
            decimal balance,
            string storeId,
            DateTime expiryDate,
            DateTime now)
        {
            string cardId = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DTHETRATRUOC (ID, NAME, NGAYHETHAN, KHOA, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @EXP, 0, 30, @U, @T)",
                "@I", cardId,
                "@N", code,
                "@EXP", expiryDate.Date,
                "@U", ActorId,
                "@T", now);

            DbHelper.Exec(conn, tx,
                "INSERT INTO TTHUCHI (ID, NAME, NGAY, LOAI, THU, CHI, CHUYENKHOAN, KHONGTHAYDOICONGNO, DTHETRATRUOCID, DCUAHANGID, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @D, 0, @B, 0, 0, 30, @C, @S, 30, @U, @T)",
                "@I", DbHelper.NewId(),
                "@N", "PT-MT-" + cardId.Substring(0, 8),
                "@D", now.Date,
                "@B", balance,
                "@C", cardId,
                "@S", storeId,
                "@U", ActorId,
                "@T", now);

            return cardId;
        }

        public static string InsertCashReason(FbConnection conn, FbTransaction tx, string name, bool isIncome, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @INC, @LT, 30, @U, @T)",
                "@I", id,
                "@N", name,
                "@INC", isIncome ? 30 : 0,
                "@LT", isIncome ? -1 : 2,
                "@U", ActorId,
                "@T", now);
            return id;
        }

        /// <summary>Đảm bảo quỹ tiền mặt của cửa hàng đủ lớn để mọi phiếu chi C6 không bị chặn vượt quỹ.</summary>
        public static void EnsureStoreCashBalance(string db, string storeId, decimal minRequired, DateTime now)
        {
            DbHelper.InTransaction(db, (conn, tx) =>
            {
                decimal current = VoucherService.GetCurrentStoreCashBalanceIn(conn, tx, storeId);
                if (current >= minRequired)
                    return;
                decimal topUp = (minRequired - current) + 10000000m;
                string tag = DbHelper.NewId().Substring(0, 8);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TTHUCHI (ID, NAME, NGAY, LOAI, THU, CHI, CHUYENKHOAN, KHONGTHAYDOICONGNO, DCUAHANGID, NOTE, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @D, 0, @A, 0, 0, 30, @S, 'MT-SEED-CASH', 30, @U, @T)",
                    "@I", DbHelper.NewId(),
                    "@N", "PT-SEED-" + tag,
                    "@D", now.Date,
                    "@A", topUp,
                    "@S", storeId,
                    "@U", ActorId,
                    "@T", now);
            });
        }

        /// <summary>Mở bàn và thêm 1 món TUẦN TỰ qua TableService (không tính giờ).</summary>
        public static SeededBillInfo OpenAndAddItemSequential(TableService svc, string tableId, string productId, decimal quantity)
        {
            ServiceOpResult open = svc.OpenTable(tableId, true);
            if (!open.Ok || open.Bill == null)
                throw new InvalidOperationException("Mở bàn mẫu thất bại: " + (open.ErrorMessage ?? ""));

            ServiceOpResult add = svc.AddItem(open.Bill.Id, tableId, productId, quantity);
            if (!add.Ok || add.Bill == null)
                throw new InvalidOperationException("Thêm món mẫu thất bại: " + (add.ErrorMessage ?? ""));

            // Quán nhiều máy thì bàn vừa mở đang do tiến trình điều phối giữ: nhả để các máy thử tranh nhau.
            svc.UnlockTable(tableId);

            return new SeededBillInfo
            {
                BillId = add.Bill.Id,
                TableId = tableId,
                TongCong = add.Bill.TongCong
            };
        }

        public static void EnsureStockProductTypes(FbConnection conn, FbTransaction tx)
        {
            // Kiểm tra chắc chắn loại '0' (kiêm vật tư) và '2' (nguyên liệu) có bật theo dõi tồn kho (COTONKHO = 30).
            DbHelper.Exec(conn, tx,
                "UPDATE DLOAIMATHANG SET COTONKHO = 30 WHERE ID IN ('0', '2') AND COALESCE(COTONKHO, 0) = 0");
        }

        private static KeyValuePair<string, Tuple<int, decimal>> Cfg(string key, int intVal, decimal decVal)
        {
            return new KeyValuePair<string, Tuple<int, decimal>>(key, Tuple.Create(intVal, decVal));
        }
    }
}
#endif
