using System;
using System.Collections.Generic;
using System.Text;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Kết nối VNPT không cần mạng (docs/specs/hddt-vnpt/nghiem-thu.md §1): dựng nội dung gửi từ hóa đơn mẫu,
    /// đọc phản hồi mẫu qua đường gửi giả. Không có tài khoản, token, Client-Id thật.
    /// </summary>
    public static partial class SelfTest
    {
        private const string VnptFakePassword = "MatKhauGia#1";
        private const string VnptFakeClientId = "client-id-gia-123";
        private const string VnptFakeToken = "token-gia-abc";

        private sealed class VnptFake
        {
            public readonly List<string> Paths = new List<string>();
            public readonly Dictionary<string, string> Bodies = new Dictionary<string, string>();
            public readonly Dictionary<string, Queue<string>> Replies = new Dictionary<string, Queue<string>>();
            public int Logins;
            public string LastAuth;
            public string LastClientId;
            public string LastUrl;

            public void Reply(string pathPart, params string[] bodies)
            {
                Replies[pathPart] = new Queue<string>(bodies);
            }

            public EInvoiceHttpResponse Send(string method, string url, IDictionary<string, string> headers, string body, string contentType)
            {
                string path = new Uri(url).AbsolutePath;
                Paths.Add(path);
                LastUrl = url;
                Bodies[path] = body;
                if (path.EndsWith("/saas/auth", StringComparison.Ordinal))
                {
                    Logins++;
                    return Ok("{\"err_code\":\"0\",\"message\":\"ok\",\"data\":{\"access_token\":\"" + VnptFakeToken + "\",\"ext\":1800}}");
                }
                string v;
                LastAuth = headers != null && headers.TryGetValue("Authorization", out v) ? v : null;
                LastClientId = headers != null && headers.TryGetValue("Client-Id", out v) ? v : null;
                foreach (KeyValuePair<string, Queue<string>> kv in Replies)
                {
                    if (path.IndexOf(kv.Key, StringComparison.Ordinal) >= 0 && kv.Value.Count > 0)
                    {
                        string b = kv.Value.Dequeue();
                        if (b == "TIMEOUT")
                            return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Unknown, Error = "Hết giờ (giả)." };
                        if (b == "HTTP401")
                            return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Failed, Status = 401, Body = "{\"err_code\":\"401\",\"message\":\"token het han\"}" };
                        return Ok(b);
                    }
                }
                return Ok("{\"err_code\":\"0\",\"data\":[]}");
            }

            private static EInvoiceHttpResponse Ok(string body)
            {
                return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Success, Status = 200, Body = body, Bytes = Encoding.UTF8.GetBytes(body) };
            }
        }

        private static EInvoiceConnection VnptConfig()
        {
            var c = new EInvoiceConnection { ProviderCode = VnptEInvoiceProvider.ProviderCode, Symbol = "C26MAA", TemplateCode = "1", DefaultTaxCode = "8", IsActive = true };
            c.Settings[UnsupportedEInvoiceProvider.KeyUser] = "selftest-vnpt-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            c.Settings[UnsupportedEInvoiceProvider.KeyPassword] = VnptFakePassword;
            c.Settings[UnsupportedEInvoiceProvider.KeyClientId] = VnptFakeClientId;
            c.Settings[UnsupportedEInvoiceProvider.KeyTaxCode] = "0100109106";
            c.Settings[VnptEInvoiceProvider.KeyCertType] = "HSM";
            c.Settings[VnptEInvoiceProvider.KeyCertSerial] = "SERIALGIA01";
            return c;
        }

        /// <summary>Hóa đơn như bộ tính tiền trả cho bill 2 ly 50.000, giá gồm thuế 8% (nghiep-vu §5.2).</summary>
        private static EInvoiceDocument VnptSampleDoc(string key, bool withDiscount)
        {
            var d = new EInvoiceDocument
            {
                DedupKey = key, IssueDate = new DateTime(2026, 12, 5), TaxCode = "8",
                Buyer = new EInvoiceBuyer { IsWalkIn = true }, PaymentMethod = EInvoicePaymentMethod.Cash
            };
            for (int i = 1; i <= 2; i++)
                d.Lines.Add(new EInvoiceLine { No = i, Kind = EInvoiceLineKind.Goods, Name = "Trà sữa", Unit = "Ly", Quantity = 1m, UnitPrice = 46296m, AmountBeforeTax = 46296m, TaxCode = "8", TaxAmount = 3704m, AmountAfterTax = 50000m });
            if (withDiscount)
                d.Lines.Add(new EInvoiceLine { No = 3, Kind = EInvoiceLineKind.Discount, Name = "Chiết khấu thương mại", Quantity = 0m, UnitPrice = -9259m, AmountBeforeTax = -9259m, TaxCode = "8", TaxAmount = -741m, AmountAfterTax = -10000m });
            foreach (EInvoiceLine l in d.Lines)
            {
                d.Subtotal += l.AmountBeforeTax;
                d.TaxAmount += l.TaxAmount;
                d.Total += l.AmountAfterTax;
            }
            return d;
        }

        private static void EInvoiceVnptTests()
        {
            var oldTransport = VnptEInvoiceProvider.Transport;
            Func<decimal, string> oldWords = EInvoiceProviderCommon.AmountWords;
            bool oldTest = EInvoiceProviderRegistry.TestServer;
            var p = new VnptEInvoiceProvider();
            var messages = new StringBuilder();
            try
            {
                EInvoiceProviderCommon.AmountWords = No1Lib.Sys.DocSo.ToVndWords;
                EInvoiceProviderRegistry.TestServer = false;

                // 1. Dựng hóa đơn
                var fake = new VnptFake();
                VnptEInvoiceProvider.Transport = fake.Send;
                fake.Reply("create-and-publish", "{\"err_code\":\"0\",\"data\":[{\"id\":\"id-1\",\"fkey\":\"B1-1\",\"khhdon\":\"C26MAA\",\"khmshdon\":1,\"shdon\":123,\"mccqt\":\"M1-26-ABCDE-00000000123\",\"status\":1}]}");
                EInvoiceCallResult ok = p.Issue(VnptConfig(), VnptSampleDoc("B1-1", false));
                messages.Append(ok.Message);
                JObject body = JObject.Parse(fake.Bodies["/pos-api/api/v1/saas/posinvoice/create-and-publish"]);
                JObject inv = (JObject)body["HDons"][0];
                Check("VNPT §1 Hai dòng 50.000 r=8%: ThTien 46296, TThue 3704, TgTTTBSo 100000, THTTLTSuat 1 phần tử 8/92592/7408",
                    (decimal)inv["HHDVu"][0]["ThTien"] == 46296m && (decimal)inv["HHDVu"][1]["TThue"] == 3704m
                    && (decimal)inv["TToan"]["TgTTTBSo"] == 100000m && ((JArray)inv["THTTLTSuat"]).Count == 1
                    && (string)inv["THTTLTSuat"][0]["TSuat"] == "8" && (decimal)inv["THTTLTSuat"][0]["ThTien"] == 92592m
                    && (decimal)inv["THTTLTSuat"][0]["TThue"] == 7408m, inv.ToString());
                Check("VNPT §1 Fkey = khóa chống trùng, NLap dd/MM/yyyy, ký hiệu/mẫu số/chứng thư từ cấu hình",
                    (string)inv["Fkey"] == "B1-1" && (string)inv["NLap"] == "05/12/2026" && (string)body["KHHDon"] == "C26MAA"
                    && (int)body["KHMSHDon"] == 1 && (string)body["type_cert"] == "HSM" && (string)body["serial_number"] == "SERIALGIA01");
                Check("VNPT §1 Khách lẻ: HVTNMHang \"Khách lẻ\", MST rỗng; tiền mặt → TM; có tiền bằng chữ",
                    (string)inv["NMua"]["HVTNMHang"] == "Khách lẻ" && (string)inv["NMua"]["MST"] == ""
                    && (string)inv["NMua"]["HTTToan"] == "TM" && !string.IsNullOrWhiteSpace((string)inv["TToan"]["TgTTTBChu"]));
                Check("VNPT §1 Header: Authorization = token (không có Bearer), Client-Id từ cấu hình",
                    fake.LastAuth == VnptFakeToken && fake.LastClientId == VnptFakeClientId);
                Check("VNPT §1 status 1 có mccqt → Thành công, đủ số, ký hiệu, mã cơ quan thuế",
                    ok.Kind == EInvoiceCallKind.Success && ok.Status == EInvoiceStatus.Succeeded && ok.InvoiceNumber == "123"
                    && ok.Symbol == "C26MAA" && ok.TaxAuthorityCode == "M1-26-ABCDE-00000000123", ok.Kind + " " + ok.Status + " " + ok.Message);

                // 2. Giảm giá tổng
                fake = new VnptFake();
                VnptEInvoiceProvider.Transport = fake.Send;
                p.Issue(VnptConfig(), VnptSampleDoc("B2-1", true));
                inv = (JObject)JObject.Parse(fake.Bodies["/pos-api/api/v1/saas/posinvoice/create-and-publish"])["HDons"][0];
                Check("VNPT §1 Giảm giá tổng: dòng TChat 3 số dương, TTCKTMai = 9259, TgTTTBSo = 90000",
                    (string)inv["HHDVu"][2]["TChat"] == "3" && (decimal)inv["HHDVu"][2]["ThTien"] == 9259m
                    && (decimal)inv["TToan"]["TTCKTMai"] == 9259m && (decimal)inv["TToan"]["TgTTTBSo"] == 90000m, inv["HHDVu"].ToString());

                // 3. Phân loại kết quả
                fake = new VnptFake();
                VnptEInvoiceProvider.Transport = fake.Send;
                fake.Reply("create-and-publish", "{\"err_code\":\"0\",\"data\":[{\"id\":\"id-2\",\"fkey\":\"B3-1\",\"status\":2}]}");
                EInvoiceCallResult created = p.Issue(VnptConfig(), VnptSampleDoc("B3-1", false));
                fake.Reply("create-and-publish", "{\"err_code\":\"999\",\"message\":\"loi he thong\"}");
                EInvoiceCallResult sys = p.Issue(VnptConfig(), VnptSampleDoc("B3-2", false));
                fake.Reply("create-and-publish", "TIMEOUT");
                EInvoiceCallResult timeout = p.Issue(VnptConfig(), VnptSampleDoc("B3-3", false));
                fake.Reply("create-and-publish", "{\"err_code\":\"22\",\"message\":\"chung thu het han\"}");
                EInvoiceCallResult cert = p.Issue(VnptConfig(), VnptSampleDoc("B3-4", false));
                messages.Append(created.Message).Append(sys.Message).Append(timeout.Message).Append(cert.Message);
                Check("VNPT §1 status 2 → Đã tạo; 999 và hết giờ → Không rõ; mã 20–29 → Lỗi chắc chắn \"Chứng thư số\"",
                    created.Kind == EInvoiceCallKind.Success && created.Status == EInvoiceStatus.Created
                    && sys.Kind == EInvoiceCallKind.Unknown && timeout.Kind == EInvoiceCallKind.Unknown
                    && cert.Kind == EInvoiceCallKind.Failed && cert.Message.StartsWith("Chứng thư số", StringComparison.Ordinal),
                    created.Status + " | " + sys.Kind + " | " + timeout.Kind + " | " + cert.Message);

                fake = new VnptFake();
                VnptEInvoiceProvider.Transport = fake.Send;
                fake.Reply("create-and-publish", "{\"err_code\":\"5021\",\"message\":\"Fkey da ton tai\"}");
                fake.Reply("get-pos-cqt-by-fkeys", "{\"err_code\":\"0\",\"data\":[{\"fkey\":\"B4-1\",\"tthaiHDon\":1,\"tthaiCQT\":2,\"shdon\":77,\"khhdon\":\"C26MAA\",\"mccqt\":\"M1-X\"}]}");
                EInvoiceCallResult dup = p.Issue(VnptConfig(), VnptSampleDoc("B4-1", false));
                Check("VNPT §1 Mã 5021 (Fkey đã dùng) → tra theo khóa, trả Thành công theo kết quả tra",
                    dup.Kind == EInvoiceCallKind.Success && dup.Status == EInvoiceStatus.Succeeded && dup.InvoiceNumber == "77"
                    && fake.Paths.Exists(x => x.EndsWith("get-pos-cqt-by-fkeys", StringComparison.Ordinal)), dup.Kind + " " + dup.Message);

                fake = new VnptFake();
                VnptEInvoiceProvider.Transport = fake.Send;
                fake.Reply("get-pos-cqt-by-fkeys", "HTTP401", "{\"err_code\":\"0\",\"data\":[{\"fkey\":\"B5-1\",\"tthaiCQT\":1}]}");
                var rec = new EInvoiceRecord { DedupKey = "B5-1" };
                EInvoiceCallResult relog = p.Lookup(VnptConfig(), rec);
                Check("VNPT §1 Bị 401 → đăng nhập lại và gửi lại đúng 1 lần",
                    fake.Logins == 2 && relog.Kind == EInvoiceCallKind.Success && relog.Status == EInvoiceStatus.Created, "logins=" + fake.Logins + " " + relog.Message);

                // 4. Tra cứu
                fake = new VnptFake();
                VnptEInvoiceProvider.Transport = fake.Send;
                fake.Reply("get-pos-cqt-by-fkeys",
                    "{\"err_code\":\"0\",\"data\":[{\"fkey\":\"B6-1\",\"tthaiCQT\":3,\"mtloi\":\"Sai MST nguoi mua\"}]}",
                    "{\"err_code\":\"0\",\"data\":[]}");
                EInvoiceCallResult rej = p.Lookup(VnptConfig(), new EInvoiceRecord { DedupKey = "B6-1" });
                EInvoiceCallResult none = p.Lookup(VnptConfig(), new EInvoiceRecord { DedupKey = "B6-2" });
                messages.Append(rej.Message).Append(none.Message);
                Check("VNPT §1 Tra cứu: tthaiCQT 3 → Bị từ chối kèm mtloi; danh sách rỗng → NotFound",
                    rej.Status == EInvoiceStatus.Rejected && rej.Message == "Sai MST nguoi mua" && none.Kind == EInvoiceCallKind.NotFound,
                    rej.Status + " " + rej.Message + " | " + none.Kind);

                // 5. Thay thế
                fake = new VnptFake();
                VnptEInvoiceProvider.Transport = fake.Send;
                fake.Reply("save-and-publish", "{\"err_code\":\"0\",\"data\":[{\"fkey\":\"B7-2\",\"shdon\":124,\"mccqt\":\"M1-Y\",\"status\":1}]}");
                var original = new EInvoiceRecord { DedupKey = "B7-1", CreatedAt = new DateTime(2026, 12, 1) };
                EInvoiceCallResult rep = p.Replace(VnptConfig(), original, VnptSampleDoc("B7-2", false), "Sửa số lượng");
                JObject rb = JObject.Parse(fake.Bodies["/pos-api/api/v1/saas/invoice-adjustment/save-and-publish"]);
                Check("VNPT §1 Thay thế: TCHDon 1, Fkey gốc, ngày gốc, lý do; HDon mang khóa mới",
                    (int)rb["TCHDon"] == 1 && (string)rb["Fkey"] == "B7-1" && (string)rb["NLHDCLQuan"] == "01/12/2026"
                    && (string)rb["LDDCTThe"] == "Sửa số lượng" && (string)rb["HDon"]["Fkey"] == "B7-2"
                    && rep.Status == EInvoiceStatus.Succeeded, rb.ToString());

                // 6. Máy thử và bí mật
                EInvoiceProviderRegistry.TestServer = true;
                fake = new VnptFake();
                VnptEInvoiceProvider.Transport = fake.Send;
                var testFields = p.Fields;
                p.Lookup(VnptConfig(), new EInvoiceRecord { DedupKey = "B8-1" });
                EInvoiceProviderRegistry.TestServer = false;
                Check("VNPT §5.2 Cờ máy thử: thêm ô URL máy thử, gọi api-hst-dev; tắt cờ thì không có ô",
                    testFields.Count == p.Fields.Count + 1 && fake.LastUrl != null
                    && fake.LastUrl.StartsWith("https://api-hst-dev.vnpt-invoice.com.vn/", StringComparison.Ordinal), "fields " + testFields.Count + "/" + p.Fields.Count);
                string all = messages.ToString();
                Check("VNPT §1 Thông báo không chứa mật khẩu, token, Client-Id",
                    all.IndexOf(VnptFakePassword, StringComparison.Ordinal) < 0 && all.IndexOf(VnptFakeToken, StringComparison.Ordinal) < 0
                    && all.IndexOf(VnptFakeClientId, StringComparison.Ordinal) < 0);
            }
            catch (Exception ex)
            {
                Check("VNPT selftest không văng lỗi", false, ex.ToString());
            }
            finally
            {
                VnptEInvoiceProvider.Transport = oldTransport;
                EInvoiceProviderCommon.AmountWords = oldWords;
                EInvoiceProviderRegistry.TestServer = oldTest;
            }
        }
    }
}
