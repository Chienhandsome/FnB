using System;
using System.Collections.Generic;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Kết nối Bkav không cần mạng (docs/specs/hddt-bkav/nghiem-thu.md §1): máy chủ giả giải CommandData bằng Key/IV giả,
    /// ghi lại lệnh, trả kết quả mẫu đã mã hóa. Không có PartnerGUID/PartnerToken thật.
    /// </summary>
    public static partial class SelfTest
    {
        private const string BkavFakeGuid = "guid-doi-tac-gia-0001";

        private sealed class BkavFake
        {
            public readonly byte[] Key = new byte[32];
            public readonly byte[] Iv = new byte[16];
            public readonly List<int> Cmds = new List<int>();
            public readonly Dictionary<int, JToken> Objects = new Dictionary<int, JToken>();
            public readonly Dictionary<int, Queue<string>> Replies = new Dictionary<int, Queue<string>>();
            public string LastUrl;

            public BkavFake()
            {
                for (int i = 0; i < Key.Length; i++)
                    Key[i] = (byte)(i * 7 + 3);
                for (int i = 0; i < Iv.Length; i++)
                    Iv[i] = (byte)(i * 5 + 1);
            }

            public string Token
            {
                get { return Convert.ToBase64String(Key) + ":" + Convert.ToBase64String(Iv); }
            }

            /// <summary>Kết quả cho lệnh: chuỗi JSON {Status, Object}; "TIMEOUT" = mất mạng.</summary>
            public void Reply(int cmd, params string[] results)
            {
                Replies[cmd] = new Queue<string>(results);
            }

            public EInvoiceHttpResponse Send(string method, string url, IDictionary<string, string> headers, string body, string contentType)
            {
                LastUrl = url;
                Match m = Regex.Match(body ?? "", "<CommandData>(.*)</CommandData>", RegexOptions.Singleline);
                string data = m.Success ? m.Groups[1].Value.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&quot;", "\"").Replace("&apos;", "'").Replace("&amp;", "&") : "";
                JObject cmd = JObject.Parse(BkavCrypto.Decrypt(data, Key, Iv));
                int type = (int)cmd["CmdType"];
                Cmds.Add(type);
                Objects[type] = cmd["CommandObject"];
                Queue<string> q;
                string result = Replies.TryGetValue(type, out q) && q.Count > 0 ? q.Dequeue() : "{\"Status\":0,\"Object\":\"\"}";
                if (result == "TIMEOUT")
                    return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Unknown, Error = "Hết giờ (giả)." };
                string soap = "<?xml version=\"1.0\" encoding=\"utf-8\"?><soap:Envelope xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\"><soap:Body>"
                    + "<ExecCommandResponse xmlns=\"http://tempuri.org/\"><ExecCommandResult>" + SecurityElement.Escape(BkavCrypto.Encrypt(result, Key, Iv))
                    + "</ExecCommandResult></ExecCommandResponse></soap:Body></soap:Envelope>";
                return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Success, Status = 200, Body = soap, Bytes = Encoding.UTF8.GetBytes(soap) };
            }
        }

        private static EInvoiceConnection BkavConfig(BkavFake fake)
        {
            var c = new EInvoiceConnection { ProviderCode = BkavEInvoiceProvider.ProviderCode, DefaultTaxCode = "8", IsActive = true };
            c.Settings[UnsupportedEInvoiceProvider.KeyPartnerGuid] = BkavFakeGuid;
            c.Settings[UnsupportedEInvoiceProvider.KeyPartnerToken] = fake.Token;
            c.Settings[UnsupportedEInvoiceProvider.KeyTaxCode] = "0100109106";
            c.Settings[EInvoiceProviderShared.KeyTemplateCode] = "1";
            c.Settings[EInvoiceProviderShared.KeySymbol] = "C26MAA";
            return c;
        }

        /// <summary>Kết quả lệnh 110/120: một phần tử {InvoiceGUID, Status, MessLog}.</summary>
        private static string BkavCreated(string key, string guid, int status, string messLog)
        {
            var item = new JObject
            {
                ["PartnerInvoiceID"] = 0, ["PartnerInvoiceStringID"] = key, ["InvoiceGUID"] = guid, ["InvoiceForm"] = "1",
                ["InvoiceSerial"] = "C26MAA", ["InvoiceNo"] = 0, ["MTC"] = "MTCGIA1", ["Status"] = status, ["MessLog"] = messLog
            };
            return new JObject { ["Status"] = 0, ["Object"] = new JArray(item).ToString(Newtonsoft.Json.Formatting.None) }.ToString();
        }

        private static string BkavDetail(string guid, int statusId, string no)
        {
            var o = new JObject { ["Invoice"] = new JObject { ["InvoiceGUID"] = guid, ["InvoiceForm"] = "1", ["InvoiceSerial"] = "C26MAA", ["InvoiceNo"] = no, ["InvoiceStatusID"] = statusId } };
            return new JObject { ["Status"] = 0, ["Object"] = o.ToString(Newtonsoft.Json.Formatting.None) }.ToString();
        }

        private static string BkavTax(int bk, int tax, string code, string err)
        {
            var o = new JObject { ["BkavStatus"] = bk, ["TaxStatus"] = tax, ["TaxAuthorityCode"] = code ?? "", ["ErrorContent"] = err ?? "" };
            return new JObject { ["Status"] = 0, ["Object"] = new JArray(o) }.ToString();
        }

        private static void EInvoiceBkavTests()
        {
            var oldTransport = EInvoiceProviderShared.Transport;
            bool oldTest = EInvoiceProviderRegistry.TestServer;
            var p = new BkavEInvoiceProvider();
            var messages = new StringBuilder();
            try
            {
                EInvoiceProviderRegistry.TestServer = false;

                // 1. Mã hóa hai chiều
                var fake = new BkavFake();
                const string sample = "{\"ItemName\":\"Trà sữa trân châu đường đen\"}";
                Check("Bkav §1 Mã hóa rồi giải mã bằng Key/IV giả ra đúng JSON (giữ dấu tiếng Việt)",
                    BkavCrypto.Decrypt(BkavCrypto.Encrypt(sample, fake.Key, fake.Iv), fake.Key, fake.Iv) == sample);

                // 2. Dựng hóa đơn + luồng tạo → ký 205 → tra 800/850
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply(BkavCmdCreate, BkavCreated("K1-1", "g-1", 0, ""));
                fake.Reply(800, BkavDetail("g-1", 2, "123"));
                fake.Reply(850, BkavTax(2, 33, "M1-26-BKAV-1", null));
                EInvoiceCallResult ok = p.Issue(BkavConfig(fake), VnptSampleDoc("K1-1", false));
                messages.Append(ok.Message);
                JObject item = (JObject)((JArray)fake.Objects[BkavCmdCreate])[0];
                JArray lines = (JArray)item["ListInvoiceDetailsWS"];
                decimal sum = 0m;
                foreach (JToken l in lines)
                    sum += (decimal)l["Amount"] + (decimal)l["TaxAmount"];
                Check("Bkav §1 Hai dòng 50.000 r=8%: Amount 46296, TaxAmount 3704, TaxRateID 9; tổng 100000",
                    lines.Count == 2 && (decimal)lines[0]["Amount"] == 46296m && (decimal)lines[1]["TaxAmount"] == 3704m
                    && (int)lines[0]["TaxRateID"] == 9 && sum == 100000m, lines.ToString());
                Check("Bkav §1 PartnerInvoiceStringID = khóa chống trùng, InvoiceNo 0, Mẫu số/Ký hiệu từ ô cấu hình",
                    (string)item["PartnerInvoiceStringID"] == "K1-1" && (int)item["Invoice"]["InvoiceNo"] == 0
                    && (string)item["Invoice"]["InvoiceForm"] == "1" && (string)item["Invoice"]["InvoiceSerial"] == "C26MAA");
                Check("Bkav §1 Status 0 → ký 205 theo GUID, tra 800/850; 2 + mã cơ quan thuế → Thành công, có số và MTC",
                    string.Join(",", fake.Cmds) == "110,205,800,850" && (string)fake.Objects[205] == "g-1"
                    && ok.Status == EInvoiceStatus.Succeeded && ok.ProviderInvoiceId == "g-1" && ok.InvoiceNumber == "123"
                    && ok.TaxAuthorityCode == "M1-26-BKAV-1" && ok.LookupCode == "MTCGIA1", string.Join(",", fake.Cmds) + " " + ok.Status + " " + ok.Message);

                // 3. Chiết khấu, phí dịch vụ
                fake = new BkavFake();
                EInvoiceProviderShared.Transport = fake.Send;
                EInvoiceDocument doc = VnptSampleDoc("K2-1", true);
                doc.Lines.Add(new EInvoiceLine { No = 4, Kind = EInvoiceLineKind.Goods, Name = EInvoiceCalculator.ServiceFeeLineName, Quantity = 1m, UnitPrice = 9259m, AmountBeforeTax = 9259m, TaxCode = "8", TaxAmount = 741m, AmountAfterTax = 10000m });
                fake.Reply(BkavCmdCreate, BkavCreated("K2-1", "g-2", 0, ""));
                p.Issue(BkavConfig(fake), doc);
                lines = (JArray)((JArray)fake.Objects[BkavCmdCreate])[0]["ListInvoiceDetailsWS"];
                Check("Bkav §1 Giảm giá tổng → IsDiscount true, số dương; phí dịch vụ → ItemTypeID 3",
                    (bool)lines[2]["IsDiscount"] && (decimal)lines[2]["Amount"] == 9259m && (int)lines[3]["ItemTypeID"] == 3
                    && (int)lines[0]["ItemTypeID"] == 0, lines.ToString());

                // 4. Thay thế
                fake = new BkavFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply(120, BkavCreated("K3-2", "g-3", 0, ""));
                var original = new EInvoiceRecord { DedupKey = "K3-1", TemplateCode = "1", Symbol = "C26MAA", InvoiceNumber = "123" };
                p.Replace(BkavConfig(fake), original, VnptSampleDoc("K3-2", false), "Sửa số lượng");
                JObject inv = (JObject)((JArray)fake.Objects[120])[0]["Invoice"];
                Check("Bkav §1 Thay thế: OriginalInvoiceIdentify [1]_[C26MAA]_[0000123], có Reason, khóa mới",
                    (string)inv["OriginalInvoiceIdentify"] == "[1]_[C26MAA]_[0000123]" && (string)inv["Reason"] == "Sửa số lượng"
                    && (string)((JArray)fake.Objects[120])[0]["PartnerInvoiceStringID"] == "K3-2", inv.ToString());

                // 5. Trùng khóa, lỗi chắc chắn, mất mạng
                fake = new BkavFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply(BkavCmdCreate, BkavCreated("K4-1", null, 1, "Đã tồn tại Hóa đơn có PartnerInvoiceStringID = K4-1"),
                    BkavCreated("K4-2", null, 1, "Sai mã số thuế người mua"), "TIMEOUT");
                fake.Reply(800, BkavDetail("g-4", 2, "88"));
                fake.Reply(850, BkavTax(2, 33, "M1-X", null));
                EInvoiceCallResult dup = p.Issue(BkavConfig(fake), VnptSampleDoc("K4-1", false));
                EInvoiceCallResult bad = p.Issue(BkavConfig(fake), VnptSampleDoc("K4-2", false));
                EInvoiceCallResult lost = p.Issue(BkavConfig(fake), VnptSampleDoc("K4-3", false));
                messages.Append(dup.Message).Append(bad.Message).Append(lost.Message);
                Check("Bkav §1 MessLog \"Đã tồn tại…\" → tra, Thành công; Status 1 khác → Lỗi chắc chắn kèm MessLog; mất mạng → Không rõ",
                    dup.Status == EInvoiceStatus.Succeeded && dup.InvoiceNumber == "88" && (string)fake.Objects[800] == "K4-1"
                    && bad.Kind == EInvoiceCallKind.Failed && bad.Message.Contains("Sai mã số thuế người mua")
                    && lost.Kind == EInvoiceCallKind.Unknown, dup.Status + " | " + bad.Kind + " " + bad.Message + " | " + lost.Kind);

                // 6. Tra cứu
                fake = new BkavFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply(800, BkavDetail("g-5", 11, "0"), "{\"Status\":1,\"Object\":\"Hóa đơn không tồn tại\"}");
                fake.Reply(850, BkavTax(11, 0, null, null));
                EInvoiceCallResult waiting = p.Lookup(BkavConfig(fake), new EInvoiceRecord { DedupKey = "K5-1" });
                EInvoiceCallResult none = p.Lookup(BkavConfig(fake), new EInvoiceRecord { DedupKey = "K5-2" });
                Check("Bkav §1 Tra cứu: 11 → Đã tạo; không có hóa đơn → NotFound",
                    waiting.Kind == EInvoiceCallKind.Success && waiting.Status == EInvoiceStatus.Created && none.Kind == EInvoiceCallKind.NotFound,
                    waiting.Status + " | " + none.Kind + " " + none.Message);

                // 7. Token sai, máy thử, bí mật
                var badCfg = BkavConfig(fake);
                badCfg.Settings[UnsupportedEInvoiceProvider.KeyPartnerToken] = "khong-phai-token";
                EInvoiceCallResult badToken = p.TestConnection(badCfg);
                messages.Append(badToken.Message);
                EInvoiceProviderRegistry.TestServer = true;
                fake = new BkavFake();
                EInvoiceProviderShared.Transport = fake.Send;
                var testFields = p.Fields;
                p.Lookup(BkavConfig(fake), new EInvoiceRecord { DedupKey = "K6-1" });
                EInvoiceProviderRegistry.TestServer = false;
                Check("Bkav §1 PartnerToken sai dạng → báo \"PartnerToken không đúng\"; cờ máy thử → gọi wsdemo, có ô URL máy thử",
                    badToken.Kind == EInvoiceCallKind.Failed && badToken.Message.Contains("PartnerToken không đúng")
                    && fake.LastUrl != null && fake.LastUrl.StartsWith("https://wsdemo.ehoadon.vn/", StringComparison.Ordinal)
                    && testFields.Count == p.Fields.Count + 1, badToken.Message + " | " + fake.LastUrl);
                string all = messages.ToString();
                Check("Bkav §1 Thông báo không chứa PartnerGUID, PartnerToken, CommandData",
                    all.IndexOf(BkavFakeGuid, StringComparison.Ordinal) < 0 && all.IndexOf(new BkavFake().Token, StringComparison.Ordinal) < 0
                    && all.IndexOf("CommandData", StringComparison.Ordinal) < 0);
            }
            catch (Exception ex)
            {
                Check("Bkav selftest không văng lỗi", false, ex.ToString());
            }
            finally
            {
                EInvoiceProviderShared.Transport = oldTransport;
                EInvoiceProviderRegistry.TestServer = oldTest;
            }
        }

        private const int BkavCmdCreate = 110;
    }
}
