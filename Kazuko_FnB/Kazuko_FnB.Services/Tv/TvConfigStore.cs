using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Tv
{
    /// <summary>
    /// Kho đọc/ghi file tv-config.dat (JSON UTF-8) cạnh DATA.FDB (theo mẫu CustomerDisplaySettingsStore).
    /// File thiếu/hỏng trả cấu hình rỗng + danh sách "Mặc định", không ném lỗi; ghi file tạm rồi đổi tên; thread-safe.
    /// </summary>
    public sealed class TvConfigStore
    {
        public const string DefaultFileName = "tv-config.dat";

        private static readonly object FileLock = new object();
        private readonly string _filePath;

        public TvConfigStore(string databasePath = null)
        {
            _filePath = ResolveFilePath(databasePath);
        }

        private TvConfigStore(string explicitFilePath, bool isExplicit)
        {
            _filePath = isExplicit ? explicitFilePath : ResolveFilePath(explicitFilePath);
        }

        public static TvConfigStore FromFilePath(string filePath)
        {
            return new TvConfigStore(filePath, true);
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

        public TvConfig Load()
        {
            lock (FileLock)
            {
                return LoadLocked();
            }
        }

        public void Save(TvConfig config)
        {
            TvConfig clean = (config ?? TvConfig.CreateDefault()).Clone();
            lock (FileLock)
            {
                WriteLocked(clean);
            }
        }

        /// <summary>Đọc-sửa-ghi nguyên tử dưới cùng một khóa (dùng cho thao tác media tức thì và đợt 2).</summary>
        public TvConfig Update(Action<TvConfig> mutator)
        {
            lock (FileLock)
            {
                TvConfig current = LoadLocked();
                if (mutator != null)
                    mutator(current);
                current.Normalize();
                WriteLocked(current);
                return current.Clone();
            }
        }

        private TvConfig LoadLocked()
        {
            try
            {
                if (!File.Exists(_filePath))
                    return TvConfig.CreateDefault();
                string raw = File.ReadAllText(_filePath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(raw))
                    return TvConfig.CreateDefault();

                JObject obj = JObject.Parse(raw);
                var cfg = new TvConfig();
                ReadMediaList(obj["media"] as JArray, cfg.Media);
                ReadPlaylistList(obj["playlists"] as JArray, cfg.Playlists);
                ReadDeviceList(obj["devices"] as JArray, cfg.Devices);
                cfg.Normalize();
                return cfg;
            }
            catch
            {
                return TvConfig.CreateDefault();
            }
        }

        private static void ReadMediaList(JArray arr, List<TvMedia> target)
        {
            if (arr == null)
                return;
            for (int i = 0; i < arr.Count; i++)
            {
                var item = arr[i] as JObject;
                if (item == null)
                    continue;
                int kindVal = ReadInt(item, "kind", 0);
                target.Add(new TvMedia
                {
                    Id = ReadStr(item, "id"),
                    DisplayName = ReadStr(item, "displayName"),
                    Kind = TvMedia.NormalizeKind((TvMediaKind)kindVal),
                    FileName = ReadStr(item, "fileName"),
                    SizeBytes = ReadLong(item, "sizeBytes", 0),
                    DurationSeconds = ReadNullableInt(item, "durationSeconds"),
                    AddedAt = ReadDateTime(item, "addedAt") ?? DateTime.MinValue
                });
            }
        }

        private static void ReadPlaylistList(JArray arr, List<TvPlaylist> target)
        {
            if (arr == null)
                return;
            for (int i = 0; i < arr.Count; i++)
            {
                var item = arr[i] as JObject;
                if (item == null)
                    continue;
                var pl = new TvPlaylist
                {
                    Id = ReadStr(item, "id"),
                    Name = ReadStr(item, "name"),
                    PauseMusicOnClip = ReadBool(item, "pauseMusicOnClip", true)
                };

                var itemsArr = item["items"] as JArray;
                if (itemsArr != null)
                {
                    for (int j = 0; j < itemsArr.Count; j++)
                    {
                        var it = itemsArr[j] as JObject;
                        if (it == null)
                            continue;
                        var pi = new TvPlaylistItem
                        {
                            MediaId = ReadStr(it, "mediaId"),
                            ImageSeconds = ReadInt(it, "imageSeconds", TvPlaylistItem.DefaultImageSeconds),
                            Enabled = ReadBool(it, "enabled", true),
                            FromTime = ReadNullableStr(it, "fromTime"),
                            ToTime = ReadNullableStr(it, "toTime"),
                            Days = ReadIntList(it["days"] as JArray)
                        };
                        pl.Items.Add(pi);
                    }
                }

                var musicArr = item["music"] as JArray;
                if (musicArr != null)
                {
                    for (int j = 0; j < musicArr.Count; j++)
                    {
                        if (musicArr[j] != null && musicArr[j].Type == JTokenType.String)
                            pl.Music.Add((string)musicArr[j]);
                    }
                }
                target.Add(pl);
            }
        }

        private static void ReadDeviceList(JArray arr, List<TvDevice> target)
        {
            if (arr == null)
                return;
            for (int i = 0; i < arr.Count; i++)
            {
                var item = arr[i] as JObject;
                if (item == null)
                    continue;
                int transVal = ReadInt(item, "transition", (int)TvTransition.Fade);
                target.Add(new TvDevice
                {
                    Id = ReadStr(item, "id"),
                    Name = ReadStr(item, "name"),
                    AreaId = ReadNullableStr(item, "areaId"),
                    PlaylistId = ReadStr(item, "playlistId"),
                    Ticker = ReadStr(item, "ticker"),
                    Volume = ReadInt(item, "volume", TvDevice.DefaultVolume),
                    Transition = TvDevice.NormalizeTransition((TvTransition)transVal),
                    TokenHash = ReadStr(item, "tokenHash"),
                    PairedIp = ReadStr(item, "pairedIp"),
                    LastSeenAt = ReadDateTime(item, "lastSeenAt"),
                    LastIp = ReadStr(item, "lastIp"),
                    NowPlaying = ReadStr(item, "nowPlaying"),
                    LastError = ReadStr(item, "lastError")
                });
            }
        }

        private void WriteLocked(TvConfig cfg)
        {
            string dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var root = new JObject
            {
                ["media"] = BuildMediaArray(cfg.Media),
                ["playlists"] = BuildPlaylistsArray(cfg.Playlists),
                ["devices"] = BuildDevicesArray(cfg.Devices)
            };

            string json = root.ToString(Formatting.Indented);
            string tempPath = _filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tempPath, json, new UTF8Encoding(false));
                if (File.Exists(_filePath))
                {
                    try
                    {
                        File.Replace(tempPath, _filePath, null, true);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Delete(_filePath);
                        File.Move(tempPath, _filePath);
                    }
                    catch (IOException)
                    {
                        File.Delete(_filePath);
                        File.Move(tempPath, _filePath);
                    }
                }
                else
                {
                    File.Move(tempPath, _filePath);
                }
            }
            catch
            {
                try
                {
                    if (File.Exists(tempPath))
                        File.Delete(tempPath);
                }
                catch
                {
                }
                throw;
            }
        }

        private static JArray BuildMediaArray(List<TvMedia> list)
        {
            var arr = new JArray();
            if (list == null)
                return arr;
            for (int i = 0; i < list.Count; i++)
            {
                TvMedia m = list[i];
                if (m == null)
                    continue;
                arr.Add(new JObject
                {
                    ["id"] = m.Id ?? "",
                    ["displayName"] = m.DisplayName ?? "",
                    ["kind"] = (int)m.Kind,
                    ["fileName"] = m.FileName ?? "",
                    ["sizeBytes"] = m.SizeBytes,
                    ["durationSeconds"] = m.DurationSeconds.HasValue ? (JToken)m.DurationSeconds.Value : new JValue((object)null),
                    ["addedAt"] = m.AddedAt == DateTime.MinValue ? "" : m.AddedAt.ToString("O", CultureInfo.InvariantCulture)
                });
            }
            return arr;
        }

        private static JArray BuildPlaylistsArray(List<TvPlaylist> list)
        {
            var arr = new JArray();
            if (list == null)
                return arr;
            for (int i = 0; i < list.Count; i++)
            {
                TvPlaylist p = list[i];
                if (p == null)
                    continue;
                var itemsArr = new JArray();
                if (p.Items != null)
                {
                    for (int j = 0; j < p.Items.Count; j++)
                    {
                        TvPlaylistItem it = p.Items[j];
                        if (it == null)
                            continue;
                        var daysArr = new JArray();
                        if (it.Days != null)
                        {
                            for (int k = 0; k < it.Days.Count; k++)
                                daysArr.Add(it.Days[k]);
                        }
                        itemsArr.Add(new JObject
                        {
                            ["mediaId"] = it.MediaId ?? "",
                            ["imageSeconds"] = it.ImageSeconds,
                            ["enabled"] = it.Enabled,
                            ["fromTime"] = string.IsNullOrEmpty(it.FromTime) ? new JValue((object)null) : (JToken)it.FromTime,
                            ["toTime"] = string.IsNullOrEmpty(it.ToTime) ? new JValue((object)null) : (JToken)it.ToTime,
                            ["days"] = daysArr
                        });
                    }
                }
                var musicArr = new JArray();
                if (p.Music != null)
                {
                    for (int j = 0; j < p.Music.Count; j++)
                        musicArr.Add(p.Music[j] ?? "");
                }
                arr.Add(new JObject
                {
                    ["id"] = p.Id ?? "",
                    ["name"] = p.Name ?? "",
                    ["pauseMusicOnClip"] = p.PauseMusicOnClip,
                    ["items"] = itemsArr,
                    ["music"] = musicArr
                });
            }
            return arr;
        }

        private static JArray BuildDevicesArray(List<TvDevice> list)
        {
            var arr = new JArray();
            if (list == null)
                return arr;
            for (int i = 0; i < list.Count; i++)
            {
                TvDevice d = list[i];
                if (d == null)
                    continue;
                arr.Add(new JObject
                {
                    ["id"] = d.Id ?? "",
                    ["name"] = d.Name ?? "",
                    ["areaId"] = string.IsNullOrEmpty(d.AreaId) ? new JValue((object)null) : (JToken)d.AreaId,
                    ["playlistId"] = d.PlaylistId ?? TvConfig.DefaultPlaylistId,
                    ["ticker"] = d.Ticker ?? "",
                    ["volume"] = d.Volume,
                    ["transition"] = (int)d.Transition,
                    ["tokenHash"] = d.TokenHash ?? "",
                    ["pairedIp"] = d.PairedIp ?? "",
                    ["lastSeenAt"] = d.LastSeenAt.HasValue ? (JToken)d.LastSeenAt.Value.ToString("O", CultureInfo.InvariantCulture) : new JValue((object)null),
                    ["lastIp"] = d.LastIp ?? "",
                    ["nowPlaying"] = d.NowPlaying ?? "",
                    ["lastError"] = d.LastError ?? ""
                });
            }
            return arr;
        }

        private static string ReadStr(JObject obj, string key)
        {
            JToken tok = obj[key];
            return tok != null && tok.Type == JTokenType.String ? ((string)tok ?? "") : "";
        }

        private static string ReadNullableStr(JObject obj, string key)
        {
            JToken tok = obj[key];
            if (tok == null || tok.Type != JTokenType.String)
                return null;
            string s = (string)tok;
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        private static int ReadInt(JObject obj, string key, int fallback)
        {
            JToken tok = obj[key];
            if (tok == null)
                return fallback;
            if (tok.Type == JTokenType.Integer)
                return (int)tok;
            int v;
            return int.TryParse(tok.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        private static int? ReadNullableInt(JObject obj, string key)
        {
            JToken tok = obj[key];
            if (tok == null || tok.Type == JTokenType.Null)
                return null;
            if (tok.Type == JTokenType.Integer)
                return (int)tok;
            int v;
            return int.TryParse(tok.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? (int?)v : null;
        }

        private static long ReadLong(JObject obj, string key, long fallback)
        {
            JToken tok = obj[key];
            if (tok == null)
                return fallback;
            if (tok.Type == JTokenType.Integer)
                return (long)tok;
            long v;
            return long.TryParse(tok.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        private static bool ReadBool(JObject obj, string key, bool fallback)
        {
            JToken tok = obj[key];
            if (tok != null && tok.Type == JTokenType.Boolean)
                return (bool)tok;
            return fallback;
        }

        private static DateTime? ReadDateTime(JObject obj, string key)
        {
            JToken tok = obj[key];
            if (tok == null || tok.Type == JTokenType.Null)
                return null;
            if (tok.Type == JTokenType.Date)
                return (DateTime)tok;
            string s = tok.ToString();
            if (string.IsNullOrWhiteSpace(s))
                return null;
            DateTime dt;
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dt))
                return dt;
            return null;
        }

        private static List<int> ReadIntList(JArray arr)
        {
            var list = new List<int>();
            if (arr == null)
                return list;
            for (int i = 0; i < arr.Count; i++)
            {
                if (arr[i] != null && arr[i].Type == JTokenType.Integer)
                    list.Add((int)arr[i]);
            }
            return list;
        }
    }
}
