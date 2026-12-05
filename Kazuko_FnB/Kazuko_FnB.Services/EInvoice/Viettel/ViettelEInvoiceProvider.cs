using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>Kết nối Viettel SInvoice (REST, ký HSM trên máy chủ Viettel). Spec: docs/specs/hddt-viettel/.</summary>
    public sealed class ViettelEInvoiceProvider : IEInvoiceProvider
    {
        public const string ProviderCode = "viettel";
        public const string PathCreate = "InvoiceAPI/InvoiceWS/createInvoice/";
        public const string PathSearch = "InvoiceAPI/InvoiceWS/searchInvoiceByTransactionUuid";
        public const string PathSend = "InvoiceAPI/InvoiceWS/sendInvoiceByTransactionUuid";
        public const string PathFile = "InvoiceAPI/InvoiceUtilsWS/getInvoiceRepresentationFile";
        public const string DefaultUrl = ViettelClient.DefaultUrl;

        /// <summary>transactionUuid gửi Viettel cho một khóa chống trùng (10–36 ký tự).</summary>
        public static string TransactionUuid(string key, string taxCode)
        {
            return ViettelClient.TransactionUuid(key, taxCode);
        }

        private static readonly List<EInvoiceProviderField> BaseFields = BuildFields();

        private static List<EInvoiceProviderField> BuildFields()
        {
            var list = new List<EInvoiceProviderField>
            {
                UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyUrl, "Địa chỉ API", false, false, "trống = " + ViettelClient.DefaultUrl),
                UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyUser, "Tên đăng nhập", true, false, null),
                UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyPassword, "Mật khẩu", true, true, null),
                UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyTaxCode, "Mã số thuế bên bán", true, false, null)
            };
            list.AddRange(EInvoiceProviderShared.ManualSymbolFields("1/001"));
            return list;
        }

        public string Code { get { return ProviderCode; } }
        public string DisplayName { get { return "Viettel"; } }
        public bool Supported { get { return true; } }
        public string Guide { get { return "Đăng nhập web SInvoice → Quản lý tài khoản → bật cho phép gọi API."; } }

        public IList<EInvoiceProviderField> Fields
        {
            get { return EInvoiceProviderCommon.WithTestUrl(BaseFields, ViettelClient.DefaultUrl); }
        }

        public EInvoiceCallResult TestConnection(EInvoiceConnection cfg)
        {
            var c = new ViettelClient(cfg);
            EInvoiceCallResult e = c.Login();
            if (e != null)
                return Done(c, e);
            EInvoiceCallResult sym = EInvoiceProviderShared.ManualSymbols(cfg);
            if (sym.Kind != EInvoiceCallKind.Success)
                return Done(c, EInvoiceCallResult.Fail("Kết nối Viettel được, nhưng: " + sym.Message));
            return Done(c, new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, Message = "Kết nối Viettel thành công." });
        }

        public EInvoiceCallResult GetSymbols(EInvoiceConnection cfg)
        {
            return EInvoiceProviderShared.ManualSymbols(cfg);
        }

        public EInvoiceCallResult Issue(EInvoiceConnection cfg, EInvoiceDocument doc)
        {
            var c = new ViettelClient(cfg);
            JObject body = ViettelRequest.Issue(cfg, doc, EInvoiceProviderCommon.Words(doc.Total));
            return Done(c, Written(c, cfg, body, doc.DedupKey));
        }

        public EInvoiceCallResult Replace(EInvoiceConnection cfg, EInvoiceRecord original, EInvoiceDocument doc, string reason)
        {
            if (original == null || string.IsNullOrEmpty(original.InvoiceNumber))
                return EInvoiceCallResult.Fail("Hóa đơn bị thay thế chưa có số.");
            if (string.IsNullOrWhiteSpace(reason))
                return EInvoiceCallResult.Fail("Nhập lý do thay thế.");
            var c = new ViettelClient(cfg);
            JObject body = ViettelRequest.Replace(cfg, original, doc, reason, EInvoiceProviderCommon.Words(doc.Total));
            return Done(c, Written(c, cfg, body, doc.DedupKey));
        }

        /// <summary>Gửi cơ quan thuế hóa đơn đã tạo (mục 7.36), khoảng ngày quanh ngày lập.</summary>
        public EInvoiceCallResult SendPending(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var c = new ViettelClient(cfg);
            System.DateTime day = rec.CreatedAt == default(System.DateTime) ? System.DateTime.Today : rec.CreatedAt.Date;
            var form = new Dictionary<string, string>
            {
                ["supplierTaxCode"] = c.TaxCode,
                ["transactionUuid"] = ViettelClient.TransactionUuid(rec.DedupKey, c.TaxCode),
                ["startDate"] = day.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["endDate"] = day.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            };
            EInvoiceCallResult login;
            ViettelReply r = c.PostForm(PathSend, form, out login);
            EInvoiceCallResult e = ViettelResponse.Error(r, login);
            if (e != null)
                return Done(c, e);
            return Done(c, LookupWith(c, cfg, rec.DedupKey));
        }

        public EInvoiceCallResult Lookup(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var c = new ViettelClient(cfg);
            return Done(c, LookupWith(c, cfg, rec.DedupKey));
        }

        public EInvoiceCallResult DownloadPdf(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var c = new ViettelClient(cfg);
            var body = new JObject
            {
                ["supplierTaxCode"] = c.TaxCode,
                ["invoiceNo"] = (rec.Symbol ?? EInvoiceProviderShared.Symbol(cfg)).Trim() + (rec.InvoiceNumber ?? ""),
                ["templateCode"] = string.IsNullOrWhiteSpace(rec.TemplateCode) ? EInvoiceProviderShared.TemplateCode(cfg) : rec.TemplateCode,
                ["transactionUuid"] = ViettelClient.TransactionUuid(rec.DedupKey, c.TaxCode),
                ["fileType"] = "PDF"
            };
            EInvoiceCallResult login;
            ViettelReply r = c.PostJson(PathFile, body, out login);
            EInvoiceCallResult e = ViettelResponse.Error(r, login);
            if (e != null)
                return Done(c, e);
            byte[] pdf = ViettelResponse.Pdf(r);
            return Done(c, pdf == null
                ? EInvoiceCallResult.Fail("Viettel chưa trả bản PDF, thử lại sau.")
                : new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, HttpStatus = r.HttpStatus, Pdf = pdf });
        }

        // ------------------------------------------------------------------ nội bộ

        /// <summary>createInvoice; lỗi chắc chắn (có thể do trùng transactionUuid) → tra, thấy thì trả kết quả tra (§3).</summary>
        private static EInvoiceCallResult Written(ViettelClient c, EInvoiceConnection cfg, JObject body, string key)
        {
            EInvoiceCallResult login;
            ViettelReply r = c.PostJson(PathCreate + c.TaxCode, body, out login);
            EInvoiceCallResult e = ViettelResponse.Error(r, login);
            if (e != null)
            {
                if (login != null || e.Kind != EInvoiceCallKind.Failed || r.Unauthorized)
                    return e;
                EInvoiceCallResult found = LookupWith(c, cfg, key);
                return found.Kind == EInvoiceCallKind.Success ? found : e;
            }
            return ViettelResponse.FromCreate(r, EInvoiceProviderShared.Symbol(cfg), EInvoiceProviderShared.TemplateCode(cfg));
        }

        private static EInvoiceCallResult LookupWith(ViettelClient c, EInvoiceConnection cfg, string key)
        {
            var form = new Dictionary<string, string>
            {
                ["supplierTaxCode"] = c.TaxCode,
                ["transactionUuid"] = ViettelClient.TransactionUuid(key, c.TaxCode)
            };
            EInvoiceCallResult login;
            ViettelReply r = c.PostForm(PathSearch, form, out login);
            if (login == null && r.ErrorCode != null && ViettelResponse.IsNotFound(r))
                return NotFound(r, key);
            EInvoiceCallResult e = ViettelResponse.Error(r, login);
            if (e != null)
                return e;
            return ViettelResponse.FromSearch(r, EInvoiceProviderShared.Symbol(cfg), EInvoiceProviderShared.TemplateCode(cfg)) ?? NotFound(r, key);
        }

        private static EInvoiceCallResult NotFound(ViettelReply r, string key)
        {
            return new EInvoiceCallResult { Kind = EInvoiceCallKind.NotFound, HttpStatus = r.HttpStatus, Message = "Viettel không có hóa đơn theo khóa " + key + "." };
        }

        private static EInvoiceCallResult Done(ViettelClient c, EInvoiceCallResult r)
        {
            return EInvoiceProviderCommon.Tag(r, c.Url);
        }
    }
}
