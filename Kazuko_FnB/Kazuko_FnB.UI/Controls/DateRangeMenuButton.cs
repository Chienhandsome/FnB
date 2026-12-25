using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>Chế độ hiển thị các mục trong menu chọn nhanh khoảng ngày.</summary>
    internal enum DateRangeMenuMode
    {
        /// <summary>Đầy đủ như app gốc cho báo cáo tự sinh (AutoReportView).</summary>
        Full = 0,
        /// <summary>Báo cáo SQL (ReportSqlView): bỏ Từ trước ngày hôm nay, Quý ▸ và Tất cả.</summary>
        SqlReport = 1
    }

    /// <summary>Tham số sự kiện khi người dùng chọn một mốc ngày từ <see cref="DateRangeMenuButton"/>.</summary>
    internal sealed class DateRangeSelectedEventArgs : EventArgs
    {
        public DateRangeSelectedEventArgs(
            AutoReportDatePreset preset,
            int periodNumber,
            DateTime? fromDate,
            DateTime? toDate,
            string label)
        {
            Preset = preset;
            PeriodNumber = periodNumber;
            FromDate = fromDate;
            ToDate = toDate;
            Label = label ?? "";
        }

        public AutoReportDatePreset Preset { get; private set; }
        public int PeriodNumber { get; private set; }
        public DateTime? FromDate { get; private set; }
        public DateTime? ToDate { get; private set; }
        public string Label { get; private set; }
    }

    /// <summary>
    /// Nút mũi tên ▼ nhỏ đặt sau cặp ô Từ/Đến ngày để mở <see cref="ThemedContextMenu"/> chọn nhanh mốc ngày
    /// (spec docs/specs/bao-cao/moc-ngay.md §2). Dùng chung cho AutoReportView và ReportSqlView;
    /// màu sắc lấy từ ThemeManager/ThemeTokens, kích thước theo DPI.
    /// </summary>
    internal sealed class DateRangeMenuButton : FlatButton
    {
        private sealed class MenuPresetTag
        {
            public AutoReportDatePreset Preset;
            public int PeriodNumber;
        }

        private readonly DateRangeMenuMode _mode;
        private readonly Func<DateTime> _referenceDateProvider;
        private readonly Font _arrowFont;
        private ThemedContextMenu _menu;

        public event EventHandler<DateRangeSelectedEventArgs> RangeSelected;

        public DateRangeMenuButton(DateRangeMenuMode mode, Func<DateTime> referenceDateProvider)
        {
            _mode = mode;
            _referenceDateProvider = referenceDateProvider;

            float s = DeviceDpi / 96f;
            _arrowFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize);
            Font = _arrowFont;
            Text = "▼";
            AccessibleName = "Chọn nhanh khoảng ngày";
            Radius = 6;
            BorderWidth = 1.4f;
            Size = new Size((int)(30 * s), (int)(32 * s));
            Margin = new Padding(0, (int)(3 * s), (int)(10 * s), (int)(3 * s));
        }

        public DateRangeMenuMode Mode
        {
            get { return _mode; }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            ShowMenu();
        }

        public void ShowMenu()
        {
            ThemedContextMenu menu = RebuildMenu();
            menu.Show(this, new Point(0, Height));
        }

        private DateTime GetReferenceDate()
        {
            if (_referenceDateProvider != null)
                return _referenceDateProvider().Date;
            return ServerClock.Today;
        }

        private ThemedContextMenu RebuildMenu()
        {
            if (_menu != null)
            {
                _menu.Close();
                _menu.Dispose();
                _menu = null;
            }

            DateTime refDate = GetReferenceDate();
            float s = DeviceDpi / 96f;
            var menu = new ThemedContextMenu();

            // Nhóm 1 (chỉ báo cáo tự sinh): Từ trước ngày hôm nay
            if (_mode == DateRangeMenuMode.Full)
            {
                AddLeafItem(menu, AutoReportDatePreset.BeforeToday, 0,
                    AutoReportDatePresets.GetLabel(AutoReportDatePreset.BeforeToday));
                menu.AddSeparator();
            }

            // Nhóm 2: Hôm nay, Hôm qua
            AddLeafItem(menu, AutoReportDatePreset.Today, 0, AutoReportDatePresets.GetLabel(AutoReportDatePreset.Today));
            AddLeafItem(menu, AutoReportDatePreset.Yesterday, 0, AutoReportDatePresets.GetLabel(AutoReportDatePreset.Yesterday));
            menu.AddSeparator();

            // Nhóm 3: Tuần này, Tuần trước
            AddLeafItem(menu, AutoReportDatePreset.ThisWeek, 0, AutoReportDatePresets.GetLabel(AutoReportDatePreset.ThisWeek));
            AddLeafItem(menu, AutoReportDatePreset.LastWeek, 0, AutoReportDatePresets.GetLabel(AutoReportDatePreset.LastWeek));
            menu.AddSeparator();

            // Nhóm 4: Tháng này, Tháng trước, Tháng ▸ (Tháng 1 .. Tháng hiện tại - 1; ẩn nếu tháng 1)
            AddLeafItem(menu, AutoReportDatePreset.ThisMonth, 0, AutoReportDatePresets.GetLabel(AutoReportDatePreset.ThisMonth));
            AddLeafItem(menu, AutoReportDatePreset.LastMonth, 0, AutoReportDatePresets.GetLabel(AutoReportDatePreset.LastMonth));
            int[] months = AutoReportDatePresets.GetMenuMonths(refDate);
            if (months.Length > 0)
            {
                ToolStripMenuItem monthParent = menu.AddItem(AutoReportDatePresets.GetLabel(AutoReportDatePreset.SpecificMonth), null);
                ConfigureSubMenu(monthParent, menu, s);
                for (int i = 0; i < months.Length; i++)
                {
                    int m = months[i];
                    string lbl = "Tháng " + m.ToString(CultureInfo.InvariantCulture);
                    AddSubLeafItem(monthParent, menu, s, AutoReportDatePreset.SpecificMonth, m, lbl);
                }
            }
            menu.AddSeparator();

            // Nhóm 5: Quý này, Quý trước, Quý ▸ (chỉ báo cáo tự sinh: Quý 1 .. Quý 4)
            AddLeafItem(menu, AutoReportDatePreset.ThisQuarter, 0, AutoReportDatePresets.GetLabel(AutoReportDatePreset.ThisQuarter));
            AddLeafItem(menu, AutoReportDatePreset.LastQuarter, 0, AutoReportDatePresets.GetLabel(AutoReportDatePreset.LastQuarter));
            if (_mode == DateRangeMenuMode.Full)
            {
                ToolStripMenuItem quarterParent = menu.AddItem(AutoReportDatePresets.GetLabel(AutoReportDatePreset.SpecificQuarter), null);
                ConfigureSubMenu(quarterParent, menu, s);
                for (int q = 1; q <= 4; q++)
                {
                    string lbl = "Quý " + q.ToString(CultureInfo.InvariantCulture);
                    AddSubLeafItem(quarterParent, menu, s, AutoReportDatePreset.SpecificQuarter, q, lbl);
                }
            }
            menu.AddSeparator();

            // Nhóm 6: Năm nay, Năm ngoái
            AddLeafItem(menu, AutoReportDatePreset.ThisYear, 0, AutoReportDatePresets.GetLabel(AutoReportDatePreset.ThisYear));
            AddLeafItem(menu, AutoReportDatePreset.LastYear, 0, AutoReportDatePresets.GetLabel(AutoReportDatePreset.LastYear));

            // Nhóm 7 (chỉ báo cáo tự sinh): Tất cả
            if (_mode == DateRangeMenuMode.Full)
            {
                menu.AddSeparator();
                AddLeafItem(menu, AutoReportDatePreset.All, 0, AutoReportDatePresets.GetLabel(AutoReportDatePreset.All));
            }

            _menu = menu;
            return menu;
        }

        private void AddLeafItem(ThemedContextMenu menu, AutoReportDatePreset preset, int periodNumber, string label)
        {
            ToolStripMenuItem item = menu.AddItem(label, delegate
            {
                OnPresetChosen(preset, periodNumber, label);
            });
            item.Tag = new MenuPresetTag { Preset = preset, PeriodNumber = periodNumber };
        }

        private void AddSubLeafItem(
            ToolStripMenuItem parent,
            ThemedContextMenu rootMenu,
            float s,
            AutoReportDatePreset preset,
            int periodNumber,
            string label)
        {
            var sub = new ToolStripMenuItem(label)
            {
                Font = rootMenu.Font,
                Padding = new Padding((int)(6 * s), (int)(5 * s), (int)(14 * s), (int)(5 * s)),
                Tag = new MenuPresetTag { Preset = preset, PeriodNumber = periodNumber }
            };
            sub.Click += delegate { OnPresetChosen(preset, periodNumber, label); };
            parent.DropDownItems.Add(sub);
        }

        private static void ConfigureSubMenu(ToolStripMenuItem parent, ThemedContextMenu rootMenu, float s)
        {
            var dd = parent.DropDown as ToolStripDropDownMenu;
            if (dd == null)
                return;
            dd.ShowImageMargin = false;
            dd.ShowCheckMargin = false;
            dd.DropShadowEnabled = true;
            dd.Padding = new Padding((int)(6 * s));
            dd.Font = rootMenu.Font;
            dd.Renderer = rootMenu.Renderer;
            dd.Resize += delegate { ApplyRoundedDropDown(dd, s); };
        }

        private static void ApplyRoundedDropDown(ToolStripDropDownMenu dd, float s)
        {
            if (dd.Width <= 0 || dd.Height <= 0)
                return;
            using (GraphicsPath gp = Draw.Rounded(new RectangleF(0, 0, dd.Width, dd.Height), 12 * s))
            {
                Region old = dd.Region;
                dd.Region = new Region(gp);
                if (old != null)
                    old.Dispose();
            }
        }

        private void OnPresetChosen(AutoReportDatePreset preset, int periodNumber, string label)
        {
            DateTime refDate = GetReferenceDate();
            DateTime? fromDate;
            DateTime? toDate;
            AutoReportDatePresets.ComputeRange(preset, refDate, periodNumber, out fromDate, out toDate);
            EventHandler<DateRangeSelectedEventArgs> handler = RangeSelected;
            if (handler != null)
                handler(this, new DateRangeSelectedEventArgs(preset, periodNumber, fromDate, toDate, label));
        }

        // ------------------------------------------------------------------ Hỗ trợ selftest

        internal ThemedContextMenu CurrentMenuForTest
        {
            get { return _menu; }
        }

        internal ThemedContextMenu RebuildMenuForTest()
        {
            return RebuildMenu();
        }

        internal bool ClickMenuItemForTest(AutoReportDatePreset preset, int periodNumber = 0)
        {
            ThemedContextMenu menu = RebuildMenu();
            ToolStripMenuItem target = FindMenuItemByPreset(menu.Items, preset, periodNumber);
            if (target == null)
                return false;
            target.PerformClick();
            return true;
        }

        private static ToolStripMenuItem FindMenuItemByPreset(
            ToolStripItemCollection items,
            AutoReportDatePreset preset,
            int periodNumber)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var mi = items[i] as ToolStripMenuItem;
                if (mi == null)
                    continue;
                var tag = mi.Tag as MenuPresetTag;
                if (tag != null && tag.Preset == preset && tag.PeriodNumber == periodNumber)
                    return mi;
                if (mi.HasDropDownItems)
                {
                    ToolStripMenuItem found = FindMenuItemByPreset(mi.DropDownItems, preset, periodNumber);
                    if (found != null)
                        return found;
                }
            }
            return null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_menu != null)
                {
                    _menu.Close();
                    _menu.Dispose();
                    _menu = null;
                }
                _arrowFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
