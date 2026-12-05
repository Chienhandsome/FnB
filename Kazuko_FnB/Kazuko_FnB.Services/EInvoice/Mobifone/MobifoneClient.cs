using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;
using Formatting = Newtonsoft.Json.Formatting;

namespace Kazuko_FnB.Services
{
    /// <summary>Một lần gọi MobiFone: kết quả HTTP + thân JSON (đối tượng hoặc mảng) hoặc byte PDF.</summary>
    internal sealed class MobifoneReply
    {
        public EInvoiceCallKind HttpKind;
        public int HttpStatus;
        public JToken Body;
        /// <summary>Trường "error" của MobiFone (lỗi chắc chắn).</summary>
        public string Error;
        public byte[] Bytes;
        public string TransportError;

        public bool Denied
        {
            get
            {
                if (HttpStatus == 401)
                    return true;
                string m = EInvoiceJson.Str(Body, "Message") ?? "";
                return m.IndexOf("Authorization has been denied", StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }
    }

    /// <summary>
    /// Gọi API MobiFone Invoice (docs/specs/hddt-mobifone/nghiep-vu.md §1): đăng nhập lấy token + ma_dvcs, header
    /// "Authorization: Bear token;ma_dvcs", mọi POST có tax_code trong body, GET có ?tax_code=. Bị từ chối xác thực →
    /// đăng nhập lại, gửi lại đúng một lần. Không ghi mật khẩu, token ra đâu cả.
    /// </summary>
    internal sealed class MobifoneClient
    {
        public const string TestUrl = "http://mobiinvoice.vn:9000";
        public const string AuthFailText = "Sai tên đăng nhập hoặc mật khẩu MobiFone";

        private readonly EInvoiceConnection _cfg;

        public MobifoneClient(EInvoiceConnection cfg)
        {
            _cfg = cfg;
            Url = EInvoiceProviderCommon.BaseUrl(cfg, EInvoiceProviderShared.Setting(cfg, UnsupportedEInvoiceProvider.KeyUrl), TestUrl);
        }

        public string Url { get; private set; }

        public string TaxCode
        {
            get { return EInvoiceProviderShared.Setting(_cfg, UnsupportedEInvoiceProvider.KeyTaxCode); }
        }

        private string CacheKey
        {
            get { return "mobifone|" + Url + "|" + EInvoiceProviderShared.Setting(_cfg, UnsupportedEInvoiceProvider.KeyUser) + "|" + TaxCode; }
        }

        /// <summary>Đăng nhập (bỏ token cũ). null = đạt; ngược lại lỗi chắc chắn.</summary>
        public EInvoiceCallResult Login()
        {
            EInvoiceTokenCache.Drop(CacheKey);
            if (Url.Length == 0)
                return EInvoiceCallResult.Fail("Nhập Địa chỉ API MobiFone (dạng https://<MST>.mobifoneinvoice.vn).");
            var body = new JObject
            {
                ["username"] = EInvoiceProviderShared.Setting(_cfg, UnsupportedEInvoiceProvider.KeyUser),
                ["password"] = _cfg.Get(UnsupportedEInvoiceProvider.KeyPassword) ?? "",
                ["tax_code"] = TaxCode
            };
            MobifoneReply r = Parse(EInvoiceProviderShared.Send("POST", Url + "/api/Account/Login", new Dictionary<string, string>(),
                body.ToString(Formatting.None), "application/json; charset=utf-8"));
            string token = EInvoiceJson.Str(r.Body, "token");
            string unit = EInvoiceJson.Str(r.Body, "ma_dvcs");
            if (r.HttpKind == EInvoiceCallKind.Success && token != null)
            {
                EInvoiceTokenCache.Set(CacheKey, token + ";" + (unit ?? ""), 1800);
                return null;
            }
            // Đăng nhập chưa gửi hóa đơn nào: mọi lỗi ở bước này là lỗi chắc chắn.
            string why = r.Error != null ? AuthFailText + " (" + r.Error + ")."
                : r.Body != null ? AuthFailText + "."
                : "Không đăng nhập được MobiFone: " + (r.TransportError ?? "HTTP " + r.HttpStatus + ".");
            return new EInvoiceCallResult { Kind = EInvoiceCallKind.Failed, HttpStatus = r.HttpStatus, Message = why };
        }

        public MobifoneReply Post(string path, JObject body, out EInvoiceCallResult loginError)
        {
            body["tax_code"] = TaxCode;
            return Call("POST", Url + "/" + path, body.ToString(Formatting.None), out loginError);
        }

        public MobifoneReply Get(string pathAndQuery, out EInvoiceCallResult loginError)
        {
            string sep = pathAndQuery.IndexOf('?') >= 0 ? "&" : "?";
            return Call("GET", Url + "/" + pathAndQuery + sep + "tax_code=" + Uri.EscapeDataString(TaxCode), null, out loginError);
        }

        private MobifoneReply Call(string method, string url, string body, out EInvoiceCallResult loginError)
        {
            loginError = null;
            if (EInvoiceTokenCache.Get(CacheKey) == null)
            {
                loginError = Login();
                if (loginError != null)
                    return null;
            }
            MobifoneReply r = Raw(method, url, body);
            if (!r.Denied)
                return r;
            loginError = Login();
            return loginError != null ? null : Raw(method, url, body);
        }

        private MobifoneReply Raw(string method, string url, string body)
        {
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Authorization"] = "Bear " + (EInvoiceTokenCache.Get(CacheKey) ?? "")
            };
            return Parse(EInvoiceProviderShared.Send(method, url, headers, body, "application/json; charset=utf-8"));
        }

        /// <summary>Đọc phản hồi; hàm thuần. Thân là PDF (inHoadon) thì chỉ giữ Bytes.</summary>
        internal static MobifoneReply Parse(EInvoiceHttpResponse resp)
        {
            var r = new MobifoneReply { HttpKind = resp.Kind, HttpStatus = resp.Status, Bytes = resp.Bytes };
            if (EasyResponse.IsPdf(resp.Bytes))
                return r;
            r.Body = EInvoiceJson.TryParse(resp.Body);
            if (r.Body == null)
            {
                r.TransportError = resp.Error ?? (string.IsNullOrWhiteSpace(resp.Body)
                    ? "MobiFone không trả nội dung (HTTP " + resp.Status + ")."
                    : "Phản hồi MobiFone không đọc được (HTTP " + resp.Status + ").");
                return r;
            }
            r.Error = EInvoiceJson.Str(r.Body, "error", " error ");
            return r;
        }
    }
}
