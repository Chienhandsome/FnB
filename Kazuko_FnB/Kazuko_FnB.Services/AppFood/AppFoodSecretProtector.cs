using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Mã hóa Client Secret và tham số cấu hình của kết nối AppFood bằng DPAPI phạm vi máy
    /// (docs/specs/appfood/nghiep-vu.md §7, appfood-polling/nghiep-vu.md §1).
    /// Chép file _APPFOOD.FDB sang máy khác thì giải mã trả null: quản trị viên nhập lại.
    /// </summary>
    public static class AppFoodSecretProtector
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("KazukoFnB.AppFood.v1");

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

        public static string ProtectSettings(IDictionary<string, string> settings)
        {
            if (settings == null || settings.Count == 0)
                return "";
            string encoded = EInvoiceSettingsCodec.Encode(settings);
            return string.IsNullOrEmpty(encoded) ? "" : Protect(encoded);
        }

        public static Dictionary<string, string> UnprotectSettings(string protectedValue)
        {
            string plain = Unprotect(protectedValue);
            return EInvoiceSettingsCodec.Decode(plain);
        }
    }
}
