using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>
    /// Tệp ghi nhớ máy chủ đã ghép: %ProgramData%\Kivaro FnB\may-con.dat, chung cho bản desktop và cảm ứng.
    /// Mật khẩu mã hóa bằng DPAPI của máy, chép sang máy khác không đọc được.
    /// </summary>
    public static class ClientModeStore
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Kivaro_FnB.may-con.v1");

        private static string FilePath
        {
            get { return Path.Combine(AppPaths.DefaultRoot, "may-con.dat"); }
        }

        /// <summary>Gọi lúc mở app. Tệp hỏng thì coi như chưa ghép: màn đăng nhập sẽ bảo ghép lại.</summary>
        public static void Apply()
        {
            KazukoConnection.Join(Load());
        }

        public static ServerLink Load()
        {
            if (!File.Exists(FilePath))
                return null;
            try
            {
                string[] f = File.ReadAllLines(FilePath, Encoding.UTF8);
                byte[] plain = ProtectedData.Unprotect(Convert.FromBase64String(f[4]), Entropy, DataProtectionScope.LocalMachine);
                return new ServerLink(f[0], f[1], int.Parse(f[2]), f[3], Encoding.UTF8.GetString(plain), f[5]);
            }
            catch (Exception ex)
            {
                UserError.WriteLog(ex);
                return null;
            }
        }

        public static void Save(ServerLink link)
        {
            AppPaths.EnsureDefaultRootDirectory();
            byte[] secret = ProtectedData.Protect(Encoding.UTF8.GetBytes(link.Password), Entropy, DataProtectionScope.LocalMachine);
            string temp = FilePath + ".tmp";
            File.WriteAllLines(temp, new[]
            {
                link.MachineName, link.Address, link.Port.ToString(), link.Database, Convert.ToBase64String(secret), link.ClientId
            }, new UTF8Encoding(false));
            File.Delete(FilePath);
            File.Move(temp, FilePath);
        }
    }
}
