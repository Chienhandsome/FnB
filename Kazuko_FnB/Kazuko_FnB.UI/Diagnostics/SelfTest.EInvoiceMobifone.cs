using System;
using System.Collections.Generic;
using System.Text;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Kết nối MobiFone không cần mạng (docs/specs/hddt-mobifone/nghiem-thu.md §1): dựng body từ hóa đơn mẫu,
    /// đọc phản hồi mẫu qua đường gửi giả. Không có tài khoản, token thật.
    /// </summary>
    public static partial class SelfTest
    {
        private const string MobiFakePassword = "MatKhauMobiGia#4";
        private const string MobiFakeToken = "token-mobi-gia-789";

        private sealed class MobiFake
        {
            public readonly List<string> Urls = new List<string>();
            public readonly Dictionary<string, JObject> Bodies = new Dictionary<string, JObject>();
            public readonly Dictionary<string, Queue<string>> Replies = new Dictionary<string, Queue<string>>();
            public int Logins;
            public string LastAuth;

            public void Reply(string pathPart, params string[] bodies)
            {
                Replies[pathPart] = new Queue<string>(bodies);
            }

            public EInvoiceHttpResponse Send(string method, string url, IDictionary<string, string> headers, string body, string contentType)
            {
                string path = new Uri(url).AbsolutePath;
                Urls.Add(method + " " + url);
                if (body != null)
                    Bodies[path] = JObject.Parse(body);
                if (path == "/api/Account/Login")
                {
                    Logins++;
                    return Ok("{\"token\":\"" + MobiFakeToken + "\",\"ma_dvcs\":\"VP\",\"wb_user_id\":\"u-1\"}");
                }
                string v;
                LastAuth = headers != null && headers.TryGetValue("Authorization", out v) ? v : null;
                foreach (KeyValuePair<string, Queue<string>> kv in Replies)
                {
                    if (path.IndexOf(kv.Key, StringComparison.Ordinal) >= 0 && kv.Value.Count > 0)
                    {
                        string b = kv.Value.Dequeue();
                        if (b == "TIMEOUT")
                            return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Unknown, Error = "Hết giờ (giả)." };
                        if (b == "DENIED")
                            return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Failed, Status = 401, Body = "{\"Message\":\"Authorization has been denied for this request.\"}" };
                        return Ok(b);
                    }
                }
                return Ok("{\"ok\":\"OK\",\"data\":[]}");
            }

            private static EInvoiceHttpResponse Ok(string body)
            {
                return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Success, Status = 200, Body = body, Bytes = Encoding.UTF8.GetBytes(body) };
            }
        }

        private static EInvoiceConnection MobiConfig()
        {
            var c = new EInvoiceConnection
            {
                ProviderCode = MobifoneEInvoiceProvider.ProviderCode, DefaultTaxCode = "8", IsActive = true,
                SymbolId = "dai-ky-hieu-1", Symbol = "C26MAA", TemplateCode = "1"
            };
            c.Settings[UnsupportedEInvoiceProvider.KeyUrl] = "https://0100109106.mobifoneinvoice.vn";
            c.Settings[UnsupportedEInvoiceProvider.KeyUser] = "selftest-mobi";
            c.Settings[UnsupportedEInvoiceProvider.KeyPassword] = MobiFakePassword;
            c.Settings[UnsupportedEInvoiceProvider.KeyTaxCode] = "0100109106";
            return c;
        }

        private static string MobiInvoice(string id, string sdhang, string tthai, string shdon, string mccqthue)
        {
            return new JObject
            {
                ["hdon_id"] = id, ["cctbao_id"] = "dai-ky-hieu-1", ["tthai"] = tthai, ["tthdon"] = 0, ["khieu"] = "1C26MAA",
                ["shdon"] = shdon, ["sdhang"] = sdhang, ["sbmat"] = "SBM" + shdon, ["mccqthue"] = mccqthue
            }.ToString();
        }

        private static void EInvoiceMobifoneTests()
        {
            var oldTransport = EInvoiceProviderShared.Transport;
            Func<decimal, string> oldWords = EInvoiceProviderCommon.AmountWords;
            bool oldTest = EInvoiceProviderRegistry.TestServer;
            var p = new MobifoneEInvoiceProvider();
            var messages = new StringBuilder();
            try
            {
                EInvoiceProviderCommon.AmountWords = No1Lib.Sys.DocSo.ToVndWords;
                EInvoiceProviderRegistry.TestServer = false;
                EInvoiceTokenCache.Clear();

                // 1. Dựng hóa đơn + luồng lưu-ký → GetById
                var fake = new MobiFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply("SaveAndSignHoadon78", "{\"tthai\":\"Đã ký\",\"ok\":true,\"lst_hdon_id_success\":[\"hd-1\"]}");
                fake.Reply("GetById", MobiInvoice("hd-1", "M1-1", "Đã cấp mã", "123", "M1-26-MOBI-1"));
                EInvoiceCallResult ok = p.Issue(MobiConfig(), VnptSampleDoc("M1-1", false));
                messages.Append(ok.Message);
                JObject body = fake.Bodies["/api/Invoice68/SaveAndSignHoadon78"];
                JObject inv = (JObject)body["data"][0];
                JArray lines = (JArray)inv["details"][0]["data"];
                Check("Mobi §1 Hai dòng 50.000 r=8%: thtien 46296, tthue 3704; tgtttbso 100000; type_cmd 206; is_hdcma 1",
                    lines.Count == 2 && (decimal)lines[0]["thtien"] == 46296m && (decimal)lines[1]["tthue"] == 3704m
                    && (decimal)inv["tgtttbso"] == 100000m && (string)body["type_cmd"] == "206" && (int)inv["is_hdcma"] == 1
                    && (string)lines[0]["tsuat"] == "8", body.ToString());
                Check("Mobi §1 sdhang = khóa, nlap yyyy-MM-dd, cctbao_id = ID dải đã chọn; certSerial trống → không gửi cer_serial",
                    (string)inv["sdhang"] == "M1-1" && (string)inv["nlap"] == "2026-12-05" && (string)inv["cctbao_id"] == "dai-ky-hieu-1"
                    && body["cer_serial"] == null);
                Check("Mobi §1 Authorization \"Bear token;ma_dvcs\"; POST có tax_code; GET có ?tax_code=",
                    fake.LastAuth == "Bear " + MobiFakeToken + ";VP" && (string)body["tax_code"] == "0100109106"
                    && fake.Urls.Exists(u => u.StartsWith("GET ", StringComparison.Ordinal) && u.Contains("GetById?id=hd-1&tax_code=0100109106")));
                Check("Mobi §1 ok true → lưu hdon_id, GetById có mccqthue → Thành công, số, ký hiệu tách 1/C26MAA",
                    ok.Status == EInvoiceStatus.Succeeded && ok.ProviderInvoiceId == "hd-1" && ok.InvoiceNumber == "123"
                    && ok.TemplateCode == "1" && ok.Symbol == "C26MAA" && ok.TaxAuthorityCode == "M1-26-MOBI-1", ok.Status + " " + ok.Message);

                // 2. Serial chứng thư, lỗi, đăng nhập lại
                fake = new MobiFake();
                EInvoiceProviderShared.Transport = fake.Send;
                EInvoiceTokenCache.Clear();
                EInvoiceConnection withCert = MobiConfig();
                withCert.Settings[MobifoneRequest.KeyCertSerial] = "SERIALGIA02";
                fake.Reply("SaveAndSignHoadon78", "DENIED", "{\"error\":\"Không có dữ liệu ký hiệu hóa đơn.\"}", "TIMEOUT");
                EInvoiceCallResult bad = p.Issue(withCert, VnptSampleDoc("M2-1", false));
                JObject cb = fake.Bodies["/api/Invoice68/SaveAndSignHoadon78"];
                EInvoiceCallResult lost = p.Issue(withCert, VnptSampleDoc("M2-2", false));
                messages.Append(bad.Message).Append(lost.Message);
                Check("Mobi §1 Có certSerial → gửi cer_serial; bị từ chối xác thực → đăng nhập lại 1 lần; \"error\" → Lỗi chắc chắn kèm nội dung; mất mạng → Không rõ",
                    (string)cb["cer_serial"] == "SERIALGIA02" && fake.Logins == 2 && bad.Kind == EInvoiceCallKind.Failed
                    && bad.Message.Contains("Không có dữ liệu ký hiệu hóa đơn") && lost.Kind == EInvoiceCallKind.Unknown,
                    "logins=" + fake.Logins + " " + bad.Kind + " " + bad.Message + " | " + lost.Kind);

                // 3. Thay thế
                fake = new MobiFake();
                EInvoiceProviderShared.Transport = fake.Send;
                fake.Reply("SaveAndSignHoadon78", "{\"tthai\":\"Đã ký\",\"ok\":true,\"lst_hdon_id_success\":[\"hd-3\"]}");
                fake.Reply("GetById", MobiInvoice("hd-3", "M3-2", "Chờ cấp mã", "124", null));
                var original = new EInvoiceRecord { DedupKey = "M3-1", ProviderInvoiceId = "hd-goc", TemplateCode = "1", Symbol = "C26MAA", InvoiceNumber = "123", CreatedAt = new DateTime(2026, 12, 1) };
                EInvoiceCallResult rep = p.Replace(MobiConfig(), original, VnptSampleDoc("M3-2", false), "Sửa số lượng");
                inv = (JObject)fake.Bodies["/api/Invoice68/SaveAndSignHoadon78"]["data"][0];
                Check("Mobi §1 Thay thế: tthdon 2, hdon_id_old, lhdclquan 1, ký hiệu/số/ngày gốc, lý do gchu; chờ mã → Đã tạo",
                    (int)inv["tthdon"] == 2 && (string)inv["hdon_id_old"] == "hd-goc" && (int)inv["lhdclquan"] == 1
                    && (string)inv["khhdclquan"] == "C26MAA" && (string)inv["shdclquan"] == "123" && (string)inv["nlhdclquan"] == "2026-12-01"
                    && (string)inv["gchu"] == "Sửa số lượng" && (string)inv["sdhang"] == "M3-2" && rep.Status == EInvoiceStatus.Created, inv.ToString());

                // 4. Tra theo ngày + sdhang, ký hiệu
                fake = new MobiFake();
                EInvoiceProviderShared.Transport = fake.Send;
                string rows = "{\"ok\":\"OK\",\"data\":[" + MobiInvoice("hd-x", "KHAC-1", "Đã cấp mã", "50", "M1-A") + "," + MobiInvoice("hd-4", "M4-1", "CQT Không cấp mã", "51", null) + "]}";
                fake.Reply("GetHoadonFkey", rows, rows);
                fake.Reply("GetDataReferencesByRefId", "[{\"qlkhsdung_id\":\"d1\",\"khhdon\":\"1C26MAA\"},{\"qlkhsdung_id\":\"d2\",\"khhdon\":\"1C26TAA\"}]");
                EInvoiceCallResult rej = p.Lookup(MobiConfig(), new EInvoiceRecord { DedupKey = "M4-1", CreatedAt = new DateTime(2026, 12, 5) });
                JObject fk = fake.Bodies["/api/Invoice68/GetHoadonFkey"];
                EInvoiceCallResult none = p.Lookup(MobiConfig(), new EInvoiceRecord { DedupKey = "M4-9", CreatedAt = new DateTime(2026, 12, 5) });
                EInvoiceCallResult syms = p.GetSymbols(MobiConfig());
                Check("Mobi §1 Tra theo ngày: lấy đúng dòng sdhang khớp (CQT Không cấp mã → Bị từ chối, lưu hdon_id); không có → NotFound",
                    rej.Status == EInvoiceStatus.Rejected && rej.ProviderInvoiceId == "hd-4" && (string)fk["tu_ngay"] == "2026/12/04"
                    && none.Kind == EInvoiceCallKind.NotFound, rej.Status + " " + rej.ProviderInvoiceId + " | " + none.Kind);
                Check("Mobi §1 Lấy ký hiệu RF00059: chỉ giữ ký hiệu máy tính tiền, ID = qlkhsdung_id",
                    syms.Kind == EInvoiceCallKind.Success && syms.Symbols.Count == 1 && syms.Symbols[0].Id == "d1" && syms.Symbols[0].Symbol == "C26MAA");

                // 5. Máy thử và bí mật
                EInvoiceProviderRegistry.TestServer = true;
                var testFields = p.Fields;
                EInvoiceProviderRegistry.TestServer = false;
                string all = messages.ToString();
                Check("Mobi §1 Cờ máy thử thêm ô URL máy thử; thông báo không chứa mật khẩu, token",
                    testFields.Count == p.Fields.Count + 1 && all.IndexOf(MobiFakePassword, StringComparison.Ordinal) < 0
                    && all.IndexOf(MobiFakeToken, StringComparison.Ordinal) < 0);
            }
            catch (Exception ex)
            {
                Check("MobiFone selftest không văng lỗi", false, ex.ToString());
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
