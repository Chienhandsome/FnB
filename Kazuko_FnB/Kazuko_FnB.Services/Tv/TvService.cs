using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.Tv
{
    /// <summary>
    /// Gom các thao tác quản trị TV quảng cáo cho tầng UI: tải/ghi cấu hình, tải khu vực bàn từ AreaRepository,
    /// thao tác thư viện media tức thì (thêm/xóa đụng đĩa) và CRUD danh sách phát / TV trên bản làm việc.
    /// </summary>
    public sealed class TvService
    {
        public const int DeviceOnlineTimeoutSeconds = 90;

        private readonly string _databasePath;
        private readonly TvConfigStore _configStore;
        private readonly TvMediaLibrary _mediaLibrary;

        public TvService(string databasePath)
        {
            _databasePath = databasePath ?? "";
            _configStore = new TvConfigStore(_databasePath);
            _mediaLibrary = new TvMediaLibrary(_databasePath);
        }

        public string DatabasePath
        {
            get { return _databasePath; }
        }

        public TvConfigStore ConfigStore
        {
            get { return _configStore; }
        }

        public TvMediaLibrary MediaLibrary
        {
            get { return _mediaLibrary; }
        }

        public TvConfig LoadConfig()
        {
            return _configStore.Load();
        }

        public void SaveConfig(TvConfig config)
        {
            _configStore.Save(config);
        }

        /// <summary>
        /// Ghi cấu hình từ bản làm việc qua TvConfigStore.Update nhưng giữ nguyên TokenHash và PairedIp
        /// đang lưu trên đĩa cho từng TV (tránh ghi đè kết quả Ghép/Thu hồi do máy chủ vừa ghi).
        /// </summary>
        public TvConfig SaveConfigPreservingServerFields(TvConfig workingConfig)
        {
            TvConfig src = (workingConfig ?? TvConfig.CreateDefault()).Clone();
            return _configStore.Update(persisted =>
            {
                var diskById = new Dictionary<string, TvDevice>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < persisted.Devices.Count; i++)
                {
                    TvDevice d = persisted.Devices[i];
                    if (d != null && !string.IsNullOrWhiteSpace(d.Id))
                        diskById[d.Id] = d;
                }
                persisted.Media = src.Media;
                persisted.Playlists = src.Playlists;
                persisted.Devices = src.Devices;
                for (int i = 0; i < persisted.Devices.Count; i++)
                {
                    TvDevice d = persisted.Devices[i];
                    TvDevice onDisk;
                    if (d != null && !string.IsNullOrWhiteSpace(d.Id) && diskById.TryGetValue(d.Id, out onDisk))
                    {
                        d.TokenHash = onDisk.TokenHash ?? "";
                        d.PairedIp = onDisk.PairedIp ?? "";
                    }
                }
            });
        }

        /// <summary>Tải danh sách khu vực bàn (DKHUVUC) qua AreaRepository có sẵn; không SQL trong View.</summary>
        public List<AreaRow> LoadAreas()
        {
            if (string.IsNullOrWhiteSpace(_databasePath))
                return new List<AreaRow>();
            try
            {
                return new AreaRepository(_databasePath).LoadAll();
            }
            catch
            {
                return new List<AreaRow>();
            }
        }

        /// <summary>
        /// Ghi ngay các media vừa chép xong vào tv-config.dat (không ghi đè thay đổi chưa lưu ở tab khác)
        /// đồng thời cập nhật vào bản làm việc <paramref name="workingConfig"/>.
        /// </summary>
        public void AddMediaImmediate(TvConfig workingConfig, IList<TvMedia> addedMedia)
        {
            if (addedMedia == null || addedMedia.Count == 0)
                return;

            _configStore.Update(persisted =>
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < persisted.Media.Count; i++)
                    seen.Add(persisted.Media[i].Id);
                for (int i = 0; i < addedMedia.Count; i++)
                {
                    TvMedia m = addedMedia[i];
                    if (m != null && !string.IsNullOrWhiteSpace(m.Id) && seen.Add(m.Id))
                        persisted.Media.Add(m.Clone());
                }
            });

            if (workingConfig != null)
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < workingConfig.Media.Count; i++)
                    seen.Add(workingConfig.Media[i].Id);
                for (int i = 0; i < addedMedia.Count; i++)
                {
                    TvMedia m = addedMedia[i];
                    if (m != null && !string.IsNullOrWhiteSpace(m.Id) && seen.Add(m.Id))
                        workingConfig.Media.Add(m.Clone());
                }
            }
        }

        /// <summary>
        /// Xóa ngay một media: gỡ khỏi mọi danh sách phát trong cả tv-config.dat lẫn bản làm việc, rồi xóa file đĩa.
        /// </summary>
        public void DeleteMediaImmediate(TvConfig workingConfig, string mediaId)
        {
            if (string.IsNullOrWhiteSpace(mediaId))
                return;

            TvMedia target = FindMedia(workingConfig, mediaId);
            _configStore.Update(persisted =>
            {
                if (target == null)
                    target = FindMedia(persisted, mediaId);
                RemoveMediaFromConfig(persisted, mediaId);
            });

            if (workingConfig != null)
                RemoveMediaFromConfig(workingConfig, mediaId);

            if (target != null)
                _mediaLibrary.DeleteMediaFile(target);
        }

        public bool RenameMedia(TvConfig config, string mediaId, string newName, out string errorMessage)
        {
            errorMessage = null;
            if (config == null || string.IsNullOrWhiteSpace(mediaId))
            {
                errorMessage = "Không tìm thấy file media.";
                return false;
            }
            string clean = (newName ?? "").Trim();
            if (clean.Length == 0)
            {
                errorMessage = "Tên hiển thị không được để trống.";
                return false;
            }
            if (clean.Length > 120)
                clean = clean.Substring(0, 120).Trim();

            TvMedia media = FindMedia(config, mediaId);
            if (media == null)
            {
                errorMessage = "Không tìm thấy file media.";
                return false;
            }
            media.DisplayName = clean;
            return true;
        }

        public static TvMedia FindMedia(TvConfig config, string mediaId)
        {
            if (config == null || config.Media == null || string.IsNullOrWhiteSpace(mediaId))
                return null;
            for (int i = 0; i < config.Media.Count; i++)
            {
                if (string.Equals(config.Media[i].Id, mediaId, StringComparison.OrdinalIgnoreCase))
                    return config.Media[i];
            }
            return null;
        }

        public static TvPlaylist FindPlaylist(TvConfig config, string playlistId)
        {
            if (config == null || config.Playlists == null || string.IsNullOrWhiteSpace(playlistId))
                return null;
            for (int i = 0; i < config.Playlists.Count; i++)
            {
                if (string.Equals(config.Playlists[i].Id, playlistId, StringComparison.OrdinalIgnoreCase))
                    return config.Playlists[i];
            }
            return null;
        }

        public static TvDevice FindDevice(TvConfig config, string deviceId)
        {
            if (config == null || config.Devices == null || string.IsNullOrWhiteSpace(deviceId))
                return null;
            for (int i = 0; i < config.Devices.Count; i++)
            {
                if (string.Equals(config.Devices[i].Id, deviceId, StringComparison.OrdinalIgnoreCase))
                    return config.Devices[i];
            }
            return null;
        }

        public static List<string> GetPlaylistNamesUsingMedia(TvConfig config, string mediaId)
        {
            var names = new List<string>();
            if (config == null || config.Playlists == null || string.IsNullOrWhiteSpace(mediaId))
                return names;
            for (int i = 0; i < config.Playlists.Count; i++)
            {
                TvPlaylist pl = config.Playlists[i];
                if (PlaylistUsesMedia(pl, mediaId))
                    names.Add(pl.Name ?? "");
            }
            return names;
        }

        public static bool PlaylistUsesMedia(TvPlaylist playlist, string mediaId)
        {
            if (playlist == null || string.IsNullOrWhiteSpace(mediaId))
                return false;
            if (playlist.Items != null)
            {
                for (int i = 0; i < playlist.Items.Count; i++)
                {
                    if (string.Equals(playlist.Items[i].MediaId, mediaId, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            if (playlist.Music != null)
            {
                for (int i = 0; i < playlist.Music.Count; i++)
                {
                    if (string.Equals(playlist.Music[i], mediaId, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            return false;
        }

        public static TvPlaylist AddPlaylist(TvConfig config, string name, out string errorMessage)
        {
            errorMessage = null;
            if (config == null)
            {
                errorMessage = "Thiếu dữ liệu cấu hình.";
                return null;
            }
            string clean = TvPlaylist.NormalizeName(name);
            if (clean.Length == 0)
            {
                errorMessage = "Tên danh sách phát không được để trống.";
                return null;
            }
            if (IsPlaylistNameTaken(config, clean, null))
            {
                errorMessage = "Tên danh sách phát \"" + clean + "\" đã tồn tại.";
                return null;
            }
            var pl = new TvPlaylist
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = clean,
                PauseMusicOnClip = true
            };
            config.Playlists.Add(pl);
            return pl;
        }

        public static bool RenamePlaylist(TvConfig config, string playlistId, string newName, out string errorMessage)
        {
            errorMessage = null;
            TvPlaylist pl = FindPlaylist(config, playlistId);
            if (pl == null)
            {
                errorMessage = "Không tìm thấy danh sách phát.";
                return false;
            }
            if (pl.IsDefault)
            {
                errorMessage = "Không thể đổi tên danh sách phát \"Mặc định\".";
                return false;
            }
            string clean = TvPlaylist.NormalizeName(newName);
            if (clean.Length == 0)
            {
                errorMessage = "Tên danh sách phát không được để trống.";
                return false;
            }
            if (IsPlaylistNameTaken(config, clean, pl.Id))
            {
                errorMessage = "Tên danh sách phát \"" + clean + "\" đã tồn tại.";
                return false;
            }
            pl.Name = clean;
            return true;
        }

        /// <summary>Xóa danh sách phát (chặn xóa "Mặc định"); mọi TV đang gán danh sách này được chuyển về "Mặc định".</summary>
        public static bool DeletePlaylist(TvConfig config, string playlistId, out string errorMessage)
        {
            errorMessage = null;
            TvPlaylist pl = FindPlaylist(config, playlistId);
            if (pl == null)
            {
                errorMessage = "Không tìm thấy danh sách phát.";
                return false;
            }
            if (pl.IsDefault)
            {
                errorMessage = "Không thể xóa danh sách phát \"Mặc định\".";
                return false;
            }
            for (int i = 0; i < config.Devices.Count; i++)
            {
                if (string.Equals(config.Devices[i].PlaylistId, pl.Id, StringComparison.OrdinalIgnoreCase))
                    config.Devices[i].PlaylistId = TvConfig.DefaultPlaylistId;
            }
            config.Playlists.Remove(pl);
            return true;
        }

        public static List<string> GetDeviceNamesUsingPlaylist(TvConfig config, string playlistId)
        {
            var list = new List<string>();
            if (config == null || config.Devices == null || string.IsNullOrWhiteSpace(playlistId))
                return list;
            for (int i = 0; i < config.Devices.Count; i++)
            {
                TvDevice d = config.Devices[i];
                if (string.Equals(d.PlaylistId, playlistId, StringComparison.OrdinalIgnoreCase))
                    list.Add(d.Name ?? "");
            }
            return list;
        }

        public static bool ValidateDevice(TvConfig config, TvDevice device, out string errorMessage)
        {
            errorMessage = null;
            if (config == null || device == null)
            {
                errorMessage = "Thiếu thông tin TV.";
                return false;
            }
            string rawName = (device.Name ?? "").Trim();
            if (rawName.Length == 0)
            {
                errorMessage = "Tên TV không được để trống.";
                return false;
            }
            if (rawName.Length > TvDevice.MaxNameLength)
            {
                errorMessage = "Tên TV tối đa " + TvDevice.MaxNameLength + " ký tự.";
                return false;
            }
            if (IsDeviceNameTaken(config, rawName, device.Id))
            {
                errorMessage = "Tên TV \"" + rawName + "\" đã tồn tại.";
                return false;
            }
            string rawTicker = (device.Ticker ?? "").Trim();
            if (rawTicker.Length > TvDevice.MaxTickerLength)
            {
                errorMessage = "Chữ chạy tối đa " + TvDevice.MaxTickerLength + " ký tự.";
                return false;
            }
            return true;
        }

        public static bool UpsertDevice(TvConfig config, TvDevice device, out string errorMessage)
        {
            if (!ValidateDevice(config, device, out errorMessage))
                return false;

            TvDevice clean = device.Clone();
            if (string.IsNullOrWhiteSpace(clean.Id))
                clean.Id = Guid.NewGuid().ToString("N");
            if (FindPlaylist(config, clean.PlaylistId) == null)
                clean.PlaylistId = TvConfig.DefaultPlaylistId;

            int idx = -1;
            for (int i = 0; i < config.Devices.Count; i++)
            {
                if (string.Equals(config.Devices[i].Id, clean.Id, StringComparison.OrdinalIgnoreCase))
                {
                    idx = i;
                    break;
                }
            }
            if (idx >= 0)
                config.Devices[idx] = clean;
            else
                config.Devices.Add(clean);
            return true;
        }

        public static bool DeleteDevice(TvConfig config, string deviceId)
        {
            TvDevice d = FindDevice(config, deviceId);
            if (d == null)
                return false;
            return config.Devices.Remove(d);
        }

        public static bool IsPlaylistNameTaken(TvConfig config, string name, string excludeId)
        {
            if (config == null || config.Playlists == null)
                return false;
            string norm = (name ?? "").Trim();
            for (int i = 0; i < config.Playlists.Count; i++)
            {
                TvPlaylist p = config.Playlists[i];
                if (!string.IsNullOrEmpty(excludeId) && string.Equals(p.Id, excludeId, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (string.Equals((p.Name ?? "").Trim(), norm, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static bool IsDeviceNameTaken(TvConfig config, string name, string excludeId)
        {
            if (config == null || config.Devices == null)
                return false;
            string norm = (name ?? "").Trim();
            for (int i = 0; i < config.Devices.Count; i++)
            {
                TvDevice d = config.Devices[i];
                if (!string.IsNullOrEmpty(excludeId) && string.Equals(d.Id, excludeId, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (string.Equals((d.Name ?? "").Trim(), norm, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>Trạng thái hiển thị của TV tại thời điểm <paramref name="now"/>: Chưa ghép / Đang mở / Mất kết nối.</summary>
        public static string GetDeviceStatusText(TvDevice device, DateTime now)
        {
            if (device == null || string.IsNullOrWhiteSpace(device.TokenHash))
                return "Chưa ghép";
            if (device.LastSeenAt.HasValue && (now - device.LastSeenAt.Value).TotalSeconds <= DeviceOnlineTimeoutSeconds)
                return "Đang mở";
            return "Mất kết nối";
        }

        private static void RemoveMediaFromConfig(TvConfig cfg, string mediaId)
        {
            if (cfg == null)
                return;
            for (int i = cfg.Media.Count - 1; i >= 0; i--)
            {
                if (string.Equals(cfg.Media[i].Id, mediaId, StringComparison.OrdinalIgnoreCase))
                    cfg.Media.RemoveAt(i);
            }
            for (int i = 0; i < cfg.Playlists.Count; i++)
            {
                TvPlaylist pl = cfg.Playlists[i];
                for (int j = pl.Items.Count - 1; j >= 0; j--)
                {
                    if (string.Equals(pl.Items[j].MediaId, mediaId, StringComparison.OrdinalIgnoreCase))
                        pl.Items.RemoveAt(j);
                }
                for (int j = pl.Music.Count - 1; j >= 0; j--)
                {
                    if (string.Equals(pl.Music[j], mediaId, StringComparison.OrdinalIgnoreCase))
                        pl.Music.RemoveAt(j);
                }
            }
        }
    }
}
