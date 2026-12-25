using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Kết nối AppFood đã lưu kèm phần bí mật và tham số đã mã hóa DPAPI (lớp Services giải mã).</summary>
    public sealed class AppFoodConnectionRow
    {
        public AppFoodConnection Connection { get; set; }
        public string ProtectedClientSecret { get; set; }
        public string ProtectedSettings { get; set; }
    }

    /// <summary>Ánh xạ món, kết nối (bật/tắt nền tảng) và nhật ký của file AppFood.</summary>
    public sealed partial class AppFoodRepository
    {
        // ------------------------------------------------------------------ Ánh xạ món

        public List<AppFoodMapping> ListMappings(AppFoodPlatform? platform)
        {
            return DbHelper.Read(_path, conn =>
            {
                DataTable dt = platform.HasValue
                    ? DbHelper.Table(conn, null, "SELECT ID, NENTANG, MAMON, TENMON, DMATHANGID, DDONVITINHID FROM AF_ANHXA WHERE NENTANG = @P ORDER BY TENMON", "@P", (int)platform.Value)
                    : DbHelper.Table(conn, null, "SELECT ID, NENTANG, MAMON, TENMON, DMATHANGID, DDONVITINHID FROM AF_ANHXA ORDER BY NENTANG, TENMON");
                var list = new List<AppFoodMapping>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(MappingFrom(r));
                return list;
            });
        }

        /// <summary>Món hãng đã xuất hiện trong đơn nhưng chưa có mặt hàng POS (mỗi khóa món một dòng, kèm số đơn đã dùng).</summary>
        public List<AppFoodMapping> ListUnmapped(AppFoodPlatform? platform)
        {
            return DbHelper.Read(_path, conn =>
            {
                string sql = "SELECT H.NENTANG, D.MAMON, D.TENMON, COUNT(*) AS SODONG FROM AF_DONCHITIET D " +
                             "JOIN AF_DONHANG H ON H.ID = D.AF_DONHANGID WHERE D.DMATHANGID IS NULL" +
                             (platform.HasValue ? " AND H.NENTANG = @P" : "") +
                             " GROUP BY H.NENTANG, D.MAMON, D.TENMON ORDER BY H.NENTANG, D.TENMON";
                DataTable dt = platform.HasValue ? DbHelper.Table(conn, null, sql, "@P", (int)platform.Value) : DbHelper.Table(conn, null, sql);
                var list = new List<AppFoodMapping>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    string code = DbHelper.Str(r["MAMON"]) ?? "";
                    string name = DbHelper.Str(r["TENMON"]) ?? "";
                    string key = string.IsNullOrWhiteSpace(code) ? name.Trim().ToLowerInvariant() : code.Trim();
                    list.Add(new AppFoodMapping
                    {
                        Platform = (AppFoodPlatform)DbHelper.Int(r["NENTANG"]),
                        PlatformItemCode = key,
                        PlatformItemName = name,
                        ProductId = "",
                        UsedCount = DbHelper.Int(r["SODONG"])
                    });
                }
                return list;
            });
        }

        public AppFoodMapping FindMapping(AppFoodPlatform platform, string key)
        {
            return DbHelper.Read(_path, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NENTANG, MAMON, TENMON, DMATHANGID, DDONVITINHID FROM AF_ANHXA WHERE NENTANG = @P AND MAMON = @K",
                    "@P", (int)platform, "@K", key);
                return dt.Rows.Count == 0 ? null : MappingFrom(dt.Rows[0]);
            });
        }

        /// <summary>Thêm hoặc sửa ánh xạ theo (nền tảng, khóa món). Không đụng dòng của đơn cũ.</summary>
        public void SaveMapping(AppFoodMapping m)
        {
            DbHelper.InTransaction(_path, (conn, tx) =>
            {
                string id = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT ID FROM AF_ANHXA WHERE NENTANG = @P AND MAMON = @K", "@P", (int)m.Platform, "@K", m.PlatformItemCode));
                if (id == null)
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO AF_ANHXA (ID, NENTANG, MAMON, TENMON, DMATHANGID, DDONVITINHID) VALUES (@I, @P, @K, @T, @M, @U)",
                        "@I", DbHelper.NewId(), "@P", (int)m.Platform, "@K", m.PlatformItemCode, "@T", Cut(m.PlatformItemName, 300),
                        "@M", m.ProductId, "@U", NullIfEmpty(m.UnitId));
                else
                    DbHelper.Exec(conn, tx,
                        "UPDATE AF_ANHXA SET TENMON = @T, DMATHANGID = @M, DDONVITINHID = @U WHERE ID = @I",
                        "@T", Cut(m.PlatformItemName, 300), "@M", m.ProductId, "@U", NullIfEmpty(m.UnitId), "@I", id);
            });
        }

        public void DeleteMapping(string id)
        {
            DbHelper.InTransaction(_path, (conn, tx) => DbHelper.Exec(conn, tx, "DELETE FROM AF_ANHXA WHERE ID = @I", "@I", id));
        }

        private static AppFoodMapping MappingFrom(DataRow r)
        {
            return new AppFoodMapping
            {
                Id = DbHelper.Str(r["ID"]),
                Platform = (AppFoodPlatform)DbHelper.Int(r["NENTANG"]),
                PlatformItemCode = DbHelper.Str(r["MAMON"]) ?? "",
                PlatformItemName = DbHelper.Str(r["TENMON"]) ?? "",
                ProductId = DbHelper.Str(r["DMATHANGID"]) ?? "",
                UnitId = DbHelper.Str(r["DDONVITINHID"]) ?? ""
            };
        }

        // ------------------------------------------------------------------ Kết nối

        public List<AppFoodConnection> LoadConnections()
        {
            List<AppFoodConnectionRow> rows = LoadConnectionRows();
            var list = new List<AppFoodConnection>(rows.Count);
            foreach (AppFoodConnectionRow r in rows)
                list.Add(r.Connection);
            return list;
        }

        public List<AppFoodConnectionRow> LoadConnectionRows()
        {
            return DbHelper.Read(_path, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT NENTANG, DCUAHANGID, BAT, CHEDO, CANHBAOPHUT, NGUOISUA, " +
                    "TENTAIKHOAN, MERCHANTID, CLIENTID, CLIENTSECRET, THAMSO, " +
                    "CHUKYGIAY, TUNHAN, TUNHANGIAY, MOCDONGBO, TTKETNOI, LOIGANNHAT, GIOHOITHANHCONG, GIOMATKETNOI, CUAHANGNHANDONID " +
                    "FROM AF_KETNOI");
                var list = new List<AppFoodConnectionRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    int pollSec = r["CHUKYGIAY"] is DBNull ? 20 : DbHelper.Int(r["CHUKYGIAY"]);
                    int autoSec = r["TUNHANGIAY"] is DBNull ? 30 : DbHelper.Int(r["TUNHANGIAY"]);
                    int stateVal = r["TTKETNOI"] is DBNull ? 0 : DbHelper.Int(r["TTKETNOI"]);
                    var c = new AppFoodConnection
                    {
                        Platform = (AppFoodPlatform)DbHelper.Int(r["NENTANG"]),
                        StoreId = DbHelper.Str(r["DCUAHANGID"]) ?? "",
                        Enabled = DbHelper.Int(r["BAT"]) == 1,
                        Automatic = DbHelper.Int(r["CHEDO"]) == 1,
                        NewOrderWarnMinutes = DbHelper.Int(r["CANHBAOPHUT"]),
                        ModifiedBy = DbHelper.Str(r["NGUOISUA"]),
                        AccountName = DbHelper.Str(r["TENTAIKHOAN"]) ?? "",
                        MerchantId = DbHelper.Str(r["MERCHANTID"]) ?? "",
                        ClientId = DbHelper.Str(r["CLIENTID"]) ?? "",
                        PollSeconds = pollSec > 0 ? pollSec : 20,
                        AutoAccept = !(r["TUNHAN"] is DBNull) && DbHelper.Int(r["TUNHAN"]) == 1,
                        AutoAcceptSeconds = autoSec > 0 ? autoSec : 30,
                        SyncCursor = DbHelper.Str(r["MOCDONGBO"]),
                        ConnState = Enum.IsDefined(typeof(AppFoodConnState), stateVal)
                            ? (AppFoodConnState)stateVal
                            : AppFoodConnState.WaitingConfig,
                        LastError = DbHelper.Str(r["LOIGANNHAT"]),
                        LastOkAt = r["GIOHOITHANHCONG"] is DBNull ? (DateTime?)null : Convert.ToDateTime(r["GIOHOITHANHCONG"]),
                        DisconnectedSince = r["GIOMATKETNOI"] is DBNull ? (DateTime?)null : Convert.ToDateTime(r["GIOMATKETNOI"]),
                        ReceiveStoreId = r.Table.Columns.Contains("CUAHANGNHANDONID") ? (DbHelper.Str(r["CUAHANGNHANDONID"]) ?? "") : ""
                    };
                    list.Add(new AppFoodConnectionRow
                    {
                        Connection = c,
                        ProtectedClientSecret = DbHelper.Str(r["CLIENTSECRET"]),
                        ProtectedSettings = DbHelper.Str(r["THAMSO"])
                    });
                }
                return list;
            });
        }

        public void SaveConnection(AppFoodConnection c)
        {
            SaveConnection(c, null, null);
        }

        /// <summary>
        /// Ghi phần cấu hình người dùng sửa (không ghi đè MOCDONGBO / GIOHOITHANHCONG đang dùng của luồng nền).
        /// Đặt lại trạng thái kết nối và xóa lỗi cũ để luồng nền chạy lại sau khi sửa tài khoản.
        /// </summary>
        public void SaveConnection(AppFoodConnection c, string protectedClientSecret, string protectedSettings)
        {
            DbHelper.InTransaction(_path, (conn, tx) =>
            {
                string store = c.StoreId ?? "";
                string id = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT ID FROM AF_KETNOI WHERE NENTANG = @P AND DCUAHANGID = @S", "@P", (int)c.Platform, "@S", store));
                int pollSec = c.PollSeconds > 0 ? c.PollSeconds : 20;
                int autoSec = c.AutoAcceptSeconds > 0 ? c.AutoAcceptSeconds : 30;
                if (id == null)
                {
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO AF_KETNOI (ID, NENTANG, DCUAHANGID, BAT, CHEDO, CANHBAOPHUT, NGUOISUA, GIOSUA, " +
                        "TENTAIKHOAN, MERCHANTID, CLIENTID, CLIENTSECRET, THAMSO, CHUKYGIAY, TUNHAN, TUNHANGIAY, " +
                        "TTKETNOI, LOIGANNHAT, GIOMATKETNOI, CUAHANGNHANDONID) " +
                        "VALUES (@I, @P, @S, @B, @C, @W, @U, @G, @TK, @MI, @CI, @CS, @TS, @CK, @TN, @TNG, @TT, NULL, NULL, @CHND)",
                        "@I", DbHelper.NewId(), "@P", (int)c.Platform, "@S", store, "@B", c.Enabled ? 1 : 0, "@C", c.Automatic ? 1 : 0,
                        "@W", c.NewOrderWarnMinutes, "@U", Cut(c.ModifiedBy, 100), "@G", DbHelper.Now(),
                        "@TK", Cut(c.AccountName, 200), "@MI", Cut(c.MerchantId, 100), "@CI", Cut(c.ClientId, 200),
                        "@CS", Cut(protectedClientSecret, 4000), "@TS", Cut(protectedSettings, 4000),
                        "@CK", pollSec, "@TN", c.AutoAccept ? 1 : 0, "@TNG", autoSec, "@TT", (int)c.ConnState,
                        "@CHND", Cut(c.ReceiveStoreId ?? "", 40));
                }
                else
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE AF_KETNOI SET BAT = @B, CHEDO = @C, CANHBAOPHUT = @W, NGUOISUA = @U, GIOSUA = @G, " +
                        "TENTAIKHOAN = @TK, MERCHANTID = @MI, CLIENTID = @CI, CLIENTSECRET = @CS, THAMSO = @TS, " +
                        "CHUKYGIAY = @CK, TUNHAN = @TN, TUNHANGIAY = @TNG, TTKETNOI = @TT, LOIGANNHAT = NULL, GIOMATKETNOI = NULL, " +
                        "CUAHANGNHANDONID = @CHND " +
                        "WHERE ID = @I",
                        "@B", c.Enabled ? 1 : 0, "@C", c.Automatic ? 1 : 0, "@W", c.NewOrderWarnMinutes,
                        "@U", Cut(c.ModifiedBy, 100), "@G", DbHelper.Now(),
                        "@TK", Cut(c.AccountName, 200), "@MI", Cut(c.MerchantId, 100), "@CI", Cut(c.ClientId, 200),
                        "@CS", Cut(protectedClientSecret, 4000), "@TS", Cut(protectedSettings, 4000),
                        "@CK", pollSec, "@TN", c.AutoAccept ? 1 : 0, "@TNG", autoSec, "@TT", (int)c.ConnState,
                        "@CHND", Cut(c.ReceiveStoreId ?? "", 40), "@I", id);
                }
            });
        }

        /// <summary>
        /// Ghi riêng mốc đồng bộ và trạng thái kết nối của luồng nền, KHÔNG chạm các cột cấu hình người dùng đang sửa.
        /// </summary>
        public void SaveConnectionSyncState(
            AppFoodPlatform platform,
            string storeId,
            string syncCursor,
            bool updateCursor,
            AppFoodConnState connState,
            string lastError,
            DateTime? lastOkAt,
            DateTime? disconnectedSince)
        {
            DbHelper.InTransaction(_path, (conn, tx) =>
            {
                string store = storeId ?? "";
                if (updateCursor)
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE AF_KETNOI SET MOCDONGBO = @MC, TTKETNOI = @TT, LOIGANNHAT = @LE, " +
                        "GIOHOITHANHCONG = @OK, GIOMATKETNOI = @DM " +
                        "WHERE NENTANG = @P AND DCUAHANGID = @S",
                        "@MC", Cut(syncCursor, 500), "@TT", (int)connState, "@LE", Cut(lastError, 1000),
                        "@OK", lastOkAt.HasValue ? (object)lastOkAt.Value : null,
                        "@DM", disconnectedSince.HasValue ? (object)disconnectedSince.Value : null,
                        "@P", (int)platform, "@S", store);
                }
                else
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE AF_KETNOI SET TTKETNOI = @TT, LOIGANNHAT = @LE, " +
                        "GIOHOITHANHCONG = @OK, GIOMATKETNOI = @DM " +
                        "WHERE NENTANG = @P AND DCUAHANGID = @S",
                        "@TT", (int)connState, "@LE", Cut(lastError, 1000),
                        "@OK", lastOkAt.HasValue ? (object)lastOkAt.Value : null,
                        "@DM", disconnectedSince.HasValue ? (object)disconnectedSince.Value : null,
                        "@P", (int)platform, "@S", store);
                }
            });
        }

        // ------------------------------------------------------------------ Nhật ký

        public void AddLog(AppFoodPlatform platform, string platformOrderId, string orderId, string action, string result, string user)
        {
            DbHelper.InTransaction(_path, (conn, tx) => WriteLog(conn, tx, platform, platformOrderId, orderId, action, result, user));
        }

        public List<AppFoodLogEntry> ListLogs(string orderId)
        {
            return DbHelper.Read(_path, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT THOIGIAN, NENTANG, MADONHANG, THAOTAC, KETQUA, NGUOITHUCHIEN FROM AF_NHATKY WHERE AF_DONHANGID = @I ORDER BY THOIGIAN, ID",
                    "@I", orderId);
                var list = new List<AppFoodLogEntry>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new AppFoodLogEntry
                    {
                        Time = Convert.ToDateTime(r["THOIGIAN"]),
                        Platform = (AppFoodPlatform)DbHelper.Int(r["NENTANG"]),
                        PlatformOrderId = DbHelper.Str(r["MADONHANG"]) ?? "",
                        Action = DbHelper.Str(r["THAOTAC"]) ?? "",
                        Result = DbHelper.Str(r["KETQUA"]) ?? "",
                        User = DbHelper.Str(r["NGUOITHUCHIEN"]) ?? ""
                    });
                }
                return list;
            });
        }

        private static void WriteLog(FbConnection conn, FbTransaction tx, AppFoodPlatform platform, string platformOrderId,
            string orderId, string action, string result, string user)
        {
            DbHelper.Exec(conn, tx,
                "INSERT INTO AF_NHATKY (ID, THOIGIAN, NENTANG, MADONHANG, AF_DONHANGID, THAOTAC, KETQUA, NGUOITHUCHIEN) " +
                "VALUES (@I, @G, @P, @M, @O, @A, @R, @U)",
                "@I", DbHelper.NewId(), "@G", ServerClock.Now, "@P", (int)platform, "@M", Cut(platformOrderId, 100), "@O", orderId,
                "@A", Cut(action, 100), "@R", Cut(result, 500), "@U", Cut(user, 100));
        }
    }
}
