using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần 4 nút lọc nhanh trên lưới (§3.4) và nhắc lặp âm báo đơn Mới (§3.3) cho <see cref="AppFoodOrdersPanel"/>.
    /// </summary>
    internal sealed partial class AppFoodOrdersPanel
    {
        private readonly FlowLayoutPanel _quickBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            WrapContents = false
        };
        private readonly Dictionary<AppFoodQuickFilter, FlatButton> _quickButtons =
            new Dictionary<AppFoodQuickFilter, FlatButton>();
        private readonly AppFoodNewOrderReminder _reminder = new AppFoodNewOrderReminder();

        private AppFoodQuickFilter _quickFilter = AppFoodQuickFilter.All;
        private int _cachedNewOrderCount = -1;

        internal Func<DateTime> ClockForTest { get; set; }
        internal Action SoundPlayerForTest { get; set; }

        internal DateBox FromDateBoxForTest { get { return _from; } }
        internal DateBox ToDateBoxForTest { get { return _to; } }
        internal ComboBox StatusComboForTest { get { return _status; } }
        internal DataGridView GridForTest { get { return _grid; } }
        internal FlatButton QuickAllButtonForTest { get { return _quickButtons[AppFoodQuickFilter.All]; } }
        internal FlatButton QuickPendingButtonForTest { get { return _quickButtons[AppFoodQuickFilter.Pending]; } }
        internal FlatButton QuickAcceptedButtonForTest { get { return _quickButtons[AppFoodQuickFilter.Accepted]; } }
        internal FlatButton QuickCancelledButtonForTest { get { return _quickButtons[AppFoodQuickFilter.Cancelled]; } }

        private void InitQuickFilterUi(float s, Font font)
        {
            _quickBar.Padding = new Padding((int)(8 * s), (int)(2 * s), (int)(8 * s), (int)(4 * s));
            AddQuickButton(s, font, "Tất cả", AppFoodQuickFilter.All);
            AddQuickButton(s, font, "Chờ nhận", AppFoodQuickFilter.Pending);
            AddQuickButton(s, font, "Đã nhận", AppFoodQuickFilter.Accepted);
            AddQuickButton(s, font, "Đã hủy", AppFoodQuickFilter.Cancelled);
        }

        private void AddQuickButton(float s, Font font, string text, AppFoodQuickFilter filter)
        {
            var b = new FlatButton
            {
                Text = text,
                Tag = filter == _quickFilter ? "primary" : "neutral",
                Font = font,
                Size = new Size(Math.Max((int)(92 * s), TextRenderer.MeasureText(text, font).Width + (int)(26 * s)), (int)(32 * s)),
                Margin = new Padding((int)(4 * s), (int)(2 * s), (int)(4 * s), (int)(2 * s))
            };
            b.Click += delegate { SelectQuickFilter(filter); };
            _quickBar.Controls.Add(b);
            _quickButtons[filter] = b;
        }

        private void SelectQuickFilter(AppFoodQuickFilter filter)
        {
            var stat = _status.SelectedItem as Option;
            bool needResetStatus = stat != null
                && AppFoodRules.DetailedFilterExcludesQuickFilter(stat.Active, stat.Status, filter);
            if (_quickFilter == filter && !needResetStatus)
                return;
            _quickFilter = filter;
            if (needResetStatus && _status.Items.Count > 1)
            {
                bool wasLoading = _loading;
                _loading = true;
                _status.SelectedIndex = 1; // "Tất cả"
                _loading = wasLoading;
            }
            ApplyQuickFilterTheme(ThemeManager.Current);
            if (!_loading)
                Reload();
        }

        private void ResetQuickFilterToAll()
        {
            _quickFilter = AppFoodQuickFilter.All;
            ApplyQuickFilterTheme(ThemeManager.Current);
        }

        private void ApplyQuickFilterTheme(ThemeTokens t)
        {
            _quickBar.BackColor = t.Background;
            foreach (KeyValuePair<AppFoodQuickFilter, FlatButton> kv in _quickButtons)
            {
                string kind = kv.Key == _quickFilter ? "primary" : "neutral"; // nút không chọn màu trung tính để thấy rõ nút đang lọc
                kv.Value.Tag = kind;
                ThemeApplier.ApplyButton(kv.Value, t, kind);
            }
        }

        private DateTime CurrentNow()
        {
            return ClockForTest != null ? ClockForTest() : DateTime.Now;
        }

        private void PlayNewOrderSound()
        {
            if (SoundPlayerForTest != null)
                SoundPlayerForTest();
            else
                System.Media.SystemSounds.Asterisk.Play();
        }

        private void CheckNewOrderSound(bool refreshCountFromDb)
        {
            if (refreshCountFromDb)
            {
                try
                {
                    DateTime? oldest;
                    _cachedNewOrderCount = _service.CountNew(out oldest);
                }
                catch
                {
                    return;
                }
            }

            if (_cachedNewOrderCount < 0)
                return;

            if (_reminder.ShouldPlay(
                _cachedNewOrderCount,
                CurrentNow(),
                AppFoodUi.SoundEnabled,
                AppFoodUi.RemindNewOrderSeconds))
            {
                PlayNewOrderSound();
            }
        }

        /// <summary>Chạy ở đồng hồ 1 giây: khi tới chu kỳ nhắc lặp, đọc lại số đơn Mới từ DB để chắc chắn còn đơn Mới rồi mới phát lại âm.</summary>
        private void OnReminderSecondTick()
        {
            if (IsDisposed || _loading)
                return;
            int interval = AppFoodUi.RemindNewOrderSeconds;
            if (interval <= 0 || !AppFoodUi.SoundEnabled || !_reminder.HasPendingNew)
                return;
            DateTime? last = _reminder.LastSoundAt;
            if (!last.HasValue || (CurrentNow() - last.Value).TotalSeconds < interval)
                return;
            CheckNewOrderSound(true);
        }

        /// <summary>Đường test giả lập nhịp đồng hồ nhắc lặp âm báo đơn Mới (AC8).</summary>
        internal void TickReminderForTest()
        {
            CheckNewOrderSound(true);
        }
    }
}
