using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Gói dữ liệu Bkav (docs/specs/hddt-bkav/nghiep-vu.md §1): UTF-8 → nén GZip → AES-256-CBC-PKCS7 → base64,
    /// Key/IV lấy từ PartnerToken "Key(base64):IV(base64)". Chiều về giải ngược; phần giải nén tự nhận GZip hay không nén.
    /// Kiểu nén và chế độ AES là giả định (câu hỏi mở 1 spec), phải xác nhận trên máy thử.
    /// </summary>
    public static class BkavCrypto
    {
        public static bool TryParseToken(string token, out byte[] key, out byte[] iv)
        {
            key = null;
            iv = null;
            string[] parts = (token ?? "").Trim().Split(':');
            if (parts.Length != 2)
                return false;
            try
            {
                key = Convert.FromBase64String(parts[0].Trim());
                iv = Convert.FromBase64String(parts[1].Trim());
            }
            catch (FormatException)
            {
                return false;
            }
            return (key.Length == 32 || key.Length == 24 || key.Length == 16) && iv.Length == 16;
        }

        public static string Encrypt(string json, byte[] key, byte[] iv)
        {
            byte[] zipped = GZip(Encoding.UTF8.GetBytes(json ?? ""));
            using (Aes aes = Create(key, iv))
            using (ICryptoTransform enc = aes.CreateEncryptor())
                return Convert.ToBase64String(enc.TransformFinalBlock(zipped, 0, zipped.Length));
        }

        /// <summary>Giải; trả null nếu không giải được (sai PartnerToken hoặc dữ liệu hỏng).</summary>
        public static string Decrypt(string base64, byte[] key, byte[] iv)
        {
            try
            {
                byte[] data = Convert.FromBase64String((base64 ?? "").Trim());
                byte[] plain;
                using (Aes aes = Create(key, iv))
                using (ICryptoTransform dec = aes.CreateDecryptor())
                    plain = dec.TransformFinalBlock(data, 0, data.Length);
                if (plain.Length > 2 && plain[0] == 0x1F && plain[1] == 0x8B)
                    plain = GUnzip(plain);
                return Encoding.UTF8.GetString(plain);
            }
            catch (FormatException)
            {
                return null;
            }
            catch (CryptographicException)
            {
                return null;
            }
            catch (InvalidDataException)
            {
                return null;
            }
        }

        private static Aes Create(byte[] key, byte[] iv)
        {
            Aes aes = Aes.Create();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key;
            aes.IV = iv;
            return aes;
        }

        private static byte[] GZip(byte[] data)
        {
            using (var ms = new MemoryStream())
            {
                using (var gz = new GZipStream(ms, CompressionMode.Compress, true))
                    gz.Write(data, 0, data.Length);
                return ms.ToArray();
            }
        }

        private static byte[] GUnzip(byte[] data)
        {
            using (var input = new MemoryStream(data))
            using (var gz = new GZipStream(input, CompressionMode.Decompress))
            using (var output = new MemoryStream())
            {
                gz.CopyTo(output);
                return output.ToArray();
            }
        }
    }
}
