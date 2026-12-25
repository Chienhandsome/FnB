using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Tệp dữ liệu Trà sữa đi kèm CSDL chính (docs/specs/kivaro-tra-sua/nghiep-vu.md §1):
    /// DATA.fdb → DATA_TRASUA.FDB. Không đổi cấu trúc DATA.FDB.
    /// Chỉ tạo tệp khi GHI; đọc khi chưa có tệp thì không tạo tệp.
    /// </summary>
    public static class MilkTeaStore
    {
        public const string Suffix = "_TRASUA";
        public const int SchemaVersion = 2;

        private static readonly object CreateLock = new object();
        private static readonly HashSet<string> UpgradedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private const string Utf = " CHARACTER SET UTF8";

        private static readonly string[] SchemaSql =
        {
            "CREATE TABLE TS_PHIENBAN (PHIENBAN INTEGER NOT NULL)",
            "CREATE TABLE TS_MON (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "TEN VARCHAR(200)" + Utf + " NOT NULL, " +
                "SIMAGEID VARCHAR(40)" + Utf + ", " +
                "THUTU INTEGER NOT NULL, " +
                "DANGDUNG SMALLINT NOT NULL, " +
                "DUNGDUONG SMALLINT NOT NULL, " +
                "DUNGDA SMALLINT NOT NULL)",
            "CREATE TABLE TS_SIZE (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "MONID VARCHAR(40)" + Utf + " NOT NULL, " +
                "DMATHANGID VARCHAR(40)" + Utf + " NOT NULL, " +
                "TENSIZE VARCHAR(100)" + Utf + " NOT NULL, " +
                "THUTU INTEGER NOT NULL, " +
                "MACDINH SMALLINT NOT NULL, " +
                "CONSTRAINT TS_SIZE_MH_UQ UNIQUE (DMATHANGID))",
            "CREATE INDEX TS_SIZE_MON ON TS_SIZE (MONID)",
            "CREATE TABLE TS_NHOMLUACHON (" +
                "NHOM INTEGER NOT NULL PRIMARY KEY, " +
                "TEN VARCHAR(100)" + Utf + " NOT NULL, " +
                "BATBUOC SMALLINT NOT NULL)",
            "CREATE TABLE TS_LUACHON (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "NHOM INTEGER NOT NULL, " +
                "TEN VARCHAR(100)" + Utf + " NOT NULL, " +
                "THUTU INTEGER NOT NULL, " +
                "MACDINH SMALLINT NOT NULL)",
            "CREATE INDEX TS_LUACHON_NHOM ON TS_LUACHON (NHOM)",
            "CREATE TABLE TS_TOPPING (" +
                "DMATHANGID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "THUTU INTEGER NOT NULL, " +
                "TOIDA INTEGER NOT NULL)",
            "CREATE TABLE TS_MON_TOPPING (" +
                "MONID VARCHAR(40)" + Utf + " NOT NULL, " +
                "DMATHANGID VARCHAR(40)" + Utf + " NOT NULL, " +
                "CONSTRAINT TS_MON_TOPPING_PK PRIMARY KEY (MONID, DMATHANGID))",
            "CREATE INDEX TS_MON_TOPPING_MH ON TS_MON_TOPPING (DMATHANGID)"
        };

        /// <summary>Phiên bản 2: bảng cấu hình tem ly theo trạm chế biến (TS_TRAM_TEM).</summary>
        private static readonly string[] UpgradeTo2 =
        {
            "CREATE TABLE TS_TRAM_TEM (" +
                "TRAMID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "CACHRA SMALLINT NOT NULL, " +
                "KHO SMALLINT NOT NULL, " +
                "MAYIN VARCHAR(300)" + Utf + ", " +
                "HIENGIA SMALLINT NOT NULL)",
            "UPDATE TS_PHIENBAN SET PHIENBAN = 2"
        };

        /// <summary>Đường dẫn tệp phụ trà sữa đi kèm một CSDL: cùng thư mục, tên + "_TRASUA.FDB".</summary>
        public static string PathFor(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL.", "databasePath");
            return DataLocation.Parse(databasePath).Companion(Suffix).ToString();
        }

        /// <summary>Tên tệp sao lưu đi kèm: "X.gbk" → "X_TRASUA.gbk".</summary>
        public static string BackupPathFor(string backupFilePath)
        {
            if (string.IsNullOrWhiteSpace(backupFilePath))
                throw new ArgumentException("Thiếu đường dẫn tệp sao lưu.", "backupFilePath");
            string full = Path.GetFullPath(backupFilePath.Trim());
            string dir = Path.GetDirectoryName(full) ?? "";
            return Path.Combine(dir, Path.GetFileNameWithoutExtension(full) + Suffix + ".gbk");
        }

        /// <summary>Kiểm tra tệp phụ đã tồn tại chưa (không tạo tệp).</summary>
        public static bool Exists(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                return false;
            return DataLocation.Exists(PathFor(databasePath));
        }

        /// <summary>Xóa cờ đã nâng cấp theo đường dẫn (dùng sau khi khôi phục bản sao lưu cũ trong cùng phiên).</summary>
        public static void ResetUpgradeCache(string databasePath = null)
        {
            lock (CreateLock)
            {
                if (string.IsNullOrWhiteSpace(databasePath))
                    UpgradedPaths.Clear();
                else
                    UpgradedPaths.Remove(PathFor(databasePath));
            }
        }

        /// <summary>
        /// Nếu tệp phụ ĐÃ TỒN TẠI thì bảo đảm schema đã nâng lên <see cref="SchemaVersion"/> (một lần mỗi phiên).
        /// Tuyệt đối KHÔNG tạo tệp mới khi chỉ đọc. Trả true nếu tệp tồn tại và sẵn sàng đọc.
        /// </summary>
        public static bool EnsureUpgradedIfExists(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                return false;
            string path = PathFor(databasePath);
            if (!DataLocation.Exists(path))
            {
                lock (CreateLock)
                    UpgradedPaths.Remove(path);
                return false;
            }
            lock (CreateLock)
            {
                if (!DataLocation.Exists(path))
                {
                    UpgradedPaths.Remove(path);
                    return false;
                }
                if (UpgradedPaths.Contains(path))
                    return true;
                try
                {
                    using (FbConnection conn = KazukoConnection.Open(path))
                        UpgradeIn(conn);
                    UpgradedPaths.Add(path);
                }
                catch (Exception ex) when (DbHelper.IsDataError(ex))
                {
                    throw DataAccessException.From(ex);
                }
            }
            return true;
        }

        /// <summary>Tạo tệp, bảng và dữ liệu đường/đá mặc định nếu chưa có; trả đường dẫn tệp phụ.</summary>
        public static string EnsureCreated(string databasePath)
        {
            string path = PathFor(databasePath);
            lock (CreateLock)
            {
                try
                {
                    bool created = false;
                    if (!DataLocation.Exists(path))
                    {
                        try
                        {
                            FbConnection.CreateDatabase(KazukoConnection.BuildConnectionString(path), 8192, true, false);
                            UpgradedPaths.Remove(path);
                            created = true;
                        }
                        catch (FbException)
                        {
                            if (!DataLocation.Exists(path))
                                throw;
                        }
                    }
                    if (created || !UpgradedPaths.Contains(path))
                    {
                        using (FbConnection conn = KazukoConnection.Open(path))
                            UpgradeIn(conn);
                        SeedDefaultsIfEmpty(path);
                        UpgradedPaths.Add(path);
                    }
                }
                catch (Exception ex) when (DbHelper.IsDataError(ex))
                {
                    throw DataAccessException.From(ex);
                }
            }
            return path;
        }

        /// <summary>Bộ nhóm lựa chọn mặc định (thuần bộ nhớ, không đụng tệp): Đường và Đá đều bắt buộc.</summary>
        public static List<MilkTeaOptionGroup> BuildDefaultOptionGroups()
        {
            return new List<MilkTeaOptionGroup>
            {
                new MilkTeaOptionGroup { Group = MilkTeaOptionGroupKind.Sugar, Name = "Đường", IsRequired = true },
                new MilkTeaOptionGroup { Group = MilkTeaOptionGroupKind.Ice, Name = "Đá", IsRequired = true }
            };
        }

        /// <summary>Bộ mức lựa chọn mặc định (thuần bộ nhớ, không đụng tệp): Đường 0%–100% (mặc định 100%), Đá Không đá/Ít đá/Đá thường (mặc định Đá thường).</summary>
        public static List<MilkTeaOption> BuildDefaultOptions()
        {
            return new List<MilkTeaOption>
            {
                new MilkTeaOption { Id = "TS-SUGAR-0", Group = MilkTeaOptionGroupKind.Sugar, Name = "0%", SortOrder = 1, IsDefault = false },
                new MilkTeaOption { Id = "TS-SUGAR-30", Group = MilkTeaOptionGroupKind.Sugar, Name = "30%", SortOrder = 2, IsDefault = false },
                new MilkTeaOption { Id = "TS-SUGAR-50", Group = MilkTeaOptionGroupKind.Sugar, Name = "50%", SortOrder = 3, IsDefault = false },
                new MilkTeaOption { Id = "TS-SUGAR-70", Group = MilkTeaOptionGroupKind.Sugar, Name = "70%", SortOrder = 4, IsDefault = false },
                new MilkTeaOption { Id = "TS-SUGAR-100", Group = MilkTeaOptionGroupKind.Sugar, Name = "100%", SortOrder = 5, IsDefault = true },
                new MilkTeaOption { Id = "TS-ICE-NONE", Group = MilkTeaOptionGroupKind.Ice, Name = "Không đá", SortOrder = 1, IsDefault = false },
                new MilkTeaOption { Id = "TS-ICE-LESS", Group = MilkTeaOptionGroupKind.Ice, Name = "Ít đá", SortOrder = 2, IsDefault = false },
                new MilkTeaOption { Id = "TS-ICE-NORMAL", Group = MilkTeaOptionGroupKind.Ice, Name = "Đá thường", SortOrder = 3, IsDefault = true }
            };
        }

        private static void UpgradeIn(FbConnection conn)
        {
            object found = DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM RDB$RELATIONS WHERE RDB$RELATION_NAME = 'TS_PHIENBAN'");
            if (DbHelper.Int(found) == 0)
            {
                RunAll(conn, SchemaSql);
                RunAll(conn, new[] { "INSERT INTO TS_PHIENBAN (PHIENBAN) VALUES (1)" });
            }
            int version = DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT MAX(PHIENBAN) FROM TS_PHIENBAN"));
            if (version < 2)
            {
                object hasTable = DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM RDB$RELATIONS WHERE RDB$RELATION_NAME = 'TS_TRAM_TEM'");
                if (DbHelper.Int(hasTable) == 0)
                    RunAll(conn, UpgradeTo2);
                else
                    RunAll(conn, new[] { "UPDATE TS_PHIENBAN SET PHIENBAN = 2" });
            }
        }

        private static void SeedDefaultsIfEmpty(string storePath)
        {
            try
            {
                DbHelper.InTransaction(storePath, (conn, tx) =>
                {
                    int groupCount = DbHelper.Int(DbHelper.Scalar(conn, tx, "SELECT COUNT(*) FROM TS_NHOMLUACHON"));
                    if (groupCount > 0)
                        return;

                    List<MilkTeaOptionGroup> groups = BuildDefaultOptionGroups();
                    for (int i = 0; i < groups.Count; i++)
                    {
                        MilkTeaOptionGroup g = groups[i];
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO TS_NHOMLUACHON (NHOM, TEN, BATBUOC) VALUES (@N, @T, @R)",
                            "@N", (int)g.Group,
                            "@T", g.Name,
                            "@R", g.IsRequired ? 1 : 0);
                    }

                    int optCount = DbHelper.Int(DbHelper.Scalar(conn, tx, "SELECT COUNT(*) FROM TS_LUACHON"));
                    if (optCount > 0)
                        return;

                    List<MilkTeaOption> options = BuildDefaultOptions();
                    for (int i = 0; i < options.Count; i++)
                    {
                        MilkTeaOption o = options[i];
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO TS_LUACHON (ID, NHOM, TEN, THUTU, MACDINH) VALUES (@ID, @N, @T, @O, @D)",
                            "@ID", o.Id,
                            "@N", (int)o.Group,
                            "@T", o.Name,
                            "@O", o.SortOrder,
                            "@D", o.IsDefault ? 1 : 0);
                    }
                });
            }
            catch (Exception ex)
            {
                if (IsUniqueKeyViolation(ex))
                    return;
                Trace.TraceWarning("MilkTeaStore.SeedDefaultsIfEmpty failed: " + ex.Message);
                throw;
            }
        }

        internal static bool IsUniqueKeyViolation(Exception ex)
        {
            for (Exception cur = ex; cur != null; cur = cur.InnerException)
            {
                var fb = cur as FbException;
                if (fb != null && (fb.ErrorCode == 335544665 || string.Equals(fb.SQLSTATE, "23000", StringComparison.Ordinal)))
                    return true;
                string msg = cur.Message ?? "";
                if (msg.IndexOf("PRIMARY or UNIQUE KEY", StringComparison.OrdinalIgnoreCase) >= 0
                    || msg.IndexOf("violation of PRIMARY", StringComparison.OrdinalIgnoreCase) >= 0
                    || msg.IndexOf("violation of UNIQUE", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static void RunAll(FbConnection conn, string[] sqls)
        {
            foreach (string sql in sqls)
            {
                using (FbTransaction tx = DbHelper.BeginWrite(conn))
                {
                    DbHelper.Exec(conn, tx, sql);
                    DbHelper.Commit(conn, tx);
                }
            }
        }
    }
}
