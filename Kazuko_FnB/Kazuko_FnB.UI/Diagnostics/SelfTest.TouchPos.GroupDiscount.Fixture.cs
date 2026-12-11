using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Dữ liệu mẫu, cấu hình và hàm dọn dẹp dùng cho selftest "giam-gia-nhom-khach".
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class TouchGroupDiscountFixture
        {
            public string Tag;
            public string UserId;
            public string StoreId;
            public string WarehouseId;
            public string UnitId;
            public string AreaId;
            public string TableCoreId;
            public string TablePromoId;
            public string TableDesktopId;
            public string TableTouchId;
            public string GroupFoodId;
            public string GroupDrinkId;
            public string GroupServiceId;
            public string GroupOtherId;
            public string ProdFoodId;
            public string ProdDrinkId;
            public string ProdServiceId;
            public string ProdOtherId;
            public string ProdComboChildId;
            public string ProdComboId;
            public string StockOrderId;
            public string CustGroupAId;
            public string CustGroupBId;
            public string CustAId;
            public string CustAName;
            public string CustBId;
            public string CustNoGroupId;
            public string CustPayDtId;
            public string CustPayTcId;
            public string CustPayTcName;
            public Dictionary<PromotionKind, string> PromoTypes;
            public readonly List<string> SeededPromoTypeIds = new List<string>();
            public readonly List<string> CreatedPromoIds = new List<string>();
            public readonly List<string> StoppedExistingPromoIds = new List<string>();
            public readonly List<string> CreatedBillIds = new List<string>();
            public readonly List<string> CreatedConfigIds = new List<string>();
        }

        private static string SaveGdPromo(
            PromotionService promoSvc, TouchGroupDiscountFixture fx,
            string name, PromotionKind kind, DateTime from, DateTime to, decimal headerPct,
            params PromotionDetailRow[] details)
        {
            PromotionSaveResult res = promoSvc.Save(new PromotionRow
            {
                Name = name,
                TypeId = fx.PromoTypes[kind],
                FromDate = from,
                ToDate = to,
                StoppedFlag = 0,
                DiscountPercent = headerPct
            }, details);
            if (!res.Ok)
                throw new InvalidOperationException("Không tạo được đợt KM thử GG: " + res.ErrorMessage);
            fx.CreatedPromoIds.Add(res.SavedId);
            return res.SavedId;
        }

        private static string ReadGdOpenBillDigest(string db, string billId)
        {
            return DbHelper.Read(db, conn =>
            {
                DataTable h = DbHelper.Table(conn, null,
                    "SELECT COALESCE(TIENHANG, 0) AS TH, COALESCE(GIAMGIAMATHANG, 0) AS GGMH, " +
                    "COALESCE(TILEGIAMGIA, 0) AS TL, COALESCE(TIENGIAMGIA, 0) AS TG, " +
                    "COALESCE(GIAMTHEOTIEN, 0) AS GTT, COALESCE(TONGCONG, 0) AS TC FROM TDONHANG WHERE ID = @I",
                    "@I", billId);
                if (h.Rows.Count == 0) return "";
                DataRow r = h.Rows[0];
                string head = string.Format(CultureInfo.InvariantCulture, "TH={0:0.##}|GG={1:0.##}|TL={2:0.##}|TG={3:0.##}|GTT={4}|TC={5:0.##}",
                    DbHelper.Dec(r["TH"]), DbHelper.Dec(r["GGMH"]), DbHelper.Dec(r["TL"]),
                    DbHelper.Dec(r["TG"]), DbHelper.Int(r["GTT"]), DbHelper.Dec(r["TC"]));
                DataTable ls = DbHelper.Table(conn, null,
                    "SELECT DMATHANGID, COALESCE(TILEGIAMGIA, 0) AS TL, COALESCE(TIENGIAMGIA, 0) AS TG, COALESCE(THANHTIEN, 0) AS TT " +
                    "FROM TDONHANGCHITIET WHERE TDONHANGID = @I ORDER BY DMATHANGID",
                    "@I", billId);
                var parts = new List<string> { head };
                foreach (DataRow lr in ls.Rows)
                    parts.Add(string.Format(CultureInfo.InvariantCulture, "{0}:{1:0.##}:{2:0.##}:{3:0.##}",
                        DbHelper.Str(lr["DMATHANGID"]), DbHelper.Dec(lr["TL"]), DbHelper.Dec(lr["TG"]), DbHelper.Dec(lr["TT"])));
                return string.Join(";", parts.ToArray());
            });
        }

        private static void SetGdConfigInt(string db, ConfigRepository cfgRepo, TouchGroupDiscountFixture fx, string name, int value)
        {
            int written = cfgRepo.Save(new[] { new ConfigChange { Name = name, DataType = 3, IntValue = value, DecimalValue = value } }, "selftest");
            if (written == 0)
            {
                string id = DbHelper.NewId();
                fx.CreatedConfigIds.Add(id);
                BookingExec(db,
                    "INSERT INTO SCONFIG (ID, NAME, DATATYPE, INTVALUE, DECIMALVALUE, STATUS, USERCREATEDID) VALUES (@I, @N, 3, @V, @V, 30, 'selftest')",
                    "@I", id, "@N", name, "@V", value);
            }
            SystemConfig.Reload(db);
        }

        private static void SetGdConfigDec(string db, ConfigRepository cfgRepo, TouchGroupDiscountFixture fx, string name, decimal value)
        {
            int written = cfgRepo.Save(new[] { new ConfigChange { Name = name, DataType = 2, IntValue = (int)value, DecimalValue = value } }, "selftest");
            if (written == 0)
            {
                string id = DbHelper.NewId();
                fx.CreatedConfigIds.Add(id);
                BookingExec(db,
                    "INSERT INTO SCONFIG (ID, NAME, DATATYPE, INTVALUE, DECIMALVALUE, STATUS, USERCREATEDID) VALUES (@I, @N, 2, @IV, @DV, 30, 'selftest')",
                    "@I", id, "@N", name, "@IV", (int)value, "@DV", value);
            }
            SystemConfig.Reload(db);
        }

        private static TouchGroupDiscountFixture SeedTouchGroupDiscountFixture(string db, string tag)
        {
            DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();
            var fx = new TouchGroupDiscountFixture
            {
                Tag = tag,
                UserId = "selftest-gd-" + tag,
                CustAName = "Khách VIP A " + tag,
                CustPayTcName = "Khách VIP TC " + tag
            };

            DbHelper.Read(db, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID FROM DDOTKHUYENMAI WHERE STATUS = 30 AND COALESCE(NGUNGAPDUNG, 0) <> 30");
                foreach (DataRow r in dt.Rows)
                {
                    string id = DbHelper.Str(r["ID"]);
                    if (!string.IsNullOrEmpty(id)) fx.StoppedExistingPromoIds.Add(id);
                }
                return 0;
            });
            foreach (string pid in fx.StoppedExistingPromoIds)
                BookingExec(db, "UPDATE DDOTKHUYENMAI SET NGUNGAPDUNG = 30 WHERE ID = @I", "@I", pid);

            fx.PromoTypes = EnsureAllPromotionTypesForTest(db, fx.SeededPromoTypeIds);

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                fx.StoreId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME"));
                fx.UnitId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME"));

                fx.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, @U, @T)",
                    "@I", fx.WarehouseId, "@N", "KHO GD " + tag, "@S", fx.StoreId, "@U", fx.UserId, "@T", now);

                fx.AreaId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZGD', @U, @T)",
                    "@I", fx.AreaId, "@N", "KV GD " + tag, "@W", fx.WarehouseId, "@U", fx.UserId, "@T", now);

                fx.TableCoreId = InsertTestTable(conn, tx, "GD-CORE-" + tag, fx.AreaId, 0, now);
                fx.TablePromoId = InsertTestTable(conn, tx, "GD-KM-" + tag, fx.AreaId, 0, now);
                fx.TableDesktopId = InsertTestTable(conn, tx, "GD-DT-" + tag, fx.AreaId, 0, now);
                fx.TableTouchId = InsertTestTable(conn, tx, "GD-TC-" + tag, fx.AreaId, 0, now);

                fx.GroupFoodId = InsertGdProdGroup(conn, tx, "GD An " + tag, "0", fx.UserId, now);
                fx.GroupDrinkId = InsertGdProdGroup(conn, tx, "GD Uong " + tag, "1", fx.UserId, now);
                fx.GroupServiceId = InsertGdProdGroup(conn, tx, "GD DichVu " + tag, "2", fx.UserId, now);
                fx.GroupOtherId = InsertGdProdGroup(conn, tx, "GD Khac " + tag, "3", fx.UserId, now);

                fx.ProdFoodId = InsertTouchProduct(conn, tx, "GD Com " + tag, fx.GroupFoodId, fx.UnitId, "0", 100000m, 100000m, 0, 0, null, now);
                fx.ProdDrinkId = InsertTouchProduct(conn, tx, "GD Tra " + tag, fx.GroupDrinkId, fx.UnitId, "0", 50000m, 50000m, 0, 0, null, now);
                fx.ProdServiceId = InsertTouchProduct(conn, tx, "GD DV " + tag, fx.GroupServiceId, fx.UnitId, "0", 40000m, 40000m, 0, 0, null, now);
                fx.ProdOtherId = InsertTouchProduct(conn, tx, "GD KhacM " + tag, fx.GroupOtherId, fx.UnitId, "0", 40000m, 40000m, 0, 0, null, now);
                fx.ProdComboChildId = InsertTouchProduct(conn, tx, "GD Con " + tag, fx.GroupFoodId, fx.UnitId, "0", 10000m, 10000m, 0, 0, null, now);
                fx.ProdComboId = InsertTouchProduct(conn, tx, "GD Combo " + tag, fx.GroupFoodId, fx.UnitId, ProductRules.TypeCombo, 60000m, 60000m, 0, 0, null, now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, @U, @T, @P, 1, @M)",
                    "@I", DbHelper.NewId(), "@U", fx.UserId, "@T", now, "@P", fx.ProdComboId, "@M", fx.ProdComboChildId);

                fx.StockOrderId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, @U, @T)",
                    "@I", fx.StockOrderId, "@N", "TONDAU-GD-" + tag, "@D", now.Date, "@W", fx.WarehouseId, "@S", fx.StoreId, "@U", fx.UserId, "@T", now);
                foreach (string pid in new[] { fx.ProdFoodId, fx.ProdDrinkId, fx.ProdServiceId, fx.ProdOtherId, fx.ProdComboChildId })
                    InsertOpeningStockLine(conn, tx, fx.StockOrderId, pid, fx.UnitId, fx.WarehouseId, 200m, now);

                fx.CustGroupAId = InsertGdCustomerGroup(conn, tx, "GD Nhom A " + tag, 5m, 8m, 10m, 20m, 15m, 25m, fx.UserId, now);
                fx.CustGroupBId = InsertGdCustomerGroup(conn, tx, "GD Nhom B " + tag, 12m, 0m, 5m, 10m, 0m, 0m, fx.UserId, now);

                fx.CustAId = InsertCpCustomer(conn, tx, "KHGA" + tag, fx.CustAName, fx.CustGroupAId, "0901000001", 0, 30, fx.UserId, now);
                fx.CustBId = InsertCpCustomer(conn, tx, "KHGB" + tag, "Khách VIP B " + tag, fx.CustGroupBId, "0901000002", 0, 30, fx.UserId, now);
                fx.CustNoGroupId = InsertCpCustomer(conn, tx, "KHGN" + tag, "Khách Không Nhóm " + tag, null, "0901000003", 0, 30, fx.UserId, now);
                fx.CustPayDtId = InsertCpCustomer(conn, tx, "KHGD" + tag, "Khách VIP DT " + tag, fx.CustGroupAId, "0901000004", 50, 30, fx.UserId, now);
                fx.CustPayTcId = InsertCpCustomer(conn, tx, "KHGT" + tag, fx.CustPayTcName, fx.CustGroupAId, "0901000005", 50, 30, fx.UserId, now);
            });
            return fx;
        }

        private static string InsertGdProdGroup(FbConnection conn, FbTransaction tx, string name, string drinkType, string userId, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, '', @DT, '', '', 'ZZGD', 30, @U, @T)",
                "@I", id, "@N", name, "@DT", drinkType, "@U", userId, "@T", now);
            return id;
        }

        private static string InsertGdCustomerGroup(
            FbConnection conn, FbTransaction tx, string name,
            decimal total, decimal goods, decimal food, decimal drink, decimal service, decimal other,
            string userId, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DNHOMKHACHHANG (ID, NAME, TILEGIAMGIA, TILEGIAMGIATIENHANG, TILEGIAMGIATIENGIO, " +
                "TILEGIAMDOAN, TILEGIAMDOUONG, TILEGIAMDICHVU, TILEGIAMDOKHAC, STATUS, PARENTID, PARENTDIR, SORTORDER, ITEMTYPE, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @TT, @TG, 0, @FA, @DU, @DV, @DK, 30, '', '', 'ZZGD', 0, @U, @T)",
                "@I", id, "@N", name, "@TT", total, "@TG", goods, "@FA", food, "@DU", drink, "@DV", service, "@DK", other, "@U", userId, "@T", now);
            return id;
        }

        private static void CleanupTouchGroupDiscountFixture(string db, TouchGroupDiscountFixture fx)
        {
            if (fx == null) return;
            try
            {
                string[] tables = { fx.TableCoreId, fx.TablePromoId, fx.TableDesktopId, fx.TableTouchId };
                foreach (string tid in tables)
                    if (!string.IsNullOrEmpty(tid))
                        BookingExec(db, "UPDATE DBAN SET TDONHANGID = NULL WHERE ID = @I", "@I", tid);

                foreach (string cid in fx.CreatedConfigIds)
                    BookingExec(db, "DELETE FROM SCONFIG WHERE ID = @I", "@I", cid);

                var allBills = new List<string>(fx.CreatedBillIds);
                if (!string.IsNullOrEmpty(fx.StockOrderId)) allBills.Add(fx.StockOrderId);
                foreach (string bid in allBills)
                {
                    if (string.IsNullOrEmpty(bid)) continue;
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TINCHEBIEN WHERE TDONHANGID = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", bid);
                }

                foreach (string pid in fx.CreatedPromoIds)
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", pid);
                    BookingExec(db, "DELETE FROM DDOTKHUYENMAICHITIET WHERE DDOTKHUYENMAIID = @I", "@I", pid);
                    SafeDeleteById(db, "DDOTKHUYENMAI", pid);
                }
                foreach (string ptid in fx.SeededPromoTypeIds)
                    SafeDeleteById(db, "DLOAIHINHKHUYENMAI", ptid);

                foreach (string cid in new[] { fx.CustAId, fx.CustBId, fx.CustNoGroupId, fx.CustPayDtId, fx.CustPayTcId })
                    if (!string.IsNullOrEmpty(cid)) SafeDeleteById(db, "DKHACHHANG", cid);
                foreach (string gid in new[] { fx.CustGroupAId, fx.CustGroupBId })
                    if (!string.IsNullOrEmpty(gid)) SafeDeleteById(db, "DNHOMKHACHHANG", gid);

                if (!string.IsNullOrEmpty(fx.ProdComboId))
                    BookingExec(db, "DELETE FROM DDINHLUONG WHERE DMATHANGID = @I", "@I", fx.ProdComboId);
                foreach (string pid in new[] { fx.ProdComboId, fx.ProdComboChildId, fx.ProdFoodId, fx.ProdDrinkId, fx.ProdServiceId, fx.ProdOtherId })
                    if (!string.IsNullOrEmpty(pid)) SafeDeleteById(db, "DMATHANG", pid);
                foreach (string gid in new[] { fx.GroupFoodId, fx.GroupDrinkId, fx.GroupServiceId, fx.GroupOtherId })
                    if (!string.IsNullOrEmpty(gid)) SafeDeleteById(db, "DNHOMMATHANG", gid);
                foreach (string tid in tables)
                    if (!string.IsNullOrEmpty(tid)) SafeDeleteById(db, "DBAN", tid);
                if (!string.IsNullOrEmpty(fx.AreaId)) SafeDeleteById(db, "DKHUVUC", fx.AreaId);
                if (!string.IsNullOrEmpty(fx.WarehouseId)) SafeDeleteById(db, "DKHOHANG", fx.WarehouseId);
            }
            catch { }
            finally
            {
                foreach (string pid in fx.StoppedExistingPromoIds)
                    BookingExec(db, "UPDATE DDOTKHUYENMAI SET NGUNGAPDUNG = 0 WHERE ID = @I", "@I", pid);
            }
        }
    }
}
