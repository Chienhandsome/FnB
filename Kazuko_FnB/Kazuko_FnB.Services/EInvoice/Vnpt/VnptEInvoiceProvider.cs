using System.Collections.Generic;
using System.Linq;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Kết nối VNPT Invoice, hóa đơn máy tính tiền qua pos-api, ký trên máy chủ (HSM/Eseal).
    /// Spec: docs/specs/hddt-vnpt/. Lớp chỉ điều phối; dựng nội dung ở <see cref="VnptRequest"/>, đọc ở <see cref="VnptResponse"/>.
    /// </summary>
    public sealed class VnptEInvoiceProvider : IEInvoiceProvider
    {
        public const string ProviderCode = "vnpt";
        public const string KeyCertType = "certType";
        public const string KeyCertSerial = "certSerial";

        private const string PathCerts = "/admin-api/api/v1/saas/ca-config/findAll?page=0&size=50";
        private const string PathSymbols = "/pos-api/api/v1/saas/symbol/gets?page=0&size=50";
        private const string PathIssue = "/pos-api/api/v1/saas/posinvoice/create-and-publish";
        private const string PathPublish = "/pos-api/api/v1/saas/posinvoice/publish";
        private const string PathLookup = "/pos-api/api/v1/saas/portal/get-pos-cqt-by-fkeys";
        private const string PathPdf = "/pos-api/api/v1/saas/portal/download-by-fkeys";
        private const string PathReplace = "/pos-api/api/v1/saas/invoice-adjustment/save-and-publish";

        private static readonly List<EInvoiceProviderField> BaseFields = new List<EInvoiceProviderField>
        {
            UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyUser, "Tên đăng nhập", true, false, null),
            UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyPassword, "Mật khẩu", true, true, null),
            UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyClientId, "Client-Id", true, true, null),
            UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyTaxCode, "Mã số thuế bên bán", true, false, null),
            UnsupportedEInvoiceProvider.Field(KeyCertType, "Loại chữ ký (HSM/ESEAL)", false, false, "HSM (để trống = HSM)"),
            UnsupportedEInvoiceProvider.Field(KeyCertSerial, "Serial chứng thư", true, false, "Kiểm tra kết nối sẽ gợi ý")
        };

        /// <summary>
        /// Đường gửi HTTP (method, url, header, body, content-type). Chỉ selftest thay bằng hàm giả để chạy không cần mạng
        /// (nha-cung-cap.md §5.7); đặt lại null = dùng <see cref="EInvoiceHttpClient.Send"/>. Đổi đường gửi thì xóa token đang giữ.
        /// </summary>
        public static System.Func<string, string, IDictionary<string, string>, string, string, EInvoiceHttpResponse> Transport
        {
            get { return VnptClient.Transport; }
            set
            {
                VnptClient.Transport = value ?? EInvoiceHttpClient.Send;
                VnptClient.ClearTokens();
            }
        }

        public string Code { get { return ProviderCode; } }
        public string DisplayName { get { return "VNPT"; } }
        public bool Supported { get { return true; } }
        public string Guide { get { return "Client-Id và chứng thư HSM/Eseal do VNPT cấp kèm tài khoản API."; } }

        public IList<EInvoiceProviderField> Fields
        {
            get { return EInvoiceProviderCommon.WithTestUrl(BaseFields, VnptClient.TestUrl); }
        }

        public EInvoiceCallResult TestConnection(EInvoiceConnection cfg)
        {
            var client = new VnptClient(cfg);
            VnptReply login = client.Login();
            if (login != null)
                return Done(client, VnptResponse.Error(login));
            VnptReply r = client.Call("GET", PathCerts, null);
            EInvoiceCallResult e = VnptResponse.Error(r);
            if (e != null)
                return Done(client, e);
            List<string> serials = VnptResponse.CertSerials(r);
            string mine = (cfg.Get(KeyCertSerial) ?? "").Trim();
            string list = serials.Count == 0 ? "(tài khoản chưa có chứng thư nào)" : string.Join(", ", serials);
            if (mine.Length == 0 || !serials.Any(s => string.Equals(s, mine, System.StringComparison.OrdinalIgnoreCase)))
                return Done(client, EInvoiceCallResult.Fail("Đăng nhập được, nhưng serial chứng thư không có trong tài khoản. Serial đang có: " + list));
            return Done(client, new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, HttpStatus = r.HttpStatus, Message = "Kết nối VNPT thành công, chứng thư hợp lệ." });
        }

        public EInvoiceCallResult GetSymbols(EInvoiceConnection cfg)
        {
            var client = new VnptClient(cfg);
            VnptReply r = client.Call("POST", PathSymbols, new JObject { ["active"] = true });
            EInvoiceCallResult e = VnptResponse.Error(r);
            if (e != null)
                return Done(client, e);
            int total;
            List<EInvoiceSymbol> list = VnptResponse.Symbols(r, out total);
            if (list.Count == 0)
                return Done(client, EInvoiceCallResult.Fail(total == 0
                    ? "Tài khoản VNPT chưa có dải ký hiệu đang dùng."
                    : "Tài khoản VNPT có " + total + " ký hiệu nhưng không có ký hiệu máy tính tiền (ký tự thứ 4 là M)."));
            return Done(client, new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, HttpStatus = r.HttpStatus, Symbols = list });
        }

        public EInvoiceCallResult Issue(EInvoiceConnection cfg, EInvoiceDocument doc)
        {
            string words = EInvoiceProviderCommon.Words(doc.Total);
            if (words == null)
                return EInvoiceCallResult.Fail("Không đọc được tổng tiền thành chữ.");
            var client = new VnptClient(cfg);
            VnptReply r = client.Call("POST", PathIssue, VnptRequest.Issue(cfg, doc, words));
            return Done(client, Written(cfg, client, r, doc.DedupKey));
        }

        public EInvoiceCallResult Replace(EInvoiceConnection cfg, EInvoiceRecord original, EInvoiceDocument doc, string reason)
        {
            if (original == null || string.IsNullOrEmpty(original.DedupKey))
                return EInvoiceCallResult.Fail("Thiếu hóa đơn bị thay thế.");
            if (string.IsNullOrWhiteSpace(reason))
                return EInvoiceCallResult.Fail("Nhập lý do thay thế.");
            string words = EInvoiceProviderCommon.Words(doc.Total);
            if (words == null)
                return EInvoiceCallResult.Fail("Không đọc được tổng tiền thành chữ.");
            var client = new VnptClient(cfg);
            VnptReply r = client.Call("POST", PathReplace, VnptRequest.Replace(cfg, original, doc, reason, words));
            return Done(client, Written(cfg, client, r, doc.DedupKey));
        }

        public EInvoiceCallResult SendPending(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var client = new VnptClient(cfg);
            VnptReply r = client.Call("POST", PathPublish, VnptRequest.Publish(cfg, rec.DedupKey));
            EInvoiceCallResult e = VnptResponse.Error(r);
            if (e != null)
                return Done(client, e);
            // Phát hành lại xong thì tra theo khóa để lấy số và mã cơ quan thuế.
            return Done(client, LookupWith(client, rec.DedupKey));
        }

        public EInvoiceCallResult Lookup(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var client = new VnptClient(cfg);
            return Done(client, LookupWith(client, rec.DedupKey));
        }

        public EInvoiceCallResult DownloadPdf(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var client = new VnptClient(cfg);
            var body = new JObject { ["typeDownload"] = 3, ["lstFkey"] = new JArray(rec.DedupKey ?? "") };
            VnptReply r = client.Call("POST", PathPdf, body);
            EInvoiceCallResult e = VnptResponse.Error(r);
            if (e != null)
                return Done(client, e);
            byte[] pdf = VnptResponse.Pdf(r);
            if (pdf == null)
                return Done(client, EInvoiceCallResult.Fail("VNPT chưa trả bản PDF, thử lại sau."));
            return Done(client, new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, HttpStatus = r.HttpStatus, Pdf = pdf });
        }

        // ------------------------------------------------------------------ nội bộ

        /// <summary>Kết quả lệnh ghi (tạo/thay thế): khóa đã dùng (5021) → tra ngay theo khóa (§5.4 chung).</summary>
        private static EInvoiceCallResult Written(EInvoiceConnection cfg, VnptClient client, VnptReply r, string fkey)
        {
            if (VnptResponse.IsDuplicate(r))
            {
                EInvoiceCallResult found = LookupWith(client, fkey);
                if (found.Kind == EInvoiceCallKind.NotFound)
                    return EInvoiceCallResult.Unclear("VNPT báo khóa " + fkey + " đã dùng nhưng tra không thấy.");
                return found;
            }
            EInvoiceCallResult e = VnptResponse.Error(r);
            return e ?? VnptResponse.FromIssue(r);
        }

        private static EInvoiceCallResult LookupWith(VnptClient client, string fkey)
        {
            VnptReply r = client.Call("POST", PathLookup, new JObject { ["lstFkey"] = new JArray(fkey ?? "") });
            EInvoiceCallResult e = VnptResponse.Error(r);
            if (e != null)
                return e;
            return VnptResponse.FromLookup(r, fkey);
        }

        private static EInvoiceCallResult Done(VnptClient client, EInvoiceCallResult r)
        {
            return EInvoiceProviderCommon.Tag(r, client.BaseUrl);
        }
    }
}
