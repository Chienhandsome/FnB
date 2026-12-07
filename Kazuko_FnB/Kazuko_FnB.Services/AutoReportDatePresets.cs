using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Một mục chọn nhanh khoảng ngày cho ô lọc ngày báo cáo tự sinh.</summary>
    public sealed class AutoReportDatePresetOption
    {
        public AutoReportDatePreset Preset { get; set; }
        public string Label { get; set; }

        public override string ToString()
        {
            return Label ?? "";
        }
    }

    /// <summary>
    /// Tính khoảng ngày theo mốc chọn nhanh (menu chọn ngày đầy đủ &amp; giá trị mặc định FILTERCONFIG.VALUE):
    /// tuần bắt đầu Chủ nhật (Chủ nhật → Thứ Bảy), N ngày gần nhất = T − N, "Tất cả" và "Từ trước ngày hôm nay" hỗ trợ biên rỗng (null).
    /// </summary>
    public static class AutoReportDatePresets
    {
        private static readonly AutoReportDatePresetOption[] Options =
        {
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.BeforeToday, Label = "Từ trước ngày hôm nay" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.Today, Label = "Hôm nay" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.Yesterday, Label = "Hôm qua" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.ThisWeek, Label = "Tuần này" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.LastWeek, Label = "Tuần trước" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.ThisMonth, Label = "Tháng này" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.LastMonth, Label = "Tháng trước" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.SpecificMonth, Label = "Tháng" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.ThisQuarter, Label = "Quý này" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.LastQuarter, Label = "Quý trước" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.SpecificQuarter, Label = "Quý" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.ThisYear, Label = "Năm nay" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.LastYear, Label = "Năm ngoái" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.All, Label = "Tất cả" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.Last7Days, Label = "7 ngày gần nhất" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.Last15Days, Label = "15 ngày gần nhất" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.Last30Days, Label = "30 ngày gần nhất" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.Last45Days, Label = "45 ngày gần nhất" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.Last90Days, Label = "90 ngày gần nhất" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.Custom, Label = "Tùy chọn" }
        };

        public static IList<AutoReportDatePresetOption> AllOptions
        {
            get { return Array.AsReadOnly(Options); }
        }

        public static string GetLabel(AutoReportDatePreset preset)
        {
            for (int i = 0; i < Options.Length; i++)
            {
                if (Options[i].Preset == preset)
                    return Options[i].Label;
            }
            return "Tháng này";
        }

        /// <summary>Danh sách các tháng hiển thị trong menu con "Tháng ▸" (Tháng 1 … Tháng hiện tại − 1; tháng 1 trả mảng rỗng).</summary>
        public static int[] GetMenuMonths(DateTime referenceDate)
        {
            int count = referenceDate.Month - 1;
            if (count <= 0)
                return new int[0];
            var months = new int[count];
            for (int i = 0; i < count; i++)
                months[i] = i + 1;
            return months;
        }

        /// <summary>Đọc tên mặc định từ FILTERCONFIG.VALUE; rỗng hoặc không nhận diện được thì về Tháng này.</summary>
        public static AutoReportDatePreset ParseOrDefault(string rawValue)
        {
            AutoReportDatePreset parsed;
            return TryParse(rawValue, out parsed) ? parsed : AutoReportDatePreset.ThisMonth;
        }

        public static bool TryParse(string rawValue, out AutoReportDatePreset preset)
        {
            preset = AutoReportDatePreset.ThisMonth;
            if (string.IsNullOrWhiteSpace(rawValue))
                return false;

            string s = rawValue.Trim().ToLowerInvariant();
            if (s == "tất cả" || s == "tat ca" || s == "all")
            {
                preset = AutoReportDatePreset.All;
                return true;
            }
            if (s == "từ trước ngày hôm nay" || s == "tu truoc ngay hom nay")
            {
                preset = AutoReportDatePreset.BeforeToday;
                return true;
            }
            if (s == "hôm nay" || s == "hom nay" || s == "today")
            {
                preset = AutoReportDatePreset.Today;
                return true;
            }
            if (s == "hôm qua" || s == "hom qua" || s == "yesterday")
            {
                preset = AutoReportDatePreset.Yesterday;
                return true;
            }
            if (s == "tuần này" || s == "tuan nay" || s == "this week")
            {
                preset = AutoReportDatePreset.ThisWeek;
                return true;
            }
            if (s == "tuần trước" || s == "tuan truoc" || s == "last week")
            {
                preset = AutoReportDatePreset.LastWeek;
                return true;
            }
            if (s == "tháng này" || s == "thang nay" || s == "this month")
            {
                preset = AutoReportDatePreset.ThisMonth;
                return true;
            }
            if (s == "tháng trước" || s == "thang truoc" || s == "last month")
            {
                preset = AutoReportDatePreset.LastMonth;
                return true;
            }
            if (s == "quý này" || s == "quy nay" || s == "this quarter")
            {
                preset = AutoReportDatePreset.ThisQuarter;
                return true;
            }
            if (s == "quý trước" || s == "quy truoc" || s == "last quarter")
            {
                preset = AutoReportDatePreset.LastQuarter;
                return true;
            }
            if (s == "năm nay" || s == "nam nay" || s == "this year")
            {
                preset = AutoReportDatePreset.ThisYear;
                return true;
            }
            if (s == "năm ngoái" || s == "nam ngoai" || s == "last year")
            {
                preset = AutoReportDatePreset.LastYear;
                return true;
            }
            if (s.IndexOf("90", StringComparison.Ordinal) >= 0)
            {
                preset = AutoReportDatePreset.Last90Days;
                return true;
            }
            if (s.IndexOf("45", StringComparison.Ordinal) >= 0)
            {
                preset = AutoReportDatePreset.Last45Days;
                return true;
            }
            if (s.IndexOf("30", StringComparison.Ordinal) >= 0)
            {
                preset = AutoReportDatePreset.Last30Days;
                return true;
            }
            if (s.IndexOf("15", StringComparison.Ordinal) >= 0)
            {
                preset = AutoReportDatePreset.Last15Days;
                return true;
            }
            if (s.IndexOf("7", StringComparison.Ordinal) >= 0)
            {
                preset = AutoReportDatePreset.Last7Days;
                return true;
            }
            return false;
        }

        /// <summary>Tính khoảng ngày của tháng <paramref name="month"/> (1..12) trong năm của <paramref name="referenceDate"/>.</summary>
        public static void ComputeMonthRange(int month, DateTime referenceDate, out DateTime fromDate, out DateTime toDate)
        {
            if (month < 1 || month > 12)
                throw new ArgumentOutOfRangeException("month", "Tháng phải nằm trong khoảng 1..12.");
            int year = referenceDate.Date.Year;
            fromDate = new DateTime(year, month, 1);
            toDate = new DateTime(year, month, DateTime.DaysInMonth(year, month));
        }

        /// <summary>Tính khoảng ngày của quý <paramref name="quarter"/> (1..4) trong năm của <paramref name="referenceDate"/>.</summary>
        public static void ComputeQuarterRange(int quarter, DateTime referenceDate, out DateTime fromDate, out DateTime toDate)
        {
            if (quarter < 1 || quarter > 4)
                throw new ArgumentOutOfRangeException("quarter", "Quý phải nằm trong khoảng 1..4.");
            int year = referenceDate.Date.Year;
            int startMonth = (quarter - 1) * 3 + 1;
            int endMonth = startMonth + 2;
            fromDate = new DateTime(year, startMonth, 1);
            toDate = new DateTime(year, endMonth, DateTime.DaysInMonth(year, endMonth));
        }

        /// <summary>Tính cặp ngày (Từ ngày, Đến ngày; có thể rỗng) theo mốc <paramref name="referenceDate"/>.</summary>
        public static void ComputeRange(
            AutoReportDatePreset preset,
            DateTime referenceDate,
            out DateTime? fromDate,
            out DateTime? toDate)
        {
            ComputeRange(preset, referenceDate, 0, out fromDate, out toDate);
        }

        /// <summary>
        /// Tính cặp ngày (Từ ngày, Đến ngày; có thể rỗng) theo mốc <paramref name="referenceDate"/>;
        /// truyền <paramref name="periodNumber"/> cho <see cref="AutoReportDatePreset.SpecificMonth"/> (1..12)
        /// hoặc <see cref="AutoReportDatePreset.SpecificQuarter"/> (1..4).
        /// </summary>
        public static void ComputeRange(
            AutoReportDatePreset preset,
            DateTime referenceDate,
            int periodNumber,
            out DateTime? fromDate,
            out DateTime? toDate)
        {
            DateTime today = referenceDate.Date;
            switch (preset)
            {
                case AutoReportDatePreset.BeforeToday:
                    fromDate = null;
                    toDate = today;
                    return;

                case AutoReportDatePreset.All:
                    fromDate = null;
                    toDate = null;
                    return;

                case AutoReportDatePreset.Today:
                    fromDate = today;
                    toDate = today;
                    return;

                case AutoReportDatePreset.Yesterday:
                    {
                        DateTime y = today.AddDays(-1);
                        fromDate = y;
                        toDate = y;
                        return;
                    }

                case AutoReportDatePreset.ThisWeek:
                    {
                        // Tuần bắt đầu Chủ nhật (DayOfWeek.Sunday = 0) đến Thứ Bảy (+6).
                        DateTime sun = today.AddDays(-(int)today.DayOfWeek);
                        fromDate = sun;
                        toDate = sun.AddDays(6);
                        return;
                    }

                case AutoReportDatePreset.LastWeek:
                    {
                        DateTime thisSun = today.AddDays(-(int)today.DayOfWeek);
                        fromDate = thisSun.AddDays(-7);
                        toDate = thisSun.AddDays(-1);
                        return;
                    }

                case AutoReportDatePreset.LastMonth:
                    {
                        DateTime prev = new DateTime(today.Year, today.Month, 1).AddMonths(-1);
                        fromDate = prev;
                        toDate = new DateTime(prev.Year, prev.Month, DateTime.DaysInMonth(prev.Year, prev.Month));
                        return;
                    }

                case AutoReportDatePreset.SpecificMonth:
                    {
                        DateTime mf, mt;
                        ComputeMonthRange(periodNumber, today, out mf, out mt);
                        fromDate = mf;
                        toDate = mt;
                        return;
                    }

                case AutoReportDatePreset.ThisQuarter:
                    {
                        int q = (today.Month - 1) / 3 + 1;
                        DateTime qf, qt;
                        ComputeQuarterRange(q, today, out qf, out qt);
                        fromDate = qf;
                        toDate = qt;
                        return;
                    }

                case AutoReportDatePreset.LastQuarter:
                    {
                        int q = (today.Month - 1) / 3 + 1;
                        int prevQ = q == 1 ? 4 : q - 1;
                        int prevYear = q == 1 ? today.Year - 1 : today.Year;
                        DateTime lqf, lqt;
                        ComputeQuarterRange(prevQ, new DateTime(prevYear, 1, 1), out lqf, out lqt);
                        fromDate = lqf;
                        toDate = lqt;
                        return;
                    }

                case AutoReportDatePreset.SpecificQuarter:
                    {
                        DateTime sqf, sqt;
                        ComputeQuarterRange(periodNumber, today, out sqf, out sqt);
                        fromDate = sqf;
                        toDate = sqt;
                        return;
                    }

                case AutoReportDatePreset.ThisYear:
                    fromDate = new DateTime(today.Year, 1, 1);
                    toDate = new DateTime(today.Year, 12, 31);
                    return;

                case AutoReportDatePreset.LastYear:
                    fromDate = new DateTime(today.Year - 1, 1, 1);
                    toDate = new DateTime(today.Year - 1, 12, 31);
                    return;

                case AutoReportDatePreset.Last7Days:
                    fromDate = today.AddDays(-7);
                    toDate = today;
                    return;

                case AutoReportDatePreset.Last15Days:
                    fromDate = today.AddDays(-15);
                    toDate = today;
                    return;

                case AutoReportDatePreset.Last30Days:
                    fromDate = today.AddDays(-30);
                    toDate = today;
                    return;

                case AutoReportDatePreset.Last45Days:
                    fromDate = today.AddDays(-45);
                    toDate = today;
                    return;

                case AutoReportDatePreset.Last90Days:
                    fromDate = today.AddDays(-90);
                    toDate = today;
                    return;

                default:
                    fromDate = new DateTime(today.Year, today.Month, 1);
                    toDate = new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
                    return;
            }
        }

        /// <summary>Tính cặp ngày không rỗng theo mốc <paramref name="referenceDate"/> (giữ tương thích cho mốc có đủ hai biên).</summary>
        public static void ComputeRange(
            AutoReportDatePreset preset,
            DateTime referenceDate,
            out DateTime fromDate,
            out DateTime toDate)
        {
            DateTime? f, t;
            ComputeRange(preset, referenceDate, 0, out f, out t);
            fromDate = f ?? DateTime.MinValue;
            toDate = t ?? DateTime.MaxValue;
        }
    }
}
