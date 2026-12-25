using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Tv
{
    /// <summary>
    /// Hộp nhỏ chỉnh khung giờ (Từ–Đến HH:mm hoặc cả ngày) và 7 ô tích ngày trong tuần (T2…CN)
    /// cho một mục trong danh sách phát (docs/specs/tv-quang-cao/giao-dien.md §1 Tab 3).
    /// </summary>
    internal sealed class TvScheduleDialog : ThemedDialog
    {
        private readonly Font _font;
        private readonly Font _smallFont;
        private readonly ThemedCheckBox _chkAllDay = new ThemedCheckBox { Text = "Chiếu cả ngày (không giới hạn khung giờ)", AutoSize = true };
        private readonly TimeBox _timeFrom = new TimeBox { CustomFormat = "HH:mm" };
        private readonly TimeBox _timeTo = new TimeBox { CustomFormat = "HH:mm" };
        private readonly ThemedCheckBox[] _dayChecks = new ThemedCheckBox[7];
        private readonly Label _lblDaysHint = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            Tag = "muted",
            Text = "Bỏ chọn tất cả hoặc chọn cả 7 ngày = chiếu mọi ngày trong tuần."
        };

        public string ResultFromTime { get; private set; }
        public string ResultToTime { get; private set; }
        public List<int> ResultDays { get; private set; }

        public TvScheduleDialog(string itemTitle, string fromTime, string toTime, IList<int> days)
            : base(
                "KHUNG GIỜ & NGÀY CHIẾU",
                string.IsNullOrWhiteSpace(itemTitle) ? "Cài đặt lịch chiếu cho mục đã chọn" : itemTitle,
                480,
                250)
        {
            _font = TvUiHelpers.MakeFont(ThemeManager.BodyFontSize, false);
            _smallFont = TvUiHelpers.MakeFont(ThemeManager.SmallFontSize, false);
            ResultDays = new List<int>();

            CancelButton = AddButton("Hủy", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            FlatButton ok = AddButton("Đồng ý", "primary", delegate { OnOkClick(); });
            AcceptButton = ok;

            BuildBody(Dpi);
            FitBody(480, 188);
            LoadInitial(fromTime, toTime, days);
            ApplyDialogTheme();
        }

        private void BuildBody(float s)
        {
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)Math.Round(34 * s)));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)Math.Round(42 * s)));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)Math.Round(24 * s)));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)Math.Round(34 * s)));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)Math.Round(24 * s)));

            _chkAllDay.Font = _font;
            _chkAllDay.CheckedChanged += delegate { SyncTimeEnabled(); };
            table.Controls.Add(_chkAllDay, 0, 0);

            var timeRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0) };
            timeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)Math.Round(72 * s)));
            timeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)Math.Round(120 * s)));
            timeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)Math.Round(84 * s)));
            timeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)Math.Round(120 * s)));
            timeRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _timeFrom.Inner.Font = _font;
            _timeFrom.Dock = DockStyle.Fill;
            _timeFrom.Margin = new Padding(0, (int)(3 * s), (int)(10 * s), (int)(3 * s));

            _timeTo.Inner.Font = _font;
            _timeTo.Dock = DockStyle.Fill;
            _timeTo.Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s));

            timeRow.Controls.Add(MakeCaption("Từ giờ:"), 0, 0);
            timeRow.Controls.Add(_timeFrom, 1, 0);
            timeRow.Controls.Add(MakeCaption("Đến giờ:"), 2, 0);
            timeRow.Controls.Add(_timeTo, 3, 0);
            table.Controls.Add(timeRow, 0, 1);

            table.Controls.Add(MakeCaption("Ngày trong tuần:"), 0, 2);

            var daysFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                Margin = new Padding(0),
                Padding = new Padding(0, (int)(2 * s), 0, 0)
            };
            for (int i = 0; i < 7; i++)
            {
                int isoDay = i + 1;
                var chk = new ThemedCheckBox
                {
                    Text = TvScheduleRules.DayLabel(isoDay),
                    Font = _font,
                    AutoSize = true,
                    Tag = isoDay,
                    Margin = new Padding(0, 0, (int)Math.Round(14 * s), 0)
                };
                _dayChecks[i] = chk;
                daysFlow.Controls.Add(chk);
            }
            table.Controls.Add(daysFlow, 0, 3);

            _lblDaysHint.Font = _smallFont;
            _lblDaysHint.Dock = DockStyle.Fill;
            table.Controls.Add(_lblDaysHint, 0, 4);

            Body.Controls.Add(table);
        }

        private Label MakeCaption(string text)
        {
            return new Label
            {
                Text = text,
                Font = _font,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
        }

        private void LoadInitial(string fromTime, string toTime, IList<int> days)
        {
            TimeSpan fromTs;
            TimeSpan toTs = TimeSpan.Zero;
            bool hasRange = TvScheduleRules.TryParseTime(fromTime, out fromTs)
                && TvScheduleRules.TryParseTime(toTime, out toTs)
                && toTs > fromTs;

            DateTime today = ServerClock.Today;
            if (hasRange)
            {
                _chkAllDay.Checked = false;
                _timeFrom.Value = today + fromTs;
                _timeTo.Value = today + toTs;
            }
            else
            {
                _chkAllDay.Checked = true;
                _timeFrom.Value = today + new TimeSpan(6, 0, 0);
                _timeTo.Value = today + new TimeSpan(10, 0, 0);
            }
            SyncTimeEnabled();

            List<int> norm = TvScheduleRules.NormalizeDays(days);
            for (int i = 0; i < 7; i++)
                _dayChecks[i].Checked = norm.Contains(i + 1);
        }

        private void SyncTimeEnabled()
        {
            bool custom = !_chkAllDay.Checked;
            _timeFrom.Enabled = custom;
            _timeTo.Enabled = custom;
        }

        private void OnOkClick()
        {
            string from = null;
            string to = null;
            if (!_chkAllDay.Checked)
            {
                _timeFrom.Commit();
                _timeTo.Commit();
                from = _timeFrom.Value.ToString("HH:mm", CultureInfo.InvariantCulture);
                to = _timeTo.Value.ToString("HH:mm", CultureInfo.InvariantCulture);
                string err;
                if (!TvScheduleRules.IsValidTimeRange(from, to, out err))
                {
                    Msg.Warning(this, err);
                    return;
                }
            }

            var selectedDays = new List<int>();
            for (int i = 0; i < 7; i++)
            {
                if (_dayChecks[i].Checked)
                    selectedDays.Add(i + 1);
            }

            ResultFromTime = from;
            ResultToTime = to;
            ResultDays = TvScheduleRules.NormalizeDays(selectedDays);
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _font.Dispose();
                _smallFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
