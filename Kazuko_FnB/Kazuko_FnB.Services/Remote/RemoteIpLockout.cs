using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Khóa tạm IP sau khi đăng nhập sai mật khẩu 5 lần liên tiếp: khóa 5 phút (ky-thuat-va-mang.md §3).
    /// </summary>
    public sealed class RemoteIpLockout
    {
        public const int MaxFailedAttempts = 5;
        public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(5);

        private sealed class Entry
        {
            public int Failures;
            public DateTime? LockedUntil;
        }

        private readonly object _sync = new object();
        private readonly Func<DateTime> _clock;
        private readonly Dictionary<string, Entry> _entries =
            new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        public RemoteIpLockout(Func<DateTime> clock = null)
        {
            _clock = clock ?? (() => DateTime.Now);
        }

        public bool IsLocked(string ip, out int remainingSeconds)
        {
            remainingSeconds = 0;
            string key = NormalizeIp(ip);
            if (key.Length == 0)
                return false;

            DateTime now = _clock();
            lock (_sync)
            {
                Entry e;
                if (!_entries.TryGetValue(key, out e) || !e.LockedUntil.HasValue)
                    return false;
                if (now >= e.LockedUntil.Value)
                {
                    _entries.Remove(key);
                    return false;
                }
                remainingSeconds = Math.Max(1, (int)Math.Ceiling((e.LockedUntil.Value - now).TotalSeconds));
                return true;
            }
        }

        /// <summary>Ghi nhận 1 lần sai mật khẩu; trả true nếu IP vừa bị khóa.</summary>
        public bool RecordFailure(string ip, out int remainingSeconds)
        {
            remainingSeconds = 0;
            string key = NormalizeIp(ip);
            if (key.Length == 0)
                return false;

            DateTime now = _clock();
            lock (_sync)
            {
                Entry e;
                if (!_entries.TryGetValue(key, out e))
                {
                    e = new Entry();
                    _entries[key] = e;
                }
                else if (e.LockedUntil.HasValue && now >= e.LockedUntil.Value)
                {
                    e.Failures = 0;
                    e.LockedUntil = null;
                }

                e.Failures++;
                if (e.Failures >= MaxFailedAttempts)
                {
                    e.LockedUntil = now.Add(LockDuration);
                    remainingSeconds = (int)Math.Ceiling(LockDuration.TotalSeconds);
                    return true;
                }
                return false;
            }
        }

        public void RecordSuccess(string ip)
        {
            string key = NormalizeIp(ip);
            if (key.Length == 0)
                return;
            lock (_sync)
            {
                _entries.Remove(key);
            }
        }

        public void Clear()
        {
            lock (_sync)
            {
                _entries.Clear();
            }
        }

        private static string NormalizeIp(string ip)
        {
            return (ip ?? "").Trim();
        }
    }
}
