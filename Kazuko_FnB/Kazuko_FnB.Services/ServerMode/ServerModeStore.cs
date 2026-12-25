using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>
    /// Tệp ghi nhớ "máy này là máy chủ": %ProgramData%\Kivaro FnB\may-chu.dat, chung cho mọi tài khoản Windows vì bản
    /// desktop và cảm ứng phải mở cùng một dịch vụ. Mật khẩu mã hóa bằng DPAPI của máy (chép sang máy khác không đọc được).
    /// </summary>
    public static class ServerModeStore
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Kivaro_FnB.may-chu.v1");

        public static string FilePath
        {
            get { return Path.Combine(AppPaths.DefaultRoot, "may-chu.dat"); }
        }

        public static bool IsOn
        {
            get { return File.Exists(FilePath); }
        }

        /// <summary>Gọi lúc mở app và sau khi bật, tắt: từ đây CSDL trong thư mục của máy chủ mở qua dịch vụ.</summary>
        public static void Apply()
        {
            KazukoConnection.Serve(Load());
        }

        /// <summary>null = máy này không làm máy chủ. Tệp hỏng thì ném lỗi có câu tiếng Việt, không lặng lẽ mở nhúng.</summary>
        public static ServedData Load()
        {
            if (!IsOn)
                return null;
            try
            {
                string[] lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                byte[] plain = ProtectedData.Unprotect(Convert.FromBase64String(lines[2]), Entropy, DataProtectionScope.LocalMachine);
                return new ServedData(lines[0], int.Parse(lines[1]), Encoding.UTF8.GetString(plain));
            }
            catch (Exception ex)
            {
                UserError.WriteLog(ex);
                throw new InvalidDataException("Không đọc được thiết lập máy chủ của máy này. Hãy liên hệ Kivaro.", ex);
            }
        }

        public static void Save(ServedData served)
        {
            AppPaths.EnsureDefaultRootDirectory();
            byte[] secret = ProtectedData.Protect(Encoding.UTF8.GetBytes(served.Password), Entropy, DataProtectionScope.LocalMachine);
            string temp = FilePath + ".tmp";
            File.WriteAllLines(temp, new[] { served.Folder, served.Port.ToString(), Convert.ToBase64String(secret) }, new UTF8Encoding(false));
            Delete();
            File.Move(temp, FilePath);
        }

        public static void Delete()
        {
            File.Delete(FilePath);
        }
    }
}
