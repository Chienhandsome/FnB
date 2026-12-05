using System;
using System.Linq;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>Đọc kết quả Viettel (docs/specs/hddt-viettel/nghiep-vu.md §1, §3, §4). Hàm thuần.</summary>
    internal static class ViettelResponse
    {
        /// <summary>null khi đạt. Mất mạng, 5xx, không đọc được sau khi gửi → Không rõ; errorCode → Lỗi chắc chắn kèm description.</summary>
        public static EInvoiceCallResult Error(ViettelReply r, EInvoiceCallResult loginError)
        {
            if (loginError != null)
                return loginError;
            EInvoiceCallResult e;
            if (r.HttpKind == EInvoiceCallKind.Unknown)
                e = EInvoiceCallResult.Unclear(r.TransportError ?? "Không rõ kết quả từ Viettel.");
            else if (r.Unauthorized)
                e = EInvoiceCallResult.Fail(ViettelClient.AuthFailText);
            else if (r.ErrorCode != null)
                e = EInvoiceCallResult.Fail("Viettel: " + (r.Description ?? r.ErrorCode));
            else if (r.Root == null)
                e = r.HttpKind == EInvoiceCallKind.Success
                    ? EInvoiceCallResult.Unclear(r.TransportError)
                    : EInvoiceCallResult.Fail(r.TransportError ?? "Viettel trả lỗi HTTP " + r.HttpStatus + ".");
            else
                return null;
            e.HttpStatus = r.HttpStatus;
            return e;
        }

        public static bool IsNotFound(ViettelReply r)
        {
            string t = ((r.ErrorCode ?? "") + " " + (r.Description ?? "")).ToLowerInvariant();
            return t.Contains("not_found") || t.Contains("not found") || t.Contains("không tồn tại") || t.Contains("không tìm thấy");
        }

        /// <summary>"C26MAA123" → "123" (Viettel trả số kèm ký hiệu).</summary>
        public static string Number(string invoiceNo, string series)
        {
            string n = (invoiceNo ?? "").Trim();
            if (n.Length == 0)
                return null;
            string s = (series ?? "").Trim();
            if (s.Length > 0 && n.StartsWith(s, StringComparison.OrdinalIgnoreCase))
                n = n.Substring(s.Length);
            else
            {
                int i = n.Length;
                while (i > 0 && char.IsDigit(n[i - 1]))
                    i--;
                n = n.Substring(i);
            }
            n = n.TrimStart('0');
            return n.Length == 0 ? null : n;
        }

        /// <summary>Kết quả createInvoice: có số + codeOfTax → Thành công; chưa có số → Đã tạo (Viettel xử lý bất đồng bộ).</summary>
        public static EInvoiceCallResult FromCreate(ViettelReply r, string series, string templateCode)
        {
            JToken res = r.Result;
            string no = Number(EInvoiceJson.Str(res, "invoiceNo"), series);
            string code = EInvoiceJson.Str(res, "codeOfTax");
            bool done = no != null && code != null;
            return new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                HttpStatus = r.HttpStatus,
                Status = done ? EInvoiceStatus.Succeeded : EInvoiceStatus.Created,
                ProviderInvoiceId = EInvoiceJson.Str(res, "transactionID"),
                InvoiceNumber = no,
                Symbol = series,
                TemplateCode = templateCode,
                LookupCode = EInvoiceJson.Str(res, "reservationCode"),
                TaxAuthorityCode = code,
                ProviderStatus = done ? "CREATED;CQT" : (no == null ? "PENDING" : "CREATED"),
                Message = done ? "Cơ quan thuế đã cấp mã." : (no == null ? "Viettel đang xử lý, chưa có số; bấm Kiểm tra lại sau 30 giây." : "Chờ mã cơ quan thuế.")
            };
        }

        /// <summary>searchInvoiceByTransactionUuid: result[] lấy phần tử đầu. null = không có hóa đơn.</summary>
        public static EInvoiceCallResult FromSearch(ViettelReply r, string series, string templateCode)
        {
            JToken item = EInvoiceJson.Items(r.Result).FirstOrDefault();
            if (item == null)
                return null;
            string no = Number(EInvoiceJson.Str(item, "invoiceNo"), series);
            string code = EInvoiceJson.Str(item, "codeOfTax");
            string exStatus = EInvoiceJson.Str(item, "exchangeStatus");
            string exDes = EInvoiceJson.Str(item, "exchangeDes");
            string status = EInvoiceJson.Str(item, "status");
            EInvoiceStatus st = code != null && no != null ? EInvoiceStatus.Succeeded
                : (exDes != null ? EInvoiceStatus.Rejected : EInvoiceStatus.Created);
            return new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                HttpStatus = r.HttpStatus,
                Status = st,
                InvoiceNumber = no,
                Symbol = series,
                TemplateCode = templateCode,
                LookupCode = EInvoiceJson.Str(item, "reservationCode"),
                TaxAuthorityCode = code,
                ProviderStatus = (status ?? "") + ";" + (exStatus ?? ""),
                Message = st == EInvoiceStatus.Rejected ? exDes
                    : st == EInvoiceStatus.Succeeded ? "Cơ quan thuế đã cấp mã." : "Chờ cơ quan thuế (" + (exStatus ?? status ?? "đang xử lý") + ")."
            };
        }

        public static byte[] Pdf(ViettelReply r)
        {
            string b64 = EInvoiceJson.Str(r.Root, "fileToBytes");
            return b64 != null ? EInvoiceJson.PdfFromBase64(b64) : EInvoiceJson.FindPdf(r.Root);
        }
    }
}
