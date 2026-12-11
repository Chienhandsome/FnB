using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Mã đăng ký dạng KZ1.dữ-liệu.chữ-ký (Base64Url), ký ECDSA P-256 + SHA-256.
    /// Tool cấp mã (tools/license) dùng chung file này.
    /// </summary>
    public static class LicenseCodec
    {
        private const string Prefix = "KZ1";
        private const string DateFormat = "yyyy-MM-dd";

        public static string Create(LicenseInfo info, CngKey privateKey)
        {
            byte[] data = Encoding.UTF8.GetBytes(string.Join("\n",
                Clean(info.MachineCode), Clean(info.Name), Clean(info.Unit),
                info.IssueDate.ToString(DateFormat, CultureInfo.InvariantCulture),
                info.WarrantyEnd.ToString(DateFormat, CultureInfo.InvariantCulture)));
            using (var signer = new ECDsaCng(privateKey) { HashAlgorithm = CngAlgorithm.Sha256 })
                return Prefix + "." + Encode(data) + "." + Encode(signer.SignData(data));
        }

        /// <summary>Kiểm chữ ký rồi đọc nội dung. Không kiểm mã máy. Sai bất cứ điều gì thì trả null.</summary>
        /// <param name="code">Mã đăng ký; cho phép lẫn khoảng trắng, xuống dòng.</param>
        /// <param name="publicKey">Khóa công khai (EccPublicBlob, Base64).</param>
        public static LicenseInfo Read(string code, string publicKey)
        {
            if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(publicKey))
                return null;
            var compact = new StringBuilder(code.Length);
            foreach (char c in code)
            {
                if (!char.IsWhiteSpace(c) && c != '﻿')
                    compact.Append(c);
            }
            string[] parts = compact.ToString().Split('.');
            if (parts.Length != 3 || parts[0] != Prefix)
                return null;
            try
            {
                byte[] data = Decode(parts[1]);
                using (CngKey key = CngKey.Import(Convert.FromBase64String(publicKey), CngKeyBlobFormat.EccPublicBlob))
                using (var verifier = new ECDsaCng(key) { HashAlgorithm = CngAlgorithm.Sha256 })
                {
                    if (!verifier.VerifyData(data, Decode(parts[2])))
                        return null;
                }

                string[] f = Encoding.UTF8.GetString(data).Split('\n');
                if (f.Length != 5)
                    return null;
                return new LicenseInfo
                {
                    MachineCode = f[0],
                    Name = f[1],
                    Unit = f[2],
                    IssueDate = DateTime.ParseExact(f[3], DateFormat, CultureInfo.InvariantCulture),
                    WarrantyEnd = DateTime.ParseExact(f[4], DateFormat, CultureInfo.InvariantCulture)
                };
            }
            catch (FormatException)
            {
                return null;
            }
            catch (CryptographicException)
            {
                return null;
            }
        }

        private static string Clean(string value)
        {
            return (value ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private static string Encode(byte[] bytes)
        {
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        private static byte[] Decode(string text)
        {
            string s = text.Replace('-', '+').Replace('_', '/');
            return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
        }
    }
}
