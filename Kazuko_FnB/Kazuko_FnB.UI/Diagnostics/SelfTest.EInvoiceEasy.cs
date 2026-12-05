using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Kết nối EasyInvoice không cần mạng (docs/specs/hddt-easyinvoice/nghiem-thu.md §1): dựng XML từ hóa đơn mẫu,
    /// đọc phản hồi mẫu qua đường gửi giả. Không có tài khoản thật.
    /// </summary>
    public static partial class SelfTest
    {
        private const string EasyFakePassword = "MatKhauEasyGia#2";

        private sealed class EasyFake
        {
            public readonly List<string> Paths = new List<string>();
            public readonly Dictionary<string, JObject> Bodies = new Dictionary<string, JObject>();
            public readonly Dictionary<string, Queue<string>> Replies = new Dictionary<string, Queue<string>>();
            public string LastAuth;
            public string LastUrl;

            public void Reply(string resource, params string[] bodies)
            {
                Replies[resource] = new Queue<string>(bodies);
            }

            public EInvoiceHttpResponse Send(string method, string url, IDictionary<string, string> headers, string body, string contentType)
            {
                LastUrl = url;
                string res = new Uri(url).AbsolutePath.TrimStart('/');
                Paths.Add(res);
                Bodies[res] = JObject.Parse(body);
                string v;
                LastAuth = headers != null && headers.TryGetValue("Authentication", out v) ? v : null;
                Queue<string> q;
                string reply = Replies.TryGetValue(res, out q) && q.Count > 0 ? q.Dequeue() : "{\"Status\":2,\"Data\":{\"Invoices\":[]}}";
                if (reply == "TIMEOUT")
                    return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Unknown, Error = "Hết giờ (giả)." };
                return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Success, Status = 200, Body = reply, Bytes = Encoding.UTF8.GetBytes(reply) };
            }

            public XmlDocument Xml(string resource)
            {
                var d = new XmlDocument { XmlResolver = null };
                d.LoadXml((string)Bodies[resource]["XmlData"]);
                return d;
            }
        }

        private static EInvoiceConnection EasyConfig()
        {
            var c = new EInvoiceConnection { ProviderCode = EasyInvoiceProvider.ProviderCode, DefaultTaxCode = "8", IsActive = true };
            c.Settings[UnsupportedEInvoiceProvider.KeyUser] = "selftest-easy";
            c.Settings[UnsupportedEInvoiceProvider.KeyPassword] = EasyFakePassword;
            c.Settings[UnsupportedEInvoiceProvider.KeyTaxCode] = "0100109106";
            c.Settings[EInvoiceProviderShared.KeyTemplateCode] = "1";
            c.Settings[EInvoiceProviderShared.KeySymbol] = "C26MAA";
            return c;
        }

        private static string EasyInvoiceReply(string ikey, int status, string no, string taxCode, string tct, string tctErr)
        {
            var inv = new JObject
            {
                ["Ikey"] = ikey, ["InvoiceStatus"] = status, ["Pattern"] = "1C26MAA", ["Serial"] = "", ["No"] = no,
                ["LookupCode"] = "LKGIA" + no, ["TaxAuthorityCode"] = taxCode ?? "", ["TCTCheckStatus"] = tct ?? "", ["TCTErrorMessage"] = tctErr ?? ""
            };
            return new JObject { ["Status"] = 2, ["Message"] = "Ok", ["ErrorCode"] = "0", ["Data"] = new JObject { ["Pattern"] = "1C26MAA", ["Serial"] = "", ["Invoices"] = new JArray(inv) } }.ToString();
        }

        private static decimal XmlMoney(XmlNode n, string path)
        {
            return decimal.Parse(n.SelectSingleNode(path).InnerText, System.Globalization.CultureInfo.InvariantCulture);
        }

        private static void EInvoiceEasyTests()
        {
            var oldTransport = EInvoiceProviderShared.Transport;
            Func<decimal, string> oldWords = EInvoiceProviderCommon.AmountWords;
            bool oldTest = EInvoiceProviderRegistry.TestServer;
            var p = new EasyInvoiceProvider();
            var messages = new StringBuilder();
            try
            {
                EInvoiceProviderCommon.AmountWords = No1Lib.Sys.DocSo.ToVndWords;
                EInvoiceProviderRegistry.TestServer = false;

                // 1. Chuỗi xác thực
                string expected;
                using (MD5 md5 = MD5.Create())
                    expected = Convert.ToBase64String(md5.ComputeHash(Encoding.UTF8.GetBytes("POST155350749068CFE3F19B4B4668AE7746A514FAF2CD")));
                string header = EasyAuth.Header("post", "u", "p", "0100109106", "1553507490", "68CFE3F19B4B4668AE7746A514FAF2CD");
                string[] parts = header.Split(':');
                Check("Easy §1 Chuỗi xác thực đủ 6 phần, chữ ký đúng ví dụ tài liệu (POST + timestamp + nonce)",
                    parts.Length == 6 && parts[0] == expected && parts[1] == "68CFE3F19B4B4668AE7746A514FAF2CD"
                    && parts[2] == "1553507490" && parts[5] == "0100109106", header);

                // 2. Dựng XML
                var fake = new EasyFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply(EasyInvoiceProvider.ResIssue, EasyInvoiceReply("E1-1", 2, "123", "M1-26-EASY-1", "1", null));
                EInvoiceDocument doc = VnptSampleDoc("E1-1", false);
                doc.Lines[0].Name = "Trà & <sữa>";
                EInvoiceCallResult ok = p.Issue(EasyConfig(), doc);
                messages.Append(ok.Message);
                XmlDocument x = fake.Xml(EasyInvoiceProvider.ResIssue);
                XmlNode inv = x.SelectSingleNode("/Invoices/Inv/Invoice");
                XmlNodeList products = inv.SelectNodes("Products/Product");
                Check("Easy §1 Hai dòng 50.000 r=8%: Product Total 46296, VATAmount 3704, VATRate 8; hóa đơn Amount 100000",
                    products.Count == 2 && XmlMoney(products[0], "Total") == 46296m && XmlMoney(products[1], "VATAmount") == 3704m
                    && products[0].SelectSingleNode("VATRate").InnerText == "8" && XmlMoney(inv, "Amount") == 100000m
                    && XmlMoney(inv, "GrossValue8") == 92592m, inv.OuterXml);
                Check("Easy §1 Ikey = khóa chống trùng, ArisingDate dd/MM/yyyy, tên có & < escape đúng; Pattern 1C26MAA, Serial rỗng",
                    inv.SelectSingleNode("Ikey").InnerText == "E1-1" && inv.SelectSingleNode("ArisingDate").InnerText == "05/12/2026"
                    && products[0].SelectSingleNode("ProdName").InnerText == "Trà & <sữa>"
                    && (string)fake.Bodies[EasyInvoiceProvider.ResIssue]["Pattern"] == "1C26MAA"
                    && (string)fake.Bodies[EasyInvoiceProvider.ResIssue]["Serial"] == "");
                Check("Easy §1 Status 2, InvoiceStatus 2 có TaxAuthorityCode → Thành công đủ số, mã tra cứu, tách 1/C26MAA",
                    ok.Kind == EInvoiceCallKind.Success && ok.Status == EInvoiceStatus.Succeeded && ok.InvoiceNumber == "123"
                    && ok.LookupCode == "LKGIA123" && ok.TemplateCode == "1" && ok.Symbol == "C26MAA", ok.Status + " " + ok.Message);
                Check("Easy §1 Header Authentication có tên đăng nhập và MST, gửi tới api.easyinvoice.vn",
                    fake.LastAuth != null && fake.LastAuth.EndsWith(":selftest-easy:" + EasyFakePassword + ":0100109106", StringComparison.Ordinal)
                    && fake.LastUrl.StartsWith("https://api.easyinvoice.vn/", StringComparison.Ordinal));

                // 3. Giảm giá tổng, thuế suất đặc biệt
                fake = new EasyFake();
                EInvoiceProviderShared.Transport = fake.Send;
                p.Issue(EasyConfig(), VnptSampleDoc("E2-1", true));
                inv = fake.Xml(EasyInvoiceProvider.ResIssue).SelectSingleNode("/Invoices/Inv/Invoice");
                XmlNode disc = inv.SelectNodes("Products/Product")[2];
                Check("Easy §1 Giảm giá tổng → Product Feature 3 số dương (theo phụ lục chiết khấu); hóa đơn Amount 90000",
                    disc.SelectSingleNode("Feature").InnerText == "3" && XmlMoney(disc, "Total") == 9259m
                    && XmlMoney(inv, "Amount") == 90000m && XmlMoney(inv, "DiscountAmount") == 9259m, inv.OuterXml);
                Check("Easy §1 KCT → VATRate -1; KKKNT → -2",
                    EasyXml.VatRate(EInvoiceTaxCodes.NotSubject) == "-1" && EasyXml.VatRate(EInvoiceTaxCodes.NotDeclared) == "-2");

                // 4. Tra cứu, trùng Ikey, lỗi
                fake = new EasyFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply(EasyInvoiceProvider.ResIssue, "{\"Status\":4,\"Message\":\"Hoa don da phat hanh\",\"ErrorCode\":\"1\",\"Data\":{\"KeyInvoiceMsg\":{\"E3-1\":\"Ikey da ton tai\"}}}", "TIMEOUT", "{\"Status\":5,\"Message\":\"Co loi xay ra\"}");
                fake.Reply(EasyInvoiceProvider.ResLookup, EasyInvoiceReply("E3-1", 1, "77", "M1-X", "1", null));
                EInvoiceCallResult dup = p.Issue(EasyConfig(), VnptSampleDoc("E3-1", false));
                EInvoiceCallResult lost = p.Issue(EasyConfig(), VnptSampleDoc("E3-2", false));
                EInvoiceCallResult server = p.Issue(EasyConfig(), VnptSampleDoc("E3-3", false));
                EInvoiceCallResult none = p.Lookup(EasyConfig(), new EInvoiceRecord { DedupKey = "E3-4" });
                messages.Append(dup.Message).Append(lost.Message).Append(server.Message).Append(none.Message);
                Check("Easy §1 Lỗi trùng Ikey → tra, Thành công; mất mạng và Status 5 → Không rõ; tra rỗng → NotFound",
                    dup.Status == EInvoiceStatus.Succeeded && dup.InvoiceNumber == "77" && lost.Kind == EInvoiceCallKind.Unknown
                    && server.Kind == EInvoiceCallKind.Unknown && none.Kind == EInvoiceCallKind.NotFound,
                    dup.Kind + " " + dup.Status + " | " + lost.Kind + " | " + server.Kind + " | " + none.Kind);

                fake = new EasyFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply(EasyInvoiceProvider.ResLookup, EasyInvoiceReply("E4-1", 2, "78", null, "-2", "Sai MST nguoi mua"),
                    EasyInvoiceReply("E4-2", 0, "0", null, null, null), EasyInvoiceReply("E4-2", 1, "79", "M1-Z", "1", null));
                EInvoiceCallResult rej = p.Lookup(EasyConfig(), new EInvoiceRecord { DedupKey = "E4-1" });
                EInvoiceCallResult sent = p.SendPending(EasyConfig(), new EInvoiceRecord { DedupKey = "E4-2" });
                messages.Append(rej.Message).Append(sent.Message);
                Check("Easy §1 TCTCheckStatus -2 → Bị từ chối kèm lỗi thuế; Gửi tiếp hóa đơn chưa ký → issueInvoices rồi Thành công",
                    rej.Status == EInvoiceStatus.Rejected && rej.Message == "Sai MST nguoi mua"
                    && fake.Paths.Contains(EasyInvoiceProvider.ResPublish) && sent.Status == EInvoiceStatus.Succeeded,
                    rej.Status + " " + rej.Message + " | " + sent.Status);

                // 5. Thay thế
                fake = new EasyFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply(EasyInvoiceProvider.ResReplace, EasyInvoiceReply("E5-2", 1, "124", "M1-Y", "1", null));
                EInvoiceCallResult rep = p.Replace(EasyConfig(), new EInvoiceRecord { DedupKey = "E5-1" }, VnptSampleDoc("E5-2", false), "Sửa số lượng");
                JObject rb = fake.Bodies[EasyInvoiceProvider.ResReplace];
                XmlDocument rx = fake.Xml(EasyInvoiceProvider.ResReplace);
                Check("Easy §1 Thay thế: Ikey ngoài = Ikey gốc, XML ReplaceInv mang Ikey mới; Thành công",
                    (string)rb["Ikey"] == "E5-1" && rx.SelectSingleNode("/ReplaceInv/Ikey").InnerText == "E5-2"
                    && rep.Status == EInvoiceStatus.Succeeded, rb.ToString());

                // 6. Máy thử và bí mật
                EInvoiceProviderRegistry.TestServer = true;
                fake = new EasyFake();
                EInvoiceProviderShared.Transport = fake.Send;
                var testFields = p.Fields;
                p.Lookup(EasyConfig(), new EInvoiceRecord { DedupKey = "E6-1" });
                EInvoiceProviderRegistry.TestServer = false;
                Check("Easy §5.2 Cờ máy thử: thêm ô URL máy thử, gọi api.softdreams.vn",
                    testFields.Count == p.Fields.Count + 1 && fake.LastUrl.StartsWith("http://api.softdreams.vn/", StringComparison.Ordinal), fake.LastUrl);
                string all = messages.ToString();
                Check("Easy §1 Thông báo không chứa mật khẩu, chuỗi Authentication",
                    all.IndexOf(EasyFakePassword, StringComparison.Ordinal) < 0 && all.IndexOf(expected, StringComparison.Ordinal) < 0);
            }
            catch (Exception ex)
            {
                Check("EasyInvoice selftest không văng lỗi", false, ex.ToString());
            }
            finally
            {
                EInvoiceProviderShared.Transport = oldTransport;
                EInvoiceProviderCommon.AmountWords = oldWords;
                EInvoiceProviderRegistry.TestServer = oldTest;
            }
        }
    }
}
