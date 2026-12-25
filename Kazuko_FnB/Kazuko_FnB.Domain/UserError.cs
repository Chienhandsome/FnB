using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Kazuko_FnB.Domain
{
    /// <summary>
    /// Câu lỗi cho người dùng: lỗi do app tự đặt câu tiếng Việt thì giữ nguyên; lỗi của Windows, CSDL, mạng thì đổi thành
    /// câu nói cần làm gì. Chi tiết kỹ thuật ghi vào %LOCALAPPDATA%\Kivaro FnB\Logs (KV §9).
    /// </summary>
    public static class UserError
    {
        private const string VietnameseLetters = "ăâđêôơưáàảãạắằẳẵặấầẩẫậéèẻẽẹếềểễệíìỉĩịóòỏõọốồổỗộớờởỡợúùủũụứừửữựýỳỷỹỵ";
        public const string ServerUnreachable = "Không kết nối được tới máy chủ dữ liệu. Hãy kiểm tra máy chủ đang bật và mạng, rồi thử lại.";
        private const int MaxLogBytes = 2 * 1024 * 1024;
        private static readonly object LogSync = new object();

        public static string Text(Exception ex)
        {
            if (ex == null)
                return "";
            for (Exception e = ex; e != null; e = e.InnerException)
                if (!(e is AggregateException) && IsVietnamese(e.Message))
                    return e.Message;
            WriteLog(ex);
            Exception root = ex.GetBaseException();
            for (Exception e = ex; e != null; e = e.InnerException)
                if (e.GetType().FullName.StartsWith("FirebirdSql.", StringComparison.Ordinal))
                    return DatabaseText(e.ToString());
            if (root is UnauthorizedAccessException)
                return "Máy tính không cho phép ghi vào chỗ này. Hãy chọn thư mục khác.";
            if (root is FileNotFoundException || root is DirectoryNotFoundException)
                return "Không tìm thấy tệp hoặc thư mục cần dùng.";
            if (root is WebException || root is SocketException || root is TimeoutException)
                return "Không kết nối được. Hãy kiểm tra mạng rồi thử lại.";
            if (root is IOException)
                return "Tệp đang được mở ở nơi khác hoặc ổ đĩa đã đầy. Hãy đóng tệp rồi thử lại.";
            if (root is OutOfMemoryException)
                return "Máy tính đang thiếu bộ nhớ. Hãy đóng bớt chương trình rồi thử lại.";
            return "Có lỗi ngoài dự kiến. Hãy thử lại, nếu vẫn lỗi thì liên hệ Kivaro.";
        }

        private static string DatabaseText(string detail)
        {
            if (Has(detail, "lock conflict") || Has(detail, "lock time-out") || Has(detail, "deadlock") || Has(detail, "update conflicts"))
                return "Dữ liệu đang được máy khác sửa. Hãy chờ vài giây rồi thử lại.";
            if (Has(detail, "FOREIGN KEY"))
                return "Dữ liệu này đang được dùng ở nơi khác nên không thay đổi được.";
            if (Has(detail, "UNIQUE") || Has(detail, "PRIMARY KEY"))
                return "Mã hoặc tên này đã có rồi. Hãy nhập giá trị khác.";
            if (Has(detail, "string truncation") || Has(detail, "string right truncation"))
                return "Có ô nhập quá dài. Hãy rút ngắn lại.";
            if (Has(detail, "user name and password"))
                return "Tài khoản kết nối dữ liệu chưa đúng.";
            if (Has(detail, "network request") || Has(detail, "335544721") || Has(detail, "connection shutdown")
                || Has(detail, "data from the connection") || Has(detail, "data to the connection"))
                return ServerUnreachable;
            return "Không làm việc được với tệp dữ liệu. Hãy kiểm tra tệp còn ở chỗ cũ và không bị phần mềm khác mở, rồi thử lại.";
        }

        private static bool Has(string text, string part)
        {
            return text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsVietnamese(string text)
        {
            return !string.IsNullOrEmpty(text) && text.ToLowerInvariant().IndexOfAny(VietnameseLetters.ToCharArray()) >= 0;
        }

        /// <summary>Ghi nhật ký kỹ thuật; không bao giờ ném lỗi. Tệp quá 2 MB thì chuyển thành bản cũ.</summary>
        public static void WriteLog(Exception ex)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppBrand.Name, "Logs");
                string file = Path.Combine(dir, "loi.txt");
                lock (LogSync)
                {
                    Directory.CreateDirectory(dir);
                    var info = new FileInfo(file);
                    if (info.Exists && info.Length > MaxLogBytes)
                    {
                        File.Delete(file + ".cu");
                        File.Move(file, file + ".cu");
                    }
                    File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + ex + Environment.NewLine + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
