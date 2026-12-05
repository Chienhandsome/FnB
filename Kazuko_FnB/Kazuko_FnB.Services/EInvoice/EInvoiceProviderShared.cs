using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Phần dùng chung của các lớp Bkav, EasyInvoice, Viettel, MobiFone (nha-cung-cap.md §5): đường gửi HTTP thay được
    /// cho selftest, ký hiệu nhập tay (§5.5), đọc JSON không phân biệt hoa thường.
    /// </summary>
    public static class EInvoiceProviderShared
    {
        public const string KeyTemplateCode = "templateCode";
        public const string KeySymbol = "symbol";

        private static Func<string, string, IDictionary<string, string>, string, string, EInvoiceHttpResponse> _transport;

        /// <summary>Đường gửi HTTP; chỉ selftest thay bằng hàm giả (§5.7). null = <see cref="EInvoiceHttpClient.Send"/>.</summary>
        public static Func<string, string, IDictionary<string, string>, string, string, EInvoiceHttpResponse> Transport
        {
            get { return _transport ?? EInvoiceHttpClient.Send; }
            set { _transport = value; }
        }

        internal static EInvoiceHttpResponse Send(string method, string url, IDictionary<string, string> headers, string body, string contentType)
        {
            return Transport(method, url, headers, body, contentType);
        }

        /// <summary>Ô Mẫu số và Ký hiệu cho bên không có API lấy dải ký hiệu.</summary>
        internal static EInvoiceProviderField[] ManualSymbolFields(string templatePlaceholder)
        {
            return new[]
            {
                UnsupportedEInvoiceProvider.Field(KeyTemplateCode, "Mẫu số", true, false, templatePlaceholder),
                UnsupportedEInvoiceProvider.Field(KeySymbol, "Ký hiệu", true, false, "ví dụ C26MAA")
            };
        }

        /// <summary>Ký hiệu máy tính tiền: 6 ký tự, ký tự thứ 4 là M (§5.5).</summary>
        public static bool IsCashRegisterSymbol(string symbol)
        {
            return symbol != null && symbol.Length == 6 && char.ToUpperInvariant(symbol[3]) == 'M';
        }

        /// <summary>GetSymbols của bên nhập tay: một dòng dựng từ hai ô.</summary>
        internal static EInvoiceCallResult ManualSymbols(EInvoiceConnection cfg)
        {
            string template = (cfg.Get(KeyTemplateCode) ?? "").Trim();
            string symbol = (cfg.Get(KeySymbol) ?? "").Trim().ToUpperInvariant();
            if (template.Length == 0 || symbol.Length == 0)
                return EInvoiceCallResult.Fail("Nhập Mẫu số và Ký hiệu trước.");
            if (!IsCashRegisterSymbol(symbol))
                return EInvoiceCallResult.Fail("Ký hiệu " + symbol + " không phải ký hiệu máy tính tiền (6 ký tự, ký tự thứ 4 là M).");
            return new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                Symbols = new List<EInvoiceSymbol> { new EInvoiceSymbol { Id = template + "|" + symbol, Symbol = symbol, TemplateCode = template } }
            };
        }

        /// <summary>Ký hiệu đang dùng: dải đã chọn, không có thì ô nhập tay.</summary>
        internal static string Symbol(EInvoiceConnection cfg)
        {
            string s = string.IsNullOrWhiteSpace(cfg.Symbol) ? cfg.Get(KeySymbol) : cfg.Symbol;
            return (s ?? "").Trim().ToUpperInvariant();
        }

        internal static string TemplateCode(EInvoiceConnection cfg)
        {
            string s = string.IsNullOrWhiteSpace(cfg.TemplateCode) ? cfg.Get(KeyTemplateCode) : cfg.TemplateCode;
            return (s ?? "").Trim();
        }

        internal static string Setting(EInvoiceConnection cfg, string key)
        {
            return (cfg.Get(key) ?? "").Trim();
        }

        internal static bool IsYes(string value)
        {
            string v = (value ?? "").Trim().ToLowerInvariant();
            return v == "có" || v == "co" || v == "1" || v == "true" || v == "x";
        }

        internal static string Text(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? "" : s.Trim();
        }

        internal static string Money(decimal d)
        {
            return d.ToString("0.####", CultureInfo.InvariantCulture);
        }

        /// <summary>Tên người mua hiện trên hóa đơn; khách lẻ = "Khách lẻ".</summary>
        internal static string BuyerName(EInvoiceBuyer b)
        {
            if (b == null || b.IsWalkIn)
                return "Khách lẻ";
            return string.IsNullOrWhiteSpace(b.BuyerName) ? b.DisplayName : b.BuyerName.Trim();
        }

        /// <summary>Dòng chiết khấu thật (âm). Dòng "chiết khấu" dương (chênh làm tròn) gửi như dòng hàng.</summary>
        internal static bool IsDiscount(EInvoiceLine l)
        {
            return l.Kind == EInvoiceLineKind.Discount && l.AmountAfterTax < 0m;
        }

        internal static string SevenDigits(string number)
        {
            string n = (number ?? "").Trim();
            return n.Length >= 7 ? n : n.PadLeft(7, '0');
        }
    }

    /// <summary>Token đăng nhập dùng lại giữa các lần gọi (nha-cung-cap.md §5.3), theo khóa máy chủ|tài khoản.</summary>
    public static class EInvoiceTokenCache
    {
        private static readonly ConcurrentDictionary<string, KeyValuePair<string, DateTime>> Tokens =
            new ConcurrentDictionary<string, KeyValuePair<string, DateTime>>(StringComparer.Ordinal);

        internal static string Get(string key)
        {
            KeyValuePair<string, DateTime> t;
            return Tokens.TryGetValue(key, out t) && t.Value > DateTime.UtcNow ? t.Key : null;
        }

        internal static void Set(string key, string token, int seconds)
        {
            Tokens[key] = new KeyValuePair<string, DateTime>(token, DateTime.UtcNow.AddSeconds(Math.Max(120, seconds) - 60));
        }

        internal static void Drop(string key)
        {
            KeyValuePair<string, DateTime> t;
            Tokens.TryRemove(key, out t);
        }

        /// <summary>Bỏ hết token (selftest).</summary>
        public static void Clear()
        {
            Tokens.Clear();
        }
    }

    /// <summary>Đọc JSON mềm: tên trường không phân biệt hoa thường, mảng có thể nằm trong data/datas/items.</summary>
    internal static class EInvoiceJson
    {
        public static JToken Prop(JToken t, string name)
        {
            var o = t as JObject;
            if (o == null)
                return null;
            JProperty p = o.Properties().FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            return p == null ? null : p.Value;
        }

        public static string Str(JToken item, params string[] names)
        {
            foreach (string n in names)
            {
                JToken v = Prop(item, n);
                if (v != null && v.Type != JTokenType.Null && v.Type != JTokenType.Object && v.Type != JTokenType.Array)
                {
                    string s = v.ToString().Trim();
                    if (s.Length > 0)
                        return s;
                }
            }
            return null;
        }

        /// <summary>Chuỗi chứa JSON (Bkav trả Object dạng chuỗi) → giải tiếp; không phải JSON thì giữ nguyên.</summary>
        public static JToken Unwrap(JToken t)
        {
            if (t != null && t.Type == JTokenType.String)
            {
                string s = ((string)t ?? "").Trim();
                if (s.StartsWith("{", StringComparison.Ordinal) || s.StartsWith("[", StringComparison.Ordinal))
                {
                    try
                    {
                        return JToken.Parse(s);
                    }
                    catch (Newtonsoft.Json.JsonException)
                    {
                        return t;
                    }
                }
            }
            return t;
        }

        public static IEnumerable<JToken> Items(JToken data)
        {
            data = Unwrap(data);
            if (data == null || data.Type == JTokenType.Null)
                return Enumerable.Empty<JToken>();
            var arr = data as JArray;
            if (arr != null)
                return arr;
            var o = data as JObject;
            if (o != null)
            {
                foreach (string name in new[] { "datas", "items", "data", "content", "result" })
                {
                    JToken child = Unwrap(Prop(o, name));
                    if (child is JArray)
                        return (JArray)child;
                }
                return new[] { (JToken)o };
            }
            return Enumerable.Empty<JToken>();
        }

        public static JObject TryParseObject(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
                return null;
            try
            {
                return JToken.Parse(body) as JObject;
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return null;
            }
        }

        public static JToken TryParse(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
                return null;
            try
            {
                return JToken.Parse(body);
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return null;
            }
        }

        /// <summary>Chuỗi base64 đầu tiên trong cây JSON giải ra file PDF.</summary>
        public static byte[] FindPdf(JToken t)
        {
            if (t == null)
                return null;
            IEnumerable<JToken> all = t is JContainer ? new[] { t }.Concat(((JContainer)t).Descendants()) : new[] { t };
            foreach (JToken d in all)
            {
                if (d.Type != JTokenType.String)
                    continue;
                byte[] b = PdfFromBase64((string)d);
                if (b != null)
                    return b;
            }
            return null;
        }

        public static byte[] PdfFromBase64(string s)
        {
            if (s == null || s.Length < 16)
                return null;
            try
            {
                byte[] b = Convert.FromBase64String(s.Trim());
                return b.Length > 4 && b[0] == '%' && b[1] == 'P' && b[2] == 'D' && b[3] == 'F' ? b : null;
            }
            catch (FormatException)
            {
                return null;
            }
        }
    }
}
