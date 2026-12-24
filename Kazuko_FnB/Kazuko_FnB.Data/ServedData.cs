using System;
using System.IO;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Dịch vụ Firebird đang phục vụ thư mục dữ liệu của máy này (máy này là máy chủ). CSDL trong thư mục đó
    /// phải mở qua dịch vụ; CSDL ở chỗ khác vẫn mở nhúng như cũ.
    /// </summary>
    public sealed class ServedData
    {
        public const string LocalAddress = "127.0.0.1";
        public const string ServiceUser = "SYSDBA";

        public ServedData(string folder, int port, string password)
        {
            if (string.IsNullOrWhiteSpace(folder))
                throw new ArgumentException("Thiếu thư mục dữ liệu.", "folder");
            Folder = Path.GetFullPath(folder.Trim()).TrimEnd('\\');
            Port = port;
            Password = password ?? "";
        }

        public string Folder { get; private set; }
        public int Port { get; private set; }
        public string Password { get; private set; }

        public bool Covers(string fullPath)
        {
            return fullPath != null && fullPath.StartsWith(Folder + "\\", StringComparison.OrdinalIgnoreCase);
        }
    }
}
