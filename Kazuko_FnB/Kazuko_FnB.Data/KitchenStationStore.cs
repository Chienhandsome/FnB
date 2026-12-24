using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// File dữ liệu Trạm chế biến, thuế suất theo nhóm &amp; màn hình bếp KDS riêng, cạnh CSDL chính
    /// (docs/specs/tram-che-bien/nghiep-vu.md §1, docs/specs/kds/nghiep-vu.md §1–§2):
    /// DATA.fdb → DATA_TRAM.FDB. Không đổi cấu trúc DATA.FDB. Chỉ tạo file khi GHI; file cũ được nâng cấp một lần mỗi phiên khi mở đọc/ghi.
    /// </summary>
    public static class KitchenStationStore
    {
        public const string Suffix = "_TRAM";
        public const int SchemaVersion = 2;

        private static readonly object CreateLock = new object();
        private static readonly HashSet<string> UpgradedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private const string Utf = " CHARACTER SET UTF8";

        private static readonly string[] SchemaSql =
        {
            "CREATE TABLE TR_PHIENBAN (PHIENBAN INTEGER NOT NULL)",
            "CREATE TABLE TR_TRAM (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "TEN VARCHAR(200)" + Utf + " NOT NULL, " +
                "MAYIN VARCHAR(300)" + Utf + ", " +
                "SOLIEN INTEGER NOT NULL, " +
                "DANGDUNG SMALLINT NOT NULL, " +
                "THUTU INTEGER NOT NULL)",
            "CREATE TABLE TR_NHOM (" +
                "DNHOMMATHANGID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "TRAMID VARCHAR(40)" + Utf + ", " +
                "THUESUAT NUMERIC(5,2))",
            "CREATE INDEX TR_NHOM_TRAM ON TR_NHOM (TRAMID)"
        };

        /// <summary>
        /// Phiên bản 2 (docs/specs/kds/nghiep-vu.md §1–§2): cột HIENTHI trên TR_TRAM và bảng TR_KDS_MON kèm bộ đếm PHIENBAN.
        /// </summary>
        private static readonly string[] UpgradeTo2 =
        {
            "ALTER TABLE TR_TRAM ADD HIENTHI SMALLINT",
            "CREATE GENERATOR GEN_TR_KDS_MON",
            "CREATE TABLE TR_KDS_MON (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "TRAMID VARCHAR(40)" + Utf + " NOT NULL, " +
                "NGUON SMALLINT NOT NULL, " +
                "TDONHANGID VARCHAR(40)" + Utf + ", " +
                "MADONHANG VARCHAR(100)" + Utf + ", " +
                "NHANCHO VARCHAR(300)" + Utf + ", " +
                "DMATHANGID VARCHAR(40)" + Utf + ", " +
                "TENHANG VARCHAR(300)" + Utf + ", " +
                "DONVI VARCHAR(100)" + Utf + ", " +
                "SOLUONG NUMERIC(18,3) NOT NULL, " +
                "GHICHU VARCHAR(1000)" + Utf + ", " +
                "TRANGTHAI SMALLINT NOT NULL, " +
                "SLHUY NUMERIC(18,3) NOT NULL, " +
                "HUYCHUAXN SMALLINT NOT NULL, " +
                "GIOGUI TIMESTAMP NOT NULL, " +
                "GIODOI TIMESTAMP NOT NULL, " +
                "NGUOIGUI VARCHAR(100)" + Utf + ", " +
                "THIETBI VARCHAR(100)" + Utf + ", " +
                "PHIENBAN BIGINT NOT NULL)",
            "CREATE INDEX TR_KDS_MON_TRAM ON TR_KDS_MON (TRAMID, TRANGTHAI)",
            "CREATE INDEX TR_KDS_MON_DON ON TR_KDS_MON (TDONHANGID)",
            "CREATE INDEX TR_KDS_MON_PB ON TR_KDS_MON (PHIENBAN)",
            "UPDATE TR_PHIENBAN SET PHIENBAN = 2"
        };

        /// <summary>Đường dẫn file trạm đi kèm một CSDL: cùng thư mục, tên + "_TRAM.FDB".</summary>
        public static string PathFor(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL.", "databasePath");
            string full = Path.GetFullPath(databasePath.Trim());
            string dir = Path.GetDirectoryName(full) ?? "";
            return Path.Combine(dir, Path.GetFileNameWithoutExtension(full) + Suffix + ".FDB");
        }

        /// <summary>Tên file sao lưu đi kèm: "X.gbk" → "X_TRAM.gbk".</summary>
        public static string BackupPathFor(string backupFilePath)
        {
            if (string.IsNullOrWhiteSpace(backupFilePath))
                throw new ArgumentException("Thiếu đường dẫn tệp sao lưu.", "backupFilePath");
            string full = Path.GetFullPath(backupFilePath.Trim());
            string dir = Path.GetDirectoryName(full) ?? "";
            return Path.Combine(dir, Path.GetFileNameWithoutExtension(full) + Suffix + ".gbk");
        }

        /// <summary>Kiểm tra file phụ đã tồn tại chưa (không tạo file).</summary>
        public static bool Exists(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                return false;
            return File.Exists(PathFor(databasePath));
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
        /// Nếu file phụ ĐÃ TỒN TẠI thì bảo đảm schema đã nâng lên <see cref="SchemaVersion"/> (một lần mỗi phiên theo đường dẫn).
        /// Tuyệt đối KHÔNG tạo file mới khi chỉ đọc. Trả true nếu file tồn tại và sẵn sàng đọc.
        /// </summary>
        public static bool EnsureUpgradedIfExists(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                return false;
            string path = PathFor(databasePath);
            if (!File.Exists(path))
            {
                lock (CreateLock)
                    UpgradedPaths.Remove(path);
                return false;
            }
            lock (CreateLock)
            {
                if (!File.Exists(path))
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
                catch (FbException ex)
                {
                    throw DataAccessException.From(ex);
                }
            }
            return true;
        }

        /// <summary>Tạo file và bảng nếu chưa có, đồng thời nâng lên <see cref="SchemaVersion"/>; trả đường dẫn file trạm.</summary>
        public static string EnsureCreated(string databasePath)
        {
            string path = PathFor(databasePath);
            lock (CreateLock)
            {
                try
                {
                    bool created = false;
                    if (!File.Exists(path))
                    {
                        try
                        {
                            FbConnection.CreateDatabase(KazukoConnection.BuildConnectionString(path), 8192, true, false);
                            UpgradedPaths.Remove(path);
                            created = true;
                        }
                        catch (FbException)
                        {
                            // Hai máy tạo file cùng lúc: nếu máy kia vừa tạo xong thì tiếp tục mở/nâng cấp.
                            if (!File.Exists(path))
                                throw;
                        }
                    }
                    if (created || !UpgradedPaths.Contains(path))
                    {
                        using (FbConnection conn = KazukoConnection.Open(path))
                            UpgradeIn(conn);
                        UpgradedPaths.Add(path);
                    }
                }
                catch (FbException ex)
                {
                    throw DataAccessException.From(ex);
                }
            }
            return path;
        }

        /// <summary>
        /// Bảo đảm trạm mặc định <see cref="KitchenStationConstants.DefaultStationId"/> tồn tại trong TR_TRAM
        /// (tạo file _TRAM.FDB nếu cần). Không ghi đè nếu đã có; bỏ qua lỗi trùng khóa khi hai máy tạo cùng lúc;
        /// lỗi khóa file / không ghi được chỉ ghi Trace và trả false, không văng ngoại lệ (docs/specs/tram-mac-dinh.md §1).
        /// </summary>
        public static bool TryEnsureDefaultStation(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                return false;
            lock (CreateLock)
            {
                try
                {
                    string path = EnsureCreated(databasePath);
                    DbHelper.InTransaction(path, (conn, tx) =>
                    {
                        object exists = DbHelper.Scalar(conn, tx,
                            "SELECT COUNT(*) FROM TR_TRAM WHERE ID = @I",
                            "@I", KitchenStationConstants.DefaultStationId);
                        if (DbHelper.Int(exists) > 0)
                            return;
                        int nextOrder = DbHelper.Int(DbHelper.Scalar(conn, tx,
                            "SELECT COALESCE(MAX(THUTU), 0) + 1 FROM TR_TRAM"));
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO TR_TRAM (ID, TEN, MAYIN, SOLIEN, DANGDUNG, THUTU, HIENTHI) " +
                            "VALUES (@ID, @TEN, @MAYIN, @SOLIEN, @DANGDUNG, @THUTU, @HIENTHI)",
                            "@ID", KitchenStationConstants.DefaultStationId,
                            "@TEN", KitchenStationConstants.DefaultStationName,
                            "@MAYIN", "",
                            "@SOLIEN", 1,
                            "@DANGDUNG", 1,
                            "@THUTU", nextOrder,
                            "@HIENTHI", (int)KitchenDisplayMode.Paper);
                    });
                    return true;
                }
                catch (Exception ex)
                {
                    if (IsUniqueKeyViolation(ex))
                        return true;
                    Trace.TraceWarning("KitchenStationStore.TryEnsureDefaultStation failed: " + ex.Message);
                    return false;
                }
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
                    || msg.IndexOf("violation of PRIMARY", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static void UpgradeIn(FbConnection conn)
        {
            object found = DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM RDB$RELATIONS WHERE RDB$RELATION_NAME = 'TR_PHIENBAN'");
            if (DbHelper.Int(found) == 0)
            {
                RunAll(conn, SchemaSql);
                RunAll(conn, new[] { "INSERT INTO TR_PHIENBAN (PHIENBAN) VALUES (1)" });
            }
            int version = DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT MAX(PHIENBAN) FROM TR_PHIENBAN"));
            if (version < 2)
                RunAll(conn, UpgradeTo2);
        }

        private static void RunAll(FbConnection conn, string[] sqls)
        {
            foreach (string sql in sqls)
            {
                using (FbTransaction tx = DbHelper.BeginWrite(conn))
                {
                    DbHelper.Exec(conn, tx, sql);
                    tx.Commit();
                }
            }
        }
    }
}
