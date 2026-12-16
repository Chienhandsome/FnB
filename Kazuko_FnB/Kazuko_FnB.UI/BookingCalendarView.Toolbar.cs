using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    internal sealed partial class BookingCalendarView
    {
        /// <summary>Thanh công cụ: ngày xem, /4 /2 [số ngày] 2x 4x, lọc loại phòng, dòng gợi ý.</summary>
        private Panel BuildToolbar(float s)
        {
            var bar = new Panel { Dock = DockStyle.Top, Height = (int)(54 * s) };
            int x = (int)(12 * s), y = (int)(10 * s), h = (int)(34 * s);

            _dtNgay.Value = _from;
            _dtNgay.Bounds = new Rectangle(x, y, (int)(140 * s), h);
            _dtNgay.Inner.Font = AppFonts.Body(10f);
            _dtNgay.ValueChanged += delegate { _from = _dtNgay.Value.Date; Reload(); };
            bar.Controls.Add(_dtNgay);
            x = _dtNgay.Right + (int)(10 * s);

            foreach (string op in new[] { "/4", "/2", null, "2x", "4x" })
            {
                // Ô giữa hiện số ngày đang xem; bấm vào mở menu "Số ngày xem".
                FlatButton btn = op == null ? _btnDays : new FlatButton { Text = op };
                btn.Font = AppFonts.Body(10f);
                btn.Radius = 6;
                btn.Bounds = new Rectangle(x, y, (int)((op == null ? 82 : 42) * s), h);
                if (op == null)
                {
                    btn.Click += delegate { _dayMenu.Show(_btnDays, new Point(0, _btnDays.Height)); };
                }
                else
                {
                    string step = op;
                    btn.Click += delegate { _days = BookingCalendarRules.ChangeDaysCount(_days, step); Reload(); };
                    _stepButtons.Add(btn);
                }
                btn.MouseUp += DayButton_MouseUp;
                bar.Controls.Add(btn);
                x = btn.Right + (int)(2 * s);
            }
            x += (int)(8 * s);

            _cboType.Font = AppFonts.Body(10f);
            _typeFrame.Bounds = new Rectangle(x, y, (int)(210 * s), h);
            _cboType.ValueChanged += delegate
            {
                if (_loadingTypeCombo)
                    return;
                _typeId = _cboType.SelectedId ?? "";
                Reload();
            };
            bar.Controls.Add(_typeFrame);

            _hint.Text = "Kéo thanh để đổi phòng / ngày · chuột phải để thêm, sửa, xóa";
            _hint.Font = AppFonts.Body(9.5f);
            _hint.AutoEllipsis = true;
            _hint.TextAlign = ContentAlignment.MiddleRight;
            bar.Controls.Add(_hint);
            int hintLeft = _typeFrame.Right + (int)(12 * s);
            bar.SizeChanged += delegate
            {
                int width = Math.Max(0, bar.Width - hintLeft - (int)(12 * s));
                _hint.Bounds = new Rectangle(hintLeft, y, width, h);
                _hint.Visible = width > (int)(220 * s);
            };
            return bar;
        }

        private void ApplyViewTheme()
        {
            ThemeTokens t = ThemeManager.Current;
            BackColor = t.Background;
            _toolbar.BackColor = t.Background;
            _gridFrame.BackColor = t.Border;
            _dtNgay.ApplyTheme(t, t.Background);
            _typeFrame.ApplyTheme(t, t.Background);
            _hint.ForeColor = t.TextMuted;
            foreach (FlatButton btn in _stepButtons)
            {
                btn.FillColor = t.Surface;
                btn.TextColor = t.Text;
                btn.BorderColor = Draw.StrongBorder(t);
                btn.SurfaceColor = t.Background;
                btn.Invalidate();
            }
            _btnDays.FillColor = t.Primary;
            _btnDays.TextColor = t.OnPrimary;
            _btnDays.SurfaceColor = t.Background;
            _btnDays.Invalidate();
        }
    }
}
