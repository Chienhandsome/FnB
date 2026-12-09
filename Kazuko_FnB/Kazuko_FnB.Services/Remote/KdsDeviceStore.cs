using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>Thông tin một thiết bị màn hình bếp KDS đã ghép để hiện ở máy quầy (docs/specs/kds/nghiep-vu.md §7).</summary>
    public sealed class KdsDeviceInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Ip { get; set; }
        public string StationId { get; set; }
        public string StationName { get; set; }
        public DateTime PairedAt { get; set; }
        public DateTime LastSeenAt { get; set; }
    }

    /// <summary>
    /// Kho quản lý thiết bị KDS đã ghép (thread-safe, không phụ thuộc HttpListener, đồng hồ truyền vào làm tham số):
    /// - Chỉ lưu băm SHA-256 của token (không bao giờ lưu token thô).
    /// - Lưu danh sách ra file kds-devices.dat cạnh remote-order.dat để mở lại app không phải quét lại QR.
    /// - Chỉ ghi file khi ghép, thu hồi hoặc đổi khóa; lần cuối thấy và trạm đang mở chỉ giữ trong bộ nhớ.
    /// - Tách hoàn toàn khỏi RemoteSessionStore của Order từ xa.
    /// </summary>
    public sealed class KdsDeviceStore
    {
        public const string DefaultFileName = "kds-devices.dat";
        public const string DefaultDeviceName = "Bếp 1";
        private const int TokenByteLength = 32;
        private const int MaxDeviceNameLength = 60;

        private sealed class StoredDevice
        {
            public string Id;
            public string Name;
            public string Ip;
            public string TokenHash;
            public DateTime PairedAt;
            public string StationId;
            public string StationName;
            public DateTime LastSeenAt;
            public DateTime LastNotifiedAt;
        }

        private readonly object _sync = new object();
        private readonly string _filePath;
        private readonly Func<DateTime> _clock;
        private readonly Dictionary<string, StoredDevice> _byId =
            new Dictionary<string, StoredDevice>(StringComparer.Ordinal);
        private readonly Dictionary<string, StoredDevice> _byHash =
            new Dictionary<string, StoredDevice>(StringComparer.Ordinal);

        public event EventHandler DevicesChanged;

        public KdsDeviceStore(string filePath = null, Func<DateTime> clock = null)
        {
            _filePath = !string.IsNullOrWhiteSpace(filePath)
                ? filePath
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DefaultFileName);
            _clock = clock ?? (() => DateTime.Now);
            LoadFromDisk();
        }

        public string FilePath
        {
            get { return _filePath; }
        }

        /// <summary>Ghép thiết bị KDS mới: sinh token ngẫu nhiên, lưu băm SHA-256 ra đĩa và trả token thô một lần duy nhất.</summary>
        public KdsDeviceInfo Pair(string name, string ip, out string rawToken)
        {
            DateTime now = _clock();
            rawToken = GenerateTokenHex();
            string tokenHash = ComputeTokenHash(rawToken);
            var rec = new StoredDevice
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = NormalizeDeviceName(name),
                Ip = (ip ?? "").Trim(),
                TokenHash = tokenHash,
                PairedAt = now,
                StationId = "",
                StationName = "",
                LastSeenAt = now,
                LastNotifiedAt = now
            };

            KdsDeviceInfo snapshot;
            lock (_sync)
            {
                _byId[rec.Id] = rec;
                _byHash[rec.TokenHash] = rec;
                SaveToDiskLocked();
                snapshot = ToInfo(rec);
            }
            RaiseDevicesChanged();
            return snapshot;
        }

        /// <summary>Xác thực token thô qua băm SHA-256 và so sánh thời gian hằng.</summary>
        public bool TryAuthenticate(string rawToken, out KdsDeviceInfo device)
        {
            device = null;
            if (string.IsNullOrWhiteSpace(rawToken))
                return false;

            string hash = ComputeTokenHash(rawToken.Trim());
            if (hash.Length == 0)
                return false;

            lock (_sync)
            {
                StoredDevice found;
                if (!_byHash.TryGetValue(hash, out found))
                    return false;
                if (!RemoteSessionStore.ConstantTimeEquals(found.TokenHash, hash))
                    return false;
                device = ToInfo(found);
                return true;
            }
        }

        /// <summary>Ghi nhận trạm đang mở, IP và lần cuối thấy của thiết bị (chỉ trong bộ nhớ, không ghi file).</summary>
        public void RecordActivity(string deviceId, string ip, string stationId, string stationName)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                return;

            DateTime now = _clock();
            bool shouldNotify = false;
            lock (_sync)
            {
                StoredDevice rec;
                if (!_byId.TryGetValue(deviceId.Trim(), out rec))
                    return;

                string nextIp = (ip ?? "").Trim();
                if (nextIp.Length > 0 && !string.Equals(rec.Ip ?? "", nextIp, StringComparison.Ordinal))
                {
                    rec.Ip = nextIp;
                    shouldNotify = true;
                }

                if (stationId != null)
                {
                    string sid = stationId.Trim();
                    string sname = (stationName ?? "").Trim();
                    if (!string.Equals(rec.StationId ?? "", sid, StringComparison.Ordinal)
                        || !string.Equals(rec.StationName ?? "", sname, StringComparison.Ordinal))
                    {
                        rec.StationId = sid;
                        rec.StationName = sname;
                        shouldNotify = true;
                    }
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

        /// <summary>Thu hồi một thiết bị KDS: xóa khỏi bộ nhớ và ghi lại kds-devices.dat.</summary>
        public bool Revoke(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                return false;

            bool removed = false;
            lock (_sync)
            {
                StoredDevice rec;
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

        /// <summary>Xóa toàn bộ thiết bị KDS (khi đổi khóa KDS) và ghi lại kds-devices.dat.</summary>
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

        public List<KdsDeviceInfo> ListDevices()
        {
            var result = new List<KdsDeviceInfo>();
            lock (_sync)
            {
                foreach (StoredDevice rec in _byId.Values)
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
                byte[] bytes = Encoding.UTF8.GetBytes(rawToken);
                byte[] hash = sha.ComputeHash(bytes);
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
                    if (!File.Exists(_filePath))
                        return;
                    string raw = File.ReadAllText(_filePath, Encoding.UTF8);
                    if (string.IsNullOrWhiteSpace(raw))
                        return;
                    JArray arr = JArray.Parse(raw);
                    for (int i = 0; i < arr.Count; i++)
                    {
                        var obj = arr[i] as JObject;
                        if (obj == null)
                            continue;
                        string id = ((string)obj["id"] ?? "").Trim();
                        string hash = ((string)obj["tokenHash"] ?? "").Trim();
                        if (id.Length == 0 || hash.Length == 0)
                            continue;

                        DateTime pairedAt;
                        string pairedText = (string)obj["pairedAt"] ?? "";
                        if (!DateTime.TryParse(pairedText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out pairedAt))
                            pairedAt = DateTime.MinValue;

                        var rec = new StoredDevice
                        {
                            Id = id,
                            Name = NormalizeDeviceName((string)obj["name"]),
                            Ip = ((string)obj["ip"] ?? "").Trim(),
                            TokenHash = hash,
                            PairedAt = pairedAt,
                            StationId = "",
                            StationName = "",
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
                string dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                var arr = new JArray();
                foreach (StoredDevice rec in _byId.Values)
                {
                    var obj = new JObject
                    {
                        ["id"] = rec.Id ?? "",
                        ["name"] = rec.Name ?? DefaultDeviceName,
                        ["ip"] = rec.Ip ?? "",
                        ["tokenHash"] = rec.TokenHash ?? "",
                        ["pairedAt"] = rec.PairedAt == DateTime.MinValue
                            ? ""
                            : rec.PairedAt.ToString("O", CultureInfo.InvariantCulture)
                    };
                    arr.Add(obj);
                }

                File.WriteAllText(_filePath, arr.ToString(Formatting.Indented), new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        private static KdsDeviceInfo ToInfo(StoredDevice rec)
        {
            return new KdsDeviceInfo
            {
                Id = rec.Id ?? "",
                Name = rec.Name ?? DefaultDeviceName,
                Ip = rec.Ip ?? "",
                StationId = rec.StationId ?? "",
                StationName = rec.StationName ?? "",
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
