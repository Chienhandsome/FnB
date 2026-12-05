using System;
using System.Security.Cryptography;
using System.Text;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Mã hóa mật khẩu, token, khóa bí mật của kết nối HĐĐT bằng DPAPI phạm vi máy (nghiep-vu §9).
    /// Chép file HĐĐT sang máy khác thì giải mã trả null: người dùng nhập lại.
    /// </summary>
    public static class EInvoiceSecretProtector
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("KazukoFnB.HDDT.v1");

        public static string Protect(string plain)
        {
            if (string.IsNullOrEmpty(plain))
                return "";
            return Convert.ToBase64String(ProtectedData.Protect(
                Encoding.UTF8.GetBytes(plain), Entropy, DataProtectionScope.LocalMachine));
        }

        public static string Unprotect(string protectedValue)
        {
            if (string.IsNullOrEmpty(protectedValue))
                return null;
            try
            {
                return Encoding.UTF8.GetString(ProtectedData.Unprotect(
                    Convert.FromBase64String(protectedValue), Entropy, DataProtectionScope.LocalMachine));
            }
            catch (CryptographicException)
            {
                return null;
            }
            catch (FormatException)
            {
                return null;
            }
        }
    }
}
