using System;
using System.IO;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// File dữ liệu hóa đơn điện tử riêng, cạnh CSDL chính (docs/specs/hoa-don-dien-tu/nghiep-vu.md §1):
    /// DATA.fdb → DATA_HDDT.FDB. Không đổi cấu trúc DATA.FDB. Tự tạo file và bảng khi cần.
    /// </summary>
    public static class EInvoiceStore
    {
        public const string Suffix = "_HDDT";
        public const int SchemaVersion = 5;

        private static readonly object CreateLock = new object();

        private const string Utf = " CHARACTER SET UTF8";
        private const string TextBlob = " BLOB SUB_TYPE TEXT CHARACTER SET UTF8";

        private static readonly string[] SchemaSql =
        {
            "CREATE TABLE HDDT_PHIENBAN (PHIENBAN INTEGER NOT NULL)",
            "CREATE TABLE HDDT_KETNOI (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "DCUAHANGID VARCHAR(40)" + Utf + " NOT NULL UNIQUE, " +
                "NHACUNGCAP VARCHAR(30)" + Utf + ", " +
                "MOITRUONG SMALLINT, " +
                "CAUHINH" + TextBlob + ", " +
                "BIMAT" + TextBlob + ", " +
                "KYHIEUID VARCHAR(100)" + Utf + ", " +
                "KYHIEU VARCHAR(50)" + Utf + ", " +
                "MAUSO VARCHAR(50)" + Utf + ", " +
                "THUESUAT VARCHAR(10)" + Utf + ", " +
                "DANGDUNG SMALLINT, " +
                "NGUOISUA VARCHAR(100)" + Utf + ", " +
                "GIOSUA TIMESTAMP)",
            "CREATE TABLE HDDT_HOADON (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "TDONHANGID VARCHAR(40)" + Utf + " NOT NULL, " +
                "SOHD VARCHAR(50)" + Utf + ", " +
                "NGAYBILL TIMESTAMP, " +
                "DCUAHANGID VARCHAR(40)" + Utf + ", " +
                "NHACUNGCAP VARCHAR(30)" + Utf + ", " +
                "KHOA VARCHAR(80)" + Utf + " NOT NULL UNIQUE, " +
                "LAN INTEGER, " +
                // Bằng TDONHANGID khi dòng còn giữ bill, NULL khi Lỗi/Đã bỏ: UNIQUE chặn hai dòng cùng giữ một bill (§3.6).
                "KHOAHIEULUC VARCHAR(40)" + Utf + " UNIQUE, " +
                "IDNCC VARCHAR(100)" + Utf + ", " +
                "KYHIEU VARCHAR(50)" + Utf + ", " +
                "MAUSO VARCHAR(50)" + Utf + ", " +
                "SOHOADON VARCHAR(50)" + Utf + ", " +
                "MACQT VARCHAR(100)" + Utf + ", " +
                "MATRACUU VARCHAR(100)" + Utf + ", " +
                "TRANGTHAI INTEGER, " +
                "TRANGTHAINCC VARCHAR(200)" + Utf + ", " +
                "TIENTRUOCTHUE NUMERIC(18,4), " +
                "TIENTHUE NUMERIC(18,4), " +
                "TONGTIEN NUMERIC(18,4), " +
                "THUESUAT VARCHAR(10)" + Utf + ", " +
                "NGUOIMUA" + TextBlob + ", " +
                "LOI VARCHAR(1000)" + Utf + ", " +
                "SOLANGUI INTEGER, " +
                "LYDOBO VARCHAR(500)" + Utf + ", " +
                "NGUOITAO VARCHAR(100)" + Utf + ", " +
                "GIOTAO TIMESTAMP, " +
                "NGUOISUA VARCHAR(100)" + Utf + ", " +
                "GIOSUA TIMESTAMP)",
            "CREATE INDEX HDDT_HOADON_BILL ON HDDT_HOADON (TDONHANGID)",
            "CREATE INDEX HDDT_HOADON_NGAY ON HDDT_HOADON (NGAYBILL)",
            "CREATE TABLE HDDT_NHATKY (" +
                "ID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "HDDT_HOADONID VARCHAR(40)" + Utf + ", " +
                "THOIGIAN TIMESTAMP, " +
                "THAOTAC VARCHAR(50)" + Utf + ", " +
                "MAHTTP INTEGER, " +
                "KETQUA VARCHAR(50)" + Utf + ", " +
                "THONGBAO VARCHAR(1000)" + Utf + ")",
            "CREATE INDEX HDDT_NHATKY_HD ON HDDT_NHATKY (HDDT_HOADONID)"
        };

        /// <summary>
        /// Phiên bản 2 (sửa đổi 1): hóa đơn thay thế và quyền theo nhóm. KHOATHAYTHE = ID dòng gốc khi dòng thay thế
        /// còn chạy; UNIQUE chặn hai dòng thay thế cùng lúc cho một dòng gốc.
        /// </summary>
        private static readonly string[] UpgradeTo2 =
        {
            "ALTER TABLE HDDT_HOADON ADD THAYTHECHO VARCHAR(40)" + Utf,
            "ALTER TABLE HDDT_HOADON ADD LYDOTHAYTHE VARCHAR(500)" + Utf,
            "ALTER TABLE HDDT_HOADON ADD KHOATHAYTHE VARCHAR(40)" + Utf,
            "ALTER TABLE HDDT_HOADON ADD CONSTRAINT HDDT_HOADON_UQTT UNIQUE (KHOATHAYTHE)",
            "CREATE TABLE HDDT_QUYEN (" +
                "SGROUPUSERID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "NGUOISUA VARCHAR(100)" + Utf + ", " +
                "GIOSUA TIMESTAMP)",
            "UPDATE HDDT_PHIENBAN SET PHIENBAN = 2"
        };

        /// <summary>
        /// Phiên bản 3 (docs/specs/hddt-tu-dong): chế độ phát hành tự động (CHEDO, MOCTUDONG) và bảng hàng đợi HDDT_TUDONG.
        /// </summary>
        private static readonly string[] UpgradeTo3 =
        {
            "ALTER TABLE HDDT_KETNOI ADD CHEDO SMALLINT",
            "ALTER TABLE HDDT_KETNOI ADD MOCTUDONG TIMESTAMP",
            "CREATE TABLE HDDT_TUDONG (" +
                "TDONHANGID VARCHAR(40)" + Utf + " NOT NULL PRIMARY KEY, " +
                "DCUAHANGID VARCHAR(40)" + Utf + ", " +
                "TRANGTHAI SMALLINT, " +
                "SOLANTHU INTEGER, " +
                "LANTHUKE TIMESTAMP, " +
                "HDDT_HOADONID VARCHAR(40)" + Utf + ", " +
                "LYDO VARCHAR(1000)" + Utf + ", " +
                "BUOCCUOI VARCHAR(20)" + Utf + ", " +
                "GIOTAO TIMESTAMP, " +
                "GIOSUA TIMESTAMP)",
            "CREATE INDEX HDDT_TUDONG_TT ON HDDT_TUDONG (TRANGTHAI, LANTHUKE)",
            "UPDATE HDDT_PHIENBAN SET PHIENBAN = 3"
        };

        /// <summary>
        /// Phiên bản 4 (docs/specs/hddt-appfood-kzpos §2.1): giờ kiểm gần nhất (GIOKIEM), kết quả kiểm (KETQUAKIEM),
        /// thông báo kiểm gần nhất (LOIKIEM) và băm thông tin đã kiểm (BAMKIEM) trên HDDT_KETNOI.
        /// </summary>
        private static readonly string[] UpgradeTo4 =
        {
            "ALTER TABLE HDDT_KETNOI ADD GIOKIEM TIMESTAMP",
            "ALTER TABLE HDDT_KETNOI ADD KETQUAKIEM SMALLINT",
            "ALTER TABLE HDDT_KETNOI ADD LOIKIEM VARCHAR(500)" + Utf,
            "ALTER TABLE HDDT_KETNOI ADD BAMKIEM VARCHAR(64)" + Utf,
            "UPDATE HDDT_PHIENBAN SET PHIENBAN = 4"
        };

        /// <summary>
        /// Phiên bản 5 (docs/specs/hddt-appfood-kzpos §2.5): cột NGUON (0 = tự động, 1 = từ hộp Thanh toán)
        /// và NGUOIMUA (người mua đã chọn cho bill) trên HDDT_TUDONG. Dòng cũ có NGUON NULL được đọc là 0.
        /// </summary>
        private static readonly string[] UpgradeTo5 =
        {
            "ALTER TABLE HDDT_TUDONG ADD NGUON SMALLINT",
            "ALTER TABLE HDDT_TUDONG ADD NGUOIMUA VARCHAR(2000)" + Utf,
            "UPDATE HDDT_PHIENBAN SET PHIENBAN = 5"
        };

        /// <summary>Đường dẫn file HĐĐT đi kèm một CSDL: cùng thư mục, tên + "_HDDT.FDB".</summary>
        public static string PathFor(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL.", "databasePath");
            string full = Path.GetFullPath(databasePath.Trim());
            string dir = Path.GetDirectoryName(full) ?? "";
            return Path.Combine(dir, Path.GetFileNameWithoutExtension(full) + Suffix + ".FDB");
        }

        /// <summary>Tên file sao lưu đi kèm: "X.gbk" → "X_HDDT.gbk".</summary>
        public static string BackupPathFor(string backupFilePath)
        {
            string full = Path.GetFullPath(backupFilePath.Trim());
            string dir = Path.GetDirectoryName(full) ?? "";
            return Path.Combine(dir, Path.GetFileNameWithoutExtension(full) + Suffix + ".gbk");
        }

        /// <summary>Tạo file và bảng nếu chưa có; trả đường dẫn file HĐĐT. Gọi khi mở màn HĐĐT, không gọi lúc đăng nhập.</summary>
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
                            "SELECT COUNT(*) FROM RDB$RELATIONS WHERE RDB$RELATION_NAME = 'HDDT_PHIENBAN'");
                        if (DbHelper.Int(found) == 0)
                        {
                            RunAll(conn, SchemaSql);
                            RunAll(conn, new[] { "INSERT INTO HDDT_PHIENBAN (PHIENBAN) VALUES (1)" });
                        }
                        int version = DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT MAX(PHIENBAN) FROM HDDT_PHIENBAN"));
                        if (version < 2)
                            RunAll(conn, UpgradeTo2);
                        if (version < 3)
                            RunAll(conn, UpgradeTo3);
                        if (version < 4)
                            RunAll(conn, UpgradeTo4);
                        if (version < 5)
                            RunUpgradeTo5(conn);
                    }
                }
                catch (FbException ex)
                {
                    throw DataAccessException.From(ex);
                }
            }
            return path;
        }

        /// <summary>Nâng 4→5: thêm cột nếu chưa có để an toàn khi nâng lại trên file kiểm thử đã có sẵn cột.</summary>
        private static void RunUpgradeTo5(FbConnection conn)
        {
            if (!ColumnExists(conn, "HDDT_TUDONG", "NGUON"))
                RunOne(conn, UpgradeTo5[0]);
            if (!ColumnExists(conn, "HDDT_TUDONG", "NGUOIMUA"))
                RunOne(conn, UpgradeTo5[1]);
            RunOne(conn, UpgradeTo5[2]);
        }

        private static bool ColumnExists(FbConnection conn, string tableName, string columnName)
        {
            object found = DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM RDB$RELATION_FIELDS " +
                "WHERE RDB$RELATION_NAME = CAST(@T AS VARCHAR(31)) AND RDB$FIELD_NAME = CAST(@C AS VARCHAR(31))",
                "@T", tableName, "@C", columnName);
            return DbHelper.Int(found) > 0;
        }

        /// <summary>Mỗi câu DDL một giao dịch (Firebird cần commit DDL trước khi dùng bảng/cột mới).</summary>
        private static void RunAll(FbConnection conn, string[] sqls)
        {
            foreach (string sql in sqls)
                RunOne(conn, sql);
        }

        private static void RunOne(FbConnection conn, string sql)
        {
            using (FbTransaction tx = DbHelper.BeginWrite(conn))
            {
                DbHelper.Exec(conn, tx, sql);
                tx.Commit();
            }
        }
    }
}
