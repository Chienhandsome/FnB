using System;
using System.Collections.Generic;
using System.Security;
using System.Xml;
using Kazuko_FnB.Domain;
using Formatting = Newtonsoft.Json.Formatting;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>Một lần gọi ExecCommand: kết quả HTTP + {Status, Object} đã giải mã.</summary>
    internal sealed class BkavReply
    {
        public EInvoiceCallKind HttpKind;
        public int HttpStatus;
        /// <summary>Status của Bkav (0 = đạt); null = không giải được phản hồi.</summary>
        public int? Status;
        /// <summary>Object đã giải tiếp nếu là chuỗi JSON.</summary>
        public JToken Object;
        public string ObjectText;
        public string TransportError;

        public bool Ok
        {
            get { return HttpKind == EInvoiceCallKind.Success && Status == 0; }
        }
    }

    /// <summary>
    /// Gọi SOAP Bkav (docs/specs/hddt-bkav/nghiep-vu.md §1): ExecCommand(partnerGUID, CommandData), dựng XML bằng tay.
    /// Ô "Gửi không mã hóa" bật khi Bkav đã tắt nén/mã hóa cho tài khoản: gửi JSON thô.
    /// </summary>
    internal sealed class BkavClient
    {
        public const string ProductionUrl = "https://ws.ehoadon.vn/WSPublicEHoaDon.asmx";
        public const string TestUrl = "https://wsdemo.ehoadon.vn/WSPublicEhoadon.asmx";
        private const string Ns = "http://tempuri.org/";

        private readonly EInvoiceConnection _cfg;
        private readonly byte[] _key;
        private readonly byte[] _iv;

        public BkavClient(EInvoiceConnection cfg)
        {
            _cfg = cfg;
            Url = EInvoiceProviderCommon.BaseUrl(cfg, ProductionUrl, TestUrl);
            Plain = EInvoiceProviderShared.IsYes(cfg.Get(BkavEInvoiceProvider.KeyPlain));
            TokenValid = Plain || BkavCrypto.TryParseToken(cfg.Get(UnsupportedEInvoiceProvider.KeyPartnerToken), out _key, out _iv);
        }

        public string Url { get; private set; }
        public bool Plain { get; private set; }
        public bool TokenValid { get; private set; }

        public BkavReply Exec(int cmdType, JToken commandObject)
        {
            var cmd = new JObject { ["CmdType"] = cmdType, ["CommandObject"] = commandObject };
            string json = cmd.ToString(Formatting.None);
            string data = Plain ? json : BkavCrypto.Encrypt(json, _key, _iv);
            string envelope = "<?xml version=\"1.0\" encoding=\"utf-8\"?>"
                + "<soap:Envelope xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\">"
                + "<soap:Body><ExecCommand xmlns=\"" + Ns + "\">"
                + "<partnerGUID>" + SecurityElement.Escape(EInvoiceProviderShared.Setting(_cfg, UnsupportedEInvoiceProvider.KeyPartnerGuid)) + "</partnerGUID>"
                + "<CommandData>" + SecurityElement.Escape(data) + "</CommandData>"
                + "</ExecCommand></soap:Body></soap:Envelope>";
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["SOAPAction"] = "\"" + Ns + "ExecCommand\"" };
            EInvoiceHttpResponse resp = EInvoiceProviderShared.Send("POST", Url, headers, envelope, "text/xml; charset=utf-8");
            return Parse(resp, Plain ? null : _key, _iv);
        }

        /// <summary>Đọc phản hồi SOAP; hàm thuần (key null = không mã hóa).</summary>
        internal static BkavReply Parse(EInvoiceHttpResponse resp, byte[] key, byte[] iv)
        {
            var r = new BkavReply { HttpKind = resp.Kind, HttpStatus = resp.Status };
            if (string.IsNullOrWhiteSpace(resp.Body))
            {
                r.TransportError = resp.Error ?? "Bkav không trả nội dung (HTTP " + resp.Status + ").";
                return r;
            }
            string result;
            try
            {
                var doc = new XmlDocument { XmlResolver = null };
                doc.LoadXml(resp.Body);
                XmlNodeList fault = doc.GetElementsByTagName("faultstring");
                XmlNodeList nodes = doc.GetElementsByTagName("ExecCommandResult", Ns);
                if (nodes.Count == 0)
                {
                    r.TransportError = fault.Count > 0 ? "Bkav báo lỗi: " + fault[0].InnerText : "Phản hồi Bkav thiếu ExecCommandResult.";
                    return r;
                }
                result = nodes[0].InnerText;
            }
            catch (XmlException)
            {
                r.TransportError = "Phản hồi Bkav không đọc được (HTTP " + resp.Status + ").";
                return r;
            }
            string json = (result ?? "").TrimStart().StartsWith("{", StringComparison.Ordinal) || key == null
                ? result
                : BkavCrypto.Decrypt(result, key, iv);
            JObject o = EInvoiceJson.TryParseObject(json);
            if (o == null)
            {
                r.TransportError = key != null && json == null
                    ? "Không giải mã được phản hồi Bkav: PartnerToken không đúng."
                    : "Phản hồi Bkav không đọc được.";
                return r;
            }
            int st;
            r.Status = int.TryParse(EInvoiceJson.Str(o, "Status"), out st) ? st : (int?)null;
            JToken obj = EInvoiceJson.Prop(o, "Object");
            r.Object = EInvoiceJson.Unwrap(obj);
            r.ObjectText = obj == null || obj.Type == JTokenType.Null ? "" : (obj.Type == JTokenType.String ? (string)obj : obj.ToString(Formatting.None));
            if (r.Status == null)
                r.TransportError = "Phản hồi Bkav thiếu Status.";
            return r;
        }
    }
}
