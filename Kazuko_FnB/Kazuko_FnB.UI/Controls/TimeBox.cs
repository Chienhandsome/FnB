using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Ô giờ (và ngày giờ) bo góc theo theme, thay DateTimePicker (docs/specs/style-chung.md ST4b, không có mũi tên
    /// lên/xuống). Giữ các hành vi màn cũ dùng: Value giữ nguyên phần không hiện (giây, ngày), ShowCheckBox/Checked
    /// (chưa tích thì khóa nhập; gán Value thì tự tích), phím ↑/↓ đổi đúng phần đang đứng, F4 mở lịch.
    /// Gõ được "8", "830", "8:30"; với ngày giờ là "d/M/yyyy H:mm" (chỉ gõ ngày thì giữ giờ cũ). Gõ sai quay về giá trị cũ.
    /// </summary>
    internal sealed class TimeBox : FieldFrame
    {
        private static readonly string[] TimeFormats = { "H:m", "H:m:s", "HHmm", "%H", "HH" };
        private static readonly string[] DateFormats = { "d/M/yyyy", "d/M/yy" };

        private readonly PlaceholderTextBox _tb;
        private ThemedCheckBox _check;
        private bool _showCheck;
        private ToolStripDropDown _drop;
        private DateTime _value = ServerClock.Now;
        private string _format = "HH:mm";
        private bool _settingCheck;

        public event EventHandler ValueChanged;

        public TimeBox() : this(new PlaceholderTextBox())
        {
        }

        private TimeBox(PlaceholderTextBox tb) : base(tb, 0)
        {
            _tb = tb;
            _tb.BorderStyle = BorderStyle.None;
            _tb.Leave += delegate { Commit(); };
            _tb.KeyDown += OnInnerKeyDown;
            Cursor = Cursors.IBeam;
            ShowText();
        }

        public TextBox Inner
        {
            get { return _tb; }
        }

        /// <summary>"HH:mm", "HH:mm:ss" hoặc "dd/MM/yyyy HH:mm".</summary>
        public string CustomFormat
        {
            get { return _format; }
            set
            {
                _format = string.IsNullOrEmpty(value) ? "HH:mm" : value;
                RightReserve = HasDate ? 20 : 0;
                PerformLayout();
                ShowText();
            }
        }

        private bool HasDate
        {
            get { return _format.IndexOf('d') >= 0; }
        }

        public bool ShowCheckBox
        {
            get { return _showCheck; }
            set
            {
                if (value && _check == null)
                {
                    _check = new ThemedCheckBox { Text = "", AutoSize = false, Checked = true };
                    _check.CheckedChanged += delegate { OnUserCheckChanged(); };
                    Controls.Add(_check);
                }
                _showCheck = value;
                if (_check != null)
                    _check.Visible = value;
                LeftReserve = value ? 18 : 0;
                PerformLayout();
                ApplyState();
            }
        }

        /// <summary>Không có ô tích thì luôn true.</summary>
        public bool Checked
        {
            get { return !ShowCheckBox || _check.Checked; }
            set
            {
                if (!ShowCheckBox)
                    return;
                SetCheck(value);
                ApplyState();
            }
        }

        public DateTime Value
        {
            get
            {
                Commit();
                return _value;
            }
            set
            {
                bool changed = value != _value;
                _value = value;
                if (ShowCheckBox)
                    SetCheck(true);
                ShowText();
                ApplyState();
                if (changed)
                    Raise();
            }
        }

        private void SetCheck(bool value)
        {
            _settingCheck = true;
            _check.Checked = value;
            _settingCheck = false;
        }

        private void OnUserCheckChanged()
        {
            if (_settingCheck)
                return;
            ApplyState();
            Raise();
        }

        private void Raise()
        {
            if (ValueChanged != null)
                ValueChanged(this, EventArgs.Empty);
        }

        private string Format(DateTime value)
        {
            return value.ToString(_format, CultureInfo.InvariantCulture);
        }

        private void ShowText()
        {
            _tb.Text = Format(_value);
        }

        private void ApplyState()
        {
            _tb.ReadOnly = !Checked;
            _tb.BackColor = EffectiveFill;
            _tb.ForeColor = Checked && Enabled ? ThemeManager.Current.Text : ThemeManager.Current.TextMuted;
            Invalidate();
        }

        public new void ApplyTheme(ThemeTokens t, Color surface)
        {
            base.ApplyTheme(t, surface);
            if (_check != null)
                _check.BackColor = EffectiveFill;
            ApplyState();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (_check != null)
                _check.BackColor = EffectiveFill;
            ApplyState();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            _tb.Focus();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_check == null)
                return;
            float s = DeviceDpi / 96f;
            int side = (int)(18 * s);
            _check.SetBounds((int)(5 * s), Math.Max(0, (Height - side) / 2), side, side);
            _check.BackColor = EffectiveFill;
        }

        /// <summary>Nhận chữ đang gõ. Chữ giống giá trị đang hiện thì giữ nguyên (không mất giây).</summary>
        public void Commit()
        {
            string text = (_tb.Text ?? "").Trim();
            if (text == Format(_value))
                return;
            DateTime next;
            if (!TryRead(text, out next))
            {
                ShowText();
                return;
            }
            bool changed = next != _value;
            _value = next;
            ShowText();
            if (changed)
                Raise();
        }

        private bool TryRead(string text, out DateTime result)
        {
            result = _value;
            string time = text;
            DateTime day = _value.Date;
            if (HasDate)
            {
                int space = text.IndexOf(' ');
                string datePart = space < 0 ? text : text.Substring(0, space);
                DateTime d;
                if (!DateTime.TryParseExact(datePart, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                    return false;
                day = d.Date;
                if (space < 0)
                {
                    result = day + _value.TimeOfDay;
                    return true;
                }
                time = text.Substring(space + 1).Trim();
            }
            // "830" = 8:30: .NET đọc "Hmm" tham hai chữ số đầu nên phải chèn số 0.
            if (time.Length == 3 && time.IndexOf(':') < 0)
                time = "0" + time;
            DateTime t;
            if (!DateTime.TryParseExact(time, TimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out t))
                return false;
            result = day + t.TimeOfDay;
            return true;
        }

        private void OnInnerKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                Commit();
            }
            else if (HasDate && (e.KeyCode == Keys.F4 || (e.Alt && e.KeyCode == Keys.Down)))
            {
                ShowCalendar();
                e.Handled = true;
            }
            else if (Checked && !e.Alt && (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down))
            {
                int caret = _tb.SelectionStart;
                Commit();
                Value = Step(_value, caret, e.KeyCode == Keys.Up ? 1 : -1);
                _tb.Select(Math.Min(caret, _tb.TextLength), 0);
                e.Handled = true;
            }
        }

        /// <summary>Đổi một đơn vị ở phần chứa con trỏ; giờ, phút, giây quay vòng trong phần của nó.</summary>
        internal DateTime Step(DateTime value, int caret, int delta)
        {
            int timeStart = HasDate ? 11 : 0;
            if (HasDate && caret < timeStart)
                return caret <= 2 ? value.AddDays(delta) : caret <= 5 ? value.AddMonths(delta) : value.AddYears(delta);
            int pos = caret - timeStart;
            int h = value.Hour, m = value.Minute, sec = value.Second;
            if (pos <= 2)
                h = (h + delta + 24) % 24;
            else if (pos <= 5)
                m = (m + delta + 60) % 60;
            else
                sec = (sec + delta + 60) % 60;
            return value.Date + new TimeSpan(h, m, sec);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!HasDate)
                return;
            float s = DeviceDpi / 96f;
            var area = new Rectangle(Width - (int)(24 * s), 0, (int)(20 * s), Height);
            using (var font = new Font("Segoe MDL2 Assets", 10f))
                TextRenderer.DrawText(e.Graphics, "\uE787", font, area, _tb.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (HasDate && e.X >= Width - (int)(24 * DeviceDpi / 96f))
                ShowCalendar();
            else
                _tb.Focus();
        }

        private void ShowCalendar()
        {
            if (!Enabled || !Checked)
                return;
            Commit();
            if (_drop == null)
            {
                var cal = new MonthCalendar { MaxSelectionCount = 1 };
                cal.DateSelected += delegate
                {
                    Value = cal.SelectionStart.Date + _value.TimeOfDay;
                    _drop.Close();
                };
                _drop = new ToolStripDropDown { Padding = Padding.Empty };
                _drop.Items.Add(new ToolStripControlHost(cal) { Margin = Padding.Empty, Padding = Padding.Empty });
            }
            var host = (ToolStripControlHost)_drop.Items[0];
            ((MonthCalendar)host.Control).SetDate(_value.Date);
            _drop.Show(this, new Point(0, Height));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _drop != null)
                _drop.Dispose();
            base.Dispose(disposing);
        }
    }
}
