using System;
using System.Globalization;

namespace Kazuko_FnB.Services
{
    /// <summary>Mốc dùng thử: ngày bắt đầu (lần đăng nhập đầu tiên) và ngày dùng gần nhất.</summary>
    public sealed class TrialStamp
    {
        public DateTime StartDate { get; set; }
        public DateTime LastUsedDate { get; set; }
    }

    /// <summary>Hạn dùng thử 7 ngày theo ngày lịch kể từ lần đăng nhập thành công đầu tiên (theo-kivaro/nghiep-vu.md §5).</summary>
    public static class TrialRules
    {
        public const int TrialDays = 7;
        private const string DateFormat = "yyyy-MM-dd";

        /// <summary>Ngày bắt đầu còn 7, +1 ngày còn 6, +6 ngày còn 1, +7 ngày còn 0; luôn nằm trong [0, TrialDays].</summary>
        public static int DaysLeft(DateTime startDate, DateTime effectiveToday)
        {
            int left = TrialDays - (effectiveToday.Date - startDate.Date).Days;
            return Math.Max(0, Math.Min(TrialDays, left));
        }

        /// <summary>Trước lần đăng nhập đầu tiên (<paramref name="stamp"/> == null) coi như còn đủ 7 ngày.</summary>
        public static int DaysLeft(TrialStamp stamp, DateTime machineToday)
        {
            if (stamp == null)
                return TrialDays;
            DateTime effectiveToday = machineToday.Date > stamp.LastUsedDate.Date
                ? machineToday.Date
                : stamp.LastUsedDate.Date;
            return DaysLeft(stamp.StartDate, effectiveToday);
        }

        /// <summary>Định dạng chuỗi lưu mốc: yyyy-MM-dd|yyyy-MM-dd.</summary>
        public static string FormatStamp(TrialStamp stamp)
        {
            if (stamp == null)
                return "";
            return stamp.StartDate.Date.ToString(DateFormat, CultureInfo.InvariantCulture)
                + "|"
                + stamp.LastUsedDate.Date.ToString(DateFormat, CultureInfo.InvariantCulture);
        }

        /// <summary>Đọc chuỗi mốc dạng yyyy-MM-dd|yyyy-MM-dd; chuỗi sai hoặc rỗng trả null.</summary>
        public static TrialStamp ParseStamp(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;
            string[] parts = text.Trim().Split('|');
            if (parts.Length != 2)
                return null;
            DateTime start, last;
            if (!DateTime.TryParseExact(parts[0].Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out start))
                return null;
            if (!DateTime.TryParseExact(parts[1].Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out last))
                return null;
            return new TrialStamp { StartDate = start.Date, LastUsedDate = last.Date };
        }

        public static bool SameStamp(TrialStamp a, TrialStamp b)
        {
            if (a == null || b == null)
                return a == null && b == null;
            return a.StartDate.Date == b.StartDate.Date && a.LastUsedDate.Date == b.LastUsedDate.Date;
        }

        /// <summary>
        /// Hàm hợp nhất thuần từ nhiều nơi lưu:
        /// bắt đầu = sớm nhất trong các nơi có; dùng gần nhất = trễ nhất;
        /// hôm nay hiệu lực = max(ngày máy, dùng gần nhất).
        /// Chưa có nơi nào có mốc: <paramref name="createIfMissing"/> = true thì khởi tạo bằng ngày máy, ngược lại trả null.
        /// </summary>
        public static TrialStamp Merge(DateTime machineToday, bool createIfMissing, params TrialStamp[] sources)
        {
            DateTime today = machineToday.Date;
            DateTime? earliestStart = null;
            DateTime? latestUsed = null;

            if (sources != null)
            {
                for (int i = 0; i < sources.Length; i++)
                {
                    TrialStamp s = sources[i];
                    if (s == null)
                        continue;
                    DateTime st = s.StartDate.Date;
                    DateTime lu = s.LastUsedDate.Date;
                    if (!earliestStart.HasValue || st < earliestStart.Value)
                        earliestStart = st;
                    if (!latestUsed.HasValue || lu > latestUsed.Value)
                        latestUsed = lu;
                }
            }

            if (!earliestStart.HasValue)
            {
                if (!createIfMissing)
                    return null;
                return new TrialStamp { StartDate = today, LastUsedDate = today };
            }

            DateTime effectiveToday = latestUsed.HasValue && latestUsed.Value > today
                ? latestUsed.Value
                : today;
            if (effectiveToday < earliestStart.Value)
                effectiveToday = earliestStart.Value;

            return new TrialStamp
            {
                StartDate = earliestStart.Value,
                LastUsedDate = effectiveToday
            };
        }
    }
}
