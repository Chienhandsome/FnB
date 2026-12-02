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
    /// Tính khoảng ngày theo nút chọn nhanh (Hôm nay, Tuần này, Tháng này, Năm nay, 7/15/30/45/90 ngày gần nhất)
    /// và đọc giá trị mặc định từ FILTERCONFIG.VALUE (rỗng thì Tháng này).
    /// </summary>
    public static class AutoReportDatePresets
    {
        private static readonly AutoReportDatePresetOption[] Options =
        {
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.Today, Label = "Hôm nay" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.ThisWeek, Label = "Tuần này" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.ThisMonth, Label = "Tháng này" },
            new AutoReportDatePresetOption { Preset = AutoReportDatePreset.ThisYear, Label = "Năm nay" },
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
            if (s == "hôm nay" || s == "hom nay" || s == "today")
            {
                preset = AutoReportDatePreset.Today;
                return true;
            }
            if (s == "tuần này" || s == "tuan nay" || s == "this week")
            {
                preset = AutoReportDatePreset.ThisWeek;
                return true;
            }
            if (s == "tháng này" || s == "thang nay" || s == "this month")
            {
                preset = AutoReportDatePreset.ThisMonth;
                return true;
            }
            if (s == "năm nay" || s == "nam nay" || s == "this year")
            {
                preset = AutoReportDatePreset.ThisYear;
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

        /// <summary>Tính cặp ngày (Từ ngày, Đến ngày) theo mốc <paramref name="referenceDate"/>.</summary>
        public static void ComputeRange(
            AutoReportDatePreset preset,
            DateTime referenceDate,
            out DateTime fromDate,
            out DateTime toDate)
        {
            DateTime today = referenceDate.Date;
            switch (preset)
            {
                case AutoReportDatePreset.Today:
                    fromDate = today;
                    toDate = today;
                    return;

                case AutoReportDatePreset.ThisWeek:
                    {
                        int offset = ((int)today.DayOfWeek + 6) % 7;
                        fromDate = today.AddDays(-offset);
                        toDate = fromDate.AddDays(6);
                        return;
                    }

                case AutoReportDatePreset.ThisYear:
                    fromDate = new DateTime(today.Year, 1, 1);
                    toDate = new DateTime(today.Year, 12, 31);
                    return;

                case AutoReportDatePreset.Last7Days:
                    fromDate = today.AddDays(-6);
                    toDate = today;
                    return;

                case AutoReportDatePreset.Last15Days:
                    fromDate = today.AddDays(-14);
                    toDate = today;
                    return;

                case AutoReportDatePreset.Last30Days:
                    fromDate = today.AddDays(-29);
                    toDate = today;
                    return;

                case AutoReportDatePreset.Last45Days:
                    fromDate = today.AddDays(-44);
                    toDate = today;
                    return;

                case AutoReportDatePreset.Last90Days:
                    fromDate = today.AddDays(-89);
                    toDate = today;
                    return;

                default:
                    fromDate = new DateTime(today.Year, today.Month, 1);
                    toDate = new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
                    return;
            }
        }
    }
}
