using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần mở rộng polling của <see cref="AppFoodOrdersPanel"/> (docs/specs/appfood-polling/giao-dien.md §2, §4):
    /// dải chip trạng thái kết nối, cột Nguồn, cờ Chưa xác nhận, đếm lùi tự nhận, dòng đỏ đơn hãng hủy, nút Xem dữ liệu gốc.
    /// </summary>
    internal sealed partial class AppFoodOrdersPanel
    {
        private const int StatusColIndex = 8;

        private readonly FlowLayoutPanel _syncBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            WrapContents = true,
            Visible = false
        };
        private readonly ToolTip _syncTip = new ToolTip();
        private readonly Timer _countdownTimer = new Timer { Interval = 1000 };
        private FlatButton _btnRaw;
        private List<AppFoodConnection> _savedConnections = new List<AppFoodConnection>();
        private Dictionary<AppFoodPlatform, AppFoodConnection> _autoConnByPlatform = new Dictionary<AppFoodPlatform, AppFoodConnection>();
        private bool _pushingStatus;
        private float _syncScale = 1f;

        private void InitSyncUi(float s, Font font)
        {
            _syncScale = s;
            _syncBar.Padding = new Padding((int)(10 * s), (int)(2 * s), (int)(10 * s), (int)(4 * s));
            _btnRaw = Add(_actions, s, font, "Xem dữ liệu gốc", null, delegate { DoViewRaw(); });
            _btnRaw.Visible = false;
            _countdownTimer.Tick += delegate { TickAutoAcceptCountdowns(); OnReminderSecondTick(); };
            _countdownTimer.Start();
        }

        private void ReloadConnectionsCache()
        {
            _savedConnections = _service.LoadAllSavedConnections();
            _warn = new Dictionary<AppFoodPlatform, int>();
            _autoConnByPlatform = new Dictionary<AppFoodPlatform, AppFoodConnection>();

            string curStore = _session != null && _session.CurrentStore != null ? (_session.CurrentStore.Id ?? "") : "";
            foreach (AppFoodPlatform p in Enum.GetValues(typeof(AppFoodPlatform)))
            {
                AppFoodConnection c = _savedConnections.FirstOrDefault(x =>
                        x.Platform == p && string.Equals(x.StoreId ?? "", curStore, StringComparison.OrdinalIgnoreCase))
                    ?? _savedConnections.FirstOrDefault(x => x.Platform == p && string.IsNullOrEmpty(x.StoreId))
                    ?? _savedConnections.FirstOrDefault(x => x.Platform == p);
                if (c != null)
                {
                    _warn[p] = c.NewOrderWarnMinutes > 0 ? c.NewOrderWarnMinutes : AppFoodRules.DefaultWarnMinutes;
                    if (c.Enabled && c.Automatic)
                        _autoConnByPlatform[p] = c;
                }
                else
                {
                    _warn[p] = AppFoodRules.DefaultWarnMinutes;
                }
            }
        }

        /// <summary>Gọi từ MainForm khi luồng nền có đơn mới, cập nhật hoặc đổi trạng thái kết nối.</summary>
        public void RefreshFromPoller()
        {
            if (IsDisposed || _loading)
                return;
            Reload();
        }

        private void DoManualRefresh()
        {
            AppFoodPollerSignal.RequestPollNow();
            Reload();
        }

        private void DoViewRaw()
        {
            if (_current != null && _session.IsAdmin)
                AppFoodUi.ShowRawData(FindForm(), _current);
        }

        private void UpdateSyncButtons()
        {
            if (_btnRaw != null)
                _btnRaw.Visible = _session.IsAdmin && _current != null && !string.IsNullOrEmpty(_current.RawData);
        }

        private void SetPushBusy(bool busy)
        {
            _pushingStatus = busy;
            UseWaitCursor = busy;
            foreach (FlatButton b in _statusButtons)
                b.Enabled = !busy;
        }

        private void RenderSyncChips()
        {
            _syncBar.SuspendLayout();
            try
            {
                while (_syncBar.Controls.Count > 0)
                    _syncBar.Controls[0].Dispose();

                List<AppFoodConnection> autos = _savedConnections
                    .Where(c => c.Enabled && c.Automatic)
                    .OrderBy(c => (int)c.Platform)
                    .ToList();

                _syncBar.Visible = autos.Count > 0;
                if (autos.Count == 0)
                    return;

                ThemeTokens t = ThemeManager.Current;
                DateTime now = DateTime.Now;
                Font chipFont = AppFoodUi.Font(9f, true);
                foreach (AppFoodConnection c in autos)
                {
                    AppFoodChipLevel level = AppFoodSyncRules.ComputeChipLevel(c, now);
                    Color accent = level == AppFoodChipLevel.Green
                        ? t.Success
                        : (level == AppFoodChipLevel.Yellow ? t.Warning : t.Danger);

                    string timePart;
                    if (c.ConnState == AppFoodConnState.AuthError)
                        timePart = "Lỗi tài khoản";
                    else if (level == AppFoodChipLevel.Red)
                        timePart = "Mất kết nối";
                    else if (c.LastOkAt.HasValue)
                        timePart = "hỏi lúc " + c.LastOkAt.Value.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                    else
                        timePart = AppFoodText.ConnState(c.ConnState);

                    var chip = new Label
                    {
                        AutoSize = true,
                        UseMnemonic = false,
                        Font = chipFont,
                        Text = "● " + AppFoodText.Platform(c.Platform) + " · " + timePart,
                        ForeColor = accent,
                        BackColor = Draw.Mix(t.Surface, accent, 0.14f),
                        Padding = new Padding((int)(8 * _syncScale), (int)(3 * _syncScale), (int)(8 * _syncScale), (int)(3 * _syncScale)),
                        Margin = new Padding(0, (int)(2 * _syncScale), (int)(8 * _syncScale), (int)(2 * _syncScale)),
                        Tag = c
                    };
                    string tip = !string.IsNullOrEmpty(c.LastError)
                        ? ("Lỗi gần nhất: " + c.LastError)
                        : (c.LastOkAt.HasValue
                            ? ("Hỏi thành công gần nhất lúc " + c.LastOkAt.Value.ToString("HH:mm:ss dd/MM/yyyy", CultureInfo.InvariantCulture))
                            : AppFoodText.ConnState(c.ConnState));
                    _syncTip.SetToolTip(chip, tip);
                    _syncBar.Controls.Add(chip);
                }
            }
            finally
            {
                _syncBar.ResumeLayout();
            }
        }

        private string FormatOrderStatus(AppFoodOrder o, DateTime now)
        {
            string text = AppFoodText.Status(o.Status);
            AppFoodConnection conn;
            if (o.Status == AppFoodStatus.New && _autoConnByPlatform.TryGetValue(o.Platform, out conn))
            {
                int? rem = AppFoodSyncRules.AutoAcceptRemainingSeconds(o, conn, now);
                if (rem.HasValue)
                    text = "Mới · tự nhận sau " + rem.Value + "s";
            }
            if (o.Unconfirmed)
                text = "⚠ " + text + " (chưa XN)";
            return text;
        }

        private void TickAutoAcceptCountdowns()
        {
            if (IsDisposed || _loading || _grid.Rows.Count == 0)
                return;
            if (_autoConnByPlatform.Count == 0)
                return;
            DateTime now = DateTime.Now;
            foreach (DataGridViewRow row in _grid.Rows)
            {
                var o = row.Tag as AppFoodOrder;
                if (o == null || o.Status != AppFoodStatus.New)
                    continue;
                string formatted = FormatOrderStatus(o, now);
                if (!string.Equals(Convert.ToString(row.Cells[StatusColIndex].Value), formatted, StringComparison.Ordinal))
                    row.Cells[StatusColIndex].Value = formatted;
            }
        }

        private string BuildOrderInfoText(AppFoodOrder o)
        {
            string head = AppFoodText.Platform(o.Platform) + " · " + o.PlatformOrderId + " · " + AppFoodText.Status(o.Status);
            if (!string.IsNullOrEmpty(o.PlatformStatus))
                head += " · gốc: " + o.PlatformStatus;
            if (o.Unconfirmed)
                head += " · ⚠ Chưa xác nhận với hãng";

            string cancelLine = "";
            if (o.PlatformCancelledAt.HasValue)
            {
                cancelLine = "\r\nHãng hủy lúc " + o.PlatformCancelledAt.Value.ToString("HH:mm:ss dd/MM", CultureInfo.InvariantCulture)
                    + (string.IsNullOrEmpty(o.CancelReason) ? "" : ", lý do: " + o.CancelReason);
            }
            else if (!string.IsNullOrEmpty(o.CancelReason))
            {
                cancelLine = "\r\nLý do (" + o.CancelledBy + "): " + o.CancelReason;
            }

            return head + "\r\n"
                + "Khách: " + o.CustomerName + "  " + o.Phone + "\r\n"
                + (o.SelfPickup ? "Khách tự lấy" : "Giao: " + o.Address) + "\r\n"
                + (string.IsNullOrEmpty(o.CustomerNote) ? "" : "Ghi chú: " + o.CustomerNote + "\r\n")
                + "Hàng " + AppFoodUi.Money(o.ItemsTotal) + " + ship " + AppFoodUi.Money(o.ShipFee)
                + " − giảm " + AppFoodUi.Money(o.PlatformDiscount) + "\r\n"
                + "Hãng thu hộ: " + AppFoodUi.Money(o.CollectedTotal) + "   Hoa hồng: " + AppFoodUi.Money(o.Commission) + "\r\n"
                + "Nguồn: " + AppFoodText.Source(o.Source) + " · " + o.CreatedBy
                + cancelLine;
        }

        private void PaintOrderRow(DataGridViewRow row, AppFoodOrder o, ThemeTokens t, Color lateBg, Font bold, DateTime now)
        {
            bool overdue = AppFoodRules.IsOverdue(o, now, _warn.ContainsKey(o.Platform) ? _warn[o.Platform] : AppFoodRules.DefaultWarnMinutes);
            bool platformCancelled = o.Status == AppFoodStatus.Cancelled
                && (o.PlatformCancelledAt.HasValue || string.Equals(o.CancelledBy, "Hãng", StringComparison.OrdinalIgnoreCase));
            row.DefaultCellStyle.BackColor = (overdue || platformCancelled) ? lateBg : Color.Empty;
            row.DefaultCellStyle.Font = o.Status == AppFoodStatus.New ? bold : null;

            bool bad = o.Status == AppFoodStatus.Rejected || o.Status == AppFoodStatus.Cancelled;
            if (o.Unconfirmed)
                row.Cells[StatusColIndex].Style.ForeColor = t.Warning;
            else
                row.Cells[StatusColIndex].Style.ForeColor = bad ? t.Danger : o.Status == AppFoodStatus.Completed ? t.Success : Color.Empty;
        }

        private void ApplySyncTheme(ThemeTokens t)
        {
            _syncBar.BackColor = t.Background;
            RenderSyncChips();
        }

        private void DisposeSyncUi()
        {
            _countdownTimer.Stop();
            _countdownTimer.Dispose();
            _syncTip.Dispose();
        }
    }
}
