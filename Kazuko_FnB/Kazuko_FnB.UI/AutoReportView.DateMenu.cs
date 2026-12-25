using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần dựng ô khoảng ngày (Từ / Đến + nút mũi tên ▼ mở menu chọn mốc ngày đầy đủ)
    /// và áp giá trị mặc định FILTERCONFIG (gồm "Tất cả" để hai ô rỗng) cho <see cref="AutoReportView"/>.
    /// </summary>
    internal sealed partial class AutoReportView
    {
        private void BuildDateRangeFilterControls(FilterUiEntry entry, float s)
        {
            string caption = string.IsNullOrWhiteSpace(entry.Field.Label) ? "Ngày" : entry.Field.Label.Trim();
            Label captionLabel = MakeFlowLabel(caption, s);

            var fromBox = new DateBox(true);
            fromBox.Inner.Font = _bodyFont;
            fromBox.Size = new Size((int)(126 * s), (int)(32 * s));
            fromBox.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(6 * s), (int)(3 * s));

            var toBox = new DateBox(true);
            toBox.Inner.Font = _bodyFont;
            toBox.Size = new Size((int)(126 * s), (int)(32 * s));
            toBox.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(2 * s), (int)(3 * s));

            var menuBtn = new DateRangeMenuButton(DateRangeMenuMode.Full, GetServerDateForDateMenu);
            menuBtn.Margin = new Padding(0, (int)(3 * s), (int)(10 * s), (int)(3 * s));
            menuBtn.RangeSelected += delegate (object sender, DateRangeSelectedEventArgs e)
            {
                fromBox.NullableValue = e.FromDate;
                toBox.NullableValue = e.ToDate;
            };

            entry.FromBox = fromBox;
            entry.ToBox = toBox;
            entry.DateMenuButton = menuBtn;

            FilterGroup.Add(_topBar, captionLabel, MakeFlowLabel("Từ", s), fromBox);
            FilterGroup.Add(_topBar, MakeFlowLabel("Đến", s), toBox, menuBtn);
        }

        private static void ApplyDateRangeDefault(FilterUiEntry entry, DateTime serverDate)
        {
            AutoReportDatePreset defPreset = AutoReportDatePresets.ParseOrDefault(entry.Field.DefaultValue);
            DateTime? fromD;
            DateTime? toD;
            AutoReportDatePresets.ComputeRange(defPreset, serverDate, out fromD, out toD);
            entry.FromBox.NullableValue = fromD;
            entry.ToBox.NullableValue = toD;
        }

        private DateTime GetServerDateForDateMenu()
        {
            return _context != null ? _context.ServerDate.Date : ServerClock.Today;
        }

        // ------------------------------------------------------------------ Hỗ trợ selftest menu mốc ngày

        internal FlowLayoutPanel TopBarForTest
        {
            get { return _topBar; }
        }

        internal DateRangeMenuButton FindDateMenuButtonForTest()
        {
            for (int i = 0; i < _filterEntries.Count; i++)
            {
                FilterUiEntry e = _filterEntries[i];
                if (e.Field.Kind == AutoReportFilterKind.DateRange && e.DateMenuButton != null)
                    return e.DateMenuButton;
            }
            return null;
        }

        internal bool SelectDatePresetForTest(AutoReportDatePreset preset)
        {
            return SelectDatePresetForTest(preset, 0);
        }

        internal bool SelectDatePresetForTest(AutoReportDatePreset preset, int periodNumber)
        {
            DateRangeMenuButton btn = FindDateMenuButtonForTest();
            return btn != null && btn.ClickMenuItemForTest(preset, periodNumber);
        }

        internal Dictionary<string, AutoReportFilterValue> CollectFilterValuesForTest()
        {
            return CollectFilterValues();
        }
    }
}
