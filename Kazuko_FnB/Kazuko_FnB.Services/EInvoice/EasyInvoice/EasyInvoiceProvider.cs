using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Kết nối EasyInvoice theo luồng ký trên máy chủ (importAndIssueInvoice). Spec: docs/specs/hddt-easyinvoice/.
    /// Pattern gửi đi = Mẫu số + Ký hiệu ("1C26MAA"), Serial rỗng (tài liệu mục VII.1, hóa đơn TT78).
    /// </summary>
    public sealed class EasyInvoiceProvider : IEInvoiceProvider
    {
        public const string ProviderCode = "easyinvoice";
        public const string ResIssue = "api/publish/importAndIssueInvoice";
        public const string ResPublish = "api/publish/issueInvoices";
        public const string ResLookup = "api/publish/getInvoicesByIkeys";
        public const string ResPdf = "api/publish/getInvoicePdf";
        public const string ResStrip = "api/business/getInvoiceStrip";
        /// <summary>Tài liệu để trống tên lệnh thay thế (câu hỏi mở 1); tạm đoán, chốt với EasyInvoice.</summary>
        public const string ResReplace = "api/business/replaceInvoice";

        private static readonly List<EInvoiceProviderField> BaseFields = BuildFields();

        private static List<EInvoiceProviderField> BuildFields()
        {
            var list = new List<EInvoiceProviderField>
            {
                UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyUser, "Tên đăng nhập", true, false, null),
                UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyPassword, "Mật khẩu", true, true, null),
                UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyTaxCode, "Mã số thuế bên bán", true, false, null)
            };
            list.AddRange(EInvoiceProviderShared.ManualSymbolFields("1"));
            list.Add(UnsupportedEInvoiceProvider.Field(EasyXml.KeyStoreCode, "Mã cửa hàng (EasyInvoice)", false, false, null));
            return list;
        }

        public string Code { get { return ProviderCode; } }
        public string DisplayName { get { return "EasyInvoice"; } }
        public bool Supported { get { return true; } }
        public string Guide { get { return "Tài khoản tích hợp do EasyInvoice cấp, ký hóa đơn trên máy chủ EasyInvoice."; } }

        public IList<EInvoiceProviderField> Fields
        {
            get { return EInvoiceProviderCommon.WithTestUrl(BaseFields, EasyClient.TestUrl); }
        }

        /// <summary>"1" + "C26MAA" → "1C26MAA".</summary>
        public static string Pattern(EInvoiceConnection cfg)
        {
            return EInvoiceProviderShared.TemplateCode(cfg) + EInvoiceProviderShared.Symbol(cfg);
        }

        public EInvoiceCallResult TestConnection(EInvoiceConnection cfg)
        {
            EInvoiceCallResult r = CheckStrip(cfg);
            if (r.Kind == EInvoiceCallKind.Success)
                r.Message = "Kết nối EasyInvoice thành công.";
            return r;
        }

        /// <summary>EasyInvoice không có lệnh liệt kê dải: lấy ô nhập tay, hỏi getInvoiceStrip xem dải có trên tài khoản không.</summary>
        public EInvoiceCallResult GetSymbols(EInvoiceConnection cfg)
        {
            EInvoiceCallResult r = CheckStrip(cfg);
            return r.Kind == EInvoiceCallKind.Success ? EInvoiceProviderShared.ManualSymbols(cfg) : r;
        }

        public EInvoiceCallResult Issue(EInvoiceConnection cfg, EInvoiceDocument doc)
        {
            var c = new EasyClient(cfg);
            var body = new JObject
            {
                ["XmlData"] = EasyXml.Issue(cfg, doc, EInvoiceProviderCommon.Words(doc.Total)),
                ["Pattern"] = Pattern(cfg),
                ["Serial"] = ""
            };
            return Done(c, Written(c, cfg, c.Post(ResIssue, body), doc.DedupKey));
        }

        public EInvoiceCallResult Replace(EInvoiceConnection cfg, EInvoiceRecord original, EInvoiceDocument doc, string reason)
        {
            if (original == null || string.IsNullOrEmpty(original.DedupKey))
                return EInvoiceCallResult.Fail("Thiếu khóa của hóa đơn bị thay thế.");
            if (string.IsNullOrWhiteSpace(reason))
                return EInvoiceCallResult.Fail("Nhập lý do thay thế.");
            var c = new EasyClient(cfg);
            var body = new JObject
            {
                ["XmlData"] = EasyXml.Replace(cfg, doc, EInvoiceProviderCommon.Words(doc.Total)),
                ["Ikey"] = original.DedupKey,
                ["Pattern"] = Pattern(cfg),
                ["Serial"] = ""
            };
            EasyReply r = c.Post(ResReplace, body);
            if (r.HttpStatus == 404)
                return Done(c, EInvoiceCallResult.Fail("EasyInvoice chưa mở lệnh thay thế qua API; lập thay thế trên trang EasyInvoice."));
            return Done(c, Written(c, cfg, r, doc.DedupKey));
        }

        public EInvoiceCallResult SendPending(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var c = new EasyClient(cfg);
            EInvoiceCallResult found = LookupWith(c, cfg, rec.DedupKey);
            if (found.Kind != EInvoiceCallKind.Success)
                return Done(c, found.Kind == EInvoiceCallKind.NotFound ? EInvoiceCallResult.Fail(found.Message) : found);
            if (EasyResponse.InvoiceStatus(found) != "0")
                return Done(c, found);
            var body = new JObject { ["Ikeys"] = new JArray(rec.DedupKey), ["Pattern"] = Pattern(cfg), ["Serial"] = "" };
            EasyReply r = c.Post(ResPublish, body);
            EInvoiceCallResult e = EasyResponse.Error(r, rec.DedupKey);
            if (e != null)
                return Done(c, e);
            return Done(c, LookupWith(c, cfg, rec.DedupKey));
        }

        public EInvoiceCallResult Lookup(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var c = new EasyClient(cfg);
            return Done(c, LookupWith(c, cfg, rec.DedupKey));
        }

        public EInvoiceCallResult DownloadPdf(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var c = new EasyClient(cfg);
            var body = new JObject { ["Ikey"] = rec.DedupKey ?? "", ["Pattern"] = Pattern(cfg), ["Option"] = 0 };
            EasyReply r = c.Post(ResPdf, body);
            EInvoiceCallResult e = EasyResponse.Error(r, rec.DedupKey);
            if (e != null)
                return Done(c, e);
            byte[] pdf = EasyResponse.Pdf(r);
            return Done(c, pdf == null
                ? EInvoiceCallResult.Fail("EasyInvoice chưa trả bản PDF, thử lại sau.")
                : new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, HttpStatus = r.HttpStatus, Pdf = pdf });
        }

        // ------------------------------------------------------------------ nội bộ

        private static EInvoiceCallResult CheckStrip(EInvoiceConnection cfg)
        {
            EInvoiceCallResult sym = EInvoiceProviderShared.ManualSymbols(cfg);
            if (sym.Kind != EInvoiceCallKind.Success)
                return sym;
            var c = new EasyClient(cfg);
            EasyReply r = c.Post(ResStrip, new JObject { ["Pattern"] = Pattern(cfg), ["Serial"] = "" });
            EInvoiceCallResult e = EasyResponse.Error(r, null);
            if (e != null)
                return Done(c, e.Kind == EInvoiceCallKind.Unknown ? EInvoiceCallResult.Fail(e.Message) : e);
            return Done(c, new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, HttpStatus = r.HttpStatus, Symbols = sym.Symbols });
        }

        /// <summary>
        /// Kết quả lệnh tạo/thay thế. Lỗi phía gửi (Status 4, có thể do Ikey đã phát hành) → tra theo Ikey;
        /// thấy hóa đơn thì trả kết quả tra (§4 "Gửi trùng Ikey"), không thấy thì Lỗi chắc chắn.
        /// </summary>
        private static EInvoiceCallResult Written(EasyClient c, EInvoiceConnection cfg, EasyReply r, string key)
        {
            EInvoiceCallResult e = EasyResponse.Error(r, key);
            if (e != null)
            {
                if (e.Kind != EInvoiceCallKind.Failed || EasyResponse.IsAuthFail(r))
                    return e;
                EInvoiceCallResult found = LookupWith(c, cfg, key);
                return found.Kind == EInvoiceCallKind.Success ? found : e;
            }
            JToken inv = EasyResponse.Invoice(r, key);
            if (inv == null)
            {
                EInvoiceCallResult after = LookupWith(c, cfg, key);
                return after.Kind == EInvoiceCallKind.NotFound
                    ? EInvoiceCallResult.Fail("EasyInvoice: " + EasyResponse.Detail(r, key))
                    : after;
            }
            return EasyResponse.FromInvoice(inv, r);
        }

        private static EInvoiceCallResult LookupWith(EasyClient c, EInvoiceConnection cfg, string key)
        {
            var body = new JObject { ["Ikeys"] = new JArray(key ?? ""), ["Pattern"] = Pattern(cfg) };
            EasyReply r = c.Post(ResLookup, body);
            EInvoiceCallResult e = EasyResponse.Error(r, key);
            if (e != null)
                return e;
            JToken inv = EasyResponse.Invoice(r, key);
            if (inv == null)
                return new EInvoiceCallResult { Kind = EInvoiceCallKind.NotFound, HttpStatus = r.HttpStatus, Message = "EasyInvoice không có hóa đơn theo khóa " + key + "." };
            return EasyResponse.FromInvoice(inv, r);
        }

        private static EInvoiceCallResult Done(EasyClient c, EInvoiceCallResult r)
        {
            return EInvoiceProviderCommon.Tag(r, c.Url);
        }
    }
}
