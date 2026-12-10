using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp chọn ngày cảm ứng nút to (dùng cho ô NGÀY trên màn Thống kê cảm ứng):
    /// chuyển tháng/năm bằng nút to, lưới 7x6 ngày trong tháng, nút Hôm nay / Đồng ý / Hủy bỏ.
    /// Hỗ trợ SuppressPopup và PromptOverrideForTest để selftest không chặn.
    /// </summary>
    internal sealed class TouchDatePickerDialog : BaseForm
    {
        internal static Func<DateTime, DateTime?> PromptOverrideForTest { get; set; }

        private static readonly string[] DayNames = { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };

        private readonly bool _built;
        private readonly DateTime _today;
        private DateTime _selectedDate;
        private int _viewYear;
        private int _viewMonth;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = "CHỌN NGÀY THỐNG KÊ" };
        private readonly TouchButton _btnPrevYear = new TouchButton { Text = "«" };
        private readonly TouchButton _btnPrevMonth = new TouchButton { Text = "‹" };
        private readonly Label _lblMonthYear = new Label();
        private readonly TouchButton _btnNextMonth = new TouchButton { Text = "›" };
        private readonly TouchButton _btnNextYear = new TouchButton { Text = "»" };
        private readonly Label[] _dayHeaders = new Label[7];
        private readonly TouchButton[] _dayButtons = new TouchButton[42];
        private readonly TouchButton _btnToday = new TouchButton { Text = "HÔM NAY" };
        private readonly TouchButton _btnOk = new TouchButton { Text = "ĐỒNG Ý" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };

        private readonly Font _titleFont;
        private readonly Font _navFont;
        private readonly Font _dayHeaderFont;
        private readonly Font _dayFont;
        private readonly Font _btnFont;

        public DateTime SelectedDate { get { return _selectedDate; } }
        internal TouchButton PrevMonthButtonForTest { get { return _btnPrevMonth; } }
        internal TouchButton NextMonthButtonForTest { get { return _btnNextMonth; } }
        internal TouchButton TodayButtonForTest { get { return _btnToday; } }
        internal TouchButton OkButtonForTest { get { return _btnOk; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal Label MonthYearLabelForTest { get { return _lblMonthYear; } }

        public TouchDatePickerDialog(DateTime initialDate, DateTime todayDate)
        {
            _today = todayDate.Date;
            _selectedDate = initialDate.Date;
            _viewYear = _selectedDate.Year;
            _viewMonth = _selectedDate.Month;

            Text = "CHỌN NGÀY";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.StatsBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(540 * s), (int)(520 * s));

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _navFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _dayHeaderFont = TouchPalette.CreateHeadingFont(-0.5f, FontStyle.Bold);
            _dayFont = TouchPalette.CreateHeadingFont(0.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1f, FontStyle.Bold);

            BuildControls();
            _built = true;
            RenderCalendar();
            PerformLayout();
        }

        public static DateTime? Ask(IWin32Window owner, DateTime currentDate, DateTime todayDate, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(currentDate.Date);
            if (suppressPopup)
                return null;
            using (var dlg = new TouchDatePickerDialog(currentDate, todayDate))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? (DateTime?)dlg.SelectedDate : null;
            }
        }

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.StatsHeaderBack;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.StatsHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _header.Controls.Add(_lblTitle);

            SetupNavBtn(_btnPrevYear, delegate { ShiftMonth(-12); });
            SetupNavBtn(_btnPrevMonth, delegate { ShiftMonth(-1); });
            SetupNavBtn(_btnNextMonth, delegate { ShiftMonth(1); });
            SetupNavBtn(_btnNextYear, delegate { ShiftMonth(12); });

            _lblMonthYear.Font = _navFont;
            _lblMonthYear.ForeColor = TouchPalette.TextLight;
            _lblMonthYear.BackColor = TouchPalette.StatsBackground;
            _lblMonthYear.TextAlign = ContentAlignment.MiddleCenter;

            for (int i = 0; i < 7; i++)
            {
                var l = new Label
                {
                    Text = DayNames[i],
                    Font = _dayHeaderFont,
                    ForeColor = TouchPalette.StatsPillBack,
                    BackColor = TouchPalette.StatsBackground,
                    TextAlign = ContentAlignment.MiddleCenter
                };
                _dayHeaders[i] = l;
                Controls.Add(l);
            }

            for (int i = 0; i < 42; i++)
            {
                var btn = new TouchButton
                {
                    Font = _dayFont,
                    CornerRadius = 6,
                    BorderColor = TouchPalette.ButtonLightBorder
                };
                int captured = i;
                btn.Click += delegate { OnDayClicked(captured); };
                _dayButtons[i] = btn;
                Controls.Add(btn);
            }

            SetupActionBtn(_btnToday, TouchPalette.StatsDateTodayBack, delegate
            {
                _selectedDate = _today;
                _viewYear = _today.Year;
                _viewMonth = _today.Month;
                RenderCalendar();
            });
            SetupActionBtn(_btnOk, TouchPalette.PrimaryButtonBack, delegate { DialogResult = DialogResult.OK; Close(); });
            SetupActionBtn(_btnCancel, TouchPalette.StatsExitBack, delegate { DialogResult = DialogResult.Cancel; Close(); });

            Controls.AddRange(new Control[]
            {
                _header, _btnPrevYear, _btnPrevMonth, _lblMonthYear, _btnNextMonth, _btnNextYear,
                _btnToday, _btnOk, _btnCancel
            });
        }

        private void SetupNavBtn(TouchButton btn, EventHandler onClick)
        {
            btn.Font = _navFont;
            btn.FillColor = TouchPalette.NumpadKeyBack;
            btn.ForeColor = TouchPalette.TextLight;
            btn.BorderColor = TouchPalette.ButtonLightBorder;
            btn.CornerRadius = 6;
            btn.Click += onClick;
        }

        private void SetupActionBtn(TouchButton btn, Color fill, EventHandler onClick)
        {
            btn.Font = _btnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
            btn.BorderColor = TouchPalette.ButtonLightBorder;
            btn.CornerRadius = 8;
            btn.Click += onClick;
        }

        private void ShiftMonth(int delta)
        {
            DateTime first = new DateTime(_viewYear, _viewMonth, 1).AddMonths(delta);
            if (first.Year < 2000 || first.Year > 2099)
                return;
            _viewYear = first.Year;
            _viewMonth = first.Month;
            RenderCalendar();
        }

        private void OnDayClicked(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _dayButtons.Length)
                return;
            if (!(_dayButtons[slotIndex].Tag is DateTime))
                return;
            _selectedDate = ((DateTime)_dayButtons[slotIndex].Tag).Date;
            RenderCalendar();
        }

        private void RenderCalendar()
        {
            _lblMonthYear.Text = string.Format("Tháng {0:00} / {1}", _viewMonth, _viewYear);
            DateTime firstDay = new DateTime(_viewYear, _viewMonth, 1);
            int daysInMonth = DateTime.DaysInMonth(_viewYear, _viewMonth);
            int startCol = ((int)firstDay.DayOfWeek + 6) % 7; // Thứ 2 = 0 .. CN = 6

            for (int i = 0; i < 42; i++)
            {
                TouchButton btn = _dayButtons[i];
                int dayNum = i - startCol + 1;
                if (dayNum < 1 || dayNum > daysInMonth)
                {
                    btn.Tag = null;
                    btn.Text = "";
                    btn.Visible = false;
                    continue;
                }

                var d = new DateTime(_viewYear, _viewMonth, dayNum);
                bool isSelected = d == _selectedDate;
                bool isToday = d == _today;

                btn.Tag = d;
                btn.Text = dayNum.ToString();
                btn.Visible = true;
                btn.IsSelected = isSelected;
                btn.FillColor = isSelected
                    ? TouchPalette.StatsDateSelectedBack
                    : (isToday ? TouchPalette.StatsDateTodayBack : TouchPalette.NumpadKeyBack);
                btn.ForeColor = TouchPalette.TextLight;
                btn.Invalidate();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
            else if (e.KeyCode == Keys.Enter)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!_built || ClientSize.Width < 260 || ClientSize.Height < 260)
                return;

            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            int pad = Math.Max(8, (int)(10 * s));
            int gap = Math.Max(4, (int)(5 * s));
            int innerW = w - pad * 2;

            int headerH = (int)(44 * s);
            _header.SetBounds(pad, pad, innerW, headerH);
            _lblTitle.SetBounds(pad, 0, innerW - pad * 2, headerH);

            int navY = _header.Bottom + gap;
            int navH = (int)(44 * s);
            int navBtnW = (int)(48 * s);
            _btnPrevYear.SetBounds(pad, navY, navBtnW, navH);
            _btnPrevMonth.SetBounds(_btnPrevYear.Right + gap, navY, navBtnW, navH);
            _btnNextYear.SetBounds(w - pad - navBtnW, navY, navBtnW, navH);
            _btnNextMonth.SetBounds(_btnNextYear.Left - gap - navBtnW, navY, navBtnW, navH);
            _lblMonthYear.SetBounds(_btnPrevMonth.Right + gap, navY,
                Math.Max(60, _btnNextMonth.Left - _btnPrevMonth.Right - gap * 2), navH);

            int dowY = navY + navH + gap;
            int dowH = (int)(26 * s);
            float colW = (innerW - gap * 6) / 7f;
            for (int c = 0; c < 7; c++)
            {
                int x1 = pad + (int)Math.Round(c * (colW + gap));
                int x2 = c == 6 ? pad + innerW : pad + (int)Math.Round(c * (colW + gap) + colW);
                _dayHeaders[c].SetBounds(x1, dowY, Math.Max(20, x2 - x1), dowH);
            }

            int bottomH = (int)(48 * s);
            int bottomY = h - pad - bottomH;
            int bw = (innerW - gap * 2) / 3;
            _btnToday.SetBounds(pad, bottomY, bw, bottomH);
            _btnOk.SetBounds(_btnToday.Right + gap, bottomY, bw, bottomH);
            _btnCancel.SetBounds(_btnOk.Right + gap, bottomY, pad + innerW - (_btnOk.Right + gap), bottomH);

            int gridTop = dowY + dowH + gap;
            int gridH = Math.Max(120, bottomY - gridTop - gap);
            float rowH = (gridH - gap * 5) / 6f;
            for (int r = 0; r < 6; r++)
            {
                int y1 = gridTop + (int)Math.Round(r * (rowH + gap));
                int y2 = r == 5 ? gridTop + gridH : gridTop + (int)Math.Round(r * (rowH + gap) + rowH);
                for (int c = 0; c < 7; c++)
                {
                    int x1 = pad + (int)Math.Round(c * (colW + gap));
                    int x2 = c == 6 ? pad + innerW : pad + (int)Math.Round(c * (colW + gap) + colW);
                    _dayButtons[r * 7 + c].SetBounds(x1, y1, Math.Max(20, x2 - x1), Math.Max(20, y2 - y1));
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.StatsHeaderBack, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _navFont.Dispose();
                _dayHeaderFont.Dispose();
                _dayFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
