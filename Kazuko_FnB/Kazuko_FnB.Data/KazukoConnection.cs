using System;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Tạo kết nối tới Firebird 2.5 embedded (fbembed.dll nằm cạnh app).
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

        public static string BuildConnectionString(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Thiếu đường dẫn DATA.FDB", nameof(databasePath));

            var csb = new FbConnectionStringBuilder
            {
                ServerType = FbServerType.Embedded,
                UserID = _userId,
                Password = _password,
                Database = databasePath,
                Charset = "UTF8",
                Pooling = false,
                // Câu đọc không có giao dịch riêng: trả bản đã lưu mới nhất ngay. Với Firebird, giá trị này là
                // "read committed, record version", KHÔNG đọc dữ liệu chưa lưu. ReadCommitted của thư viện lại chờ dòng đang ghi dở.
                IsolationLevel = System.Data.IsolationLevel.ReadUncommitted
            };
            return csb.ToString();
        }

        /// <summary>
        /// Chuỗi kết nối cho dịch vụ sao lưu/khôi phục (FbBackup/FbRestore). API dịch vụ của Firebird
        /// bắt buộc có mật khẩu khác rỗng dù là embedded; khi chưa đặt mật khẩu thì dùng giá trị giữ chỗ
        /// (embedded bỏ qua mật khẩu, nên không có tác dụng bảo mật và không phải mật khẩu thật).
        /// </summary>
        public static string BuildServiceConnectionString(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Thiếu đường dẫn DATA.FDB", nameof(databasePath));

            var csb = new FbConnectionStringBuilder
            {
                ServerType = FbServerType.Embedded,
                UserID = _userId,
                Password = _password.Length > 0 ? _password : "kazuko-embedded",
                Database = databasePath,
                Charset = "UTF8",
                Pooling = false
            };
            return csb.ToString();
        }

        public static FbConnection Open(string databasePath)
        {
            var conn = new FbConnection(BuildConnectionString(databasePath));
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
