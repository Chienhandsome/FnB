using System;
using System.Collections.Generic;
using System.Text;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Kết nối Viettel không cần mạng (docs/specs/hddt-viettel/nghiem-thu.md §1): dựng JSON từ hóa đơn mẫu,
    /// đọc phản hồi mẫu qua đường gửi giả. Không có tài khoản, token thật.
    /// </summary>
    public static partial class SelfTest
    {
        private const string ViettelFakePassword = "MatKhauViettelGia#3";
        private const string ViettelFakeToken = "token-viettel-gia-xyz";

        private sealed class ViettelFake
        {
            public readonly List<string> Paths = new List<string>();
            public readonly Dictionary<string, string> Bodies = new Dictionary<string, string>();
            public readonly Dictionary<string, string> Types = new Dictionary<string, string>();
            public readonly Dictionary<string, Queue<string>> Replies = new Dictionary<string, Queue<string>>();
            public int Logins;
            public string LastCookie;
            public string LastUrl;

            public void Reply(string pathPart, params string[] bodies)
            {
                Replies[pathPart] = new Queue<string>(bodies);
            }

            public EInvoiceHttpResponse Send(string method, string url, IDictionary<string, string> headers, string body, string contentType)
            {
                string path = new Uri(url).AbsolutePath;
                LastUrl = url;
                Paths.Add(path);
                Bodies[path] = body;
                Types[path] = contentType;
                if (path == "/auth/login")
                {
                    Logins++;
                    return Ok(200, "{\"access_token\":\"" + ViettelFakeToken + "\",\"token_type\":\"bearer\",\"expires_in\":1800}");
                }
                string v;
                LastCookie = headers != null && headers.TryGetValue("Cookie", out v) ? v : null;
                foreach (KeyValuePair<string, Queue<string>> kv in Replies)
                {
                    if (path.IndexOf(kv.Key, StringComparison.Ordinal) >= 0 && kv.Value.Count > 0)
                    {
                        string b = kv.Value.Dequeue();
                        if (b == "TIMEOUT")
                            return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Unknown, Error = "Hết giờ (giả)." };
                        if (b == "HTTP401")
                            return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Failed, Status = 401, Body = "{\"error\":\"unauthorized\"}" };
                        return Ok(200, b);
                    }
                }
                return Ok(200, "{\"errorCode\":null,\"description\":null,\"result\":[]}");
            }

            private static EInvoiceHttpResponse Ok(int status, string body)
            {
                return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Success, Status = status, Body = body, Bytes = Encoding.UTF8.GetBytes(body) };
            }

            public JObject Json(string pathPart)
            {
                foreach (KeyValuePair<string, string> kv in Bodies)
                    if (kv.Key.IndexOf(pathPart, StringComparison.Ordinal) >= 0)
                        return JObject.Parse(kv.Value);
                return null;
            }
        }

        private static EInvoiceConnection ViettelConfig()
        {
            var c = new EInvoiceConnection { ProviderCode = ViettelEInvoiceProvider.ProviderCode, DefaultTaxCode = "8", IsActive = true };
            c.Settings[UnsupportedEInvoiceProvider.KeyUrl] = ViettelEInvoiceProvider.DefaultUrl;
            c.Settings[UnsupportedEInvoiceProvider.KeyUser] = "selftest-viettel-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            c.Settings[UnsupportedEInvoiceProvider.KeyPassword] = ViettelFakePassword;
            c.Settings[UnsupportedEInvoiceProvider.KeyTaxCode] = "0100109106";
            c.Settings[EInvoiceProviderShared.KeyTemplateCode] = "1/001";
            c.Settings[EInvoiceProviderShared.KeySymbol] = "C26MAA";
            return c;
        }

        private static string ViettelCreated(string invoiceNo, string codeOfTax)
        {
            var res = new JObject { ["supplierTaxCode"] = "0100109106", ["invoiceNo"] = invoiceNo, ["transactionID"] = "T-1", ["reservationCode"] = "RSVGIA", ["codeOfTax"] = codeOfTax };
            return new JObject { ["errorCode"] = null, ["description"] = null, ["result"] = res }.ToString();
        }

        private static void EInvoiceViettelTests()
        {
            var oldTransport = EInvoiceProviderShared.Transport;
            Func<decimal, string> oldWords = EInvoiceProviderCommon.AmountWords;
            bool oldTest = EInvoiceProviderRegistry.TestServer;
            var p = new ViettelEInvoiceProvider();
            var messages = new StringBuilder();
            try
            {
                EInvoiceProviderCommon.AmountWords = No1Lib.Sys.DocSo.ToVndWords;
                EInvoiceProviderRegistry.TestServer = false;
                EInvoiceTokenCache.Clear();

                // 1. Dựng hóa đơn
                var fake = new ViettelFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply("createInvoice", ViettelCreated("C26MAA123", "M1-26-VT-1"));
                EInvoiceCallResult ok = p.Issue(ViettelConfig(), VnptSampleDoc("V1-0000001", false));
                messages.Append(ok.Message);
                JObject body = fake.Json("createInvoice/0100109106");
                JArray items = (JArray)body["itemInfo"];
                Check("Viettel §1 Hai dòng 50.000 r=8%: itemTotalAmountWithoutTax 46296, taxAmount 3704; totalAmountWithTax 100000; taxBreakdowns 1 phần tử 8",
                    items.Count == 2 && (decimal)items[0]["itemTotalAmountWithoutTax"] == 46296m && (decimal)items[1]["taxAmount"] == 3704m
                    && (decimal)body["summarizeInfo"]["totalAmountWithTax"] == 100000m && ((JArray)body["taxBreakdowns"]).Count == 1
                    && (decimal)body["taxBreakdowns"][0]["taxPercentage"] == 8m, body.ToString());
                long expectedMs = new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.FromHours(7)).ToUnixTimeMilliseconds();
                Check("Viettel §1 transactionUuid = khóa (10–36 ký tự), invoiceIssuedDate = ms Unix giờ Việt Nam; khóa ngắn đệm KZ+MST",
                    (string)body["generalInvoiceInfo"]["transactionUuid"] == "V1-0000001"
                    && (long)body["generalInvoiceInfo"]["invoiceIssuedDate"] == expectedMs
                    && ViettelEInvoiceProvider.TransactionUuid("B1", "0100109106") == "KZ0100109106-B1", body["generalInvoiceInfo"].ToString());
                Check("Viettel §1 Có invoiceNo + codeOfTax → Thành công, số 123 (bỏ ký hiệu), mã tra cứu; Cookie access_token",
                    ok.Status == EInvoiceStatus.Succeeded && ok.InvoiceNumber == "123" && ok.TaxAuthorityCode == "M1-26-VT-1"
                    && ok.LookupCode == "RSVGIA" && fake.LastCookie == "access_token=" + ViettelFakeToken, ok.Status + " " + ok.InvoiceNumber + " " + ok.Message);

                // 2. Giảm giá tổng
                fake = new ViettelFake();
                EInvoiceProviderShared.Transport = fake.Send;
                p.Issue(ViettelConfig(), VnptSampleDoc("V2-0000001", true));
                body = fake.Json("createInvoice/");
                JToken disc = body["itemInfo"][2];
                Check("Viettel §1 Giảm giá tổng → dòng selection 3 số dương, isIncreaseItem false; tổng 90000",
                    (int)disc["selection"] == 3 && (decimal)disc["itemTotalAmountWithoutTax"] == 9259m && !(bool)disc["isIncreaseItem"]
                    && (decimal)body["summarizeInfo"]["totalAmountWithTax"] == 90000m, disc.ToString());

                // 3. Thay thế
                fake = new ViettelFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply("createInvoice", ViettelCreated("C26MAA124", "M1-26-VT-2"));
                var original = new EInvoiceRecord { DedupKey = "V3-0000001", Symbol = "C26MAA", TemplateCode = "1/001", InvoiceNumber = "123", CreatedAt = new DateTime(2026, 12, 1) };
                EInvoiceCallResult rep = p.Replace(ViettelConfig(), original, VnptSampleDoc("V3-0000002", false), "Sửa số lượng");
                JObject g = (JObject)fake.Json("createInvoice/")["generalInvoiceInfo"];
                Check("Viettel §1 Thay thế: adjustmentType 3, originalInvoiceId C26MAA123, originalInvoiceIssueDate, adjustedNote; khóa mới",
                    (string)g["adjustmentType"] == "3" && (string)g["originalInvoiceId"] == "C26MAA123"
                    && (long)g["originalInvoiceIssueDate"] == new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.FromHours(7)).ToUnixTimeMilliseconds()
                    && (string)g["adjustedNote"] == "Sửa số lượng" && (string)g["transactionUuid"] == "V3-0000002"
                    && rep.Status == EInvoiceStatus.Succeeded, g.ToString());

                // 4. Phân loại, tra cứu
                fake = new ViettelFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply("createInvoice", ViettelCreated("", null), "{\"errorCode\":\"INVOICE_SERIES_INVALID\",\"description\":\"Ky hieu khong hop le\",\"result\":null}", "TIMEOUT");
                EInvoiceCallResult pending = p.Issue(ViettelConfig(), VnptSampleDoc("V4-0000001", false));
                EInvoiceCallResult bad = p.Issue(ViettelConfig(), VnptSampleDoc("V4-0000002", false));
                EInvoiceCallResult lost = p.Issue(ViettelConfig(), VnptSampleDoc("V4-0000003", false));
                messages.Append(pending.Message).Append(bad.Message).Append(lost.Message);
                Check("Viettel §1 invoiceNo rỗng → Đã tạo; errorCode → Lỗi chắc chắn kèm description; mất mạng → Không rõ",
                    pending.Kind == EInvoiceCallKind.Success && pending.Status == EInvoiceStatus.Created
                    && bad.Kind == EInvoiceCallKind.Failed && bad.Message.Contains("Ky hieu khong hop le") && lost.Kind == EInvoiceCallKind.Unknown,
                    pending.Status + " | " + bad.Kind + " " + bad.Message + " | " + lost.Kind);

                fake = new ViettelFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply("searchInvoiceByTransactionUuid", "HTTP401",
                    "{\"errorCode\":null,\"result\":[{\"invoiceNo\":\"C26MAA77\",\"reservationCode\":\"R7\",\"status\":\"Hóa đơn gốc\",\"exchangeStatus\":\"Mã CQT cấp\",\"codeOfTax\":\"M1-X\"}]}");
                EInvoiceConnection vcfg = ViettelConfig();
                EInvoiceCallResult found = p.Lookup(vcfg, new EInvoiceRecord { DedupKey = "V5-0000001" });
                string searchPath = fake.Paths.Find(x => x.EndsWith("searchInvoiceByTransactionUuid", StringComparison.Ordinal));
                EInvoiceCallResult none = p.Lookup(vcfg, new EInvoiceRecord { DedupKey = "V5-0000002" });
                Check("Viettel §1 Tra cứu gửi form-urlencoded; 401 → đăng nhập lại 1 lần; có codeOfTax → Thành công; rỗng → NotFound",
                    searchPath != null && fake.Types[searchPath].StartsWith("application/x-www-form-urlencoded", StringComparison.Ordinal)
                    && fake.Bodies[searchPath].Contains("transactionUuid=V5-0000002") && fake.Logins == 2
                    && found.Status == EInvoiceStatus.Succeeded && found.InvoiceNumber == "77" && none.Kind == EInvoiceCallKind.NotFound,
                    "logins=" + fake.Logins + " " + found.Status + " | " + none.Kind);

                // 5. Máy thử và bí mật
                EInvoiceProviderRegistry.TestServer = true;
                var testFields = p.Fields;
                EInvoiceProviderRegistry.TestServer = false;
                string all = messages.ToString();
                Check("Viettel §1 Cờ máy thử thêm ô URL máy thử; thông báo không chứa mật khẩu, token",
                    testFields.Count == p.Fields.Count + 1 && all.IndexOf(ViettelFakePassword, StringComparison.Ordinal) < 0
                    && all.IndexOf(ViettelFakeToken, StringComparison.Ordinal) < 0);
            }
            catch (Exception ex)
            {
                Check("Viettel selftest không văng lỗi", false, ex.ToString());
            }
            finally
            {
                EInvoiceProviderShared.Transport = oldTransport;
                EInvoiceProviderCommon.AmountWords = oldWords;
                EInvoiceProviderRegistry.TestServer = oldTest;
                EInvoiceTokenCache.Clear();
            }
        }
    }
}
