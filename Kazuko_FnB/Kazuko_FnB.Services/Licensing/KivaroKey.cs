// Phần khóa key dùng chung cho mọi phần mềm Kivaro. Rút gọn từ Kivaro Bán hàng, cùng cách hoạt động.
// Dùng Newtonsoft.Json thay JavaScriptSerializer (DateParseHandling.None); ghi tệp qua tệp tạm + khóa liên tiến trình.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    public sealed class KeyInfo
    {
        public bool Valid;
        /// <summary>Khóa hẳn, KHÔNG được quay về dùng thử (bị khóa từ xa, mất mạng quá hạn, ngày máy sai).</summary>
        public bool Locked;
        public string Reason = "";
        public string Customer = "";
        public DateTime? ExpiresUtc;
        /// <summary>Dòng features trong key: "GOI,KHO,...". Trống hoặc không có chữ GOI = đủ chức năng.</summary>
        public string Features = "";

        /// <summary>Key có ghi gói (chữ GOI).</summary>
        public bool IsPackaged { get { return Lists("GOI"); } }

        /// <summary>Gói có phần này không. Có chữ GOI thì chỉ dùng các phần được ghi.</summary>
        public bool Allows(string part)
        {
            return !IsPackaged || Lists(part);
        }

        private bool Lists(string code)
        {
            return ("," + (Features ?? "").Replace(" ", "") + ",").IndexOf("," + code + ",", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Số máy con được dùng chung dữ liệu với máy này; key không ghi thì 0.</summary>
        public int Clients;
    }

    public sealed class ServerReply
    {
        public bool Ok;
        /// <summary>PENDING, ACTIVE, EXPIRED, REVOKED, UNKNOWN.</summary>
        public string Status = "";
        /// <summary>Câu hiện cho khách khi Ok = false.</summary>
        public string Message = "";
    }

    public sealed class KivaroKey
    {
        private const string Server = "https://admin.kivarosoft.tech";
        /// <summary>Khóa công khai của máy chủ: chỉ kiểm được chữ ký, không tạo được key. Không cần giấu.</summary>
        private const string PublicKey = "<RSAKeyValue><Modulus>vaA1OiULgjUNGXpx4zwH+uoQ3xboV7SYEqoprorpn2lVAyW6JUhn1bS2+uM2CNuYrVt29MDHvM7j75aJldptaA8xPb8mhm6xCRY6tBTozqS2aV2+v/0UeAmG8NsfWPb3PB9kRSU744SGq6EnrO+X8zRXeaS3RGMVElPI+uvM4vkZx2vk+3ZNmw4tAFl4A0vksn5cV5NjYKFbf47/oNTI9S1tGAcQx7V5vahKqF4avuEJ9QagD4Znvq41R9VEfwasODhm2ZRgOjhisaR+PYqcjP4IXuxT8m6nrlyq/XL0c3mJSrONU7E9vOvZ+iG+b2ytcaByO62drDrHihIC+0AKkQ==</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
        private const string NoNet = "Chưa kết nối được tới Kivaro. Kiểm tra mạng rồi thử lại.";
        private const int MutexTimeoutMs = 3000;

        private readonly string _product, _name, _version, _dir, _mutexName;
        private readonly object _gate = new object();

        /// <param name="product">KIVARO-FNB, KIVARO-BIDA hoặc KIVARO-KARAOKE</param>
        /// <param name="name">Tên hiện cho khách, ví dụ "Kivaro FnB"</param>
        /// <param name="dataDir">Thư mục dữ liệu chung, ví dụ C:\ProgramData\Kivaro FnB. Người dùng Windows thường phải ghi được.</param>
        public KivaroKey(string product, string name, string version, string dataDir)
        {
            _product = product;
            _name = name;
            _version = version;
            _dir = dataDir;
            _mutexName = BuildMutexName(dataDir);
        }

        private string KeyFile { get { return Path.Combine(_dir, "kivaro.lic"); } }
        private string StateFile { get { return Path.Combine(_dir, "kivaro-online.json"); } }

        // Chỉ bản Debug đổi được máy chủ và khóa, để thử không gửi gì lên máy chủ thật.
        private static string Dev(string name, string real)
        {
#if DEBUG
            var v = Environment.GetEnvironmentVariable(name);
            if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
#endif
            return real;
        }

        // ---------- mã máy ----------
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool GetVolumeInformation(string root, StringBuilder name, int nameSize, out uint serial, out uint maxLen, out uint flags, StringBuilder fs, int fsSize);

        public static string MachineCode()
        {
            string guid = "NO-GUID", vol = "NO-VOL";
            try { using (var h = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (var k = h.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography")) guid = (k == null ? null : k.GetValue("MachineGuid") as string) ?? guid; } catch { }
            try { uint s, a, b; if (GetVolumeInformation(Environment.GetFolderPath(Environment.SpecialFolder.System).Substring(0, 3), null, 0, out s, out a, out b, null, 0)) vol = s.ToString("X8"); } catch { }
            return MachineCodeOf(guid, vol);
        }

        public static string MachineCodeOf(string guid, string vol)
        {
            const string abc = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
            byte[] h; using (var sha = SHA256.Create()) h = sha.ComputeHash(Encoding.UTF8.GetBytes("G=" + guid + ";V=" + vol));
            var sb = new StringBuilder("KVR"); int bits = 0, value = 0, n = 0;
            for (int i = 0; i < 10; i++)
            {
                value = ((value << 8) | h[i]) & 0xFFFF; bits += 8;
                while (bits >= 5) { if (n++ % 4 == 0) sb.Append('-'); sb.Append(abc[(value >> (bits - 5)) & 31]); bits -= 5; }
            }
            return sb.ToString();
        }

        // ---------- kiểm key ----------
        /// <summary>Key đang dùng trên máy. Gọi khi mở phần mềm và mỗi lần hỏi máy chủ xong.</summary>
        public KeyInfo Current()
        {
            if (Get("revoked") == "1") return new KeyInfo { Locked = true, Reason = "Key trên máy này đã bị khóa. Dữ liệu của cửa hàng vẫn giữ nguyên." };
            try { return File.Exists(KeyFile) ? Verify(File.ReadAllText(KeyFile, Encoding.UTF8), DateTime.UtcNow, true) : Bad("Chưa có key."); }
            catch (IOException) { return Bad("Không đọc được key trên máy này."); }
            catch (UnauthorizedAccessException) { return Bad("Không đọc được key trên máy này."); }
        }

        private static KeyInfo Bad(string why) { return new KeyInfo { Reason = why }; }

        public KeyInfo Verify(string text, DateTime now, bool installed) { return Verify(text, now, installed, MachineCode(), Dev("KIVARO_KEY_XML", PublicKey)); }

        /// <summary>Kiểm bản sao key của máy khác (máy con kiểm key của máy chủ); không ghi gì trên máy này.</summary>
        public KeyInfo VerifyFor(string text, DateTime now, string machine) { return Verify(text, now, false, machine ?? "", Dev("KIVARO_KEY_XML", PublicKey)); }

        /// <summary>Nguyên văn key trên máy này, để chép cho máy con; không có thì rỗng.</summary>
        public string KeyText()
        {
            try { return File.Exists(KeyFile) ? File.ReadAllText(KeyFile, Encoding.UTF8) : ""; }
            catch (IOException) { return ""; }
            catch (UnauthorizedAccessException) { return ""; }
        }

        public KeyInfo Verify(string text, DateTime now, bool installed, string machine, string publicKeyXml)
        {
            var l = new List<string>();
            foreach (var x in (text ?? "").Split('\n')) { var t = x.Trim().Trim('\uFEFF'); if (t.Length > 0) l.Add(t); }
            if (l.Count < 3 || l[0] != "KIVARO-LICENSE-1") return Bad("Key không đúng. Kiểm tra lại đã chép đủ chưa.");
            byte[] body;
            try
            {
                body = Convert.FromBase64String(l[1]);
                using (var rsa = new RSACryptoServiceProvider())
                {
                    rsa.PersistKeyInCsp = false; rsa.FromXmlString(publicKeyXml);
                    if (!rsa.VerifyData(body, "SHA256", Convert.FromBase64String(l[2]))) return Bad("Key không đúng. Kiểm tra lại đã chép đủ chưa.");
                }
            }
            catch (FormatException) { return Bad("Key không đúng. Kiểm tra lại đã chép đủ chưa."); }

            var f = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var x in Encoding.UTF8.GetString(body).Split('\n')) { int i = x.IndexOf('='); if (i > 0) f[x.Substring(0, i).Trim()] = x.Substring(i + 1).Trim(); }
            if (!string.Equals(Val(f, "product"), _product, StringComparison.OrdinalIgnoreCase)) return Bad("Key này không dành cho " + _name + ".");
            if (!string.Equals(Val(f, "machine"), machine, StringComparison.OrdinalIgnoreCase)) return Bad("Key này được cấp cho máy khác.");
            DateTime? issued = Utc(Val(f, "issued")), expires = Utc(Val(f, "expires"));
            if (issued == null || expires == null) return Bad("Key không đúng. Liên hệ Kivaro để được cấp lại.");

            bool online = !string.Equals(Val(f, "mode"), "MANUAL", StringComparison.OrdinalIgnoreCase);
            if (online)
            {
                var seen = installed ? Seen(issued.Value, now) : issued.Value;
                if (now < seen.AddDays(-1)) return new KeyInfo { Locked = true, Reason = "Ngày giờ trên máy đang sai. Chỉnh lại ngày giờ, nối mạng rồi chờ phần mềm tự mở lại." };
            }
            if (now > expires.Value) return Bad("Key đã hết hạn.");
            if (online)
            {
                int days; if (!int.TryParse(Val(f, "offline"), out days)) days = 30;
                if (now > issued.Value.AddDays(days)) return new KeyInfo { Locked = true, Reason = "Máy đã mất mạng quá " + days + " ngày. Nối mạng rồi chờ phần mềm tự mở lại." };
            }
            int clients; if (!int.TryParse(Val(f, "clients"), NumberStyles.None, CultureInfo.InvariantCulture, out clients)) clients = 0;
            return new KeyInfo { Valid = true, Customer = Val(f, "customer"), ExpiresUtc = expires, Clients = clients, Features = Val(f, "features") };
        }

        /// <summary>Giờ trễ nhất từng thấy kể từ khi nhận key này, để chỉnh lùi ngày máy không kéo dài được key. Key mới thì tính lại.</summary>
        private DateTime Seen(DateTime issued, DateTime now)
        {
            long s; DateTime seen = issued;
            if (Get("seen_key") == issued.Ticks.ToString() && long.TryParse(Get("seen"), out s)) seen = new DateTime(s, DateTimeKind.Utc);
            if (now > seen.AddMinutes(1)) Set(d => { d["seen_key"] = issued.Ticks.ToString(); d["seen"] = now.Ticks.ToString(); });
            return seen;
        }

        private static string Val(Dictionary<string, string> f, string k) { string v; return f.TryGetValue(k, out v) ? v : ""; }

        private static DateTime? Utc(string s)
        {
            DateTime t;
            return DateTime.TryParseExact(s, "yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out t) ? t : (DateTime?)null;
        }

        /// <summary>Cài key: máy chủ gửi về, hoặc khách dán tay.</summary>
        public KeyInfo Install(string text)
        {
            var i = Verify(text, DateTime.UtcNow, false);
            if (!i.Valid) return i;
            try
            {
                string normalized = text.Replace("\r\n", "\n").Trim() + "\n";
                WithFileLock(delegate
                {
                    WriteTextAtomic(KeyFile, normalized);
                    SetUnlocked(d => d["revoked"] = "0");
                });
                return i;
            }
            catch (Exception ex) { if (ex is IOException || ex is UnauthorizedAccessException) return Bad("Không lưu được key trên máy này. Liên hệ Kivaro để được hỗ trợ."); throw; }
        }

        // ---------- hỏi máy chủ (chạy ở luồng nền, không chặn màn bán hàng) ----------
        public bool Registered { get { return Get("registered") == "1"; } }
        /// <summary>Có gì để hỏi máy chủ: đã khai báo, đang có key, hoặc key vừa bị khóa (chờ mở lại).</summary>
        public bool CanCheck { get { return Registered || File.Exists(KeyFile) || Get("revoked") == "1"; } }
        public string Status { get { return Get("status"); } }
        /// <summary>Điều khách đã khai lần trước, để điền sẵn và đổ vào cấu hình cửa hàng.</summary>
        public string Sent(string field) { return Get("sent_" + field); }
        public string ContactPhone { get { return Get("phone"); } }
        public string ContactZalo { get { return Get("zalo"); } }
        public string ContactEmail { get { return Get("email"); } }

        /// <summary>info: tax, shop, address, province, phone (bắt buộc), contact, email, name.</summary>
        public ServerReply Register(IDictionary<string, string> info)
        {
            var b = new Dictionary<string, object>();
            foreach (var x in info) b[x.Key] = x.Value ?? "";
            var r = Call("register", b);
            if (r.Ok) Set(d => { foreach (var x in info) d["sent_" + x.Key] = x.Value ?? ""; });
            return r;
        }

        public ServerReply Check() { return Call("check", new Dictionary<string, object>()); }

        private ServerReply Call(string path, Dictionary<string, object> b)
        {
            b["machine"] = MachineCode(); b["product"] = _product; b["version"] = _version;
            JObject d;
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var q = (HttpWebRequest)WebRequest.Create(Dev("KIVARO_KEY_URL", Server) + "/api/v1/" + path);
                q.Method = "POST"; q.ContentType = "application/json"; q.UserAgent = "Kivaro/1.0"; q.Timeout = q.ReadWriteTimeout = 10000;
                var raw = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(b));
                using (var s = q.GetRequestStream()) s.Write(raw, 0, raw.Length);
                using (var p = q.GetResponse()) d = Read(p);
            }
            catch (WebException ex)
            {
                string m = "";
                if (ex.Response != null) try { using (ex.Response) m = Str(Read(ex.Response), "message"); } catch { }
                return new ServerReply { Message = m.Length > 0 ? m : NoNet };
            }
            catch (Exception) { return new ServerReply { Message = NoNet }; }

            if (d == null) return new ServerReply { Message = NoNet };
            string st = Str(d, "status");
            // mạng quán, nhà mạng có thể trả trang lạ: coi như chưa hỏi được, không đụng key đang có
            if (Array.IndexOf(new[] { "PENDING", "ACTIVE", "EXPIRED", "REVOKED", "UNKNOWN" }, st) < 0) return new ServerReply { Message = NoNet };
            if (st == "ACTIVE") { var i = Install(Str(d, "license")); if (!i.Valid) return new ServerReply { Message = i.Reason }; }
            JObject ct = d["contact"] as JObject;
            Set(s =>
            {
                s["status"] = st; s["revoked"] = st == "REVOKED" ? "1" : "0";
                if (st == "UNKNOWN") s["registered"] = "0"; else if (st != "REVOKED") s["registered"] = "1";
                foreach (var k in new[] { "phone", "zalo", "email" }) s[k] = Str(ct, k);
            });
            if (st == "REVOKED")
            {
                WithFileLock(delegate
                {
                    try { File.Delete(KeyFile); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                });
            }
            return new ServerReply { Ok = true, Status = st };
        }

        /// <summary>Phân tích JSON object với DateParseHandling.None; không phải JSON hoặc không phải object trả null.</summary>
        public static Dictionary<string, string> ParseJsonObject(string json)
        {
            JObject obj = ParseObject(json);
            if (obj == null)
                return null;
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (JProperty prop in obj.Properties())
                map[prop.Name] = TokenToString(prop.Value);
            return map;
        }

        private static JObject ParseObject(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                using (var sr = new StringReader(json))
                using (var jr = new JsonTextReader(sr) { DateParseHandling = DateParseHandling.None })
                {
                    return JToken.ReadFrom(jr) as JObject;
                }
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static JObject Read(WebResponse r)
        {
            using (var s = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                return ParseObject(s.ReadToEnd());
        }

        private static string TokenToString(JToken v)
        {
            if (v == null || v.Type == JTokenType.Null)
                return "";
            return v.Type == JTokenType.String ? (string)v : v.ToString();
        }

        private static string Str(JObject d, string k)
        {
            if (d == null)
                return "";
            JToken v;
            return d.TryGetValue(k, out v) ? TokenToString(v) : "";
        }

        private static string Str(Dictionary<string, string> d, string k)
        {
            string v;
            return d != null && d.TryGetValue(k, out v) && v != null ? v : "";
        }

        // ---------- ghi nhớ trên máy ----------
        private Dictionary<string, string> Load()
        {
            try
            {
                if (File.Exists(StateFile))
                    return ParseJsonObject(File.ReadAllText(StateFile, Encoding.UTF8)) ?? new Dictionary<string, string>(StringComparer.Ordinal);
            }
            catch { }
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        private string Get(string k)
        {
            lock (_gate)
                return Str(Load(), k);
        }

        private void Set(Action<Dictionary<string, string>> change)
        {
            WithFileLock(delegate { SetUnlocked(change); });
        }

        private void SetUnlocked(Action<Dictionary<string, string>> change)
        {
            var d = Load();
            change(d);
            try { WriteTextAtomic(StateFile, JsonConvert.SerializeObject(d)); }
            catch (Exception ex) { if (!(ex is IOException || ex is UnauthorizedAccessException)) throw; }
        }

        private void EnsureDir()
        {
            if (AppPaths.IsDefaultRoot(_dir))
                AppPaths.EnsureDefaultRootDirectory();
            else
                Directory.CreateDirectory(_dir);
        }

        private void WriteTextAtomic(string targetPath, string content)
        {
            EnsureDir();
            string tmp = targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tmp, content, new UTF8Encoding(false));
                if (File.Exists(targetPath))
                {
                    File.Replace(tmp, targetPath, null, true);
                }
                else
                {
                    try
                    {
                        File.Move(tmp, targetPath);
                    }
                    catch (IOException)
                    {
                        if (File.Exists(targetPath))
                            File.Replace(tmp, targetPath, null, true);
                        else
                            throw;
                    }
                }
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }

        private void WithFileLock(Action action)
        {
            lock (_gate)
            {
                Mutex mutex = null;
                bool acquired = false;
                try
                {
                    try { mutex = new Mutex(false, _mutexName); }
                    catch (UnauthorizedAccessException) { mutex = null; }
                    catch (IOException) { mutex = null; }
                    catch (WaitHandleCannotBeOpenedException) { mutex = null; }
                    catch (ArgumentException) { mutex = null; }
                    catch (SecurityException) { mutex = null; }

                    if (mutex != null)
                    {
                        try { acquired = mutex.WaitOne(MutexTimeoutMs); }
                        catch (AbandonedMutexException) { acquired = true; }
                    }

                    action();
                }
                finally
                {
                    if (mutex != null)
                    {
                        if (acquired)
                        {
                            try { mutex.ReleaseMutex(); } catch (ApplicationException) { }
                        }
                        mutex.Dispose();
                    }
                }
            }
        }

        private static string BuildMutexName(string dir)
        {
            string norm;
            try { norm = Path.GetFullPath((dir ?? "").Trim()).TrimEnd('\\').ToUpperInvariant(); }
            catch { norm = (dir ?? "").Trim().ToUpperInvariant(); }
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(norm));
                return @"Local\KivaroFnB_Key_" + BitConverter.ToString(hash, 0, 8).Replace("-", "");
            }
        }
    }
}
