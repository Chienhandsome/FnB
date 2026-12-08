using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>Kết quả lưu đệm cho chống gửi trùng (X-Req-Id).</summary>
    public sealed class RemoteIdempotencyEntry
    {
        public int StatusCode { get; set; }
        public string JsonBody { get; set; }
    }

    /// <summary>Thông tin thiết bị đang kết nối để hiển thị trên lưới tab "Từ xa".</summary>
    public sealed class RemoteDeviceInfo
    {
        public string SessionId { get; set; }
        public string UserName { get; set; }
        public string DisplayName { get; set; }
        public string ClientIp { get; set; }
        public string HeldTable { get; set; }
        public DateTime LastActivityAt { get; set; }
    }

    /// <summary>Một phiên đăng nhập từ điện thoại/iPad, chỉ giữ trong bộ nhớ server.</summary>
    public sealed class RemoteSession
    {
        public string Id { get; set; }
        public string Token { get; set; }
        public UserSession User { get; set; }
        public string ClientIp { get; set; }
        public string HeldTableId { get; set; }
        public string HeldTable { get; set; }
        public string AccessKeySnapshot { get; set; }
        public string CredentialDigest { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime LastActivityAt { get; set; }
        public DateTime LastAccountCheckAt { get; set; }

        internal readonly Dictionary<string, RemoteIdempotencyEntry> IdempotencyMap =
            new Dictionary<string, RemoteIdempotencyEntry>(StringComparer.Ordinal);
        internal readonly Queue<string> IdempotencyOrder = new Queue<string>();
    }

    /// <summary>
    /// Quản lý phiên đăng nhập order từ xa (ky-thuat-va-mang.md §2, §3):
    /// - Mã phiên ngẫu nhiên 32 byte (64 ký tự hex), chỉ lưu trong bộ nhớ.
    /// - Hết hạn sau 12 giờ không thao tác; đổi mã kết nối xóa toàn bộ phiên cũ.
    /// - Nhớ 200 mã lệnh X-Req-Id gần nhất mỗi phiên để chống gửi trùng.
    /// - Phát sự kiện DevicesChanged khi danh sách thiết bị thay đổi.
    /// </summary>
    public sealed class RemoteSessionStore
    {
        public static readonly TimeSpan IdleTimeout = TimeSpan.FromHours(12);
        public const int MaxIdempotencyEntries = 200;
        private const int TokenByteLength = 32;

        private readonly object _sync = new object();
        private readonly Func<DateTime> _clock;
        private readonly Dictionary<string, RemoteSession> _byToken =
            new Dictionary<string, RemoteSession>(StringComparer.Ordinal);
        private readonly Dictionary<string, RemoteSession> _byId =
            new Dictionary<string, RemoteSession>(StringComparer.Ordinal);
        private readonly HashSet<string> _rotatedTokens =
            new HashSet<string>(StringComparer.Ordinal);

        public event EventHandler DevicesChanged;
        public event Action<RemoteSession> SessionRemoved;

        public RemoteSessionStore(Func<DateTime> clock = null)
        {
            _clock = clock ?? (() => DateTime.Now);
        }

        public RemoteSession Create(UserSession user, string clientIp, string accessKey, string credentialDigest = "")
        {
            if (user == null)
                throw new ArgumentNullException("user");

            DateTime now = _clock();
            var session = new RemoteSession
            {
                Id = Guid.NewGuid().ToString("N"),
                Token = GenerateTokenHex(),
                User = user,
                ClientIp = (clientIp ?? "").Trim(),
                HeldTableId = "",
                HeldTable = "",
                AccessKeySnapshot = accessKey ?? "",
                CredentialDigest = credentialDigest ?? "",
                CreatedAt = now,
                LastActivityAt = now,
                LastAccountCheckAt = now
            };

            List<RemoteSession> expired = null;
            lock (_sync)
            {
                expired = PruneExpiredLocked(now);
                _byToken[session.Token] = session;
                _byId[session.Id] = session;
            }
            RaiseSessionsRemoved(expired);
            RaiseDevicesChanged();
            return session;
        }

        public void SetHeldTable(RemoteSession session, string tableId, string tableName)
        {
            if (session == null)
                return;
            string tid = (tableId ?? "").Trim();
            string tname = (tableName ?? "").Trim();
            bool changed;
            lock (_sync)
            {
                changed = !string.Equals(session.HeldTableId ?? "", tid, StringComparison.Ordinal)
                    || !string.Equals(session.HeldTable ?? "", tname, StringComparison.Ordinal);
                session.HeldTableId = tid;
                session.HeldTable = tname;
            }
            if (changed)
                RaiseDevicesChanged();
        }

        public string GetHeldTableId(RemoteSession session)
        {
            if (session == null)
                return "";
            lock (_sync)
            {
                return session.HeldTableId ?? "";
            }
        }

        /// <summary>
        /// Kiểm tra phiên hợp lệ (còn hạn 12 giờ và khớp mã kết nối hiện tại).
        /// Nếu mã kết nối đã đổi, trả keyMismatch = true để client báo quét lại QR.
        /// </summary>
        public RemoteSession TryGetValid(string token, string currentAccessKey, out bool keyMismatch)
        {
            keyMismatch = false;
            if (string.IsNullOrWhiteSpace(token))
                return null;

            DateTime now = _clock();
            bool changed = false;
            RemoteSession found = null;
            RemoteSession removed = null;

            lock (_sync)
            {
                RemoteSession s;
                if (_byToken.TryGetValue(token.Trim(), out s))
                {
                    if (!ConstantTimeEquals(s.AccessKeySnapshot, currentAccessKey))
                    {
                        RemoveLocked(s);
                        removed = s;
                        changed = true;
                        keyMismatch = true;
                    }
                    else if (now - s.LastActivityAt > IdleTimeout)
                    {
                        RemoveLocked(s);
                        removed = s;
                        changed = true;
                    }
                    else
                    {
                        TimeSpan sinceLast = now - s.LastActivityAt;
                        s.LastActivityAt = now;
                        // Cập nhật giờ thao tác trên lưới định kỳ (mỗi >= 15 giây) để không spam sự kiện UI.
                        if (sinceLast.TotalSeconds >= 15.0)
                            changed = true;
                        found = s;
                    }
                }
                else if (_rotatedTokens.Contains(token.Trim()))
                {
                    keyMismatch = true;
                }
            }

            if (removed != null)
                RaiseSessionRemoved(removed);
            if (changed)
                RaiseDevicesChanged();
            return found;
        }

        public bool TryGetIdempotent(RemoteSession session, string reqId, out RemoteIdempotencyEntry entry)
        {
            entry = null;
            if (session == null || string.IsNullOrWhiteSpace(reqId))
                return false;
            string key = reqId.Trim();
            lock (_sync)
            {
                return session.IdempotencyMap.TryGetValue(key, out entry);
            }
        }

        public void StoreIdempotent(RemoteSession session, string reqId, int statusCode, string jsonBody)
        {
            if (session == null || string.IsNullOrWhiteSpace(reqId))
                return;
            string key = reqId.Trim();
            if (key.Length > 128)
                key = key.Substring(0, 128);

            lock (_sync)
            {
                if (!session.IdempotencyMap.ContainsKey(key))
                {
                    while (session.IdempotencyOrder.Count >= MaxIdempotencyEntries)
                    {
                        string oldest = session.IdempotencyOrder.Dequeue();
                        session.IdempotencyMap.Remove(oldest);
                    }
                    session.IdempotencyOrder.Enqueue(key);
                }
                session.IdempotencyMap[key] = new RemoteIdempotencyEntry
                {
                    StatusCode = statusCode,
                    JsonBody = jsonBody ?? ""
                };
            }
        }

        public RemoteSession RevokeByToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return null;
            RemoteSession removed = null;
            lock (_sync)
            {
                RemoteSession s;
                if (_byToken.TryGetValue(token.Trim(), out s))
                {
                    RemoveLocked(s);
                    removed = s;
                }
            }
            if (removed != null)
            {
                RaiseSessionRemoved(removed);
                RaiseDevicesChanged();
            }
            return removed;
        }

        public RemoteSession RevokeById(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
                return null;
            RemoteSession removed = null;
            lock (_sync)
            {
                RemoteSession s;
                if (_byId.TryGetValue(sessionId.Trim(), out s))
                {
                    RemoveLocked(s);
                    removed = s;
                }
            }
            if (removed != null)
            {
                RaiseSessionRemoved(removed);
                RaiseDevicesChanged();
            }
            return removed;
        }

        public void ClearAll(bool markAsKeyRotated = false)
        {
            List<RemoteSession> removed = null;
            lock (_sync)
            {
                if (_byId.Count > 0)
                    removed = new List<RemoteSession>(_byId.Values);
                if (markAsKeyRotated)
                {
                    if (_rotatedTokens.Count > 500)
                        _rotatedTokens.Clear();
                    foreach (string tok in _byToken.Keys)
                        _rotatedTokens.Add(tok);
                }
                else
                {
                    _rotatedTokens.Clear();
                }
                _byToken.Clear();
                _byId.Clear();
            }
            if (removed != null && removed.Count > 0)
            {
                RaiseSessionsRemoved(removed);
                RaiseDevicesChanged();
            }
        }

        public List<RemoteDeviceInfo> ListDevices()
        {
            DateTime now = _clock();
            List<RemoteSession> expired;
            var result = new List<RemoteDeviceInfo>();

            lock (_sync)
            {
                expired = PruneExpiredLocked(now);
                foreach (RemoteSession s in _byId.Values)
                {
                    result.Add(new RemoteDeviceInfo
                    {
                        SessionId = s.Id,
                        UserName = s.User != null ? (s.User.UserName ?? "") : "",
                        DisplayName = s.User != null ? (s.User.DisplayName ?? "") : "",
                        ClientIp = s.ClientIp ?? "",
                        HeldTable = s.HeldTable ?? "",
                        LastActivityAt = s.LastActivityAt
                    });
                }
            }

            result.Sort((a, b) => b.LastActivityAt.CompareTo(a.LastActivityAt));
            if (expired != null && expired.Count > 0)
            {
                RaiseSessionsRemoved(expired);
                RaiseDevicesChanged();
            }
            return result;
        }

        public static bool ConstantTimeEquals(string a, string b)
        {
            string left = a ?? "";
            string right = b ?? "";
            int diff = left.Length ^ right.Length;
            int min = Math.Min(left.Length, right.Length);
            for (int i = 0; i < min; i++)
                diff |= left[i] ^ right[i];
            return diff == 0 && left.Length > 0;
        }

        public static string ComputeCredentialDigest(string userId, string password)
        {
            using (var sha = SHA256.Create())
            {
                byte[] input = Encoding.UTF8.GetBytes((userId ?? "") + "\u001F" + (password ?? ""));
                byte[] hash = sha.ComputeHash(input);
                return ToHex(hash);
            }
        }

        private List<RemoteSession> PruneExpiredLocked(DateTime now)
        {
            List<RemoteSession> expired = null;
            foreach (RemoteSession s in _byId.Values)
            {
                if (now - s.LastActivityAt > IdleTimeout)
                {
                    if (expired == null)
                        expired = new List<RemoteSession>();
                    expired.Add(s);
                }
            }
            if (expired == null)
                return null;
            for (int i = 0; i < expired.Count; i++)
                RemoveLocked(expired[i]);
            return expired;
        }

        private void RaiseSessionsRemoved(List<RemoteSession> sessions)
        {
            if (sessions == null || sessions.Count == 0)
                return;
            for (int i = 0; i < sessions.Count; i++)
                RaiseSessionRemoved(sessions[i]);
        }

        private void RaiseSessionRemoved(RemoteSession session)
        {
            Action<RemoteSession> h = SessionRemoved;
            if (h != null && session != null)
            {
                try { h(session); }
                catch { }
            }
        }

        private void RemoveLocked(RemoteSession s)
        {
            _byToken.Remove(s.Token);
            _byId.Remove(s.Id);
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
