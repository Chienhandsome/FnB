using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Cấu hình Order từ xa lưu cục bộ trên máy quầy (docs/specs/order-tu-xa/ky-thuat-va-mang.md §3, §7).
    /// Không ghi vào DATA.FDB, không đưa vào sao lưu CSDL.
    /// </summary>
    public sealed class RemoteOrderSettings
    {
        /// <summary>Dải cổng của Kivaro FnB (KV §1): cổng đầu là mặc định, bận thì thử tiếp trong dải.</summary>
        public const int DefaultPort = AppBrand.FirstPort;
        public const int LastDefaultPort = AppBrand.LastPort;
        public const int AccessKeyLength = 16;

        // 32 ký tự không gây nhầm lẫn (không có 0/O/1/l/I); lũy thừa của 2 nên chọn ngẫu nhiên đều không lệch modulo.
        private const string AccessKeyAlphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

        public bool Enabled { get; set; }
        public int Port { get; set; }
        /// <summary>IPv4 được chọn từ danh sách card mạng; rỗng = tự chọn card có default gateway.</summary>
        public string SelectedIp { get; set; }
        /// <summary>IP hoặc tên máy nhập tay (ưu tiên hơn SelectedIp, dùng khi port-forward qua router).</summary>
        public string ManualHost { get; set; }
        /// <summary>Mã kết nối 16 ký tự gắn trong URL QR (?k=...).</summary>
        public string AccessKey { get; set; }
        /// <summary>Khóa truy cập riêng 16 ký tự cho màn hình bếp KDS (/kds/?k=...).</summary>
        public string KdsAccessKey { get; set; }

        public RemoteOrderSettings()
        {
            Port = DefaultPort;
            SelectedIp = "";
            ManualHost = "";
            AccessKey = "";
            KdsAccessKey = "";
        }

        public RemoteOrderSettings Clone()
        {
            return new RemoteOrderSettings
            {
                Enabled = Enabled,
                Port = NormalizePort(Port),
                SelectedIp = (SelectedIp ?? "").Trim(),
                ManualHost = (ManualHost ?? "").Trim(),
                AccessKey = (AccessKey ?? "").Trim(),
                KdsAccessKey = (KdsAccessKey ?? "").Trim()
            };
        }

        /// <summary>Sinh mã kết nối mới nếu chưa có; trả true nếu vừa sinh mới.</summary>
        public bool EnsureAccessKey()
        {
            if (!string.IsNullOrWhiteSpace(AccessKey))
                return false;
            AccessKey = GenerateAccessKey();
            return true;
        }

        /// <summary>Sinh khóa KDS mới nếu chưa có; trả true nếu vừa sinh mới. Không đụng AccessKey của Order từ xa.</summary>
        public bool EnsureKdsAccessKey()
        {
            if (!string.IsNullOrWhiteSpace(KdsAccessKey))
                return false;
            KdsAccessKey = GenerateAccessKey();
            return true;
        }

        public string ResolveHost(string autoDetectedIp)
        {
            string manual = (ManualHost ?? "").Trim();
            if (manual.Length > 0)
                return manual;
            string selected = (SelectedIp ?? "").Trim();
            if (selected.Length > 0)
                return selected;
            return (autoDetectedIp ?? "").Trim();
        }

        public string BuildBaseUrl(string autoDetectedIp)
        {
            string host = ResolveHost(autoDetectedIp);
            if (host.Length == 0)
                return "";
            return "http://" + host + ":" + NormalizePort(Port);
        }

        public string BuildQrUrl(string autoDetectedIp)
        {
            string baseUrl = BuildBaseUrl(autoDetectedIp);
            if (baseUrl.Length == 0)
                return "";
            string key = (AccessKey ?? "").Trim();
            return key.Length > 0 ? baseUrl + "/?k=" + key : baseUrl + "/";
        }

        public string BuildKdsUrl(string autoDetectedIp)
        {
            string baseUrl = BuildBaseUrl(autoDetectedIp);
            if (baseUrl.Length == 0)
                return "";
            string key = (KdsAccessKey ?? "").Trim();
            return key.Length > 0 ? baseUrl + "/kds/?k=" + key : baseUrl + "/kds/";
        }

        public string BuildLocalKdsUrl()
        {
            string baseUrl = "http://localhost:" + NormalizePort(Port);
            string key = (KdsAccessKey ?? "").Trim();
            return key.Length > 0 ? baseUrl + "/kds/?k=" + key : baseUrl + "/kds/";
        }

        public static int NormalizePort(int port)
        {
            return port >= 1 && port <= 65535 ? port : DefaultPort;
        }

        public static bool IsDefaultRange(int port)
        {
            return port >= DefaultPort && port <= LastDefaultPort;
        }

        /// <summary>Các cổng thử lần lượt: cổng đã lưu, rồi phần còn lại của dải. Cổng người dùng tự đặt ngoài dải thì chỉ dùng cổng đó.</summary>
        public static IEnumerable<int> CandidatePorts(int port)
        {
            yield return port;
            if (!IsDefaultRange(port))
                yield break;
            for (int p = port + 1; p <= LastDefaultPort; p++)
                yield return p;
            for (int p = DefaultPort; p < port; p++)
                yield return p;
        }

        public static string GenerateAccessKey()
        {
            var bytes = new byte[AccessKeyLength];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            var chars = new char[AccessKeyLength];
            for (int i = 0; i < AccessKeyLength; i++)
                chars[i] = AccessKeyAlphabet[bytes[i] & 0x1F];
            return new string(chars);
        }
    }

    /// <summary>
    /// Kho lưu file remote-order.dat cạnh exe (bám cách lưu key=value UTF-8 của kitchen-printers.dat).
    /// </summary>
    public sealed class RemoteOrderSettingsStore
    {
        public const string DefaultFileName = "remote-order.dat";

        private readonly string _filePath;

        public RemoteOrderSettingsStore(string filePath = null)
        {
            _filePath = !string.IsNullOrWhiteSpace(filePath)
                ? filePath
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DefaultFileName);
        }

        public string FilePath
        {
            get { return _filePath; }
        }

        public RemoteOrderSettings Load()
        {
            var settings = new RemoteOrderSettings();
            try
            {
                if (!File.Exists(_filePath))
                    return settings;
                string[] lines = File.ReadAllLines(_filePath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrWhiteSpace(line))
                        continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                        continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    ApplyEntry(settings, k, v);
                }
            }
            catch
            {
                return new RemoteOrderSettings();
            }
            settings.Port = RemoteOrderSettings.NormalizePort(settings.Port);
            return settings;
        }

        public void Save(RemoteOrderSettings settings)
        {
            RemoteOrderSettings s = settings == null ? new RemoteOrderSettings() : settings.Clone();
            string dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            var lines = new List<string>
            {
                "Enabled=" + (s.Enabled ? "1" : "0"),
                "Port=" + s.Port.ToString(CultureInfo.InvariantCulture),
                "SelectedIp=" + s.SelectedIp,
                "ManualHost=" + s.ManualHost,
                "AccessKey=" + s.AccessKey,
                "KdsAccessKey=" + s.KdsAccessKey
            };
            File.WriteAllLines(_filePath, lines.ToArray(), new UTF8Encoding(false));
        }

        private static void ApplyEntry(RemoteOrderSettings s, string key, string value)
        {
            if (string.Equals(key, "Enabled", StringComparison.OrdinalIgnoreCase))
            {
                s.Enabled = value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
            }
            else if (string.Equals(key, "Port", StringComparison.OrdinalIgnoreCase))
            {
                int port;
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out port))
                    s.Port = RemoteOrderSettings.NormalizePort(port);
            }
            else if (string.Equals(key, "SelectedIp", StringComparison.OrdinalIgnoreCase))
            {
                s.SelectedIp = value ?? "";
            }
            else if (string.Equals(key, "ManualHost", StringComparison.OrdinalIgnoreCase))
            {
                s.ManualHost = value ?? "";
            }
            else if (string.Equals(key, "AccessKey", StringComparison.OrdinalIgnoreCase))
            {
                s.AccessKey = value ?? "";
            }
            else if (string.Equals(key, "KdsAccessKey", StringComparison.OrdinalIgnoreCase))
            {
                s.KdsAccessKey = value ?? "";
            }
        }
    }
}
