using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Nơi chứa một CSDL: tệp trên máy này, hoặc tên dữ liệu ở máy chủ khác (may-chu-may-con/ket-noi.md §1).
    /// Dạng chữ của máy chủ khác là "máy/cổng:TÊN.FDB", nên mọi chỗ đang truyền đường dẫn CSDL dùng được ngay.
    /// </summary>
    public sealed class DataLocation
    {
        private const int FileNotFoundCode = 335544344;
        private static readonly Regex RemotePattern = new Regex(@"^([^\\/:*?""<>|\s]+)/(\d{1,5}):([^\\/:*?""<>|]+)$", RegexOptions.CultureInvariant);
        private static readonly HashSet<string> KnownRemote = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private DataLocation()
        {
        }

        /// <summary>Tên máy hoặc IP của máy chủ; null khi là tệp trên máy này.</summary>
        public string Host { get; private set; }
        public int Port { get; private set; }

        /// <summary>Đường dẫn đầy đủ trên máy này, hoặc tên tệp trong thư mục dữ liệu của máy chủ.</summary>
        public string Name { get; private set; }

        public bool IsRemote
        {
            get { return Host != null; }
        }

        public static DataLocation Parse(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL.", "databasePath");
            string text = databasePath.Trim();
            Match m = RemotePattern.Match(text);
            return m.Success
                ? ForServer(m.Groups[1].Value, int.Parse(m.Groups[2].Value), m.Groups[3].Value)
                : new DataLocation { Name = Path.GetFullPath(text) };
        }

        public static DataLocation ForServer(string host, int port, string name)
        {
            return new DataLocation { Host = host, Port = port, Name = name };
        }

        /// <summary>Có phải dữ liệu nằm ở máy khác không; chữ rỗng hoặc sai dạng thì coi là không.</summary>
        public static bool IsRemotePath(string databasePath)
        {
            return !string.IsNullOrWhiteSpace(databasePath) && RemotePattern.IsMatch(databasePath.Trim());
        }

        /// <summary>
        /// Màn đăng nhập, tự đăng nhập: tệp trên máy này phải đang có; dữ liệu ở máy chủ thì để bước kết nối trả lời.
        /// </summary>
        public static bool CanTryOpen(string databasePath)
        {
            return IsRemotePath(databasePath) || File.Exists(databasePath ?? "");
        }

        /// <summary>Tệp phụ đi kèm (_TRAM, _HDDT, _APPFOOD): cùng chỗ với CSDL chính, tên + hậu tố.</summary>
        public DataLocation Companion(string suffix)
        {
            string file = Path.GetFileNameWithoutExtension(Name) + suffix + ".FDB";
            return IsRemote
                ? ForServer(Host, Port, file)
                : new DataLocation { Name = Path.Combine(Path.GetDirectoryName(Name) ?? "", file) };
        }

        /// <summary>
        /// CSDL đã có chưa. Ở máy chủ khác thì phải mở thử; đã thấy một lần thì nhớ, chưa thấy thì lần sau hỏi lại.
        /// </summary>
        public bool Exists()
        {
            if (!IsRemote)
                return File.Exists(Name);
            string key = ToString();
            lock (KnownRemote)
                if (KnownRemote.Contains(key))
                    return true;
            try
            {
                KazukoConnection.OpenOnce(key).Dispose();
            }
            catch (DataAccessException ex)
            {
                var fb = ex.InnerException as FbException;
                if (fb != null && fb.ErrorCode == FileNotFoundCode)
                    return false;
                throw;
            }
            lock (KnownRemote)
                KnownRemote.Add(key);
            return true;
        }

        public static bool Exists(string databasePath)
        {
            return !string.IsNullOrWhiteSpace(databasePath) && Parse(databasePath).Exists();
        }

        public override string ToString()
        {
            return IsRemote ? Host + "/" + Port + ":" + Name : Name;
        }
    }
}
