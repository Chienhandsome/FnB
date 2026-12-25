using System;
using System.Collections.Generic;
using System.IO;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Tệp phụ của quán nhiều máy, cạnh CSDL chính: DATA.FDB → DATA_MAYCON.FDB (may-chu-may-con/ket-noi.md §1).
    /// Chỉ máy chủ tạo tệp, lúc ghép máy con đầu tiên; quán một máy không có tệp này.
    /// </summary>
    public static class ClientStore
    {
        public const string Suffix = "_MAYCON";
        private const string Utf = " CHARACTER SET UTF8";
        private static readonly object CreateLock = new object();

        private static readonly string[] SchemaSql =
        {
            "CREATE TABLE MC_THIETLAP (" +
                "TEN VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "GIATRI VARCHAR(8000)" + Utf + ", " +
                "GIO TIMESTAMP NOT NULL)",
            "CREATE TABLE MC_MAYCON (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "TENMAY VARCHAR(100)" + Utf + " NOT NULL, " +
                "TENHIEN VARCHAR(100)" + Utf + " NOT NULL, " +
                "GIOGHEP TIMESTAMP NOT NULL, " +
                "LANCUOI TIMESTAMP, " +
                "PHIENBAN VARCHAR(40)" + Utf + ", " +
                "BIGO SMALLINT NOT NULL)"
        };

        public static string PathFor(string databasePath)
        {
            return DataLocation.Parse(databasePath).Companion(Suffix).ToString();
        }

        /// <summary>"X.gbk" → "X_MAYCON.gbk".</summary>
        public static string BackupPathFor(string backupFilePath)
        {
            string full = Path.GetFullPath(backupFilePath.Trim());
            return Path.Combine(Path.GetDirectoryName(full) ?? "", Path.GetFileNameWithoutExtension(full) + Suffix + ".gbk");
        }

        public static bool Exists(string databasePath)
        {
            return !string.IsNullOrWhiteSpace(databasePath) && DataLocation.Exists(PathFor(databasePath));
        }

        /// <summary>CSDL chính của từng tệp _MAYCON có trong thư mục.</summary>
        public static List<string> DatabasesWithClients(string folder)
        {
            var list = new List<string>();
            foreach (string file in Directory.GetFiles(folder, "*" + Suffix + ".FDB"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                list.Add(Path.Combine(folder, name.Substring(0, name.Length - Suffix.Length) + ".FDB"));
            }
            return list;
        }

        public static string EnsureCreated(string databasePath)
        {
            string path = PathFor(databasePath);
            lock (CreateLock)
            {
                try
                {
                    if (!DataLocation.Exists(path))
                        FbConnection.CreateDatabase(KazukoConnection.BuildConnectionString(path), 8192, true, false);
                    using (FbConnection conn = KazukoConnection.Open(path))
                        CreateTables(conn);
                }
                catch (FbException ex)
                {
                    throw DataAccessException.From(ex);
                }
            }
            return path;
        }

        /// <summary>Từng bảng một: lần tạo trước hỏng giữa chừng thì lần này làm nốt.</summary>
        private static void CreateTables(FbConnection conn)
        {
            foreach (string sql in SchemaSql)
            {
                string table = sql.Split(' ')[2];
                if (DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM RDB$RELATIONS WHERE RDB$RELATION_NAME = @T", "@T", table)) > 0)
                    continue;
                using (FbTransaction tx = DbHelper.BeginWrite(conn))
                {
                    DbHelper.Exec(conn, tx, sql);
                    DbHelper.Commit(conn, tx);
                }
            }
        }
    }
}
