using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Tab "Cấu hình" (chỉ quản trị viên; docs/specs/appfood/giao-dien.md §2): bật/tắt từng hãng, cảnh báo đơn mới, âm báo.
    /// Ô khóa/URL của hãng khóa mờ: P1 chưa nối thật nên không lưu khóa nào (AC13).
    /// </summary>
    internal sealed class AppFoodConfigPanel : Panel
    {
        private sealed class Row
        {
            public AppFoodConnection Connection;
            public ThemedCheckBox Enabled;
            public InputBox Minutes;
        }

        private readonly AppFoodService _service;
        private readonly List<Row> _rows = new List<Row>();
        private readonly ThemedCheckBox _sound = new ThemedCheckBox { Text = "Phát âm báo khi có đơn mới (lưu theo máy này)", AutoSize = true };
        private readonly List<Label> _heads = new List<Label>();
        private readonly List<Label> _labels = new List<Label>();
        private readonly List<FlatButton> _buttons = new List<FlatButton>();

        public AppFoodConfigPanel(AppFoodService service)
        {
            _service = service;
            float s = DeviceDpi / 96f;
            Font font = AppFoodUi.Font();
            Padding = new Padding((int)(16 * s));
            AutoScroll = true;

            AddHead(s, "Hãng giao đồ ăn", 16, 150);
            AddHead(s, "Bật", 180, 70);
            AddHead(s, "Chế độ", 260, 100);
            AddHead(s, "Cảnh báo (phút)", 380, 120);
            AddHead(s, "Tài khoản đối tác", 520, 300);

            int y = 48;
            foreach (AppFoodConnection c in service.LoadConnections())
            {
                var row = new Row { Connection = c, Enabled = new ThemedCheckBox { Text = "Bật", AutoSize = true, Checked = c.Enabled }, Minutes = new InputBox() };
                row.Minutes.Text = c.NewOrderWarnMinutes.ToString(CultureInfo.InvariantCulture);
                row.Minutes.Inner.Font = font;
                AddLabel(s, font, AppFoodText.Platform(c.Platform), 16, y, 150);
                row.Enabled.Font = font;
                row.Enabled.Location = new Point((int)(180 * s), (int)((y + 6) * s));
                AddLabel(s, font, "Thủ công", 260, y, 90);
                row.Minutes.Bounds = new Rectangle((int)(380 * s), (int)(y * s), (int)(80 * s), (int)(34 * s));
                AddLabel(s, font, "Sẽ có khi nối thật với hãng (quán tự nhập tài khoản đối tác của mình)", 520, y, 600);
                Controls.Add(row.Enabled);
                Controls.Add(row.Minutes);
                _rows.Add(row);
                y += 46;
            }

            _sound.Font = font;
            _sound.Checked = AppFoodUi.SoundEnabled;
            _sound.Location = new Point((int)(16 * s), (int)((y + 10) * s));
            Controls.Add(_sound);

            FlatButton save = AppFoodUi.Button(s, font, "Lưu cấu hình", "primary", delegate { Save(); });
            save.Margin = new Padding(0);
            save.Location = new Point((int)(16 * s), (int)((y + 56) * s));
            Controls.Add(save);
            _buttons.Add(save);

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
        }

        private void AddHead(float s, string text, int x, int w)
        {
            var l = new Label
            {
                Text = text,
                AutoSize = false,
                Font = AppFoodUi.Font(10f, true),
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle((int)(x * s), (int)(12 * s), (int)(w * s), (int)(28 * s))
            };
            _heads.Add(l);
            Controls.Add(l);
        }

        private void AddLabel(float s, Font font, string text, int x, int y, int w)
        {
            var l = new Label
            {
                Text = text,
                AutoSize = false,
                Font = font,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle((int)(x * s), (int)(y * s), (int)(w * s), (int)(34 * s))
            };
            _labels.Add(l);
            Controls.Add(l);
        }

        private void Save()
        {
            if (!_rows.Exists(r => r.Enabled.Checked))
            {
                Msg.Warning(FindForm(), "Phải bật ít nhất một hãng.");
                return;
            }
            foreach (Row r in _rows)
            {
                int minutes;
                if (!int.TryParse((r.Minutes.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out minutes))
                    minutes = 0;
                r.Connection.Enabled = r.Enabled.Checked;
                r.Connection.NewOrderWarnMinutes = minutes;
                AppFoodResult res = _service.SaveConnection(r.Connection);
                if (!res.Ok)
                {
                    Msg.Warning(FindForm(), AppFoodText.Platform(r.Connection.Platform) + ": " + res.Message);
                    return;
                }
            }
            AppFoodUi.SoundEnabled = _sound.Checked;
            Msg.Info(FindForm(), "Đã lưu cấu hình AppFood. Hãng bị tắt sẽ không hiện ở hộp Nhập đơn và bộ lọc sau khi mở lại màn.");
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            ThemeApplier.Apply(this, t);
            BackColor = t.Background;
            foreach (Label l in _labels)
                l.ForeColor = t.TextMuted;
            foreach (Label h in _heads)
                h.ForeColor = t.Text;
            foreach (FlatButton b in _buttons)
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }
}
