using System;
using System.IO;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// File dữ liệu Trạm chế biến &amp; thuế suất theo nhóm riêng, cạnh CSDL chính (docs/specs/tram-che-bien/nghiep-vu.md §1):
    /// DATA.fdb → DATA_TRAM.FDB. Không đổi cấu trúc DATA.FDB. Chỉ tạo file và bảng khi GHI.
    /// </summary>
    public static class KitchenStationStore
    {
        public const string Suffix = "_TRAM";
        public const int SchemaVersion = 1;

        private static readonly object CreateLock = new object();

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

        /// <summary>Tạo file và bảng nếu chưa có; trả đường dẫn file trạm. Chỉ gọi khi GHI.</summary>
        public static string EnsureCreated(string databasePath)
        {
            string path = PathFor(databasePath);
            lock (CreateLock)
            {
                try
                {
                    if (!File.Exists(path))
                        FbConnection.CreateDatabase(KazukoConnection.BuildConnectionString(path), 8192, true, false);
                    using (FbConnection conn = KazukoConnection.Open(path))
                    {
                        object found = DbHelper.Scalar(conn, null,
                            "SELECT COUNT(*) FROM RDB$RELATIONS WHERE RDB$RELATION_NAME = 'TR_PHIENBAN'");
                        if (DbHelper.Int(found) == 0)
                        {
                            RunAll(conn, SchemaSql);
                            RunAll(conn, new[] { "INSERT INTO TR_PHIENBAN (PHIENBAN) VALUES (" + SchemaVersion + ")" });
                        }
                    }
                }
                catch (FbException ex)
                {
                    throw DataAccessException.From(ex);
                }
            }
            return path;
        }

        private static void RunAll(FbConnection conn, string[] sqls)
        {
            foreach (string sql in sqls)
            {
                using (FbTransaction tx = conn.BeginTransaction())
                {
                    DbHelper.Exec(conn, tx, sql);
                    tx.Commit();
                }
            }
        }
    }
}
