using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Services.CustomerDisplay;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>Thông tin thiết bị web màn hình phụ đã ghép để hiện trên lưới ở máy quầy.</summary>
    public sealed class CustomerDisplayDeviceInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Ip { get; set; }
        public DateTime PairedAt { get; set; }
        public DateTime LastSeenAt { get; set; }
    }

    /// <summary>
    /// Kho quản lý thiết bị web màn hình phụ (theo mẫu KdsDeviceStore, lưu bền trong customer-display.dat cạnh DATA.FDB):
    /// - Chỉ lưu băm SHA-256 của token; không bao giờ lưu token thô.
    /// - Tách hoàn toàn khỏi RemoteSessionStore và KdsDeviceStore.
    /// - Lần cuối hỏi chỉ giữ trong bộ nhớ (không ghi đĩa mỗi giây).
    /// </summary>
    public sealed class CustomerDisplayDeviceStore
    {
        public const string DefaultDeviceName = "Màn hình khách";
        private const int TokenByteLength = 32;
        private const int MaxDeviceNameLength = 60;

        private sealed class StoredEntry
        {
            public string Id;
            public string Name;
            public string Ip;
            public string TokenHash;
            public DateTime PairedAt;
            public DateTime LastSeenAt;
            public DateTime LastNotifiedAt;
        }

        private readonly object _sync = new object();
        private readonly Func<DateTime> _clock;
        private CustomerDisplaySettingsStore _settingsStore;
        private string _databasePath = "";

        private readonly Dictionary<string, StoredEntry> _byId =
            new Dictionary<string, StoredEntry>(StringComparer.Ordinal);
        private readonly Dictionary<string, StoredEntry> _byHash =
            new Dictionary<string, StoredEntry>(StringComparer.Ordinal);

        public event EventHandler DevicesChanged;

        public CustomerDisplayDeviceStore(string databasePath = null, Func<DateTime> clock = null)
        {
            _clock = clock ?? (() => DateTime.Now);
            _databasePath = (databasePath ?? "").Trim();
            _settingsStore = new CustomerDisplaySettingsStore(_databasePath);
            LoadFromDisk();
        }

        /// <summary>Chuyển kho sang đường dẫn CSDL mới (khi đăng nhập) và nạp danh sách thiết bị từ customer-display.dat cạnh DATA.FDB.</summary>
        public void SetDatabasePath(string databasePath)
        {
            string nextPath = (databasePath ?? "").Trim();
            bool needReload;
            lock (_sync)
            {
                needReload = !string.Equals(_databasePath, nextPath, StringComparison.OrdinalIgnoreCase);
                if (needReload)
                {
                    _databasePath = nextPath;
                    _settingsStore = new CustomerDisplaySettingsStore(_databasePath);
                }
            }
            if (needReload)
            {
                LoadFromDisk();
                RaiseDevicesChanged();
            }
        }

        public CustomerDisplayDeviceInfo Pair(string name, string ip, out string rawToken)
        {
            DateTime now = _clock();
            rawToken = GenerateTokenHex();
            string hash = ComputeTokenHash(rawToken);
            var rec = new StoredEntry
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = NormalizeDeviceName(name),
                Ip = (ip ?? "").Trim(),
                TokenHash = hash,
                PairedAt = now,
                LastSeenAt = now,
                LastNotifiedAt = now
            };

            CustomerDisplayDeviceInfo info;
            lock (_sync)
            {
                _byId[rec.Id] = rec;
                _byHash[rec.TokenHash] = rec;
                SaveToDiskLocked();
                info = ToInfo(rec);
            }
            RaiseDevicesChanged();
            return info;
        }

        public bool TryAuthenticate(string rawToken, out CustomerDisplayDeviceInfo device)
        {
            device = null;
            if (string.IsNullOrWhiteSpace(rawToken))
                return false;

            string hash = ComputeTokenHash(rawToken.Trim());
            if (hash.Length == 0)
                return false;

            lock (_sync)
            {
                StoredEntry found;
                if (!_byHash.TryGetValue(hash, out found))
                    return false;
                if (!RemoteSessionStore.ConstantTimeEquals(found.TokenHash, hash))
                    return false;
                device = ToInfo(found);
                return true;
            }
        }

        public void RecordActivity(string deviceId, string ip)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                return;

            DateTime now = _clock();
            bool shouldNotify = false;
            lock (_sync)
            {
                StoredEntry rec;
                if (!_byId.TryGetValue(deviceId.Trim(), out rec))
                    return;

                string nextIp = (ip ?? "").Trim();
                if (nextIp.Length > 0 && !string.Equals(rec.Ip ?? "", nextIp, StringComparison.Ordinal))
                {
                    rec.Ip = nextIp;
                    shouldNotify = true;
                }

                rec.LastSeenAt = now;
                if (rec.LastNotifiedAt == DateTime.MinValue || (now - rec.LastNotifiedAt).TotalSeconds >= 15.0)
                    shouldNotify = true;
                if (shouldNotify)
                    rec.LastNotifiedAt = now;
            }

            if (shouldNotify)
                RaiseDevicesChanged();
        }

        public bool Revoke(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                return false;

            bool removed = false;
            lock (_sync)
            {
                StoredEntry rec;
                if (_byId.TryGetValue(deviceId.Trim(), out rec))
                {
                    _byId.Remove(rec.Id);
                    if (!string.IsNullOrEmpty(rec.TokenHash))
                        _byHash.Remove(rec.TokenHash);
                    SaveToDiskLocked();
                    removed = true;
                }
            }

            if (removed)
                RaiseDevicesChanged();
            return removed;
        }

        public void ClearAll()
        {
            bool hadAny;
            lock (_sync)
            {
                hadAny = _byId.Count > 0;
                _byId.Clear();
                _byHash.Clear();
                SaveToDiskLocked();
            }
            if (hadAny)
                RaiseDevicesChanged();
        }

        public List<CustomerDisplayDeviceInfo> ListDevices()
        {
            var result = new List<CustomerDisplayDeviceInfo>();
            lock (_sync)
            {
                foreach (StoredEntry rec in _byId.Values)
                    result.Add(ToInfo(rec));
            }
            result.Sort((a, b) =>
            {
                int seenCmp = b.LastSeenAt.CompareTo(a.LastSeenAt);
                if (seenCmp != 0)
                    return seenCmp;
                return b.PairedAt.CompareTo(a.PairedAt);
            });
            return result;
        }

        public static string NormalizeDeviceName(string name)
        {
            string trimmed = (name ?? "").Trim();
            if (trimmed.Length == 0)
                return DefaultDeviceName;
            return trimmed.Length <= MaxDeviceNameLength ? trimmed : trimmed.Substring(0, MaxDeviceNameLength);
        }

        public static string ComputeTokenHash(string rawToken)
        {
            if (string.IsNullOrEmpty(rawToken))
                return "";
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(rawToken));
                return ToHex(hash);
            }
        }

        private void LoadFromDisk()
        {
            lock (_sync)
            {
                _byId.Clear();
                _byHash.Clear();
                try
                {
                    CustomerDisplaySettings settings = _settingsStore.Load();
                    if (settings == null || settings.WebDevices == null)
                        return;
                    for (int i = 0; i < settings.WebDevices.Count; i++)
                    {
                        CustomerDisplayStoredDevice d = settings.WebDevices[i];
                        if (d == null || string.IsNullOrWhiteSpace(d.Id) || string.IsNullOrWhiteSpace(d.TokenHash))
                            continue;
                        DateTime pairedAt;
                        if (!DateTime.TryParse(d.PairedAt ?? "", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out pairedAt))
                            pairedAt = DateTime.MinValue;

                        var rec = new StoredEntry
                        {
                            Id = d.Id.Trim(),
                            Name = NormalizeDeviceName(d.Name),
                            Ip = (d.Ip ?? "").Trim(),
                            TokenHash = d.TokenHash.Trim(),
                            PairedAt = pairedAt,
                            LastSeenAt = DateTime.MinValue,
                            LastNotifiedAt = DateTime.MinValue
                        };
                        _byId[rec.Id] = rec;
                        _byHash[rec.TokenHash] = rec;
                    }
                }
                catch
                {
                    _byId.Clear();
                    _byHash.Clear();
                }
            }
        }

        private void SaveToDiskLocked()
        {
            try
            {
                var list = new List<CustomerDisplayStoredDevice>(_byId.Count);
                foreach (StoredEntry rec in _byId.Values)
                {
                    list.Add(new CustomerDisplayStoredDevice
                    {
                        Id = rec.Id ?? "",
                        Name = rec.Name ?? DefaultDeviceName,
                        Ip = rec.Ip ?? "",
                        TokenHash = rec.TokenHash ?? "",
                        PairedAt = rec.PairedAt == DateTime.MinValue
                            ? ""
                            : rec.PairedAt.ToString("O", CultureInfo.InvariantCulture)
                    });
                }
                _settingsStore.SaveDevicesOnly(list);
            }
            catch
            {
            }
        }

        private static CustomerDisplayDeviceInfo ToInfo(StoredEntry rec)
        {
            return new CustomerDisplayDeviceInfo
            {
                Id = rec.Id ?? "",
                Name = rec.Name ?? DefaultDeviceName,
                Ip = rec.Ip ?? "",
                PairedAt = rec.PairedAt,
                LastSeenAt = rec.LastSeenAt
            };
        }

        private void RaiseDevicesChanged()
        {
            EventHandler h = DevicesChanged;
            if (h != null)
            {
                try { h(this, EventArgs.Empty); }
                catch { }
            }
        }

        private static string GenerateTokenHex()
        {
            var bytes = new byte[TokenByteLength];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            return ToHex(bytes);
        }

        private static string ToHex(byte[] bytes)
        {
            const string hex = "0123456789abcdef";
            var chars = new char[bytes.Length * 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                byte b = bytes[i];
                chars[i * 2] = hex[b >> 4];
                chars[i * 2 + 1] = hex[b & 0x0F];
            }
            return new string(chars);
        }
    }
}
