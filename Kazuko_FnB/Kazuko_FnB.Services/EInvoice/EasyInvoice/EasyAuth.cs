using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Chuỗi xác thực EasyInvoice (docs/specs/hddt-easyinvoice/nghiep-vu.md §1): signature:nonce:timestamp:username:password:taxCode,
    /// signature = base64(MD5(METHOD + timestamp + nonce)). Chuỗi chứa mật khẩu: không ghi ra đâu cả.
    /// </summary>
    public static class EasyAuth
    {
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static string Timestamp(DateTime utcNow)
        {
            return Convert.ToUInt64((utcNow - Epoch).TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        public static string NewNonce()
        {
            return Guid.NewGuid().ToString("N").ToLowerInvariant();
        }

        public static string Signature(string method, string timestamp, string nonce)
        {
            using (MD5 md5 = MD5.Create())
                return Convert.ToBase64String(md5.ComputeHash(Encoding.UTF8.GetBytes((method ?? "").ToUpperInvariant() + timestamp + nonce)));
        }

        public static string Header(string method, string user, string password, string taxCode, string timestamp, string nonce)
        {
            return Signature(method, timestamp, nonce) + ":" + nonce + ":" + timestamp + ":" + user + ":" + password + ":" + taxCode;
        }
    }
}
