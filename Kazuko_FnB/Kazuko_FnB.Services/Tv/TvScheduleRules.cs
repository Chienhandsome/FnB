using System;
using System.Collections.Generic;
using System.Globalization;

namespace Kazuko_FnB.Services.Tv
{
    /// <summary>
    /// Luật thuần kiểm tra lịch chiếu theo khung giờ + thứ trong tuần và lọc danh sách mục phát được.
    /// Không phụ thuộc WinForms hay đồng hồ hệ thống (truyền <paramref name="now"/> làm tham số; đợt 2 dùng lại).
    /// </summary>
    public static class TvScheduleRules
    {
        private static readonly string[] TimeFormats = { "HH:mm", "H:mm" };
        private static readonly string[] DayLabels = { "", "T2", "T3", "T4", "T5", "T6", "T7", "CN" };

        /// <summary>Đổi DayOfWeek của .NET sang số thứ ISO (1 = T2 .. 6 = T7, 7 = CN).</summary>
        public static int ToIsoDayOfWeek(DayOfWeek dayOfWeek)
        {
            return dayOfWeek == DayOfWeek.Sunday ? 7 : (int)dayOfWeek;
        }

        /// <summary>Nhãn hiển thị của thứ (1..7 -> T2..CN).</summary>
        public static string DayLabel(int isoDay)
        {
            return isoDay >= 1 && isoDay <= 7 ? DayLabels[isoDay] : "";
        }

        public static bool TryParseTime(string text, out TimeSpan time)
        {
            time = TimeSpan.Zero;
            if (string.IsNullOrWhiteSpace(text))
                return false;
            string s = text.Trim();
            DateTime dt;
            if (!DateTime.TryParseExact(s, TimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                return false;
            time = new TimeSpan(dt.Hour, dt.Minute, 0);
            return true;
        }

        public static string NormalizeTimeString(string text)
        {
            TimeSpan ts;
            if (!TryParseTime(text, out ts))
                return "";
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", ts.Hours, ts.Minutes);
        }

        /// <summary>
        /// Kiểm tra khung giờ hợp lệ: cả hai trống (= cả ngày), hoặc đủ HH:mm và Đến giờ lớn hơn Từ giờ.
        /// </summary>
        public static bool IsValidTimeRange(string fromTime, string toTime, out string errorMessage)
        {
            errorMessage = null;
            bool hasFrom = !string.IsNullOrWhiteSpace(fromTime);
            bool hasTo = !string.IsNullOrWhiteSpace(toTime);
            if (!hasFrom && !hasTo)
                return true;
            if (!hasFrom || !hasTo)
            {
                errorMessage = "Cần nhập đủ cả Từ giờ và Đến giờ, hoặc để trống cả hai (cả ngày).";
                return false;
            }
            TimeSpan from;
            if (!TryParseTime(fromTime, out from))
            {
                errorMessage = "Từ giờ không hợp lệ (định dạng HH:mm, ví dụ 06:00).";
                return false;
            }
            TimeSpan to;
            if (!TryParseTime(toTime, out to))
            {
                errorMessage = "Đến giờ không hợp lệ (định dạng HH:mm, ví dụ 10:00).";
                return false;
            }
            if (to <= from)
            {
                errorMessage = "Đến giờ phải lớn hơn Từ giờ.";
                return false;
            }
            return true;
        }

        /// <summary>Chuẩn hóa danh sách ngày (lọc 1..7, loại trùng, xếp tăng dần; chọn đủ 7 ngày = rỗng / mọi ngày).</summary>
        public static List<int> NormalizeDays(IEnumerable<int> days)
        {
            var result = new List<int>();
            if (days == null)
                return result;
            var seen = new HashSet<int>();
            foreach (int d in days)
            {
                if (d >= 1 && d <= 7 && seen.Add(d))
                    result.Add(d);
            }
            if (result.Count == 7)
                return new List<int>();
            result.Sort();
            return result;
        }

        /// <summary>Kiểm tra một mục có khớp thời điểm <paramref name="now"/> về cả ngày trong tuần lẫn khung giờ không.</summary>
        public static bool IsMatch(TvPlaylistItem item, DateTime now)
        {
            if (item == null)
                return false;

            if (item.Days != null && item.Days.Count > 0)
            {
                int isoDay = ToIsoDayOfWeek(now.DayOfWeek);
                if (!item.Days.Contains(isoDay))
                    return false;
            }

            bool hasFrom = !string.IsNullOrWhiteSpace(item.FromTime);
            bool hasTo = !string.IsNullOrWhiteSpace(item.ToTime);
            if (!hasFrom && !hasTo)
                return true;

            TimeSpan from;
            TimeSpan to;
            if (!TryParseTime(item.FromTime, out from) || !TryParseTime(item.ToTime, out to) || to <= from)
                return true;

            TimeSpan current = now.TimeOfDay;
            return current >= from && current < to;
        }

        /// <summary>
        /// Lọc danh sách mục hình phát được tại <paramref name="now"/>:
        /// đang bật (Enabled), có media ảnh/clip hợp lệ, còn file trên đĩa (qua <paramref name="fileExists"/>), và khớp lịch chiếu.
        /// </summary>
        public static List<TvPlaylistItem> FilterPlayableItems(
            TvPlaylist playlist,
            IList<TvMedia> mediaList,
            Func<TvMedia, bool> fileExists,
            DateTime now)
        {
            var result = new List<TvPlaylistItem>();
            if (playlist == null || playlist.Items == null || mediaList == null)
                return result;

            Dictionary<string, TvMedia> mediaMap = BuildMediaMap(mediaList);
            for (int i = 0; i < playlist.Items.Count; i++)
            {
                TvPlaylistItem item = playlist.Items[i];
                if (item == null || !item.Enabled || string.IsNullOrWhiteSpace(item.MediaId))
                    continue;
                TvMedia media;
                if (!mediaMap.TryGetValue(item.MediaId, out media) || media == null)
                    continue;
                if (media.Kind != TvMediaKind.Image && media.Kind != TvMediaKind.Clip)
                    continue;
                if (fileExists != null && !fileExists(media))
                    continue;
                if (!IsMatch(item, now))
                    continue;
                result.Add(item);
            }
            return result;
        }

        /// <summary>Lọc danh sách nhạc nền phát được (có media loại Nhạc và còn file).</summary>
        public static List<TvMedia> FilterPlayableMusic(
            TvPlaylist playlist,
            IList<TvMedia> mediaList,
            Func<TvMedia, bool> fileExists)
        {
            var result = new List<TvMedia>();
            if (playlist == null || playlist.Music == null || mediaList == null)
                return result;

            Dictionary<string, TvMedia> mediaMap = BuildMediaMap(mediaList);
            for (int i = 0; i < playlist.Music.Count; i++)
            {
                string id = playlist.Music[i];
                if (string.IsNullOrWhiteSpace(id))
                    continue;
                TvMedia media;
                if (!mediaMap.TryGetValue(id, out media) || media == null)
                    continue;
                if (media.Kind != TvMediaKind.Music)
                    continue;
                if (fileExists != null && !fileExists(media))
                    continue;
                result.Add(media);
            }
            return result;
        }

        public static string FormatTimeRange(string fromTime, string toTime)
        {
            string from = NormalizeTimeString(fromTime);
            string to = NormalizeTimeString(toTime);
            string err;
            if (from.Length == 0 || to.Length == 0 || !IsValidTimeRange(from, to, out err))
                return "Cả ngày";
            return from + "–" + to;
        }

        public static string FormatDays(IList<int> days)
        {
            List<int> norm = NormalizeDays(days);
            if (norm.Count == 0)
                return "Mọi ngày";
            var labels = new string[norm.Count];
            for (int i = 0; i < norm.Count; i++)
                labels[i] = DayLabel(norm[i]);
            return string.Join(", ", labels);
        }

        private static Dictionary<string, TvMedia> BuildMediaMap(IList<TvMedia> mediaList)
        {
            var map = new Dictionary<string, TvMedia>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < mediaList.Count; i++)
            {
                TvMedia m = mediaList[i];
                if (m != null && !string.IsNullOrWhiteSpace(m.Id) && !map.ContainsKey(m.Id))
                    map[m.Id] = m;
            }
            return map;
        }
    }
}
