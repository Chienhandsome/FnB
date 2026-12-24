using System;
using System.IO;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// File dữ liệu AppFood riêng, cạnh CSDL chính (docs/specs/appfood/nghiep-vu.md §1):
    /// DATA.fdb → DATA_APPFOOD.FDB. Không đổi cấu trúc DATA.FDB. Tự tạo file và bảng khi cần.
    /// </summary>
    public static class AppFoodStore
    {
        public const string Suffix = "_APPFOOD";
        public const int SchemaVersion = 3;

        private static readonly object CreateLock = new object();

        private const string Utf = " CHARACTER SET UTF8";
        private const string TextBlob = " BLOB SUB_TYPE TEXT CHARACTER SET UTF8";

        private static readonly string[] SchemaSql =
        {
            "CREATE TABLE AF_PHIENBAN (PHIENBAN INTEGER NOT NULL)",
            "CREATE TABLE AF_KETNOI (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "NENTANG INTEGER NOT NULL, " +
                "DCUAHANGID VARCHAR(40)" + Utf + " NOT NULL, " +
                "BAT SMALLINT, " +
                "CHEDO SMALLINT, " +
                "CANHBAOPHUT INTEGER, " +
                "NGUOISUA VARCHAR(100)" + Utf + ", " +
                "GIOSUA TIMESTAMP, " +
                "CONSTRAINT AF_KETNOI_UQ UNIQUE (NENTANG, DCUAHANGID))",
            "CREATE TABLE AF_DONHANG (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "NENTANG INTEGER NOT NULL, " +
                "MADONHANG VARCHAR(100)" + Utf + " NOT NULL, " +
                "MANGAN VARCHAR(30)" + Utf + ", " +
                "DCUAHANGID VARCHAR(40)" + Utf + ", " +
                "GIONHAN TIMESTAMP, " +
                "GIOHEN TIMESTAMP, " +
                "TRANGTHAI INTEGER NOT NULL, " +
                "TENKHACH VARCHAR(200)" + Utf + ", " +
                "DIENTHOAI VARCHAR(50)" + Utf + ", " +
                "DIACHI VARCHAR(500)" + Utf + ", " +
                "GHICHUKHACH VARCHAR(1000)" + Utf + ", " +
                "TULAY SMALLINT, " +
                "TIENHANG NUMERIC(18,2), " +
                "PHISHIP NUMERIC(18,2), " +
                "GIAMGIAHANG NUMERIC(18,2), " +
                "HOAHONG NUMERIC(18,2), " +
                "TONGTHU NUMERIC(18,2), " +
                "LYDOHUY VARCHAR(500)" + Utf + ", " +
                "BENHUY VARCHAR(30)" + Utf + ", " +
                "NGUON SMALLINT, " +
                "NGUOITAO VARCHAR(100)" + Utf + ", " +
                "DULIEUGOC" + TextBlob + ", " +
                "CONSTRAINT AF_DONHANG_UQ UNIQUE (NENTANG, MADONHANG))",
            "CREATE INDEX AF_DONHANG_NGAY ON AF_DONHANG (GIONHAN)",
            "CREATE INDEX AF_DONHANG_TT ON AF_DONHANG (TRANGTHAI)",
            "CREATE TABLE AF_DONCHITIET (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "AF_DONHANGID VARCHAR(40)" + Utf + " NOT NULL, " +
                "STT INTEGER, " +
                "TENMON VARCHAR(300)" + Utf + ", " +
                "MAMON VARCHAR(100)" + Utf + ", " +
                "SOLUONG NUMERIC(18,3), " +
                "DONGIA NUMERIC(18,2), " +
                "GHICHU VARCHAR(1000)" + Utf + ", " +
                "DMATHANGID VARCHAR(40)" + Utf + ", " +
                "DDONVITINHID VARCHAR(40)" + Utf + ", " +
                "TENDONVI VARCHAR(100)" + Utf + ", " +
                "LOAIDOID VARCHAR(10)" + Utf + ")",
            "CREATE INDEX AF_DONCHITIET_DH ON AF_DONCHITIET (AF_DONHANGID)",
            "CREATE TABLE AF_ANHXA (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "NENTANG INTEGER NOT NULL, " +
                "MAMON VARCHAR(100)" + Utf + " NOT NULL, " +
                "TENMON VARCHAR(300)" + Utf + ", " +
                "DMATHANGID VARCHAR(40)" + Utf + " NOT NULL, " +
                "DDONVITINHID VARCHAR(40)" + Utf + ", " +
                "CONSTRAINT AF_ANHXA_UQ UNIQUE (NENTANG, MAMON))",
            "CREATE TABLE AF_NHATKY (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "THOIGIAN TIMESTAMP, " +
                "NENTANG INTEGER, " +
                "MADONHANG VARCHAR(100)" + Utf + ", " +
                "AF_DONHANGID VARCHAR(40)" + Utf + ", " +
                "THAOTAC VARCHAR(100)" + Utf + ", " +
                "KETQUA VARCHAR(500)" + Utf + ", " +
                "NGUOITHUCHIEN VARCHAR(100)" + Utf + ")",
            "CREATE INDEX AF_NHATKY_DH ON AF_NHATKY (AF_DONHANGID)"
        };

        /// <summary>
        /// Phiên bản 2 (docs/specs/appfood-polling): cột cấu hình tài khoản, chu kỳ, tự nhận, mốc/trạng thái kết nối
        /// trên AF_KETNOI; cờ chưa xác nhận, trạng thái gốc và giờ hãng hủy trên AF_DONHANG.
        /// </summary>
        private static readonly string[] UpgradeTo2 =
        {
            "ALTER TABLE AF_KETNOI ADD TENTAIKHOAN VARCHAR(200)" + Utf,
            "ALTER TABLE AF_KETNOI ADD MERCHANTID VARCHAR(100)" + Utf,
            "ALTER TABLE AF_KETNOI ADD CLIENTID VARCHAR(200)" + Utf,
            "ALTER TABLE AF_KETNOI ADD CLIENTSECRET VARCHAR(4000)" + Utf,
            "ALTER TABLE AF_KETNOI ADD THAMSO VARCHAR(4000)" + Utf,
            "ALTER TABLE AF_KETNOI ADD CHUKYGIAY INTEGER",
            "ALTER TABLE AF_KETNOI ADD TUNHAN SMALLINT",
            "ALTER TABLE AF_KETNOI ADD TUNHANGIAY INTEGER",
            "ALTER TABLE AF_KETNOI ADD MOCDONGBO VARCHAR(500)" + Utf,
            "ALTER TABLE AF_KETNOI ADD TTKETNOI SMALLINT",
            "ALTER TABLE AF_KETNOI ADD LOIGANNHAT VARCHAR(1000)" + Utf,
            "ALTER TABLE AF_KETNOI ADD GIOHOITHANHCONG TIMESTAMP",
            "ALTER TABLE AF_KETNOI ADD GIOMATKETNOI TIMESTAMP",
            "ALTER TABLE AF_DONHANG ADD CHUAXACNHAN SMALLINT",
            "ALTER TABLE AF_DONHANG ADD TRANGTHAIGOC VARCHAR(100)" + Utf,
            "ALTER TABLE AF_DONHANG ADD GIOHANGHUY TIMESTAMP",
            "UPDATE AF_PHIENBAN SET PHIENBAN = 2"
        };

        /// <summary>
        /// Phiên bản 3 (docs/specs/hddt-appfood-kzpos §3.5): cột CUAHANGNHANDONID trên AF_KETNOI
        /// lưu cửa hàng nhận đơn riêng cho từng nền tảng khi hệ thống chia cửa hàng.
        /// </summary>
        private static readonly string[] UpgradeTo3 =
        {
            "ALTER TABLE AF_KETNOI ADD CUAHANGNHANDONID VARCHAR(40)" + Utf,
            "UPDATE AF_PHIENBAN SET PHIENBAN = 3"
        };

        /// <summary>Đường dẫn file AppFood đi kèm một CSDL: cùng thư mục, tên + "_APPFOOD.FDB".</summary>
        public static string PathFor(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL.", "databasePath");
            string full = Path.GetFullPath(databasePath.Trim());
            string dir = Path.GetDirectoryName(full) ?? "";
            return Path.Combine(dir, Path.GetFileNameWithoutExtension(full) + Suffix + ".FDB");
        }

        /// <summary>Tên file sao lưu đi kèm: "X.gbk" → "X_APPFOOD.gbk".</summary>
        public static string BackupPathFor(string backupFilePath)
        {
            string full = Path.GetFullPath(backupFilePath.Trim());
            string dir = Path.GetDirectoryName(full) ?? "";
            return Path.Combine(dir, Path.GetFileNameWithoutExtension(full) + Suffix + ".gbk");
        }

        /// <summary>Tạo file và bảng nếu chưa có; trả đường dẫn. Gọi khi mở màn AppFood, không gọi lúc đăng nhập.</summary>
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
                            "SELECT COUNT(*) FROM RDB$RELATIONS WHERE RDB$RELATION_NAME = 'AF_PHIENBAN'");
                        if (DbHelper.Int(found) == 0)
                        {
                            RunAll(conn, SchemaSql);
                            RunAll(conn, new[] { "INSERT INTO AF_PHIENBAN (PHIENBAN) VALUES (1)" });
                        }
                        int version = DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT MAX(PHIENBAN) FROM AF_PHIENBAN"));
                        if (version < 2)
                            RunAll(conn, UpgradeTo2);
                        if (version < 3)
                            RunAll(conn, UpgradeTo3);
                    }
                }
                catch (FbException ex)
                {
                    throw DataAccessException.From(ex);
                }
            }
            return path;
        }

        /// <summary>Mỗi câu DDL một giao dịch (Firebird cần commit DDL trước khi dùng cột mới).</summary>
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
