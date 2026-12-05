using System;
using System.Linq;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>Đọc kết quả EasyInvoice (docs/specs/hddt-easyinvoice/nghiep-vu.md §1, §4). Hàm thuần.</summary>
    internal static class EasyResponse
    {
        public const string AuthFailText = "Sai tên đăng nhập hoặc mật khẩu EasyInvoice.";

        public static bool IsPdf(byte[] b)
        {
            return b != null && b.Length > 4 && b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46;
        }

        /// <summary>null khi Status = 2. Status 5, mất mạng, không đọc được sau khi gửi → Không rõ; Status 4 → Lỗi chắc chắn.</summary>
        public static EInvoiceCallResult Error(EasyReply r, string ikey)
        {
            EInvoiceCallResult e;
            if (r.HttpKind == EInvoiceCallKind.Unknown)
                e = EInvoiceCallResult.Unclear(r.TransportError ?? "Không rõ kết quả từ EasyInvoice.");
            else if (IsAuthFail(r))
                e = EInvoiceCallResult.Fail(AuthFailText);
            else if (r.Status == null)
                e = r.HttpKind == EInvoiceCallKind.Success
                    ? EInvoiceCallResult.Unclear(r.TransportError)
                    : EInvoiceCallResult.Fail(r.TransportError ?? "EasyInvoice trả lỗi HTTP " + r.HttpStatus + ".");
            else if (r.Status == 2)
                return null;
            else if (r.Status == 5)
                e = EInvoiceCallResult.Unclear("EasyInvoice lỗi máy chủ: " + Detail(r, ikey));
            else
                e = EInvoiceCallResult.Fail("EasyInvoice: " + Detail(r, ikey));
            e.HttpStatus = r.HttpStatus;
            return e;
        }

        public static bool IsAuthFail(EasyReply r)
        {
            if (r.HttpStatus == 401 || r.HttpStatus == 403)
                return true;
            string m = (r.Message ?? r.TransportError ?? "").ToLowerInvariant();
            return m.Contains("xác thực") || m.Contains("authentication") || m.Contains("mật khẩu") || m.Contains("unauthorized");
        }

        /// <summary>Lỗi riêng của hóa đơn trong Data.KeyInvoiceMsg[ikey], không có thì Message chung.</summary>
        public static string Detail(EasyReply r, string ikey)
        {
            string own = ikey == null ? null : EInvoiceJson.Str(EInvoiceJson.Prop(r.Data, "KeyInvoiceMsg"), ikey);
            string msg = own ?? r.Message;
            return string.IsNullOrWhiteSpace(msg) ? "lỗi " + r.Status + (r.ErrorCode == null ? "" : " (mã " + r.ErrorCode + ")") : msg.Trim();
        }

        /// <summary>Hóa đơn theo Ikey trong Data.Invoices.</summary>
        public static JToken Invoice(EasyReply r, string ikey)
        {
            JToken list = EInvoiceJson.Prop(r.Data, "Invoices");
            return EInvoiceJson.Items(list).FirstOrDefault(i => string.Equals(EInvoiceJson.Str(i, "Ikey"), ikey, StringComparison.Ordinal));
        }

        public static EInvoiceCallResult FromInvoice(JToken inv, EasyReply r)
        {
            string st = EInvoiceJson.Str(inv, "InvoiceStatus") ?? "";
            string tct = EInvoiceJson.Str(inv, "TCTCheckStatus") ?? "";
            string err = EInvoiceJson.Str(inv, "TCTErrorMessage");
            string code = EInvoiceJson.Str(inv, "TaxAuthorityCode");
            var res = new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                HttpStatus = r.HttpStatus,
                TemplateCode = EInvoiceJson.Str(inv, "Pattern") ?? EInvoiceJson.Str(r.Data, "Pattern"),
                Symbol = EInvoiceJson.Str(inv, "Serial") ?? EInvoiceJson.Str(r.Data, "Serial"),
                InvoiceNumber = NonZero(EInvoiceJson.Str(inv, "No")),
                LookupCode = EInvoiceJson.Str(inv, "LookupCode"),
                TaxAuthorityCode = code,
                ProviderStatus = "INV=" + st + ";TCT=" + tct,
                Status = Map(st, tct, err, !string.IsNullOrEmpty(code))
            };
            string p = res.TemplateCode ?? "";
            if (string.IsNullOrEmpty(res.Symbol) && p.Length == 7)
            {
                // TT78: Pattern = mẫu số + ký hiệu ("1C26MAA"), Serial rỗng (tài liệu mục VII.1).
                res.TemplateCode = p.Substring(0, 1);
                res.Symbol = p.Substring(1);
            }
            if (res.Status == EInvoiceStatus.Rejected)
                res.Message = err ?? "Cơ quan thuế không chấp nhận hóa đơn.";
            else if (st == "5" || st == "-1")
                res.Message = "Hóa đơn đã hủy/không hợp lệ trên EasyInvoice.";
            else if (res.Status == EInvoiceStatus.Succeeded)
                res.Message = "Cơ quan thuế đã cấp mã.";
            else
                res.Message = st == "0" ? "EasyInvoice đã tạo hóa đơn, chưa ký." : "Chờ cơ quan thuế (EasyInvoice " + st + ", thuế " + tct + ").";
            return res;
        }

        /// <summary>
        /// §4: 1, 2 (và 3, 4 đã từng phát hành) có mã cơ quan thuế → Thành công; TCTCheckStatus -2, hoặc có lỗi thuế mà chưa có mã → Bị từ chối;
        /// còn lại Đã tạo.
        /// </summary>
        public static EInvoiceStatus Map(string invoiceStatus, string tctStatus, string tctError, bool hasTaxCode)
        {
            bool issued = invoiceStatus == "1" || invoiceStatus == "2" || invoiceStatus == "3" || invoiceStatus == "4";
            if (!issued)
                return EInvoiceStatus.Created;
            if (hasTaxCode)
                return EInvoiceStatus.Succeeded;
            if (tctStatus == "-2" || !string.IsNullOrWhiteSpace(tctError))
                return EInvoiceStatus.Rejected;
            return EInvoiceStatus.Created;
        }

        public static string InvoiceStatus(EInvoiceCallResult res)
        {
            string s = res.ProviderStatus ?? "";
            if (!s.StartsWith("INV=", StringComparison.Ordinal))
                return null;
            int end = s.IndexOf(';');
            return end < 0 ? s.Substring(4) : s.Substring(4, end - 4);
        }

        public static byte[] Pdf(EasyReply r)
        {
            return IsPdf(r.Bytes) ? r.Bytes : EInvoiceJson.FindPdf(r.Data);
        }

        private static string NonZero(string s)
        {
            return s == "0" ? null : s;
        }
    }
}
