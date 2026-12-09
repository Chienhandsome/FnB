using System;
using System.Collections.Generic;
using Kazuko_FnB.Services.Tv;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>Trạng thái chạy thực tế của một TV quảng cáo, chỉ giữ trong bộ nhớ máy chủ (không ghi đĩa mỗi 30 giây).</summary>
    public sealed class TvDeviceRuntimeInfo
    {
        public string DeviceId { get; set; }
        public DateTime? LastSeenAt { get; set; }
        public string LastIp { get; set; }
        public string NowPlaying { get; set; }
        public string LastError { get; set; }
        public bool PendingReload { get; set; }

        public TvDeviceRuntimeInfo()
        {
            DeviceId = "";
            LastIp = "";
            NowPlaying = "";
            LastError = "";
        }

        public TvDeviceRuntimeInfo Clone()
        {
            return new TvDeviceRuntimeInfo
            {
                DeviceId = DeviceId ?? "",
                LastSeenAt = LastSeenAt,
                LastIp = LastIp ?? "",
                NowPlaying = NowPlaying ?? "",
                LastError = LastError ?? "",
                PendingReload = PendingReload
            };
        }
    }

    /// <summary>
    /// Kho trạng thái runtime trong bộ nhớ cho từng TV (IP, giờ hỏi cuối, mục đang chiếu, lỗi gần nhất, cờ Tải lại).
    /// Thread-safe; dùng mốc 90 giây (TvService.DeviceOnlineTimeoutSeconds) để phân Đang mở / Mất kết nối.
    /// </summary>
    public sealed class TvDeviceRuntimeStore
    {
        private const int MaxFieldLength = 200;

        private readonly object _sync = new object();
        private readonly Dictionary<string, TvDeviceRuntimeInfo> _byDeviceId =
            new Dictionary<string, TvDeviceRuntimeInfo>(StringComparer.OrdinalIgnoreCase);

        public event EventHandler RuntimeChanged;

        public void RecordPoll(string deviceId, string ip, string nowPlaying, string errorText, DateTime now)
        {
            string id = (deviceId ?? "").Trim();
            if (id.Length == 0)
                return;

            string cleanIp = TrimField(ip);
            string cleanPlaying = TrimField(nowPlaying);
            string cleanError = TrimField(errorText);
            bool notify = false;

            lock (_sync)
            {
                TvDeviceRuntimeInfo info;
                if (!_byDeviceId.TryGetValue(id, out info))
                {
                    info = new TvDeviceRuntimeInfo { DeviceId = id };
                    _byDeviceId[id] = info;
                    notify = true;
                }

                if (!info.LastSeenAt.HasValue || (now - info.LastSeenAt.Value).TotalSeconds >= 10.0)
                    notify = true;
                if (cleanIp.Length > 0 && !string.Equals(info.LastIp, cleanIp, StringComparison.Ordinal))
                {
                    info.LastIp = cleanIp;
                    notify = true;
                }
                if (!string.Equals(info.NowPlaying, cleanPlaying, StringComparison.Ordinal))
                {
                    info.NowPlaying = cleanPlaying;
                    notify = true;
                }
                if (cleanError.Length > 0 && !string.Equals(info.LastError, cleanError, StringComparison.Ordinal))
                {
                    info.LastError = cleanError;
                    notify = true;
                }
                info.LastSeenAt = now;
            }

            if (notify)
                RaiseChanged();
        }

        public void RequestReload(string deviceId)
        {
            string id = (deviceId ?? "").Trim();
            if (id.Length == 0)
                return;

            lock (_sync)
            {
                TvDeviceRuntimeInfo info;
                if (!_byDeviceId.TryGetValue(id, out info))
                {
                    info = new TvDeviceRuntimeInfo { DeviceId = id };
                    _byDeviceId[id] = info;
                }
                info.PendingReload = true;
            }
            RaiseChanged();
        }

        /// <summary>Đọc và tắt cờ Tải lại sau khi đã trả về cho TV một lần.</summary>
        public bool ConsumeReloadFlag(string deviceId)
        {
            string id = (deviceId ?? "").Trim();
            if (id.Length == 0)
                return false;

            lock (_sync)
            {
                TvDeviceRuntimeInfo info;
                if (!_byDeviceId.TryGetValue(id, out info) || !info.PendingReload)
                    return false;
                info.PendingReload = false;
                return true;
            }
        }

        public void ClearDevice(string deviceId)
        {
            string id = (deviceId ?? "").Trim();
            if (id.Length == 0)
                return;

            bool removed;
            lock (_sync)
            {
                removed = _byDeviceId.Remove(id);
            }
            if (removed)
                RaiseChanged();
        }

        public void ClearAll()
        {
            bool hadAny;
            lock (_sync)
            {
                hadAny = _byDeviceId.Count > 0;
                _byDeviceId.Clear();
            }
            if (hadAny)
                RaiseChanged();
        }

        public TvDeviceRuntimeInfo GetSnapshot(string deviceId)
        {
            string id = (deviceId ?? "").Trim();
            if (id.Length == 0)
                return null;

            lock (_sync)
            {
                TvDeviceRuntimeInfo info;
                return _byDeviceId.TryGetValue(id, out info) ? info.Clone() : null;
            }
        }

        public Dictionary<string, TvDeviceRuntimeInfo> GetAllSnapshots()
        {
            var copy = new Dictionary<string, TvDeviceRuntimeInfo>(StringComparer.OrdinalIgnoreCase);
            lock (_sync)
            {
                foreach (KeyValuePair<string, TvDeviceRuntimeInfo> kv in _byDeviceId)
                    copy[kv.Key] = kv.Value.Clone();
            }
            return copy;
        }

        /// <summary>Luật thuần tính chữ trạng thái TV tại thời điểm <paramref name="now"/>.</summary>
        public static string ComputeStatusText(string tokenHash, DateTime? lastSeenAt, DateTime now)
        {
            if (string.IsNullOrWhiteSpace(tokenHash))
                return "Chưa ghép";
            if (lastSeenAt.HasValue && (now - lastSeenAt.Value).TotalSeconds <= TvService.DeviceOnlineTimeoutSeconds)
                return "Đang mở";
            return "Mất kết nối";
        }

        private static string TrimField(string raw)
        {
            string s = (raw ?? "").Trim();
            if (s.Length > MaxFieldLength)
                s = s.Substring(0, MaxFieldLength);
            return s;
        }

        private void RaiseChanged()
        {
            EventHandler h = RuntimeChanged;
            if (h != null)
            {
                try { h(this, EventArgs.Empty); }
                catch { }
            }
        }
    }
}
