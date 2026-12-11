using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Dữ liệu mẫu, cấu hình và hàm hỗ trợ dùng chung cho selftest "khach-hang-tru-diem".
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class TouchCustPointsFixture
        {
            public string Tag;
            public string UserId;
            public string StoreId;
            public string WarehouseId;
            public string UnitId;
            public string AreaId;
            public string TableOrderId;
            public string TablePayOffId;
            public string TablePayNoCustId;
            public string TablePay50Id;
            public string TablePayDtId;
            public string TablePayTcId;
            public string TableGrp1Id;
            public string TableGrp2Id;
            public string GroupId;
            public string Prod20kId;
            public string StockOrderId;
            public string CustGroupVipId;
            public string CustActive1Id;
            public string CustActive1Code;
            public string CustActive1Name;
            public string CustActive2Id;
            public string CustActive2Code;
            public string CustActive2Name;
            public string CustInactiveId;
            public string CustPts50Id;
            public string CustPts50Name;
            public string CustPayDtId;
            public string CustPayTcId;
            public string CustGrpId;
            public readonly List<string> CreatedBillIds = new List<string>();
            public readonly List<string> CreatedCustomerIds = new List<string>();
            public readonly List<string> CreatedConfigIds = new List<string>();
        }

        private static void InvokeRealClickForTest(Control ctrl)
        {
            MethodInfo onClick = typeof(Control).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic);
            if (onClick != null && ctrl != null)
                onClick.Invoke(ctrl, new object[] { EventArgs.Empty });
        }

        private static void SetCpConfigInt(string db, ConfigRepository cfgRepo, TouchCustPointsFixture fx, string name, int value)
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

        private static void SetCpConfigDec(string db, ConfigRepository cfgRepo, TouchCustPointsFixture fx, string name, decimal value)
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

        private static ServiceOrderHeader OpenCpBill(
            TableService svc, TouchCustPointsFixture fx, string tableId, decimal qty, string customerId)
        {
            ServiceOpResult open = svc.OpenTable(tableId, true);
            ServiceOrderHeader bill = open.Bill;
            fx.CreatedBillIds.Add(bill.Id);
            bill = svc.AddItem(bill.Id, tableId, fx.Prod20kId, qty).Bill;
            if (!string.IsNullOrEmpty(customerId))
                bill = svc.UpdateBillMeta(bill.Id, tableId, customerId, 1, "").Bill;
            return bill;
        }

        private static string ReadPaidBillPointsDigest(string db, string billId)
        {
            return DbHelper.Read(db, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT DATHANHTOAN, COALESCE(TONGCONG, 0) AS TC, COALESCE(TIENMAT, 0) AS TM, " +
                    "COALESCE(TRUTICHLUY, 0) AS TTL, COALESCE(DIEMGIAM, 0) AS DG, COALESCE(KHACHDUA, 0) AS KD, " +
                    "COALESCE(TRALAI, 0) AS TL, COALESCE(TIENTHANHTOAN, 0) AS TTT, COALESCE(CONGNO, 0) AS CN, COALESCE(DIEM, 0) AS DIEM " +
                    "FROM TDONHANG WHERE ID = @I",
                    "@I", billId);
                if (dt.Rows.Count == 0)
                    return "";
                DataRow r = dt.Rows[0];
                return string.Format(CultureInfo.InvariantCulture,
                    "DT={0}|TC={1:0.##}|TM={2:0.##}|TTL={3:0.##}|DG={4:0.##}|KD={5:0.##}|TL={6:0.##}|TTT={7:0.##}|CN={8:0.##}|D={9:0.##}|",
                    DbHelper.Int(r["DATHANHTOAN"]), DbHelper.Dec(r["TC"]), DbHelper.Dec(r["TM"]),
                    DbHelper.Dec(r["TTL"]), DbHelper.Dec(r["DG"]), DbHelper.Dec(r["KD"]),
                    DbHelper.Dec(r["TL"]), DbHelper.Dec(r["TTT"]), DbHelper.Dec(r["CN"]), DbHelper.Dec(r["DIEM"]));
            });
        }

        private static string FormatBillFundDigest(string db, string billId)
        {
            return DbHelper.Read(db, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT LOAI, STATUS, DATHANHTOAN, COALESCE(TIENMAT, 0) AS TM, COALESCE(THE, 0) AS THE, " +
                    "COALESCE(CHUYENKHOAN, 0) AS CK, DTAIKHOANNGANHANGID FROM TDONHANG WHERE ID = @I",
                    "@I", billId);
                if (dt.Rows.Count == 0)
                    return "";
                DataRow r = dt.Rows[0];
                List<FundEntry> entries = FundRules.ForBill(new FundBill
                {
                    Type = DbHelper.Int(r["LOAI"]),
                    Status = DbHelper.Int(r["STATUS"]),
                    PaidFlag = DbHelper.Int(r["DATHANHTOAN"]),
                    Cash = DbHelper.Dec(r["TM"]),
                    Card = DbHelper.Dec(r["THE"]),
                    Transfer = DbHelper.Dec(r["CK"]),
                    AccountId = DbHelper.Str(r["DTAIKHOANNGANHANGID"])
                });
                var parts = new List<string>(entries.Count);
                for (int i = 0; i < entries.Count; i++)
                {
                    FundEntry e = entries[i];
                    parts.Add(string.Format(CultureInfo.InvariantCulture, "{0} {1}{2:0.##}",
                        e.Fund == FundKind.Cash ? "TM" : ("TK[" + (e.AccountId ?? "") + "]"),
                        e.Amount >= 0m ? "+" : "",
                        e.Amount));
                }
                return string.Join(", ", parts.ToArray());
            });
        }

        private static TouchCustPointsFixture SeedTouchCustPointsFixture(string db, string tag)
        {
            DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();
            var fx = new TouchCustPointsFixture
            {
                Tag = tag,
                UserId = "selftest-khd-" + tag,
                CustActive1Code = "KHCP01" + tag,
                CustActive1Name = "Nguyễn Văn Ánh " + tag,
                CustActive2Code = "KHCP02" + tag,
                CustActive2Name = "Đặng Thị Bích " + tag,
                CustPts50Name = "Khách Thử Điểm " + tag
            };

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                fx.StoreId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME"));
                fx.UnitId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME"));

                fx.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, @U, @T)",
                    "@I", fx.WarehouseId, "@N", "KHO KHD " + tag, "@S", fx.StoreId, "@U", fx.UserId, "@T", now);

                fx.AreaId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZKHD', @U, @T)",
                    "@I", fx.AreaId, "@N", "KV KHD " + tag, "@W", fx.WarehouseId, "@U", fx.UserId, "@T", now);

                fx.TableOrderId = InsertTestTable(conn, tx, "KHD-ORD-" + tag, fx.AreaId, 0, now);
                fx.TablePayOffId = InsertTestTable(conn, tx, "KHD-OFF-" + tag, fx.AreaId, 0, now);
                fx.TablePayNoCustId = InsertTestTable(conn, tx, "KHD-NC-" + tag, fx.AreaId, 0, now);
                fx.TablePay50Id = InsertTestTable(conn, tx, "KHD-50-" + tag, fx.AreaId, 0, now);
                fx.TablePayDtId = InsertTestTable(conn, tx, "KHD-DT-" + tag, fx.AreaId, 0, now);
                fx.TablePayTcId = InsertTestTable(conn, tx, "KHD-TC-" + tag, fx.AreaId, 0, now);
                fx.TableGrp1Id = InsertTestTable(conn, tx, "KHD-G1-" + tag, fx.AreaId, 0, now);
                fx.TableGrp2Id = InsertTestTable(conn, tx, "KHD-G2-" + tag, fx.AreaId, 0, now);

                fx.GroupId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '1', '', '', 'ZZKHD', 30, @U, @T)",
                    "@I", fx.GroupId, "@N", "Nhóm KHD " + tag, "@U", fx.UserId, "@T", now);

                fx.Prod20kId = InsertTouchProduct(conn, tx, "KHD Cà Phê " + tag, fx.GroupId, fx.UnitId, "0", 20000m, 20000m, 0, 0, null, now);

                fx.StockOrderId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, @U, @T)",
                    "@I", fx.StockOrderId, "@N", "TONDAU-KHD-" + tag, "@D", now.Date, "@W", fx.WarehouseId, "@S", fx.StoreId, "@U", fx.UserId, "@T", now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.Prod20kId, fx.UnitId, fx.WarehouseId, 200m, now);

                fx.CustGroupVipId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMKHACHHANG (ID, NAME, TILEGIAMGIA, TILEGIAMGIATIENHANG, TILEGIAMDOUONG, STATUS, PARENTID, PARENTDIR, SORTORDER, ITEMTYPE, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 15, 15, 15, 30, '', '', 'ZZKHD', 0, @U, @T)",
                    "@I", fx.CustGroupVipId, "@N", "VIP KHD " + tag, "@U", fx.UserId, "@T", now);

                fx.CustActive1Id = InsertCpCustomer(conn, tx, fx.CustActive1Code, fx.CustActive1Name, fx.CustGroupVipId, "0901112222", 0, 30, fx.UserId, now);
                fx.CustActive2Id = InsertCpCustomer(conn, tx, fx.CustActive2Code, fx.CustActive2Name, null, "0988777666", 0, 30, fx.UserId, now);
                fx.CustInactiveId = InsertCpCustomer(conn, tx, "KHCP99" + tag, "Khách Ẩn " + tag, null, "0900000000", 0, -30, fx.UserId, now);
                fx.CustPts50Id = InsertCpCustomer(conn, tx, "KHPT50" + tag, fx.CustPts50Name, null, "0912345678", 50, 30, fx.UserId, now);
                fx.CustPayDtId = InsertCpCustomer(conn, tx, "KHPTDT" + tag, "Khách DT " + tag, null, "0912000001", 50, 30, fx.UserId, now);
                fx.CustPayTcId = InsertCpCustomer(conn, tx, "KHPTTC" + tag, "Khách TC " + tag, null, "0912000002", 50, 30, fx.UserId, now);
                fx.CustGrpId = InsertCpCustomer(conn, tx, "KHPTGR" + tag, "Khách Nhóm " + tag, null, "0912000003", 50, 30, fx.UserId, now);
            });
            return fx;
        }

        private static string InsertCpCustomer(
            FbConnection conn, FbTransaction tx,
            string code, string name, string groupId, string phone, int initialPoints, int status, string userId, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DNHOMKHACHHANGID, DIENTHOAI, DIEMTICHLUYBANDAU, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @M, @N, @G, @P, @D, 0, @S, @U, @T)",
                "@I", id, "@M", code, "@N", name, "@G", groupId, "@P", phone, "@D", initialPoints, "@S", status, "@U", userId, "@T", now);
            return id;
        }

        private static void CleanupTouchCustPointsFixture(string db, TouchCustPointsFixture fx)
        {
            if (fx == null)
                return;
            try
            {
                string[] allTables =
                {
                    fx.TableOrderId, fx.TablePayOffId, fx.TablePayNoCustId, fx.TablePay50Id,
                    fx.TablePayDtId, fx.TablePayTcId, fx.TableGrp1Id, fx.TableGrp2Id
                };
                foreach (string tid in allTables)
                    if (!string.IsNullOrEmpty(tid))
                        BookingExec(db, "UPDATE DBAN SET TDONHANGID = NULL WHERE ID = @I", "@I", tid);

                foreach (string cid in fx.CreatedConfigIds)
                    BookingExec(db, "DELETE FROM SCONFIG WHERE ID = @I", "@I", cid);

                var allBills = new List<string>(fx.CreatedBillIds);
                if (!string.IsNullOrEmpty(fx.StockOrderId))
                    allBills.Add(fx.StockOrderId);
                foreach (string bid in allBills)
                {
                    if (string.IsNullOrEmpty(bid)) continue;
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TINCHEBIEN WHERE TDONHANGID = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", bid);
                }

                var allCusts = new List<string>(fx.CreatedCustomerIds);
                allCusts.AddRange(new[]
                {
                    fx.CustActive1Id, fx.CustActive2Id, fx.CustInactiveId,
                    fx.CustPts50Id, fx.CustPayDtId, fx.CustPayTcId, fx.CustGrpId
                });
                foreach (string cid in allCusts)
                {
                    if (string.IsNullOrEmpty(cid)) continue;
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", cid);
                    BookingExec(db, "DELETE FROM DKHACHHANG WHERE ID = @I", "@I", cid);
                }

                if (!string.IsNullOrEmpty(fx.CustGroupVipId))
                    BookingExec(db, "DELETE FROM DNHOMKHACHHANG WHERE ID = @I", "@I", fx.CustGroupVipId);
                if (!string.IsNullOrEmpty(fx.Prod20kId))
                    BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", fx.Prod20kId);
                if (!string.IsNullOrEmpty(fx.GroupId))
                    BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", fx.GroupId);

                foreach (string tid in allTables)
                    if (!string.IsNullOrEmpty(tid))
                        BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", tid);

                if (!string.IsNullOrEmpty(fx.AreaId))
                    BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", fx.AreaId);
                if (!string.IsNullOrEmpty(fx.WarehouseId))
                    BookingExec(db, "DELETE FROM DKHOHANG WHERE ID = @I", "@I", fx.WarehouseId);
            }
            catch { }
        }
    }
}
