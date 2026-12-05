using System;
using System.Linq;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>Đọc kết quả Bkav (docs/specs/hddt-bkav/nghiep-vu.md §3, §4). Hàm thuần.</summary>
    internal static class BkavResponse
    {
        public const string DuplicateText = "Đã tồn tại Hóa đơn có PartnerInvoiceStringID";

        /// <summary>null khi đạt; ngược lại lỗi đã phân loại (lỗi mạng/không đọc được sau khi gửi → Không rõ).</summary>
        public static EInvoiceCallResult Error(BkavReply r)
        {
            EInvoiceCallResult e;
            if (r.HttpKind == EInvoiceCallKind.Unknown)
                e = EInvoiceCallResult.Unclear(r.TransportError ?? "Không rõ kết quả từ Bkav.");
            else if (r.Status == null)
                e = r.HttpKind == EInvoiceCallKind.Success && r.TransportError != null && r.TransportError.IndexOf("PartnerToken", StringComparison.Ordinal) < 0
                    ? EInvoiceCallResult.Unclear(r.TransportError)
                    : EInvoiceCallResult.Fail(r.TransportError ?? "Bkav trả lỗi HTTP " + r.HttpStatus + ".");
            else if (r.Status != 0)
                e = EInvoiceCallResult.Fail("Bkav: " + (string.IsNullOrWhiteSpace(r.ObjectText) ? "lỗi " + r.Status : r.ObjectText.Trim()));
            else
                return null;
            e.HttpStatus = r.HttpStatus;
            return e;
        }

        /// <summary>Kết quả lệnh tạo/thay thế: phần tử đầu {InvoiceGUID, InvoiceForm, InvoiceSerial, InvoiceNo, MTC, Status, MessLog}.</summary>
        public static JToken FirstResult(BkavReply r)
        {
            return EInvoiceJson.Items(r.Object).FirstOrDefault();
        }

        public static bool IsDuplicate(JToken item)
        {
            string log = EInvoiceJson.Str(item, "MessLog") ?? "";
            return log.IndexOf("Đã tồn tại", StringComparison.OrdinalIgnoreCase) >= 0
                && log.IndexOf("PartnerInvoiceStringID", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool ItemOk(JToken item)
        {
            return EInvoiceJson.Str(item, "Status") == "0";
        }

        public static EInvoiceCallResult FromCreated(JToken item, int http)
        {
            return new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                HttpStatus = http,
                Status = EInvoiceStatus.Created,
                ProviderInvoiceId = Guid(item),
                TemplateCode = EInvoiceJson.Str(item, "InvoiceForm"),
                Symbol = EInvoiceJson.Str(item, "InvoiceSerial"),
                InvoiceNumber = NonZero(EInvoiceJson.Str(item, "InvoiceNo")),
                LookupCode = EInvoiceJson.Str(item, "MTC"),
                TaxAuthorityCode = EInvoiceJson.Str(item, "MaCuaCQT"),
                ProviderStatus = "BK=1",
                Message = "Bkav đã tạo hóa đơn, chờ ký."
            };
        }

        /// <summary>Lệnh 800 (chi tiết theo PartnerInvoiceStringID): đọc khối Invoice.</summary>
        public static EInvoiceCallResult FromDetail(BkavReply r)
        {
            JToken root = EInvoiceJson.Items(r.Object).FirstOrDefault();
            JToken inv = EInvoiceJson.Prop(root, "Invoice") ?? root;
            if (inv == null)
                return null;
            string status = EInvoiceJson.Str(inv, "InvoiceStatusID");
            string code = EInvoiceJson.Str(inv, "MaCuaCQT", "TaxAuthorityCode");
            return new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                HttpStatus = r.HttpStatus,
                Status = Map(status, null, !string.IsNullOrEmpty(code)),
                TaxAuthorityCode = code,
                ProviderInvoiceId = Guid(inv),
                TemplateCode = EInvoiceJson.Str(inv, "InvoiceForm"),
                Symbol = EInvoiceJson.Str(inv, "InvoiceSerial"),
                InvoiceNumber = NonZero(EInvoiceJson.Str(inv, "InvoiceNo")),
                LookupCode = EInvoiceJson.Str(inv, "InvoiceCode", "MTC"),
                ProviderStatus = "BK=" + (status ?? ""),
                Message = "Bkav: trạng thái " + (status ?? "?") + "."
            };
        }

        /// <summary>Lỗi của lệnh 800 có phải "không có hóa đơn" không (để trả NotFound).</summary>
        public static bool IsNotFound(BkavReply r)
        {
            if (r.Status == null || r.Status == 0)
                return false;
            string t = (r.ObjectText ?? "").ToLowerInvariant();
            return t.Contains("không tồn tại") || t.Contains("không tìm thấy") || t.Contains("not found") || t.Contains("not exist");
        }

        /// <summary>Lệnh 850 bổ sung trạng thái thuế vào kết quả của lệnh 800 (§4).</summary>
        public static void ApplyTax(EInvoiceCallResult res, BkavReply r, string detailStatus)
        {
            JToken item = EInvoiceJson.Items(r.Object).FirstOrDefault();
            if (item == null)
                return;
            string bk = EInvoiceJson.Str(item, "BkavStatus", "InvoiceStatusID") ?? detailStatus;
            string tax = EInvoiceJson.Str(item, "TaxStatus") ?? "";
            string code = EInvoiceJson.Str(item, "TaxAuthorityCode");
            if (!string.IsNullOrEmpty(code))
                res.TaxAuthorityCode = code;
            res.ProviderStatus = "BK=" + (bk ?? "") + ";TAX=" + tax;
            res.Status = Map(bk, tax, !string.IsNullOrEmpty(res.TaxAuthorityCode));
            if (res.Status == EInvoiceStatus.Rejected)
                res.Message = EInvoiceJson.Str(item, "ErrorContent") ?? "Cơ quan thuế báo lỗi (TaxStatus " + tax + ").";
            else if (res.Status == EInvoiceStatus.Succeeded)
                res.Message = "Cơ quan thuế đã duyệt.";
            else
                res.Message = "Chờ ký hoặc chờ cơ quan thuế (Bkav " + (bk ?? "?") + ", thuế " + tax + ").";
        }

        /// <summary>
        /// Spec §4: 1, 11 = chưa ký → Đã tạo; 2, 6 (và 5, 9 đã từng phát hành) có mã cơ quan thuế hoặc TaxStatus 33 → Thành công;
        /// TaxStatus 34, 35, 37, 38, 39 → Bị từ chối; còn lại Đã tạo.
        /// </summary>
        public static EInvoiceStatus Map(string bkavStatus, string taxStatus, bool hasTaxCode)
        {
            if (bkavStatus == "1" || bkavStatus == "11")
                return EInvoiceStatus.Created;
            switch (taxStatus)
            {
                case "34":
                case "35":
                case "37":
                case "38":
                case "39": return EInvoiceStatus.Rejected;
            }
            bool issued = bkavStatus == "2" || bkavStatus == "6" || bkavStatus == "5" || bkavStatus == "9";
            return issued && (hasTaxCode || taxStatus == "33") ? EInvoiceStatus.Succeeded : EInvoiceStatus.Created;
        }

        /// <summary>InvoiceStatusID lưu trong ProviderStatus "BK=x" của kết quả lệnh 800.</summary>
        public static string DetailStatus(EInvoiceCallResult res)
        {
            string s = res.ProviderStatus ?? "";
            return s.StartsWith("BK=", StringComparison.Ordinal) ? s.Substring(3) : null;
        }

        public static byte[] Pdf(BkavReply r)
        {
            return EInvoiceJson.FindPdf(r.Object);
        }

        private static string Guid(JToken t)
        {
            string g = EInvoiceJson.Str(t, "InvoiceGUID");
            return g == null || g.Trim('0', '-').Length == 0 ? null : g;
        }

        private static string NonZero(string s)
        {
            return s == "0" ? null : s;
        }
    }
}
