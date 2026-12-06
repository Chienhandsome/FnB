using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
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
            return DbHelper.Read(_path, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null, "SELECT NENTANG, DCUAHANGID, BAT, CHEDO, CANHBAOPHUT, NGUOISUA FROM AF_KETNOI");
                var list = new List<AppFoodConnection>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new AppFoodConnection
                    {
                        Platform = (AppFoodPlatform)DbHelper.Int(r["NENTANG"]),
                        StoreId = DbHelper.Str(r["DCUAHANGID"]) ?? "",
                        Enabled = DbHelper.Int(r["BAT"]) == 1,
                        Automatic = DbHelper.Int(r["CHEDO"]) == 1,
                        NewOrderWarnMinutes = DbHelper.Int(r["CANHBAOPHUT"]),
                        ModifiedBy = DbHelper.Str(r["NGUOISUA"])
                    });
                }
                return list;
            });
        }

        public void SaveConnection(AppFoodConnection c)
        {
            DbHelper.InTransaction(_path, (conn, tx) =>
            {
                string store = c.StoreId ?? "";
                string id = DbHelper.Str(DbHelper.Scalar(conn, tx,
                    "SELECT ID FROM AF_KETNOI WHERE NENTANG = @P AND DCUAHANGID = @S", "@P", (int)c.Platform, "@S", store));
                if (id == null)
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO AF_KETNOI (ID, NENTANG, DCUAHANGID, BAT, CHEDO, CANHBAOPHUT, NGUOISUA, GIOSUA) " +
                        "VALUES (@I, @P, @S, @B, @C, @W, @U, @G)",
                        "@I", DbHelper.NewId(), "@P", (int)c.Platform, "@S", store, "@B", c.Enabled ? 1 : 0, "@C", c.Automatic ? 1 : 0,
                        "@W", c.NewOrderWarnMinutes, "@U", Cut(c.ModifiedBy, 100), "@G", DbHelper.Now());
                else
                    DbHelper.Exec(conn, tx,
                        "UPDATE AF_KETNOI SET BAT = @B, CHEDO = @C, CANHBAOPHUT = @W, NGUOISUA = @U, GIOSUA = @G WHERE ID = @I",
                        "@B", c.Enabled ? 1 : 0, "@C", c.Automatic ? 1 : 0, "@W", c.NewOrderWarnMinutes,
                        "@U", Cut(c.ModifiedBy, 100), "@G", DbHelper.Now(), "@I", id);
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
                "@I", DbHelper.NewId(), "@G", DateTime.Now, "@P", (int)platform, "@M", Cut(platformOrderId, 100), "@O", orderId,
                "@A", Cut(action, 100), "@R", Cut(result, 500), "@U", Cut(user, 100));
        }
    }
}
