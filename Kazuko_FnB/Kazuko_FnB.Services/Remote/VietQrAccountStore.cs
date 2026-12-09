using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Cấu hình VietQR gắn với một tài khoản ngân hàng (DTAIKHOANNGANHANG.ID).
    /// Lưu ở file vietqr-accounts.dat cạnh DATA.FDB (không đổi cấu trúc DB — spec order-tu-xa Q1).
    /// </summary>
    public sealed class VietQrAccountConfig
    {
        public string AccountId { get; set; }
        /// <summary>Mã ngân hàng NAPAS BIN gồm đúng 6 chữ số (vd: 970436 = Vietcombank).</summary>
        public string Bin { get; set; }
        /// <summary>Số tài khoản nhận (chữ số / chữ cái ASCII, tối đa 19 ký tự).</summary>
        public string AccountNo { get; set; }

        [JsonIgnore]
        public bool IsConfigured
        {
            get { return IsValidBin(Bin) && IsValidAccountNo(AccountNo); }
        }

        public static bool IsValidBin(string bin)
        {
            if (string.IsNullOrWhiteSpace(bin))
                return false;
            string s = bin.Trim();
            if (s.Length != 6)
                return false;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] < '0' || s[i] > '9')
                    return false;
            }
            return true;
        }

        public static bool IsValidAccountNo(string accountNo)
        {
            if (string.IsNullOrWhiteSpace(accountNo))
                return false;
            string s = accountNo.Trim();
            if (s.Length == 0 || s.Length > 19)
                return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool ok = (c >= '0' && c <= '9')
                    || (c >= 'A' && c <= 'Z')
                    || (c >= 'a' && c <= 'z');
                if (!ok)
                    return false;
            }
            return true;
        }
    }

    /// <summary>
    /// Kho đọc/ghi file vietqr-accounts.dat (JSON UTF-8) đặt cùng thư mục với DATA.FDB.
    /// An toàn khi truy cập đồng thời từ luồng UI (tab Từ xa) và các luồng nền HttpListener.
    /// </summary>
    public sealed class VietQrAccountStore
    {
        public const string DefaultFileName = "vietqr-accounts.dat";

        private static readonly object FileLock = new object();
        private readonly string _filePath;

        public VietQrAccountStore(string databasePath)
        {
            _filePath = ResolveFilePath(databasePath);
        }

        public string FilePath
        {
            get { return _filePath; }
        }

        public static string ResolveFilePath(string databasePath)
        {
            if (!string.IsNullOrWhiteSpace(databasePath))
            {
                try
                {
                    string dir = Path.GetDirectoryName(databasePath.Trim());
                    if (!string.IsNullOrEmpty(dir))
                        return Path.Combine(dir, DefaultFileName);
                }
                catch
                {
                }
            }
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DefaultFileName);
        }

        public List<VietQrAccountConfig> Load()
        {
            lock (FileLock)
            {
                try
                {
                    if (!File.Exists(_filePath))
                        return new List<VietQrAccountConfig>();
                    string raw = File.ReadAllText(_filePath, Encoding.UTF8);
                    if (string.IsNullOrWhiteSpace(raw))
                        return new List<VietQrAccountConfig>();
                    List<VietQrAccountConfig> parsed = JsonConvert.DeserializeObject<List<VietQrAccountConfig>>(raw);
                    if (parsed == null)
                        return new List<VietQrAccountConfig>();

                    var result = new List<VietQrAccountConfig>(parsed.Count);
                    for (int i = 0; i < parsed.Count; i++)
                    {
                        VietQrAccountConfig item = parsed[i];
                        if (item == null || string.IsNullOrWhiteSpace(item.AccountId))
                            continue;
                        result.Add(new VietQrAccountConfig
                        {
                            AccountId = item.AccountId.Trim(),
                            Bin = (item.Bin ?? "").Trim(),
                            AccountNo = (item.AccountNo ?? "").Trim()
                        });
                    }
                    return result;
                }
                catch
                {
                    return new List<VietQrAccountConfig>();
                }
            }
        }

        public Dictionary<string, VietQrAccountConfig> LoadMap()
        {
            List<VietQrAccountConfig> list = Load();
            var map = new Dictionary<string, VietQrAccountConfig>(StringComparer.Ordinal);
            for (int i = 0; i < list.Count; i++)
                map[list[i].AccountId] = list[i];
            return map;
        }

        public VietQrAccountConfig FindConfigured(string accountId)
        {
            if (string.IsNullOrWhiteSpace(accountId))
                return null;
            Dictionary<string, VietQrAccountConfig> map = LoadMap();
            VietQrAccountConfig cfg;
            if (map.TryGetValue(accountId.Trim(), out cfg) && cfg != null && cfg.IsConfigured)
                return cfg;
            return null;
        }

        public void Save(IEnumerable<VietQrAccountConfig> items)
        {
            var normalized = new List<VietQrAccountConfig>();
            if (items != null)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (VietQrAccountConfig item in items)
                {
                    if (item == null || string.IsNullOrWhiteSpace(item.AccountId))
                        continue;
                    string id = item.AccountId.Trim();
                    string bin = (item.Bin ?? "").Trim();
                    string accNo = (item.AccountNo ?? "").Trim();
                    if (bin.Length == 0 && accNo.Length == 0)
                        continue;
                    if (!seen.Add(id))
                        continue;
                    normalized.Add(new VietQrAccountConfig
                    {
                        AccountId = id,
                        Bin = bin,
                        AccountNo = accNo
                    });
                }
            }

            lock (FileLock)
            {
                string dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                string json = JsonConvert.SerializeObject(normalized, Formatting.Indented);
                File.WriteAllText(_filePath, json, new UTF8Encoding(false));
            }
        }
    }
}
