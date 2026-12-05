using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;
using Formatting = Newtonsoft.Json.Formatting;

namespace Kazuko_FnB.Services
{
    /// <summary>Một lần gọi EasyInvoice: kết quả HTTP + {Status, Message, ErrorCode, Data}.</summary>
    internal sealed class EasyReply
    {
        public EInvoiceCallKind HttpKind;
        public int HttpStatus;
        /// <summary>Status EasyInvoice: 2 đạt, 4 lỗi phía gửi, 5 lỗi máy chủ; null = không đọc được.</summary>
        public int? Status;
        public string Message;
        public string ErrorCode;
        public JToken Data;
        public byte[] Bytes;
        public string TransportError;
    }

    /// <summary>Gọi REST EasyInvoice (nghiep-vu.md §1): POST JSON, header Authentication tạo mới mỗi lần.</summary>
    internal sealed class EasyClient
    {
        public const string ProductionUrl = "https://api.easyinvoice.vn";
        /// <summary>Domain demo tài liệu ghi (mục IV); ô "URL máy thử" ghi đè được.</summary>
        public const string TestUrl = "http://api.softdreams.vn";

        private readonly EInvoiceConnection _cfg;

        public EasyClient(EInvoiceConnection cfg)
        {
            _cfg = cfg;
            Url = EInvoiceProviderCommon.BaseUrl(cfg, ProductionUrl, TestUrl);
        }

        public string Url { get; private set; }

        public EasyReply Post(string resource, JObject body)
        {
            string ts = EasyAuth.Timestamp(DateTime.UtcNow);
            string nonce = EasyAuth.NewNonce();
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Authentication"] = EasyAuth.Header("POST",
                    EInvoiceProviderShared.Setting(_cfg, UnsupportedEInvoiceProvider.KeyUser),
                    _cfg.Get(UnsupportedEInvoiceProvider.KeyPassword) ?? "",
                    EInvoiceProviderShared.Setting(_cfg, UnsupportedEInvoiceProvider.KeyTaxCode), ts, nonce)
            };
            EInvoiceHttpResponse resp = EInvoiceProviderShared.Send("POST", Url + "/" + resource, headers,
                body.ToString(Formatting.None), "application/json; charset=utf-8");
            return Parse(resp);
        }

        /// <summary>Đọc phản hồi; hàm thuần. Thân là file PDF (getInvoicePdf) thì chỉ giữ Bytes.</summary>
        internal static EasyReply Parse(EInvoiceHttpResponse resp)
        {
            var r = new EasyReply { HttpKind = resp.Kind, HttpStatus = resp.Status, Bytes = resp.Bytes };
            if (EasyResponse.IsPdf(resp.Bytes))
            {
                r.Status = 2;
                return r;
            }
            JObject o = EInvoiceJson.TryParseObject(resp.Body);
            if (o == null)
            {
                r.TransportError = resp.Error ?? (string.IsNullOrWhiteSpace(resp.Body)
                    ? "EasyInvoice không trả nội dung (HTTP " + resp.Status + ")."
                    : "Phản hồi EasyInvoice không đọc được (HTTP " + resp.Status + ").");
                return r;
            }
            int st;
            r.Status = int.TryParse(EInvoiceJson.Str(o, "Status"), out st) ? st : (int?)null;
            r.Message = EInvoiceJson.Str(o, "Message");
            r.ErrorCode = EInvoiceJson.Str(o, "ErrorCode");
            r.Data = EInvoiceJson.Unwrap(EInvoiceJson.Prop(o, "Data"));
            if (r.Status == null)
                r.TransportError = r.Message ?? "Phản hồi EasyInvoice thiếu Status.";
            return r;
        }
    }
}
