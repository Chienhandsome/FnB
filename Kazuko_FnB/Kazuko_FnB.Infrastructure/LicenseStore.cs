using System;
using System.IO;
using System.Text;

namespace Kazuko_FnB.Infrastructure
{
    /// <summary>Mã đăng ký lưu ở %PROGRAMDATA%\KazukoFnB\license.key, dùng chung mọi tài khoản Windows.</summary>
    public static class LicenseStore
    {
        private static string FilePath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "KazukoFnB", "license.key");
            }
        }

        /// <summary>Chưa có hoặc không đọc được thì trả rỗng.</summary>
        public static string Load()
        {
            try
            {
                return File.Exists(FilePath) ? File.ReadAllText(FilePath, Encoding.UTF8) : "";
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            return "";
        }

        public static bool Save(string code)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, code.Trim(), new UTF8Encoding(false));
                return true;
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            return false;
        }
    }
}
