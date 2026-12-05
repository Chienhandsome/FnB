using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;
using Formatting = Newtonsoft.Json.Formatting;

namespace Kazuko_FnB.Services
{
    /// <summary>Một lần gọi Viettel: kết quả HTTP + {errorCode, description, result} (hoặc {code, message, data}).</summary>
    internal sealed class ViettelReply
    {
        public EInvoiceCallKind HttpKind;
        public int HttpStatus;
        public JObject Root;
        public string ErrorCode;
        public string Description;
        public JToken Result;
        public byte[] Bytes;
        public string TransportError;

        public bool Unauthorized
        {
            get { return HttpStatus == 401 || HttpStatus == 403; }
        }
    }

    /// <summary>
    /// Gọi API Viettel SInvoice (docs/specs/hddt-viettel/nghiep-vu.md §1): đăng nhập auth/login lấy access_token, gửi kèm
    /// "Cookie: access_token=…"; 401/403 → đăng nhập lại, gửi lại đúng một lần. Không ghi mật khẩu, token ra đâu cả.
    /// </summary>
    internal sealed class ViettelClient
    {
        /// <summary>Địa chỉ trong tài liệu (mục 7.1); ô "Địa chỉ API" sửa được cho tới khi Viettel xác nhận máy thật.</summary>
        public const string DefaultUrl = "https://api-vinvoice.viettel.vn/services/einvoiceapplication/api";
        public const string AuthFailText = "Sai tài khoản hoặc tài khoản chưa bật gọi API trên SInvoice.";

        private readonly EInvoiceConnection _cfg;

        public ViettelClient(EInvoiceConnection cfg)
        {
            _cfg = cfg;
            string url = EInvoiceProviderShared.Setting(cfg, UnsupportedEInvoiceProvider.KeyUrl);
            if (url.Length == 0)
                url = DefaultUrl;
            Url = EInvoiceProviderCommon.BaseUrl(cfg, url, DefaultUrl);
        }

        public string Url { get; private set; }

        public string TaxCode
        {
            get { return EInvoiceProviderShared.Setting(_cfg, UnsupportedEInvoiceProvider.KeyTaxCode); }
        }

        private string User
        {
            get { return EInvoiceProviderShared.Setting(_cfg, UnsupportedEInvoiceProvider.KeyUser); }
        }

        private string CacheKey
        {
            get { return "viettel|" + Url + "|" + User; }
        }

        /// <summary>auth/login nằm ở gốc máy chủ (tài liệu mục 5.5: "API: /auth/login").</summary>
        public string LoginUrl
        {
            get
            {
                Uri u;
                return Uri.TryCreate(Url, UriKind.Absolute, out u) ? u.GetLeftPart(UriPartial.Authority) + "/auth/login" : Url + "/auth/login";
            }
        }

        /// <summary>Đăng nhập (bỏ token cũ). null = đạt; ngược lại lỗi chắc chắn để báo người dùng.</summary>
        public EInvoiceCallResult Login()
        {
            EInvoiceTokenCache.Drop(CacheKey);
            var body = new JObject { ["username"] = User, ["password"] = _cfg.Get(UnsupportedEInvoiceProvider.KeyPassword) ?? "" };
            EInvoiceHttpResponse resp = EInvoiceProviderShared.Send("POST", LoginUrl, new Dictionary<string, string>(), body.ToString(Formatting.None), "application/json; charset=utf-8");
            JObject o = EInvoiceJson.TryParseObject(resp.Body);
            string token = EInvoiceJson.Str(o, "access_token");
            if (resp.Kind == EInvoiceCallKind.Success && !string.IsNullOrEmpty(token))
            {
                int ttl;
                if (!int.TryParse(EInvoiceJson.Str(o, "expires_in"), NumberStyles.Integer, CultureInfo.InvariantCulture, out ttl))
                    ttl = 1800;
                EInvoiceTokenCache.Set(CacheKey, token, ttl);
                return null;
            }
            // Đăng nhập chưa gửi hóa đơn nào: mọi lỗi ở bước này là lỗi chắc chắn.
            string why = resp.Status == 401 || resp.Status == 403 || resp.Status == 400 || o != null
                ? AuthFailText
                : "Không đăng nhập được Viettel: " + (resp.Error ?? "HTTP " + resp.Status + ".");
            return new EInvoiceCallResult { Kind = EInvoiceCallKind.Failed, HttpStatus = resp.Status, Message = why };
        }

        public ViettelReply PostJson(string path, JObject body, out EInvoiceCallResult loginError)
        {
            return Call(path, body.ToString(Formatting.None), "application/json; charset=utf-8", out loginError);
        }

        public ViettelReply PostForm(string path, IDictionary<string, string> form, out EInvoiceCallResult loginError)
        {
            string body = string.Join("&", form.Select(kv => Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value ?? "")));
            return Call(path, body, "application/x-www-form-urlencoded; charset=utf-8", out loginError);
        }

        private ViettelReply Call(string path, string body, string contentType, out EInvoiceCallResult loginError)
        {
            loginError = null;
            if (EInvoiceTokenCache.Get(CacheKey) == null)
            {
                loginError = Login();
                if (loginError != null)
                    return null;
            }
            ViettelReply r = Raw(path, body, contentType);
            if (!r.Unauthorized)
                return r;
            loginError = Login();
            return loginError != null ? null : Raw(path, body, contentType);
        }

        private ViettelReply Raw(string path, string body, string contentType)
        {
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Cookie"] = "access_token=" + (EInvoiceTokenCache.Get(CacheKey) ?? "")
            };
            return Parse(EInvoiceProviderShared.Send("POST", Url + "/" + path, headers, body, contentType));
        }

        /// <summary>Đọc phản hồi; hàm thuần.</summary>
        internal static ViettelReply Parse(EInvoiceHttpResponse resp)
        {
            var r = new ViettelReply { HttpKind = resp.Kind, HttpStatus = resp.Status, Bytes = resp.Bytes };
            JObject o = EInvoiceJson.TryParseObject(resp.Body);
            if (o == null)
            {
                r.TransportError = resp.Error ?? (string.IsNullOrWhiteSpace(resp.Body)
                    ? "Viettel không trả nội dung (HTTP " + resp.Status + ")."
                    : "Phản hồi Viettel không đọc được (HTTP " + resp.Status + ").");
                return r;
            }
            r.Root = o;
            r.ErrorCode = EInvoiceJson.Str(o, "errorCode");
            r.Description = EInvoiceJson.Str(o, "description");
            r.Result = EInvoiceJson.Prop(o, "result");
            string code = EInvoiceJson.Str(o, "code");
            if (r.ErrorCode == null && code != null && code != "200")
            {
                // Lỗi dữ liệu đầu vào dạng {code: 400, message: "MA_LOI", data: "mô tả"}.
                r.ErrorCode = EInvoiceJson.Str(o, "message") ?? code;
                r.Description = EInvoiceJson.Str(o, "data") ?? r.ErrorCode;
            }
            string err = EInvoiceJson.Str(o, "error");
            if (r.ErrorCode == null && err != null)
            {
                r.ErrorCode = err;
                r.Description = EInvoiceJson.Str(o, "error_description") ?? err;
            }
            return r;
        }

        /// <summary>transactionUuid 10–36 ký tự từ khóa chống trùng (spec §3); cùng khóa luôn ra cùng chuỗi.</summary>
        public static string TransactionUuid(string key, string taxCode)
        {
            string k = (key ?? "").Trim();
            if (k.Length >= 10 && k.Length <= 36)
                return k;
            string padded = "KZ" + (taxCode ?? "").Trim() + "-" + k;
            if (k.Length < 10 && padded.Length <= 36)
                return padded;
            using (var md5 = System.Security.Cryptography.MD5.Create())
            {
                byte[] h = md5.ComputeHash(Encoding.UTF8.GetBytes(k));
                return "KZ" + string.Concat(h.Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
            }
        }
    }
}
