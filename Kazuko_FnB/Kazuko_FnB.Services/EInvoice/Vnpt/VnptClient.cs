using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>Một lần gọi VNPT: kết quả HTTP + phần đọc được của {err_code, message, data}.</summary>
    internal sealed class VnptReply
    {
        public EInvoiceCallKind HttpKind;
        public int HttpStatus;
        /// <summary>err_code dạng chuỗi; null = không đọc được JSON.</summary>
        public string ErrCode;
        public string Message;
        public JToken Data;
        /// <summary>Lỗi mạng (không có phản hồi) hoặc phản hồi không đọc được.</summary>
        public string TransportError;
        public byte[] Bytes;

        public bool Ok
        {
            get { return HttpKind == EInvoiceCallKind.Success && ErrCode == "0"; }
        }

        public bool Unauthorized
        {
            get { return HttpStatus == 401 || ErrCode == "401"; }
        }
    }

    /// <summary>
    /// Gọi API VNPT (docs/specs/hddt-vnpt/nghiep-vu.md §1): đăng nhập, giữ token, header Authorization + Client-Id,
    /// đăng nhập lại và gửi lại đúng một lần khi bị 401. Không ghi mật khẩu, token, Client-Id ra đâu cả.
    /// </summary>
    internal sealed class VnptClient
    {
        public const string ProductionUrl = "https://api-hst.vnpt-invoice.com.vn";
        public const string TestUrl = "https://api-hst-dev.vnpt-invoice.com.vn";
        public const string AuthPath = "/admin-api/api/v1/saas/auth";

        private sealed class Token
        {
            public string Value;
            public DateTime ExpiresUtc;
        }

        private static readonly ConcurrentDictionary<string, Token> Tokens = new ConcurrentDictionary<string, Token>(StringComparer.Ordinal);

        /// <summary>Đường gửi HTTP; selftest thay bằng hàm giả để chạy không cần mạng.</summary>
        internal static Func<string, string, IDictionary<string, string>, string, string, EInvoiceHttpResponse> Transport = EInvoiceHttpClient.Send;

        private readonly EInvoiceConnection _cfg;

        public VnptClient(EInvoiceConnection cfg)
        {
            _cfg = cfg;
            BaseUrl = EInvoiceProviderCommon.BaseUrl(cfg, ProductionUrl, TestUrl);
        }

        public string BaseUrl { get; private set; }

        private string User { get { return (_cfg.Get(UnsupportedEInvoiceProvider.KeyUser) ?? "").Trim(); } }

        private string CacheKey
        {
            get { return BaseUrl + "|" + User + "|" + (_cfg.Get(UnsupportedEInvoiceProvider.KeyTaxCode) ?? "").Trim(); }
        }

        internal static void ClearTokens()
        {
            Tokens.Clear();
        }

        /// <summary>Đăng nhập (bỏ token cũ). Trả null nếu đạt, ngược lại trả lời lỗi để báo người dùng.</summary>
        public VnptReply Login()
        {
            Token dropped;
            Tokens.TryRemove(CacheKey, out dropped);
            var body = new JObject
            {
                ["username"] = User,
                ["password"] = _cfg.Get(UnsupportedEInvoiceProvider.KeyPassword) ?? ""
            };
            VnptReply r = Raw("POST", AuthPath, body.ToString(Formatting.None), false);
            if (r.Ok && r.Data is JObject)
            {
                string token = (string)r.Data["access_token"];
                if (!string.IsNullOrEmpty(token))
                {
                    int ext;
                    if (!int.TryParse(Convert.ToString(r.Data["ext"], System.Globalization.CultureInfo.InvariantCulture), out ext))
                        ext = 1800;
                    Tokens[CacheKey] = new Token { Value = token, ExpiresUtc = DateTime.UtcNow.AddSeconds(Math.Max(120, ext) - 60) };
                    return null;
                }
            }
            if (r.Unauthorized || r.ErrCode != null && r.ErrCode != "0")
                r.Message = "Sai tên đăng nhập hoặc mật khẩu VNPT" + (string.IsNullOrEmpty(r.Message) ? "." : " (" + r.Message + ").");
            else if (string.IsNullOrEmpty(r.Message))
                r.Message = "Không đăng nhập được VNPT: " + (r.TransportError ?? "không có token.");
            // Đăng nhập chưa gửi hóa đơn nào: mọi lỗi ở bước này là lỗi chắc chắn.
            r.HttpKind = EInvoiceCallKind.Failed;
            r.TransportError = null;
            r.ErrCode = r.ErrCode == "0" ? "login" : r.ErrCode;
            return r;
        }

        /// <summary>Gọi một lệnh có xác thực. Hết hạn → đăng nhập trước; 401 → đăng nhập lại và gửi lại đúng một lần.</summary>
        public VnptReply Call(string method, string path, JObject body)
        {
            Token t;
            if (!Tokens.TryGetValue(CacheKey, out t) || t.ExpiresUtc <= DateTime.UtcNow)
            {
                VnptReply fail = Login();
                if (fail != null)
                    return fail;
            }
            string json = body == null ? null : body.ToString(Formatting.None);
            VnptReply r = Raw(method, path, json, true);
            if (!r.Unauthorized)
                return r;
            VnptReply again = Login();
            if (again != null)
                return again;
            return Raw(method, path, json, true);
        }

        private VnptReply Raw(string method, string path, string json, bool auth)
        {
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (auth)
            {
                Token t;
                headers["Authorization"] = Tokens.TryGetValue(CacheKey, out t) ? t.Value : "";
                headers["Client-Id"] = (_cfg.Get(UnsupportedEInvoiceProvider.KeyClientId) ?? "").Trim();
            }
            EInvoiceHttpResponse resp = Transport(method, BaseUrl + path, headers, json, "application/json; charset=utf-8");
            return Parse(resp);
        }

        /// <summary>Đọc phản hồi; hàm thuần để selftest dùng lại.</summary>
        internal static VnptReply Parse(EInvoiceHttpResponse resp)
        {
            var r = new VnptReply { HttpKind = resp.Kind, HttpStatus = resp.Status, Bytes = resp.Bytes };
            if (string.IsNullOrWhiteSpace(resp.Body))
            {
                r.TransportError = resp.Error ?? (resp.Status > 0 ? "VNPT trả HTTP " + resp.Status + " không có nội dung." : "Không có phản hồi.");
                return r;
            }
            try
            {
                JObject o = JObject.Parse(resp.Body);
                JToken code = o["err_code"] ?? o["errCode"];
                r.ErrCode = code == null || code.Type == JTokenType.Null ? null : code.ToString().Trim();
                r.Message = (string)o["message"];
                r.Data = o["data"];
                if (r.ErrCode == null)
                    r.TransportError = "Phản hồi VNPT thiếu err_code (HTTP " + resp.Status + ").";
            }
            catch (JsonException)
            {
                r.TransportError = "Phản hồi VNPT không đọc được (HTTP " + resp.Status + ").";
            }
            return r;
        }
    }
}
