using System;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Tạo kết nối: nhúng (fbembed.dll nằm cạnh app), qua dịch vụ của máy này, hoặc tới máy chủ khác.
    /// Chỉ đọc/ghi dữ liệu, không đổi schema.
    /// </summary>
    public static class KazukoConnection
    {
        private static string _userId = "SYSDBA";
        private static string _password = "";

        /// <summary>
        /// Tài khoản Firebird dùng cho mọi kết nối (đặt từ tab "Cơ sở dữ liệu").
        /// Lưu ý: Firebird embedded bỏ qua tài khoản/mật khẩu; chúng có tác dụng khi dùng máy chủ.
        /// </summary>
        public static void Configure(string userId, string password)
        {
            _userId = string.IsNullOrWhiteSpace(userId) ? "SYSDBA" : userId.Trim();
            _password = password ?? "";
        }

        private static volatile ServedData _served;

        /// <summary>Dịch vụ Firebird của máy này; null khi máy này không làm máy chủ.</summary>
        public static ServedData Served
        {
            get { return _served; }
        }

        /// <summary>Đặt lúc mở app, bật hoặc tắt máy chủ. null = mọi CSDL trên máy này mở nhúng.</summary>
        public static void Serve(ServedData served)
        {
            _served = served;
            ReleaseIdle();
        }

        /// <summary>CSDL trên máy này có đang mở qua dịch vụ không.</summary>
        public static bool IsServed(string databasePath)
        {
            ServedData served = _served;
            if (served == null || string.IsNullOrWhiteSpace(databasePath))
                return false;
            DataLocation place = DataLocation.Parse(databasePath);
            return !place.IsRemote && served.Covers(place.Name);
        }

        /// <summary>Bỏ các kết nối đang giữ sẵn, để thay được tệp CSDL.</summary>
        public static void ReleaseIdle()
        {
            ConnectionKeeper.Release();
        }

        private static FbConnectionStringBuilder Builder(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Thiếu đường dẫn DATA.FDB", nameof(databasePath));

            DataLocation place = DataLocation.Parse(databasePath);
            ServedData served = _served;
            bool local = !place.IsRemote && served != null && served.Covers(place.Name);
            var csb = new FbConnectionStringBuilder
            {
                ServerType = place.IsRemote || local ? FbServerType.Default : FbServerType.Embedded,
                UserID = local ? ServedData.ServiceUser : _userId,
                Password = local ? served.Password : _password,
                Database = place.IsRemote || local ? place.Name : databasePath,
                Charset = "UTF8",
                Pooling = false
            };
            if (place.IsRemote || local)
            {
                csb.DataSource = local ? ServedData.LocalAddress : place.Host;
                csb.Port = local ? served.Port : place.Port;
            }
            return csb;
        }

        public static string BuildConnectionString(string databasePath)
        {
            FbConnectionStringBuilder csb = Builder(databasePath);
            // Câu đọc không có giao dịch riêng: trả bản đã lưu mới nhất ngay. Với Firebird, giá trị này là
            // "read committed, record version", KHÔNG đọc dữ liệu chưa lưu. ReadCommitted của thư viện lại chờ dòng đang ghi dở.
            csb.IsolationLevel = System.Data.IsolationLevel.ReadUncommitted;
            return csb.ToString();
        }

        /// <summary>
        /// Chuỗi kết nối cho dịch vụ sao lưu/khôi phục (FbBackup/FbRestore). API dịch vụ của Firebird
        /// bắt buộc có mật khẩu khác rỗng dù là embedded; khi chưa đặt mật khẩu thì dùng giá trị giữ chỗ
        /// (embedded bỏ qua mật khẩu, nên không có tác dụng bảo mật và không phải mật khẩu thật).
        /// </summary>
        public static string BuildServiceConnectionString(string databasePath)
        {
            FbConnectionStringBuilder csb = Builder(databasePath);
            if (csb.ServerType == FbServerType.Embedded && csb.Password.Length == 0)
                csb.Password = "kazuko-embedded";
            return csb.ToString();
        }

        public static FbConnection Open(string databasePath)
        {
            string text = BuildConnectionString(databasePath);
            FbConnection conn = OpenText(text);
            if (DataLocation.IsRemotePath(databasePath) || IsServed(databasePath))
                ConnectionKeeper.Touch(text);
            return conn;
        }

        /// <summary>Mở mà không giữ sẵn kết nối: tệp tạm lúc phục hồi, kiểm tệp có hay không.</summary>
        public static FbConnection OpenOnce(string databasePath)
        {
            return OpenText(BuildConnectionString(databasePath));
        }

        private static FbConnection OpenText(string connectionString)
        {
            var conn = new FbConnection(connectionString);
            try
            {
                conn.Open();
            }
            catch (FbException ex)
            {
                conn.Dispose();
                throw DataAccessException.From(ex);
            }
            return conn;
        }
    }
}
