using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>Kết quả tra mã số thuế (mst-nha-cung-cap.md §2).</summary>
    public sealed class TaxCodeLookupResult
    {
        public bool Found { get; set; }
        /// <summary>Lỗi mạng / hết giờ / trả về lạ: người dùng nhập tay.</summary>
        public bool ConnectionFailed { get; set; }
        public string Name { get; set; }
        public string Address { get; set; }
        /// <summary>Tình trạng người nộp thuế (data.status), vd "NNT đang hoạt động".</summary>
        public string Status { get; set; }

        /// <summary>Tình trạng khác "đang hoạt động" (có tình trạng và không chứa "đang hoạt động").</summary>
        public bool IsInactive
        {
            get
            {
                return Found && !string.IsNullOrWhiteSpace(Status)
                    && Status.IndexOf("đang hoạt động", StringComparison.OrdinalIgnoreCase) < 0;
            }
        }
    }

    /// <summary>
    /// Tra tên, địa chỉ doanh nghiệp theo mã số thuế qua API VietQR (mst-nha-cung-cap.md §2):
    /// GET https://api.vietqr.io/v2/business/{mst10}, không khóa, timeout 8 giây, TLS 1.2. Chỉ gửi MST.
    /// MST chi nhánh "xxxxxxxxxx-xxx" tra theo 10 số đầu.
    /// </summary>
    public static class TaxCodeLookupService
    {
        public const string InvalidFormatMessage = "Mã số thuế phải có 10 số hoặc dạng 10 số-3 số";
        private const string Endpoint = "https://api.vietqr.io/v2/business/";
        private const int TimeoutMs = 8000;

        private static readonly Regex FullPattern = new Regex(@"^\d{10}(-\d{3})?$", RegexOptions.CultureInvariant);

        /// <summary>Rỗng hoặc đúng dạng 10 số / 10 số-3 số (sau khi cắt khoảng trắng).</summary>
        public static bool IsValidFormat(string taxCode)
        {
            string v = (taxCode ?? "").Trim();
            return v.Length == 0 || FullPattern.IsMatch(v);
        }

        /// <summary>Ô đã gõ đủ số để tra chưa (10 số hoặc 10 số-3 số).</summary>
        public static bool IsComplete(string taxCode)
        {
            string v = (taxCode ?? "").Trim();
            return v.Length > 0 && FullPattern.IsMatch(v);
        }

        /// <summary>Mã dùng để tra: 10 số đầu (cơ sở chính).</summary>
        public static string LookupKey(string taxCode)
        {
            string v = (taxCode ?? "").Trim();
            return v.Length >= 10 ? v.Substring(0, 10) : v;
        }

        /// <summary>Tra bất đồng bộ; không văng lỗi (lỗi mạng → <see cref="TaxCodeLookupResult.ConnectionFailed"/>).</summary>
        public static Task<TaxCodeLookupResult> LookupAsync(string taxCode, CancellationToken cancel)
        {
            string key = LookupKey(taxCode);
            return Task.Run(() => Lookup(key), cancel);
        }

        /// <summary>Tra đúng mã đã nhận (10, 12 hoặc 13 số), không cắt: dùng cho màn khai báo Kivaro (theo-kivaro §6).</summary>
        public static Task<TaxCodeLookupResult> LookupExactAsync(string digits, CancellationToken cancel)
        {
            return Task.Run(() => Lookup(digits ?? ""), cancel);
        }

        private static TaxCodeLookupResult Lookup(string key)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var req = (HttpWebRequest)WebRequest.Create(Endpoint + Uri.EscapeDataString(key));
                req.Method = "GET";
                req.Timeout = TimeoutMs;
                req.ReadWriteTimeout = TimeoutMs;
                req.Accept = "application/json";
                string body;
                try
                {
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        body = reader.ReadToEnd();
                }
                catch (WebException ex)
                {
                    // API trả mã HTTP lỗi kèm JSON (vd không tìm thấy) thì vẫn đọc thân.
                    if (ex.Response == null)
                        return new TaxCodeLookupResult { ConnectionFailed = true };
                    using (var reader = new StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8))
                        body = reader.ReadToEnd();
                }
                return Parse(body);
            }
            catch (Exception)
            {
                return new TaxCodeLookupResult { ConnectionFailed = true };
            }
        }

        /// <summary>Đọc JSON VietQR: code "00" + data → tìm thấy; code khác hoặc data null → không tìm thấy.</summary>
        public static TaxCodeLookupResult Parse(string body)
        {
            JObject o;
            try
            {
                o = JObject.Parse(body ?? "");
            }
            catch (Exception)
            {
                return new TaxCodeLookupResult { ConnectionFailed = true };
            }
            string code = (string)o["code"];
            JObject data = o["data"] as JObject;
            if (code != "00" || data == null)
                return new TaxCodeLookupResult { Found = false };
            return new TaxCodeLookupResult
            {
                Found = true,
                Name = ((string)data["name"] ?? "").Trim(),
                Address = ((string)data["address"] ?? "").Trim(),
                Status = ((string)data["status"] ?? "").Trim()
            };
        }
    }
}
