using System;
using System.Collections.Generic;
using System.Linq;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Đọc phản hồi VNPT thành <see cref="EInvoiceCallResult"/> (docs/specs/hddt-vnpt/nghiep-vu.md §1, §3, §4).
    /// Hàm thuần. Tên trường đọc không phân biệt hoa thường vì tài liệu VNPT viết lẫn hai kiểu.
    /// </summary>
    internal static class VnptResponse
    {
        public const string DuplicateCode = "5021";

        public static bool IsDuplicate(VnptReply r)
        {
            return r.HttpKind != EInvoiceCallKind.Unknown && r.ErrCode == DuplicateCode;
        }

        /// <summary>null khi đạt; ngược lại trả kết quả lỗi đã phân loại (§1 nghiep-vu, §5.4 chung).</summary>
        public static EInvoiceCallResult Error(VnptReply r)
        {
            EInvoiceCallResult e = Classify(r);
            if (e != null)
                e.HttpStatus = r.HttpStatus;
            return e;
        }

        private static EInvoiceCallResult Classify(VnptReply r)
        {
            string msg = string.IsNullOrWhiteSpace(r.Message) ? "" : r.Message.Trim();
            if (r.HttpKind == EInvoiceCallKind.Unknown)
                return EInvoiceCallResult.Unclear(First(r.TransportError, msg, "Không rõ kết quả từ VNPT."));
            if (r.ErrCode == null)
            {
                return r.HttpKind == EInvoiceCallKind.Success
                    ? EInvoiceCallResult.Unclear(First(r.TransportError, "Phản hồi VNPT không đọc được."))
                    : EInvoiceCallResult.Fail(First(r.TransportError, msg, "VNPT trả lỗi HTTP " + r.HttpStatus + "."));
            }
            if (r.ErrCode == "0")
                return null;
            if (r.ErrCode == "999")
                return EInvoiceCallResult.Unclear("VNPT báo lỗi hệ thống (999)" + (msg.Length > 0 ? ": " + msg : "."));
            if (r.ErrCode == "404")
                return new EInvoiceCallResult { Kind = EInvoiceCallKind.NotFound, Message = First(msg, "VNPT không có hóa đơn này.") };
            int n;
            if (int.TryParse(r.ErrCode, out n) && n >= 20 && n <= 29)
                return EInvoiceCallResult.Fail("Chứng thư số: " + First(msg, "lỗi " + n) + " (mã " + n + ").");
            if (r.ErrCode == "login")
                return EInvoiceCallResult.Fail(First(msg, "Không đăng nhập được VNPT."));
            return EInvoiceCallResult.Fail("VNPT: " + First(msg, "lỗi") + " (mã " + r.ErrCode + ").");
        }

        /// <summary>Kết quả create-and-publish / save-and-publish / publish (§3).</summary>
        public static EInvoiceCallResult FromIssue(VnptReply r)
        {
            JToken item = FirstItem(r.Data);
            if (item == null)
                return EInvoiceCallResult.Unclear("VNPT không trả thông tin hóa đơn; bấm Kiểm tra lại.");
            string status = Str(item, "status");
            string tax = Str(item, "mccqt");
            var res = new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                HttpStatus = r.HttpStatus,
                ProviderInvoiceId = Str(item, "id"),
                Symbol = Str(item, "khhdon"),
                TemplateCode = Str(item, "khmshdon"),
                InvoiceNumber = NonZero(Str(item, "shdon")),
                TaxAuthorityCode = tax,
                ProviderStatus = "status=" + (status ?? "")
            };
            if (status == "1" && !string.IsNullOrEmpty(tax))
            {
                res.Status = EInvoiceStatus.Succeeded;
                res.Message = "VNPT đã phát hành, có mã cơ quan thuế.";
            }
            else
            {
                res.Status = EInvoiceStatus.Created;
                res.Message = status == "1"
                    ? "VNPT đã phát hành, chờ cơ quan thuế cấp mã. Bấm Kiểm tra lại sau."
                    : "VNPT đã tạo nhưng chưa phát hành (status " + (status ?? "?") + "). Bấm Gửi tiếp.";
            }
            return res;
        }

        /// <summary>Kết quả get-pos-cqt-by-fkeys (§4).</summary>
        public static EInvoiceCallResult FromLookup(VnptReply r, string fkey)
        {
            JToken item = Items(r.Data).FirstOrDefault(i => string.Equals(Str(i, "fkey"), fkey, StringComparison.OrdinalIgnoreCase));
            if (item == null)
                return new EInvoiceCallResult { Kind = EInvoiceCallKind.NotFound, HttpStatus = r.HttpStatus, Message = "VNPT không có hóa đơn theo khóa " + fkey + "." };
            string hd = Str(item, "tthaiHDon");
            string cqt = Str(item, "tthaiCQT");
            string tax = Str(item, "mccqt", "maCQT");
            var res = new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                HttpStatus = r.HttpStatus,
                ProviderInvoiceId = Str(item, "id"),
                Symbol = Str(item, "khhdon"),
                TemplateCode = Str(item, "khmshdon"),
                InvoiceNumber = NonZero(Str(item, "shdon")),
                TaxAuthorityCode = tax,
                ProviderStatus = "HD=" + (hd ?? "") + ";CQT=" + (cqt ?? "")
            };
            if (cqt == "3")
            {
                res.Status = EInvoiceStatus.Rejected;
                res.Message = First(Str(item, "mtloi"), "Cơ quan thuế báo lỗi.");
            }
            else if (cqt == "2" || string.IsNullOrEmpty(cqt) && !string.IsNullOrEmpty(tax))
            {
                res.Status = EInvoiceStatus.Succeeded;
                res.Message = "Cơ quan thuế đã cấp mã.";
            }
            else
            {
                res.Status = EInvoiceStatus.Created;
                res.Message = "Chờ cơ quan thuế cấp mã.";
            }
            return res;
        }

        /// <summary>Lấy PDF: chuỗi base64 đầu tiên trong data giải ra file bắt đầu bằng %PDF.</summary>
        public static byte[] Pdf(VnptReply r)
        {
            foreach (JValue v in Strings(r.Data))
            {
                string s = (string)v;
                if (s == null || s.Length < 16)
                    continue;
                try
                {
                    byte[] b = Convert.FromBase64String(s.Trim());
                    if (b.Length > 4 && b[0] == '%' && b[1] == 'P' && b[2] == 'D' && b[3] == 'F')
                        return b;
                }
                catch (FormatException)
                {
                    // không phải base64, bỏ qua
                }
            }
            return null;
        }

        /// <summary>Danh sách ký hiệu (symbol/gets → data.datas[]); chỉ giữ ký hiệu máy tính tiền (ký tự thứ 4 = M).</summary>
        public static List<EInvoiceSymbol> Symbols(VnptReply r, out int total)
        {
            var all = new List<EInvoiceSymbol>();
            foreach (JToken i in Items(r.Data))
            {
                string sym = Str(i, "khhdon", "symbol", "kyHieu");
                if (string.IsNullOrEmpty(sym))
                    continue;
                all.Add(new EInvoiceSymbol
                {
                    Id = First(Str(i, "id"), sym),
                    Symbol = sym,
                    TemplateCode = First(Str(i, "khmshdon", "invPattern", "pattern", "typeInv"), "1")
                });
            }
            total = all.Count;
            return all.Where(s => IsCashRegisterSymbol(s.Symbol)).ToList();
        }

        public static bool IsCashRegisterSymbol(string symbol)
        {
            return symbol != null && symbol.Length == 6 && char.ToUpperInvariant(symbol[3]) == 'M';
        }

        /// <summary>Các serial chứng thư trong ca-config/findAll: mọi trường có tên chứa "serial".</summary>
        public static List<string> CertSerials(VnptReply r)
        {
            var list = new List<string>();
            foreach (JToken i in Items(r.Data))
            {
                var o = i as JObject;
                if (o == null)
                    continue;
                foreach (JProperty p in o.Properties())
                {
                    if (p.Name.IndexOf("serial", StringComparison.OrdinalIgnoreCase) >= 0 && p.Value.Type == JTokenType.String)
                    {
                        string s = ((string)p.Value ?? "").Trim();
                        if (s.Length > 0 && !list.Contains(s, StringComparer.OrdinalIgnoreCase))
                            list.Add(s);
                    }
                }
            }
            return list;
        }

        // ------------------------------------------------------------------ đọc JSON

        internal static IEnumerable<JToken> Items(JToken data)
        {
            if (data == null || data.Type == JTokenType.Null)
                return Enumerable.Empty<JToken>();
            var arr = data as JArray;
            if (arr != null)
                return arr;
            var o = data as JObject;
            if (o != null)
            {
                foreach (string name in new[] { "datas", "items", "content", "data" })
                {
                    JToken child = Prop(o, name);
                    if (child is JArray)
                        return (JArray)child;
                }
                return new[] { (JToken)o };
            }
            return Enumerable.Empty<JToken>();
        }

        private static JToken FirstItem(JToken data)
        {
            return Items(data).FirstOrDefault();
        }

        private static IEnumerable<JValue> Strings(JToken t)
        {
            if (t == null)
                yield break;
            if (t.Type == JTokenType.String)
            {
                yield return (JValue)t;
                yield break;
            }
            var c = t as JContainer;
            if (c == null)
                yield break;
            foreach (JToken d in c.Descendants())
                if (d.Type == JTokenType.String)
                    yield return (JValue)d;
        }

        private static JToken Prop(JObject o, string name)
        {
            JProperty p = o.Properties().FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            return p == null ? null : p.Value;
        }

        internal static string Str(JToken item, params string[] names)
        {
            var o = item as JObject;
            if (o == null)
                return null;
            foreach (string n in names)
            {
                JToken v = Prop(o, n);
                if (v != null && v.Type != JTokenType.Null && v.Type != JTokenType.Object && v.Type != JTokenType.Array)
                {
                    string s = v.ToString().Trim();
                    if (s.Length > 0)
                        return s;
                }
            }
            return null;
        }

        private static string NonZero(string s)
        {
            return s == "0" ? null : s;
        }

        private static string First(params string[] values)
        {
            return values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
        }
    }
}
