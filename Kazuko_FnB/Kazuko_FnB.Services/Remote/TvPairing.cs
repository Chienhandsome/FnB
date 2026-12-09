using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Services.Tv;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>Phiếu mã ghép 1 lần cho một TV (hết hạn sau 15 phút, chỉ giữ trong bộ nhớ máy chủ).</summary>
    public sealed class TvPairCodeTicket
    {
        public string Code { get; set; }
        public string DeviceId { get; set; }
        public string ServerIp { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }

        public TvPairCodeTicket Clone()
        {
            return new TvPairCodeTicket
            {
                Code = Code ?? "",
                DeviceId = DeviceId ?? "",
                ServerIp = ServerIp ?? "",
                CreatedAt = CreatedAt,
                ExpiresAt = ExpiresAt
            };
        }
    }

    /// <summary>Kết quả so sánh IP LAN hiện tại của máy quầy với IP lúc ghép của các TV.</summary>
    public sealed class TvIpMismatchResult
    {
        public bool HasMismatch { get; set; }
        public string OldIp { get; set; }
        public string CurrentIp { get; set; }
        public List<string> AffectedDeviceNames { get; private set; }

        public TvIpMismatchResult()
        {
            OldIp = "";
            CurrentIp = "";
            AffectedDeviceNames = new List<string>();
        }
    }

    /// <summary>
    /// Quản lý mã ghép 1 lần (hết hạn 15 phút, mỗi TV tối đa 1 mã còn hiệu lực) và hàm tạo/băm token TV.
    /// Thời gian hiện tại truyền vào qua tham số (hoặc đồng hồ tiêm vào) để dễ kiểm chứng thuần.
    /// </summary>
    public sealed class TvPairingManager
    {
        public static readonly TimeSpan PairCodeLifetime = TimeSpan.FromMinutes(15);
        private const int TokenByteLength = 32;
        private const int PairCodeLength = 16;
        private const string PairCodeAlphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

        private readonly object _sync = new object();
        private readonly Dictionary<string, TvPairCodeTicket> _byCode =
            new Dictionary<string, TvPairCodeTicket>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _codeByDeviceId =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public TvPairCodeTicket CreatePairCode(string deviceId, string serverIp, DateTime now)
        {
            string cleanDeviceId = (deviceId ?? "").Trim();
            if (cleanDeviceId.Length == 0)
                throw new ArgumentException("Thiếu mã TV.", "deviceId");

            string cleanIp = (serverIp ?? "").Trim();
            string code = GeneratePairCode();
            var ticket = new TvPairCodeTicket
            {
                Code = code,
                DeviceId = cleanDeviceId,
                ServerIp = cleanIp,
                CreatedAt = now,
                ExpiresAt = now.Add(PairCodeLifetime)
            };

            lock (_sync)
            {
                PruneExpiredLocked(now);
                RemoveByDeviceLocked(cleanDeviceId);
                _byCode[code] = ticket;
                _codeByDeviceId[cleanDeviceId] = code;
            }
            return ticket.Clone();
        }

        /// <summary>
        /// Kiểm tra và tiêu thụ mã ghép 1 lần tại thời điểm <paramref name="now"/>.
        /// Trả true nếu mã tồn tại và chưa hết hạn; mã bị xóa ngay dù đúng hay hết hạn.
        /// </summary>
        public bool ConsumePairCode(string code, DateTime now, out TvPairCodeTicket ticket)
        {
            ticket = null;
            string cleanCode = (code ?? "").Trim();
            if (cleanCode.Length == 0)
                return false;

            lock (_sync)
            {
                PruneExpiredLocked(now);
                TvPairCodeTicket found;
                if (!_byCode.TryGetValue(cleanCode, out found))
                    return false;

                _byCode.Remove(found.Code);
                string mappedCode;
                if (_codeByDeviceId.TryGetValue(found.DeviceId, out mappedCode)
                    && string.Equals(mappedCode, found.Code, StringComparison.OrdinalIgnoreCase))
                {
                    _codeByDeviceId.Remove(found.DeviceId);
                }

                if (now > found.ExpiresAt)
                    return false;

                ticket = found.Clone();
                return true;
            }
        }

        public void InvalidateForDevice(string deviceId)
        {
            string cleanId = (deviceId ?? "").Trim();
            if (cleanId.Length == 0)
                return;
            lock (_sync)
            {
                RemoveByDeviceLocked(cleanId);
            }
        }

        public void Clear()
        {
            lock (_sync)
            {
                _byCode.Clear();
                _codeByDeviceId.Clear();
            }
        }

        public static string GenerateRawToken()
        {
            var bytes = new byte[TokenByteLength];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            return ToHex(bytes);
        }

        public static string GeneratePairCode()
        {
            var bytes = new byte[PairCodeLength];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            var chars = new char[PairCodeLength];
            for (int i = 0; i < PairCodeLength; i++)
                chars[i] = PairCodeAlphabet[bytes[i] & 0x1F];
            return new string(chars);
        }

        public static string ComputeTokenHash(string rawToken)
        {
            if (string.IsNullOrWhiteSpace(rawToken))
                return "";
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(rawToken.Trim()));
                return ToHex(hash);
            }
        }

        public static bool VerifyTokenHash(string rawToken, string expectedHash)
        {
            if (string.IsNullOrWhiteSpace(rawToken) || string.IsNullOrWhiteSpace(expectedHash))
                return false;
            string actualHash = ComputeTokenHash(rawToken);
            return RemoteSessionStore.ConstantTimeEquals(actualHash, expectedHash.Trim());
        }

        /// <summary>Tìm TV khớp token thô trong danh sách cấu hình (so bằng hằng thời gian trên băm SHA-256).</summary>
        public static TvDevice FindDeviceByToken(IList<TvDevice> devices, string rawToken)
        {
            if (devices == null || devices.Count == 0 || string.IsNullOrWhiteSpace(rawToken))
                return null;
            string hash = ComputeTokenHash(rawToken);
            if (hash.Length == 0)
                return null;
            for (int i = 0; i < devices.Count; i++)
            {
                TvDevice d = devices[i];
                if (d == null || string.IsNullOrWhiteSpace(d.TokenHash))
                    continue;
                if (RemoteSessionStore.ConstantTimeEquals(d.TokenHash.Trim(), hash))
                    return d;
            }
            return null;
        }

        private void RemoveByDeviceLocked(string deviceId)
        {
            string oldCode;
            if (_codeByDeviceId.TryGetValue(deviceId, out oldCode))
            {
                _codeByDeviceId.Remove(deviceId);
                if (!string.IsNullOrEmpty(oldCode))
                    _byCode.Remove(oldCode);
            }
        }

        private void PruneExpiredLocked(DateTime now)
        {
            if (_byCode.Count == 0)
                return;
            List<TvPairCodeTicket> expired = null;
            foreach (TvPairCodeTicket t in _byCode.Values)
            {
                if (now > t.ExpiresAt)
                {
                    if (expired == null)
                        expired = new List<TvPairCodeTicket>();
                    expired.Add(t);
                }
            }
            if (expired == null)
                return;
            for (int i = 0; i < expired.Count; i++)
            {
                TvPairCodeTicket t = expired[i];
                _byCode.Remove(t.Code);
                string mapped;
                if (_codeByDeviceId.TryGetValue(t.DeviceId, out mapped)
                    && string.Equals(mapped, t.Code, StringComparison.OrdinalIgnoreCase))
                {
                    _codeByDeviceId.Remove(t.DeviceId);
                }
            }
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

    /// <summary>Luật thuần kiểm tra IP máy quầy đổi so với IP lúc ghép của các TV (nghiep-vu.md §5).</summary>
    public static class TvNetworkRules
    {
        public static TvIpMismatchResult CheckPairedIpMismatch(string currentLanIp, IList<TvDevice> devices)
        {
            var result = new TvIpMismatchResult();
            string cur = (currentLanIp ?? "").Trim();
            if (cur.Length == 0 || IsLoopbackHost(cur) || devices == null || devices.Count == 0)
                return result;

            result.CurrentIp = cur;
            for (int i = 0; i < devices.Count; i++)
            {
                TvDevice d = devices[i];
                if (d == null || string.IsNullOrWhiteSpace(d.TokenHash))
                    continue;
                string paired = (d.PairedIp ?? "").Trim();
                if (paired.Length == 0 || IsLoopbackHost(paired))
                    continue;
                if (!string.Equals(paired, cur, StringComparison.OrdinalIgnoreCase))
                {
                    if (!result.HasMismatch)
                    {
                        result.HasMismatch = true;
                        result.OldIp = paired;
                    }
                    result.AffectedDeviceNames.Add(string.IsNullOrWhiteSpace(d.Name) ? d.Id : d.Name);
                }
            }
            return result;
        }

        public static string FormatMismatchWarning(TvIpMismatchResult mismatch)
        {
            if (mismatch == null || !mismatch.HasMismatch)
                return "";
            return "IP máy quầy đã đổi từ " + mismatch.OldIp + " sang " + mismatch.CurrentIp
                + " — TV cần quét lại QR, hoặc đặt IP cố định cho máy quầy";
        }

        private static bool IsLoopbackHost(string host)
        {
            return string.Equals(host, "127.0.0.1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
                || string.Equals(host, "::1", StringComparison.OrdinalIgnoreCase);
        }
    }
}
