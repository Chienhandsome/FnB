using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Reflection;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Dữ liệu mẫu và hàm trợ giúp cho selftest "chuyen-khoan-coupon"
    /// (docs/specs/pos-cam-ung/chuyen-khoan-coupon.md).
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class TouchTransferCouponFixture
        {
            public string Tag;
            public string StoreId;
            public string UnitId;
            public string WarehouseId;
            public string AreaId;
            public string GroupId;
            public string Prod100kId;
            public string BankId;
            public string CreatedBankId;
            public string StockOrderId;

            public string TableOffId;
            public string TableTrDtId;
            public string TableTrTcId;
            public string TableTrNoBankId;
            public string TableCpCodeDtId;
            public string TableCpCodeTcId;
            public string TableCpUsedSeedId;
            public string TableCpManualDtId;
            public string TableCpManualTcId;
            public string TableComboDtId;
            public string TableComboTcId;
            public string TableQrId;
            public string TableLayoutId;

            public string VoucherValidDtId;
            public string VoucherValidDtCode;
            public string VoucherValidTcId;
            public string VoucherValidTcCode;
            public string VoucherComboDtId;
            public string VoucherComboDtCode;
            public string VoucherComboTcId;
            public string VoucherComboTcCode;
            public string VoucherExpiredId;
            public string VoucherExpiredCode;
            public string VoucherUsedId;
            public string VoucherUsedCode;

            public string CardComboDtId;
            public string CardComboDtCode;
            public string CardComboTcId;
            public string CardComboTcCode;
            public string CustComboDtId;
            public string CustComboTcId;

            public readonly List<string> CreatedBillIds = new List<string>();
            public readonly List<string> CreatedCashVoucherIds = new List<string>();
            public readonly List<string> CreatedConfigIds = new List<string>();
        }

        private static void SetTcConfigInt(string db, ConfigRepository cfgRepo, TouchTransferCouponFixture fx, string name, int value)
        {
            int written = cfgRepo.Save(new[] { new ConfigChange { Name = name, DataType = 3, IntValue = value, DecimalValue = value } }, "selftest");
            if (written == 0)
            {
                string id = DbHelper.NewId();
                fx.CreatedConfigIds.Add(id);
                BookingExec(db,
                    "INSERT INTO SCONFIG (ID, NAME, DATATYPE, INTVALUE, DECIMALVALUE, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @N, 3, @V, @V, 30, 'selftest')",
                    "@I", id, "@N", name, "@V", value);
            }
            SystemConfig.Reload(db);
        }

        private static void SetTcConfigDec(string db, ConfigRepository cfgRepo, TouchTransferCouponFixture fx, string name, decimal value)
        {
            int written = cfgRepo.Save(new[] { new ConfigChange { Name = name, DataType = 2, IntValue = (int)value, DecimalValue = value } }, "selftest");
            if (written == 0)
            {
                string id = DbHelper.NewId();
                fx.CreatedConfigIds.Add(id);
                BookingExec(db,
                    "INSERT INTO SCONFIG (ID, NAME, DATATYPE, INTVALUE, DECIMALVALUE, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @N, 2, @IV, @DV, 30, 'selftest')",
                    "@I", id, "@N", name, "@IV", (int)value, "@DV", value);
            }
            SystemConfig.Reload(db);
        }

        private static ServiceOrderHeader OpenTcBill(
            TableService svc, TouchTransferCouponFixture fx, string tableId, decimal qty, string customerId)
        {
            ServiceOpResult open = svc.OpenTable(tableId, true);
            if (!open.Ok || open.Bill == null)
                throw new InvalidOperationException("OpenTcBill failed: " + open.ErrorMessage);
            ServiceOrderHeader bill = open.Bill;
            fx.CreatedBillIds.Add(bill.Id);
            ServiceOpResult add = svc.AddItem(bill.Id, tableId, fx.Prod100kId, qty);
            if (!add.Ok || add.Bill == null)
                throw new InvalidOperationException("AddItem TC failed: " + add.ErrorMessage);
            bill = add.Bill;
            if (!string.IsNullOrEmpty(customerId))
                bill = svc.UpdateBillMeta(bill.Id, tableId, customerId, 1, "").Bill;
            return bill;
        }

        private static void SetDesktopVoucherIdForTest(PaymentDialog dlg, string voucherId)
        {
            FieldInfo fi = typeof(PaymentDialog).GetField("_voucherId", BindingFlags.Instance | BindingFlags.NonPublic);
            if (fi != null && dlg != null)
                fi.SetValue(dlg, voucherId);
        }

        private static string ReadTcPaidBillDigest(string db, string billId, bool includeVoucherId, bool includePrepaidId)
        {
            return DbHelper.Read(db, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT DATHANHTOAN, COALESCE(TONGCONG, 0) AS TONGCONG, " +
                    "COALESCE(TIENMAT, 0) AS TM, COALESCE(THE, 0) AS THE, COALESCE(CHUYENKHOAN, 0) AS CK, " +
                    "COALESCE(DTAIKHOANNGANHANGID, '') AS TK, " +
                    "COALESCE(VOUCHER, 0) AS VC, COALESCE(DVOUCHERID, '') AS VID, " +
                    "COALESCE(THETRATRUOC, 0) AS TTT_THE, COALESCE(DTHETRATRUOCID, '') AS TID, " +
                    "COALESCE(TRUTICHLUY, 0) AS TTL, COALESCE(DIEMGIAM, 0) AS DG, " +
                    "COALESCE(KHACHDUA, 0) AS KD, COALESCE(TRALAI, 0) AS TL, " +
                    "COALESCE(TIENTHANHTOAN, 0) AS TTT, COALESCE(CONLAI, 0) AS CL, " +
                    "COALESCE(CONGNO, 0) AS CN, COALESCE(CONNO, 0) AS CNF " +
                    "FROM TDONHANG WHERE ID = @I",
                    "@I", billId);
                if (dt.Rows.Count == 0)
                    return "";
                DataRow r = dt.Rows[0];
                return string.Format(CultureInfo.InvariantCulture,
                    "DT={0}|TC={1:0.##}|TM={2:0.##}|THE={3:0.##}|CK={4:0.##}|TK={5}|VC={6:0.##}|VID={7}|PRE={8:0.##}|PID={9}|TTL={10:0.##}|DG={11:0.##}|KD={12:0.##}|TL={13:0.##}|TTT={14:0.##}|CL={15:0.##}|CN={16:0.##}|CNF={17}",
                    DbHelper.Int(r["DATHANHTOAN"]), DbHelper.Dec(r["TONGCONG"]),
                    DbHelper.Dec(r["TM"]), DbHelper.Dec(r["THE"]), DbHelper.Dec(r["CK"]),
                    DbHelper.Str(r["TK"]) ?? "",
                    DbHelper.Dec(r["VC"]), includeVoucherId ? (DbHelper.Str(r["VID"]) ?? "") : "*",
                    DbHelper.Dec(r["TTT_THE"]), includePrepaidId ? (DbHelper.Str(r["TID"]) ?? "") : "*",
                    DbHelper.Dec(r["TTL"]), DbHelper.Dec(r["DG"]),
                    DbHelper.Dec(r["KD"]), DbHelper.Dec(r["TL"]),
                    DbHelper.Dec(r["TTT"]), DbHelper.Dec(r["CL"]),
                    DbHelper.Dec(r["CN"]), DbHelper.Int(r["CNF"]));
            });
        }

        private static TouchTransferCouponFixture SeedTouchTransferCouponFixture(string db)
        {
            var fx = new TouchTransferCouponFixture { Tag = DbHelper.NewId().Substring(0, 6) };
            DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();
            DateTime today = now.Date;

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
                        "@I", fx.BankId, "@N", "TK CKCP " + fx.Tag, "@T", now);
                }

                fx.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 'selftest', @T)",
                    "@I", fx.WarehouseId, "@N", "KHO CKCP " + fx.Tag, "@S", fx.StoreId, "@T", now);

                fx.AreaId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZCKCP', 'selftest', @T)",
                    "@I", fx.AreaId, "@N", "KV CKCP " + fx.Tag, "@W", fx.WarehouseId, "@T", now);

                fx.TableOffId = InsertTestTable(conn, tx, "CK-OFF-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableTrDtId = InsertTestTable(conn, tx, "CK-TRD-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableTrTcId = InsertTestTable(conn, tx, "CK-TRT-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableTrNoBankId = InsertTestTable(conn, tx, "CK-NBK-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableCpCodeDtId = InsertTestTable(conn, tx, "CK-CPD-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableCpCodeTcId = InsertTestTable(conn, tx, "CK-CPT-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableCpUsedSeedId = InsertTestTable(conn, tx, "CK-CPU-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableCpManualDtId = InsertTestTable(conn, tx, "CK-CMD-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableCpManualTcId = InsertTestTable(conn, tx, "CK-CMT-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableComboDtId = InsertTestTable(conn, tx, "CK-CBD-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableComboTcId = InsertTestTable(conn, tx, "CK-CBT-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableQrId = InsertTestTable(conn, tx, "CK-QR-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableLayoutId = InsertTestTable(conn, tx, "CK-LAY-" + fx.Tag, fx.AreaId, 0, now);

                fx.GroupId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '1', '', '', 'ZZCKCP', 30, 'selftest', @T)",
                    "@I", fx.GroupId, "@N", "Nhóm CKCP " + fx.Tag, "@T", now);

                fx.Prod100kId = InsertTouchProduct(conn, tx, "CKCP Set " + fx.Tag, fx.GroupId, fx.UnitId, "0", 100000m, 100000m, 0, 0, null, now);

                fx.StockOrderId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, 'selftest', @T)",
                    "@I", fx.StockOrderId, "@N", "TONDAU-CKCP-" + fx.Tag, "@D", today, "@W", fx.WarehouseId, "@S", fx.StoreId, "@T", now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.Prod100kId, fx.UnitId, fx.WarehouseId, 500m, now);

                fx.VoucherValidDtCode = "CP-DT-" + fx.Tag;
                fx.VoucherValidTcCode = "CP-TC-" + fx.Tag;
                fx.VoucherComboDtCode = "CP-CBD-" + fx.Tag;
                fx.VoucherComboTcCode = "CP-CBT-" + fx.Tag;
                fx.VoucherExpiredCode = "CP-EXP-" + fx.Tag;
                fx.VoucherUsedCode = "CP-USD-" + fx.Tag;

                fx.VoucherValidDtId = InsertTcVoucher(conn, tx, fx.VoucherValidDtCode, 30000m, today.AddDays(30), now);
                fx.VoucherValidTcId = InsertTcVoucher(conn, tx, fx.VoucherValidTcCode, 30000m, today.AddDays(30), now);
                fx.VoucherComboDtId = InsertTcVoucher(conn, tx, fx.VoucherComboDtCode, 30000m, today.AddDays(30), now);
                fx.VoucherComboTcId = InsertTcVoucher(conn, tx, fx.VoucherComboTcCode, 30000m, today.AddDays(30), now);
                fx.VoucherExpiredId = InsertTcVoucher(conn, tx, fx.VoucherExpiredCode, 30000m, today.AddDays(-2), now);
                fx.VoucherUsedId = InsertTcVoucher(conn, tx, fx.VoucherUsedCode, 30000m, today.AddDays(30), now);

                fx.CardComboDtCode = "TTCBD-" + fx.Tag;
                fx.CardComboTcCode = "TTCBT-" + fx.Tag;
                fx.CardComboDtId = InsertTcPrepaidCard(conn, tx, fx, fx.CardComboDtCode, 40000m, today, now);
                fx.CardComboTcId = InsertTcPrepaidCard(conn, tx, fx, fx.CardComboTcCode, 40000m, today, now);

                fx.CustComboDtId = InsertTcCustomer(conn, tx, "KHCKD" + fx.Tag, "Khách Combo DT " + fx.Tag, fx.CardComboDtId, 50, now);
                fx.CustComboTcId = InsertTcCustomer(conn, tx, "KHCKT" + fx.Tag, "Khách Combo TC " + fx.Tag, null, 50, now);
            });
            return fx;
        }

        private static string InsertTcVoucher(FbConnection conn, FbTransaction tx, string code, decimal value, DateTime expiry, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DVOUCHER (ID, NAME, GIATRI, HANSUDUNG, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @V, @H, 30, 'selftest', @T)",
                "@I", id, "@N", code, "@V", value, "@H", expiry.Date, "@T", now);
            return id;
        }

        private static string InsertTcPrepaidCard(
            FbConnection conn, FbTransaction tx, TouchTransferCouponFixture fx, string code, decimal balance, DateTime today, DateTime now)
        {
            string cardId = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DTHETRATRUOC (ID, NAME, NGAYHETHAN, KHOA, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @H, 0, 30, 'selftest', @T)",
                "@I", cardId, "@N", code, "@H", today.AddDays(30), "@T", now);

            string vId = DbHelper.NewId();
            fx.CreatedCashVoucherIds.Add(vId);
            DbHelper.Exec(conn, tx,
                "INSERT INTO TTHUCHI (ID, NAME, NGAY, LOAI, THU, CHI, CHUYENKHOAN, KHONGTHAYDOICONGNO, DTHETRATRUOCID, DCUAHANGID, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @D, 0, @TH, 0, 0, 30, @C, @S, 30, 'selftest', @T)",
                "@I", vId, "@N", "PT-CK-" + code, "@D", today, "@TH", balance, "@C", cardId, "@S", fx.StoreId, "@T", now);
            return cardId;
        }

        private static string InsertTcCustomer(
            FbConnection conn, FbTransaction tx, string code, string name, string cardId, int points, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DIACHI, DTHETRATRUOCID, DIEMTICHLUYBANDAU, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @M, @N, 'CKCP Test', @C, @P, 0, 30, 'selftest', @T)",
                "@I", id, "@M", code, "@N", name, "@C", cardId, "@P", points, "@T", now);
            return id;
        }

        private static void CleanupTouchTransferCouponFixture(string db, TouchTransferCouponFixture fx)
        {
            if (fx == null)
                return;
            try
            {
                string[] tables =
                {
                    fx.TableOffId, fx.TableTrDtId, fx.TableTrTcId, fx.TableTrNoBankId,
                    fx.TableCpCodeDtId, fx.TableCpCodeTcId, fx.TableCpUsedSeedId,
                    fx.TableCpManualDtId, fx.TableCpManualTcId, fx.TableComboDtId,
                    fx.TableComboTcId, fx.TableQrId, fx.TableLayoutId
                };
                foreach (string tid in tables)
                    if (!string.IsNullOrEmpty(tid))
                        BookingExec(db, "UPDATE DBAN SET TDONHANGID = NULL WHERE ID = @I", "@I", tid);

                foreach (string cid in fx.CreatedConfigIds)
                    BookingExec(db, "DELETE FROM SCONFIG WHERE ID = @I", "@I", cid);
                foreach (string vid in fx.CreatedCashVoucherIds)
                    BookingExec(db, "DELETE FROM TTHUCHI WHERE ID = @I", "@I", vid);

                var bills = new List<string>(fx.CreatedBillIds);
                if (!string.IsNullOrEmpty(fx.StockOrderId))
                    bills.Add(fx.StockOrderId);
                foreach (string bid in bills)
                {
                    if (string.IsNullOrEmpty(bid)) continue;
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TINCHEBIEN WHERE TDONHANGID = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", bid);
                }

                foreach (string cid in new[] { fx.CustComboDtId, fx.CustComboTcId })
                    if (!string.IsNullOrEmpty(cid))
                        BookingExec(db, "DELETE FROM DKHACHHANG WHERE ID = @I", "@I", cid);
                foreach (string cid in new[] { fx.CardComboDtId, fx.CardComboTcId })
                    if (!string.IsNullOrEmpty(cid))
                        BookingExec(db, "DELETE FROM DTHETRATRUOC WHERE ID = @I", "@I", cid);
                foreach (string vid in new[]
                {
                    fx.VoucherValidDtId, fx.VoucherValidTcId, fx.VoucherComboDtId,
                    fx.VoucherComboTcId, fx.VoucherExpiredId, fx.VoucherUsedId
                })
                    if (!string.IsNullOrEmpty(vid))
                        BookingExec(db, "DELETE FROM DVOUCHER WHERE ID = @I", "@I", vid);

                if (!string.IsNullOrEmpty(fx.Prod100kId))
                    BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", fx.Prod100kId);
                if (!string.IsNullOrEmpty(fx.GroupId))
                    BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", fx.GroupId);
                foreach (string tid in tables)
                    if (!string.IsNullOrEmpty(tid))
                        BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", tid);
                if (!string.IsNullOrEmpty(fx.AreaId))
                    BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", fx.AreaId);
                if (!string.IsNullOrEmpty(fx.WarehouseId))
                    BookingExec(db, "DELETE FROM DKHOHANG WHERE ID = @I", "@I", fx.WarehouseId);
                if (!string.IsNullOrEmpty(fx.CreatedBankId))
                    BookingExec(db, "DELETE FROM DTAIKHOANNGANHANG WHERE ID = @I", "@I", fx.CreatedBankId);
            }
            catch { }
        }
    }
}
