using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Services.Tv;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Hàm thuần dựng JSON và tính phiên bản (version) cho API TV quảng cáo (/tv/api/*) và màn hình phụ rảnh (/cd/api/idle).
    /// Không phụ thuộc HttpListener hay đồng hồ hệ thống.
    /// </summary>
    public static class TvJson
    {
        public static string ComputeStateVersion(
            TvDevice device,
            TvPlaylist playlist,
            IList<TvPlaylistItem> playableItems,
            IList<TvMedia> playableMusic,
            Dictionary<string, TvMedia> mediaMap,
            string storeName,
            bool hasLogo,
            long logoVersion)
        {
            var sb = new StringBuilder(256);
            if (device != null)
            {
                sb.Append(device.Id ?? "").Append('|')
                  .Append(device.Name ?? "").Append('|')
                  .Append(device.PlaylistId ?? "").Append('|')
                  .Append(device.Ticker ?? "").Append('|')
                  .Append(device.Volume.ToString(CultureInfo.InvariantCulture)).Append('|')
                  .Append(((int)device.Transition).ToString(CultureInfo.InvariantCulture)).Append('|');
            }
            if (playlist != null)
            {
                sb.Append(playlist.Id ?? "").Append('|')
                  .Append(playlist.Name ?? "").Append('|')
                  .Append(playlist.PauseMusicOnClip ? "1" : "0").Append('|');
            }
            sb.Append(storeName ?? "").Append('|')
              .Append(hasLogo ? "1" : "0").Append('|')
              .Append(logoVersion.ToString(CultureInfo.InvariantCulture)).Append('#');

            if (playableItems != null)
            {
                for (int i = 0; i < playableItems.Count; i++)
                {
                    TvPlaylistItem it = playableItems[i];
                    if (it == null)
                        continue;
                    TvMedia m = null;
                    if (mediaMap != null && !string.IsNullOrEmpty(it.MediaId))
                        mediaMap.TryGetValue(it.MediaId, out m);
                    sb.Append(it.MediaId ?? "").Append(':')
                      .Append(m != null ? ((int)m.Kind).ToString(CultureInfo.InvariantCulture) : "0").Append(':')
                      .Append(it.ImageSeconds.ToString(CultureInfo.InvariantCulture)).Append(':')
                      .Append(m != null ? (m.DisplayName ?? "") : "").Append(';');
                }
            }
            sb.Append('#');
            if (playableMusic != null)
            {
                for (int i = 0; i < playableMusic.Count; i++)
                {
                    TvMedia m = playableMusic[i];
                    if (m != null)
                        sb.Append(m.Id ?? "").Append(';');
                }
            }

            return HashShortHex(sb.ToString());
        }

        public static string BuildStateJson(
            string version,
            bool changed,
            TvDevice device,
            TvPlaylist playlist,
            IList<TvPlaylistItem> playableItems,
            IList<TvMedia> playableMusic,
            Dictionary<string, TvMedia> mediaMap,
            string storeName,
            bool hasLogo,
            long logoVersion,
            bool reload,
            DateTime serverNow)
        {
            var itemsArr = new List<object>(playableItems != null ? playableItems.Count : 0);
            if (playableItems != null)
            {
                for (int i = 0; i < playableItems.Count; i++)
                {
                    TvPlaylistItem it = playableItems[i];
                    if (it == null || string.IsNullOrWhiteSpace(it.MediaId))
                        continue;
                    TvMedia media = null;
                    if (mediaMap != null)
                        mediaMap.TryGetValue(it.MediaId, out media);
                    if (media == null)
                        continue;

                    bool isClip = media.Kind == TvMediaKind.Clip;
                    itemsArr.Add(new
                    {
                        mediaId = media.Id ?? "",
                        name = media.DisplayName ?? "",
                        kind = isClip ? "clip" : "image",
                        seconds = isClip ? 0 : TvPlaylistItem.ClampImageSeconds(it.ImageSeconds),
                        url = "/tv/media/" + Uri.EscapeDataString(media.Id ?? "")
                    });
                }
            }

            var musicArr = new List<object>(playableMusic != null ? playableMusic.Count : 0);
            if (playableMusic != null)
            {
                for (int i = 0; i < playableMusic.Count; i++)
                {
                    TvMedia m = playableMusic[i];
                    if (m == null || string.IsNullOrWhiteSpace(m.Id))
                        continue;
                    musicArr.Add(new
                    {
                        mediaId = m.Id ?? "",
                        name = m.DisplayName ?? "",
                        url = "/tv/media/" + Uri.EscapeDataString(m.Id ?? "")
                    });
                }
            }

            string transitionText = (device != null && device.Transition == TvTransition.None) ? "none" : "fade";
            string logoUrl = hasLogo ? ("/tv/api/logo?v=" + logoVersion.ToString(CultureInfo.InvariantCulture)) : "";

            return JsonConvert.SerializeObject(new
            {
                ok = true,
                changed = changed,
                version = version ?? "",
                reload = reload,
                revoked = false,
                unknown = false,
                serverTime = serverNow.ToString("O", CultureInfo.InvariantCulture),
                deviceId = device != null ? (device.Id ?? "") : "",
                deviceName = device != null ? (device.Name ?? "") : "",
                playlistName = playlist != null ? (playlist.Name ?? TvConfig.DefaultPlaylistName) : TvConfig.DefaultPlaylistName,
                storeName = storeName ?? "",
                hasLogo = hasLogo,
                logoUrl = logoUrl,
                ticker = device != null ? (device.Ticker ?? "") : "",
                volume = device != null ? TvDevice.ClampVolume(device.Volume) : TvDevice.DefaultVolume,
                transition = transitionText,
                pauseMusicOnClip = playlist == null || playlist.PauseMusicOnClip,
                items = itemsArr,
                music = musicArr
            });
        }

        public static string BuildPairResultJson(string rawToken, string deviceId, string deviceName)
        {
            return JsonConvert.SerializeObject(new
            {
                ok = true,
                token = rawToken ?? "",
                deviceId = deviceId ?? "",
                deviceName = deviceName ?? ""
            });
        }

        public static string BuildErrorJson(
            string message,
            int? retryAfterSeconds = null,
            bool revoked = false,
            bool unknown = false,
            bool invalidCode = false)
        {
            var obj = new JObject
            {
                ["ok"] = false,
                ["message"] = message ?? "",
                ["revoked"] = revoked,
                ["unknown"] = unknown
            };
            if (retryAfterSeconds.HasValue)
                obj["retryAfter"] = retryAfterSeconds.Value;
            if (invalidCode)
                obj["invalidCode"] = true;
            return obj.ToString(Formatting.None);
        }

        /// <summary>Dựng JSON danh sách phát lúc rảnh cho trang web màn hình phụ /cd/api/idle (ảnh + clip, không nhạc).</summary>
        public static string BuildCdIdleJson(
            bool enabled,
            string playlistId,
            IList<TvPlaylistItem> playableItems,
            Dictionary<string, TvMedia> mediaMap,
            DateTime serverNow)
        {
            var sig = new StringBuilder(128);
            sig.Append(enabled ? "1|" : "0|").Append(playlistId ?? "").Append('|');
            var itemsArr = new List<object>();

            if (enabled && playableItems != null)
            {
                for (int i = 0; i < playableItems.Count; i++)
                {
                    TvPlaylistItem it = playableItems[i];
                    if (it == null || string.IsNullOrWhiteSpace(it.MediaId))
                        continue;
                    TvMedia media = null;
                    if (mediaMap != null)
                        mediaMap.TryGetValue(it.MediaId, out media);
                    if (media == null)
                        continue;
                    if (media.Kind != TvMediaKind.Image && media.Kind != TvMediaKind.Clip)
                        continue;

                    bool isClip = media.Kind == TvMediaKind.Clip;
                    int sec = isClip ? 0 : TvPlaylistItem.ClampImageSeconds(it.ImageSeconds);
                    sig.Append(media.Id).Append(':').Append(isClip ? "c" : "i").Append(':').Append(sec).Append(';');
                    itemsArr.Add(new
                    {
                        mediaId = media.Id ?? "",
                        name = media.DisplayName ?? "",
                        kind = isClip ? "clip" : "image",
                        seconds = sec,
                        url = "/cd/media/" + Uri.EscapeDataString(media.Id ?? "")
                    });
                }
            }

            return JsonConvert.SerializeObject(new
            {
                ok = true,
                enabled = enabled,
                version = HashShortHex(sig.ToString()),
                serverTime = serverNow.ToString("O", CultureInfo.InvariantCulture),
                items = itemsArr
            });
        }

        private static string HashShortHex(string input)
        {
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input ?? ""));
                const string hex = "0123456789abcdef";
                var chars = new char[16];
                for (int i = 0; i < 8; i++)
                {
                    byte b = bytes[i];
                    chars[i * 2] = hex[b >> 4];
                    chars[i * 2 + 1] = hex[b & 0x0F];
                }
                return new string(chars);
            }
        }
    }
}
