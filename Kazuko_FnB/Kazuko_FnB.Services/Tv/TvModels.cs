using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Kazuko_FnB.Services.Tv
{
    /// <summary>Loại file media trong thư viện TV quảng cáo.</summary>
    public enum TvMediaKind
    {
        Image = 0,
        Clip = 1,
        Music = 2
    }

    /// <summary>Hiệu ứng chuyển mục chiếu trên TV.</summary>
    public enum TvTransition
    {
        None = 0,
        Fade = 1
    }

    /// <summary>Một mục media trong thư viện (tv-media\).</summary>
    public sealed class TvMedia
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public TvMediaKind Kind { get; set; }
        public string FileName { get; set; }
        public long SizeBytes { get; set; }
        public int? DurationSeconds { get; set; }
        public DateTime AddedAt { get; set; }

        public TvMedia()
        {
            Id = "";
            DisplayName = "";
            FileName = "";
        }

        public TvMedia Clone()
        {
            return new TvMedia
            {
                Id = (Id ?? "").Trim(),
                DisplayName = (DisplayName ?? "").Trim(),
                Kind = NormalizeKind(Kind),
                FileName = (FileName ?? "").Trim(),
                SizeBytes = SizeBytes < 0 ? 0 : SizeBytes,
                DurationSeconds = DurationSeconds.HasValue && DurationSeconds.Value >= 0 ? DurationSeconds : null,
                AddedAt = AddedAt
            };
        }

        public static TvMediaKind NormalizeKind(TvMediaKind kind)
        {
            if (kind == TvMediaKind.Clip || kind == TvMediaKind.Music)
                return kind;
            return TvMediaKind.Image;
        }
    }

    /// <summary>Một mục hình (ảnh/clip) trong danh sách phát kèm thời gian và lịch chiếu.</summary>
    public sealed class TvPlaylistItem
    {
        public const int MinImageSeconds = 3;
        public const int MaxImageSeconds = 60;
        public const int DefaultImageSeconds = 8;

        public string MediaId { get; set; }
        public int ImageSeconds { get; set; }
        public bool Enabled { get; set; }
        public string FromTime { get; set; }
        public string ToTime { get; set; }
        /// <summary>Các thứ trong tuần được chiếu (1 = T2 .. 6 = T7, 7 = CN). Rỗng = mọi ngày.</summary>
        public List<int> Days { get; set; }

        public TvPlaylistItem()
        {
            MediaId = "";
            ImageSeconds = DefaultImageSeconds;
            Enabled = true;
            FromTime = null;
            ToTime = null;
            Days = new List<int>();
        }

        public static int ClampImageSeconds(int seconds)
        {
            if (seconds < MinImageSeconds)
                return MinImageSeconds;
            if (seconds > MaxImageSeconds)
                return MaxImageSeconds;
            return seconds;
        }

        public TvPlaylistItem Clone()
        {
            string from = TvScheduleRules.NormalizeTimeString(FromTime);
            string to = TvScheduleRules.NormalizeTimeString(ToTime);
            string err;
            if (!TvScheduleRules.IsValidTimeRange(from, to, out err))
            {
                from = null;
                to = null;
            }
            return new TvPlaylistItem
            {
                MediaId = (MediaId ?? "").Trim(),
                ImageSeconds = ClampImageSeconds(ImageSeconds),
                Enabled = Enabled,
                FromTime = string.IsNullOrEmpty(from) ? null : from,
                ToTime = string.IsNullOrEmpty(to) ? null : to,
                Days = TvScheduleRules.NormalizeDays(Days)
            };
        }
    }

    /// <summary>Danh sách phát gồm các mục hình theo thứ tự và nhạc nền theo thứ tự.</summary>
    public sealed class TvPlaylist
    {
        public const int MaxNameLength = 80;

        public string Id { get; set; }
        public string Name { get; set; }
        public List<TvPlaylistItem> Items { get; set; }
        public List<string> Music { get; set; }
        public bool PauseMusicOnClip { get; set; }

        [JsonIgnore]
        public bool IsDefault
        {
            get { return string.Equals(Id, TvConfig.DefaultPlaylistId, StringComparison.OrdinalIgnoreCase); }
        }

        public TvPlaylist()
        {
            Id = "";
            Name = "";
            Items = new List<TvPlaylistItem>();
            Music = new List<string>();
            PauseMusicOnClip = true;
        }

        public static string NormalizeName(string raw)
        {
            string s = (raw ?? "").Trim();
            if (s.Length > MaxNameLength)
                s = s.Substring(0, MaxNameLength).Trim();
            return s;
        }

        public TvPlaylist Clone()
        {
            var copy = new TvPlaylist
            {
                Id = (Id ?? "").Trim(),
                Name = NormalizeName(Name),
                Items = new List<TvPlaylistItem>(),
                Music = new List<string>(),
                PauseMusicOnClip = PauseMusicOnClip
            };
            if (Items != null)
            {
                for (int i = 0; i < Items.Count; i++)
                {
                    if (Items[i] != null && !string.IsNullOrWhiteSpace(Items[i].MediaId))
                        copy.Items.Add(Items[i].Clone());
                }
            }
            if (Music != null)
            {
                for (int i = 0; i < Music.Count; i++)
                {
                    string mid = (Music[i] ?? "").Trim();
                    if (mid.Length > 0)
                        copy.Music.Add(mid);
                }
            }
            return copy;
        }
    }

    /// <summary>Một TV quảng cáo trong quán (đợt 1 quản trị thông tin; đợt 2 ghép token/trạng thái).</summary>
    public sealed class TvDevice
    {
        public const int MaxNameLength = 40;
        public const int MaxTickerLength = 180;
        public const int MinVolume = 0;
        public const int MaxVolume = 100;
        public const int DefaultVolume = 60;

        public string Id { get; set; }
        public string Name { get; set; }
        public string AreaId { get; set; }
        public string PlaylistId { get; set; }
        public string Ticker { get; set; }
        public int Volume { get; set; }
        public TvTransition Transition { get; set; }

        // Trường phục vụ đợt 2 (ghép TV & theo dõi trạng thái): đợt 1 chỉ lưu/hiển thị, giá trị rỗng.
        public string TokenHash { get; set; }
        public string PairedIp { get; set; }
        public DateTime? LastSeenAt { get; set; }
        public string LastIp { get; set; }
        public string NowPlaying { get; set; }
        public string LastError { get; set; }

        public TvDevice()
        {
            Id = "";
            Name = "";
            AreaId = null;
            PlaylistId = TvConfig.DefaultPlaylistId;
            Ticker = "";
            Volume = DefaultVolume;
            Transition = TvTransition.Fade;
            TokenHash = "";
            PairedIp = "";
            LastSeenAt = null;
            LastIp = "";
            NowPlaying = "";
            LastError = "";
        }

        public static int ClampVolume(int volume)
        {
            if (volume < MinVolume)
                return MinVolume;
            if (volume > MaxVolume)
                return MaxVolume;
            return volume;
        }

        public static string NormalizeName(string raw)
        {
            string s = (raw ?? "").Trim();
            if (s.Length > MaxNameLength)
                s = s.Substring(0, MaxNameLength).Trim();
            return s;
        }

        public static string NormalizeTicker(string raw)
        {
            string s = (raw ?? "").Trim();
            if (s.Length > MaxTickerLength)
                s = s.Substring(0, MaxTickerLength);
            return s;
        }

        public static TvTransition NormalizeTransition(TvTransition transition)
        {
            return transition == TvTransition.None ? TvTransition.None : TvTransition.Fade;
        }

        public TvDevice Clone()
        {
            string area = (AreaId ?? "").Trim();
            string plId = (PlaylistId ?? "").Trim();
            return new TvDevice
            {
                Id = (Id ?? "").Trim(),
                Name = NormalizeName(Name),
                AreaId = area.Length == 0 ? null : area,
                PlaylistId = plId.Length == 0 ? TvConfig.DefaultPlaylistId : plId,
                Ticker = NormalizeTicker(Ticker),
                Volume = ClampVolume(Volume),
                Transition = NormalizeTransition(Transition),
                TokenHash = (TokenHash ?? "").Trim(),
                PairedIp = (PairedIp ?? "").Trim(),
                LastSeenAt = LastSeenAt,
                LastIp = (LastIp ?? "").Trim(),
                NowPlaying = (NowPlaying ?? "").Trim(),
                LastError = (LastError ?? "").Trim()
            };
        }
    }

    /// <summary>Cấu hình TV quảng cáo đầy đủ lưu trong tv-config.dat cạnh DATA.FDB.</summary>
    public sealed class TvConfig
    {
        public const string DefaultPlaylistId = "default";
        public const string DefaultPlaylistName = "Mặc định";

        public List<TvMedia> Media { get; set; }
        public List<TvPlaylist> Playlists { get; set; }
        public List<TvDevice> Devices { get; set; }

        public TvConfig()
        {
            Media = new List<TvMedia>();
            Playlists = new List<TvPlaylist>();
            Devices = new List<TvDevice>();
        }

        public static TvConfig CreateDefault()
        {
            var cfg = new TvConfig();
            cfg.Playlists.Add(CreateDefaultPlaylist());
            return cfg;
        }

        public static TvPlaylist CreateDefaultPlaylist()
        {
            return new TvPlaylist
            {
                Id = DefaultPlaylistId,
                Name = DefaultPlaylistName,
                Items = new List<TvPlaylistItem>(),
                Music = new List<string>(),
                PauseMusicOnClip = true
            };
        }

        public void Normalize()
        {
            var cleanMedia = new List<TvMedia>();
            var mediaIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (Media != null)
            {
                for (int i = 0; i < Media.Count; i++)
                {
                    TvMedia m = Media[i];
                    if (m == null)
                        continue;
                    TvMedia c = m.Clone();
                    if (c.Id.Length == 0 || c.FileName.Length == 0 || !mediaIds.Add(c.Id))
                        continue;
                    if (c.DisplayName.Length == 0)
                        c.DisplayName = c.FileName;
                    cleanMedia.Add(c);
                }
            }
            Media = cleanMedia;

            TvPlaylist defaultPlaylist = null;
            var otherPlaylists = new List<TvPlaylist>();
            var playlistIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (Playlists != null)
            {
                for (int i = 0; i < Playlists.Count; i++)
                {
                    TvPlaylist p = Playlists[i];
                    if (p == null)
                        continue;
                    TvPlaylist c = p.Clone();
                    if (c.Id.Length == 0)
                        continue;
                    if (string.Equals(c.Id, DefaultPlaylistId, StringComparison.OrdinalIgnoreCase))
                    {
                        if (defaultPlaylist == null)
                        {
                            c.Id = DefaultPlaylistId;
                            c.Name = DefaultPlaylistName;
                            PruneUnknownMedia(c, mediaIds);
                            defaultPlaylist = c;
                            playlistIds.Add(DefaultPlaylistId);
                        }
                        continue;
                    }
                    if (c.Name.Length == 0 || !playlistIds.Add(c.Id))
                        continue;
                    PruneUnknownMedia(c, mediaIds);
                    otherPlaylists.Add(c);
                }
            }
            if (defaultPlaylist == null)
            {
                defaultPlaylist = CreateDefaultPlaylist();
                playlistIds.Add(DefaultPlaylistId);
            }

            var cleanPlaylists = new List<TvPlaylist>(otherPlaylists.Count + 1);
            cleanPlaylists.Add(defaultPlaylist);
            cleanPlaylists.AddRange(otherPlaylists);
            Playlists = cleanPlaylists;

            var cleanDevices = new List<TvDevice>();
            var deviceIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (Devices != null)
            {
                for (int i = 0; i < Devices.Count; i++)
                {
                    TvDevice d = Devices[i];
                    if (d == null)
                        continue;
                    TvDevice c = d.Clone();
                    if (c.Id.Length == 0 || c.Name.Length == 0 || !deviceIds.Add(c.Id))
                        continue;
                    if (!playlistIds.Contains(c.PlaylistId))
                        c.PlaylistId = DefaultPlaylistId;
                    cleanDevices.Add(c);
                }
            }
            Devices = cleanDevices;
        }

        public TvConfig Clone()
        {
            var copy = new TvConfig();
            if (Media != null)
            {
                for (int i = 0; i < Media.Count; i++)
                    if (Media[i] != null)
                        copy.Media.Add(Media[i].Clone());
            }
            if (Playlists != null)
            {
                for (int i = 0; i < Playlists.Count; i++)
                    if (Playlists[i] != null)
                        copy.Playlists.Add(Playlists[i].Clone());
            }
            if (Devices != null)
            {
                for (int i = 0; i < Devices.Count; i++)
                    if (Devices[i] != null)
                        copy.Devices.Add(Devices[i].Clone());
            }
            copy.Normalize();
            return copy;
        }

        private static void PruneUnknownMedia(TvPlaylist playlist, HashSet<string> mediaIds)
        {
            for (int i = playlist.Items.Count - 1; i >= 0; i--)
            {
                if (!mediaIds.Contains(playlist.Items[i].MediaId))
                    playlist.Items.RemoveAt(i);
            }
            for (int i = playlist.Music.Count - 1; i >= 0; i--)
            {
                if (!mediaIds.Contains(playlist.Music[i]))
                    playlist.Music.RemoveAt(i);
            }
        }
    }
}
