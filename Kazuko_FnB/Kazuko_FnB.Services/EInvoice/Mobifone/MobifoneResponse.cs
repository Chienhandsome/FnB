using System;
using System.Collections.Generic;
using System.Linq;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>Đọc kết quả MobiFone (docs/specs/hddt-mobifone/nghiep-vu.md §1, §3, §4). Hàm thuần.</summary>
    internal static class MobifoneResponse
    {
        /// <summary>null khi đạt. Mất mạng, 5xx, không đọc được sau khi gửi → Không rõ; "error" hoặc ok = false → Lỗi chắc chắn.</summary>
        public static EInvoiceCallResult Error(MobifoneReply r, EInvoiceCallResult loginError)
        {
            if (loginError != null)
                return loginError;
            EInvoiceCallResult e;
            if (r.HttpKind == EInvoiceCallKind.Unknown)
                e = EInvoiceCallResult.Unclear(r.TransportError ?? "Không rõ kết quả từ MobiFone.");
            else if (r.Error != null)
                e = EInvoiceCallResult.Fail("MobiFone: " + r.Error);
            else if (r.Denied)
                e = EInvoiceCallResult.Fail(MobifoneClient.AuthFailText + ".");
            else if (r.Body == null && r.Bytes != null && EasyResponse.IsPdf(r.Bytes))
                return null;
            else if (r.Body == null)
                e = r.HttpKind == EInvoiceCallKind.Success
                    ? EInvoiceCallResult.Unclear(r.TransportError)
                    : EInvoiceCallResult.Fail(r.TransportError ?? "MobiFone trả lỗi HTTP " + r.HttpStatus + ".");
            else if (r.HttpKind == EInvoiceCallKind.Failed)
                e = EInvoiceCallResult.Fail("MobiFone trả lỗi HTTP " + r.HttpStatus + ".");
            else
                return null;
            e.HttpStatus = r.HttpStatus;
            return e;
        }

        /// <summary>SaveAndSignHoadon78: ok true + lst_hdon_id_success[0]. null = không có ID (ok false).</summary>
        public static string SavedId(MobifoneReply r)
        {
            string ok = EInvoiceJson.Str(r.Body, "ok");
            JToken ids = EInvoiceJson.Prop(r.Body, "lst_hdon_id_success");
            string id = ids is JArray && ((JArray)ids).Count > 0 ? ((JArray)ids)[0].ToString().Trim() : null;
            return string.Equals(ok, "true", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(id) ? id : null;
        }

        /// <summary>Lý do khi ok = false (tthai hoặc lst_hdon_id_error nếu có).</summary>
        public static string FailText(MobifoneReply r)
        {
            return EInvoiceJson.Str(r.Body, "tthai", "message", "trang_thai") ?? "MobiFone không lưu được hóa đơn.";
        }

        /// <summary>GetHoadonFkey: { ok, data: [...] } → dòng có sdhang = khóa.</summary>
        public static JToken FindByKey(MobifoneReply r, string key)
        {
            IEnumerable<JToken> rows = EInvoiceJson.Items(EInvoiceJson.Prop(r.Body, "data") ?? r.Body);
            return rows.FirstOrDefault(x => string.Equals(EInvoiceJson.Str(x, "sdhang"), key, StringComparison.Ordinal));
        }

        /// <summary>GetById: đối tượng hóa đơn (có thể bọc trong data).</summary>
        public static JToken Invoice(MobifoneReply r)
        {
            JToken d = EInvoiceJson.Prop(r.Body, "data");
            JToken inv = d is JObject ? d : (d is JArray ? ((JArray)d).FirstOrDefault() : r.Body);
            return EInvoiceJson.Str(inv, "hdon_id") == null ? null : inv;
        }

        public static EInvoiceCallResult FromInvoice(JToken inv, int http)
        {
            string tthai = EInvoiceJson.Str(inv, "tthai") ?? "";
            string tthdon = EInvoiceJson.Str(inv, "tthdon") ?? "";
            string code = EInvoiceJson.Str(inv, "mccqthue");
            string khieu = EInvoiceJson.Str(inv, "khieu") ?? "";
            EInvoiceStatus st = Map(tthai, code != null);
            return new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                HttpStatus = http,
                Status = st,
                ProviderInvoiceId = EInvoiceJson.Str(inv, "hdon_id"),
                TemplateCode = khieu.Length == 7 ? khieu.Substring(0, 1) : null,
                Symbol = khieu.Length == 7 ? khieu.Substring(1) : (khieu.Length > 0 ? khieu : null),
                InvoiceNumber = NonZero(EInvoiceJson.Str(inv, "shdon")),
                LookupCode = EInvoiceJson.Str(inv, "sbmat"),
                TaxAuthorityCode = code,
                ProviderStatus = "TT=" + tthai + ";HD=" + tthdon,
                Message = st == EInvoiceStatus.Rejected ? "Cơ quan thuế: " + tthai + "."
                    : st == EInvoiceStatus.Succeeded ? "Cơ quan thuế đã cấp mã."
                    : "Chờ ký hoặc chờ cơ quan thuế (MobiFone: " + (tthai.Length == 0 ? "?" : tthai) + ")."
            };
        }

        /// <summary>§4: "CQT Không cấp mã", "không tiếp nhận", "sai định dạng" → Bị từ chối; có mã hoặc "Đã cấp mã"/"CQT đã nhận" → Thành công.</summary>
        public static EInvoiceStatus Map(string tthai, bool hasTaxCode)
        {
            string t = (tthai ?? "").ToLowerInvariant();
            if (t.Contains("không cấp mã") || t.Contains("không tiếp nhận") || t.Contains("sai định dạng"))
                return EInvoiceStatus.Rejected;
            if (hasTaxCode || t.Contains("đã cấp mã") || t.Contains("đã nhận"))
                return EInvoiceStatus.Succeeded;
            return EInvoiceStatus.Created;
        }

        /// <summary>RF00059 → dải ký hiệu máy tính tiền: khhdon "1C26MAA" = loại hóa đơn + ký hiệu 6 ký tự.</summary>
        public static List<EInvoiceSymbol> Symbols(MobifoneReply r)
        {
            var list = new List<EInvoiceSymbol>();
            foreach (JToken x in EInvoiceJson.Items(r.Body))
            {
                string id = EInvoiceJson.Str(x, "qlkhsdung_id", "id");
                string kh = EInvoiceJson.Str(x, "khhdon", "value") ?? "";
                if (id == null || kh.Length != 7)
                    continue;
                string symbol = kh.Substring(1);
                if (EInvoiceProviderShared.IsCashRegisterSymbol(symbol))
                    list.Add(new EInvoiceSymbol { Id = id, Symbol = symbol, TemplateCode = kh.Substring(0, 1) });
            }
            return list;
        }

        /// <summary>GetListCertificatesFile68: có serial trong danh sách không.</summary>
        public static bool HasCert(MobifoneReply r, string serial)
        {
            return EInvoiceJson.Items(r.Body).Any(x =>
                new[] { "cer_serial", "so_serial", "id" }.Any(n => string.Equals(EInvoiceJson.Str(x, n), serial, StringComparison.OrdinalIgnoreCase)));
        }

        private static string NonZero(string s)
        {
            return s == "0" ? null : s;
        }
    }
}
