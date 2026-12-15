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
    /// <summary>Xử lý dữ liệu, kiểm tra kết nối nền và lưu cấu hình cho <see cref="AppFoodConfigPanel"/>.</summary>
    internal sealed partial class AppFoodConfigPanel
    {
        private List<AppFoodConnection> _connections = new List<AppFoodConnection>();
        private AppFoodConnection _current;
        private int _lastRowIndex = -1;
        private bool _filling;
        private bool _dirty;
        private bool? _testOk;
        private bool _busy;

        private void WireEvents()
        {
            _store.SelectedIndexChanged += delegate { if (!_filling) LoadConnections(true); };
            _grid.SelectionChanged += delegate { OnGridSelectionChanged(); };
            _sound.CheckedChanged += delegate
            {
                if (!_filling)
                    AppFoodUi.SoundEnabled = _sound.Checked;
            };
            _enabled.CheckedChanged += delegate
            {
                if (_filling)
                    return;
                _dirty = true;
                if (!_enabled.Checked)
                    SetModeChecked(false);
                UpdateModeControls();
            };
            _warnMinutes.TextChanged += delegate { if (!_filling) _dirty = true; };
            _pollSeconds.TextChanged += delegate { if (!_filling) _dirty = true; };
            _autoAccept.CheckedChanged += delegate
            {
                if (_filling)
                    return;
                _dirty = true;
                _autoAcceptSeconds.Enabled = _autoAccept.Checked;
            };
            _autoAcceptSeconds.TextChanged += delegate { if (!_filling) _dirty = true; };

            _accountName.TextChanged += delegate { if (!_filling) _dirty = true; };
            _merchantId.TextChanged += delegate { if (!_filling) TouchCredentials(); };
            _clientId.TextChanged += delegate { if (!_filling) TouchCredentials(); };
            _clientSecret.TextChanged += delegate { if (!_filling) TouchCredentials(); };
            foreach (FieldRow row in _extraFields)
                row.Box.TextChanged += delegate { if (!_filling) TouchCredentials(); };

            _modeManual.CheckedChanged += delegate { OnModeChanged(); };
            _modeAuto.CheckedChanged += delegate { OnModeChanged(); };

            _btnTest.Click += delegate { DoTest(); };
            _btnSave.Click += delegate { DoSave(); };
            _btnRevert.Click += delegate { ShowConnection(_current); };
        }

        private void TouchCredentials()
        {
            _dirty = true;
            _testOk = null;
            _testResult.Text = "";
            if (_modeAuto.Checked)
                SetModeChecked(false);
            UpdateModeControls();
            PaintTestResult(ThemeManager.Current);
        }

        private string SelectedStoreId()
        {
            var opt = _store.SelectedItem as StoreOption;
            return opt == null ? "" : (opt.Id ?? "");
        }

        private void LoadConnections(bool keepPlatform)
        {
            AppFoodPlatform? keep = keepPlatform && _current != null ? (AppFoodPlatform?)_current.Platform : null;
            _connections = _service.LoadConnections(SelectedStoreId());

            _filling = true;
            _grid.Rows.Clear();
            int selectIdx = 0;
            for (int i = 0; i < _connections.Count; i++)
            {
                AppFoodConnection c = _connections[i];
                int idx = _grid.Rows.Add(
                    AppFoodText.Platform(c.Platform),
                    c.Enabled ? "Bật" : "Tắt",
                    c.Automatic ? "Tự động" : "Thủ công",
                    AppFoodText.ConnState(c.ConnState));
                _grid.Rows[idx].Tag = c;
                if (keep.HasValue && c.Platform == keep.Value)
                    selectIdx = idx;
            }
            _lastRowIndex = -1;
            if (_grid.Rows.Count > 0)
            {
                _grid.ClearSelection();
                _grid.Rows[selectIdx].Selected = true;
                _grid.CurrentCell = _grid.Rows[selectIdx].Cells[0];
                _lastRowIndex = selectIdx;
            }
            _filling = false;

            PaintGridRows(ThemeManager.Current);
            ShowConnection(_grid.Rows.Count > 0 ? _grid.Rows[selectIdx].Tag as AppFoodConnection : null);
        }

        /// <summary>Cập nhật riêng cột trạng thái kết nối khi luồng nền báo đổi (không làm mất dữ liệu đang nhập).</summary>
        public void RefreshConnectionStates()
        {
            if (IsDisposed || _busy)
                return;
            try
            {
                List<AppFoodConnection> latest = _service.LoadConnections(SelectedStoreId());
                for (int i = 0; i < _grid.Rows.Count; i++)
                {
                    var old = _grid.Rows[i].Tag as AppFoodConnection;
                    if (old == null)
                        continue;
                    AppFoodConnection fresh = latest.FirstOrDefault(x => x.Platform == old.Platform);
                    if (fresh == null)
                        continue;
                    old.ConnState = fresh.ConnState;
                    old.LastError = fresh.LastError;
                    old.LastOkAt = fresh.LastOkAt;
                    old.DisconnectedSince = fresh.DisconnectedSince;
                    _grid.Rows[i].Cells[3].Value = AppFoodText.ConnState(fresh.ConnState);
                }
                PaintGridRows(ThemeManager.Current);
            }
            catch
            {
            }
        }

        private void OnGridSelectionChanged()
        {
            if (_filling || _grid.SelectedRows.Count == 0)
                return;
            int idx = _grid.SelectedRows[0].Index;
            if (idx == _lastRowIndex)
                return;
            if (_dirty && _lastRowIndex >= 0 && !Msg.Confirm(FindForm(), "Bỏ các thay đổi chưa lưu của nền tảng hiện tại?"))
            {
                _filling = true;
                _grid.ClearSelection();
                _grid.Rows[_lastRowIndex].Selected = true;
                _grid.CurrentCell = _grid.Rows[_lastRowIndex].Cells[0];
                _filling = false;
                return;
            }
            _lastRowIndex = idx;
            ShowConnection(_grid.Rows[idx].Tag as AppFoodConnection);
        }

        private void ShowConnection(AppFoodConnection c)
        {
            _current = c;
            if (c == null)
                return;

            IAppFoodProvider provider = AppFoodProviderRegistry.Get(c.Platform);
            _filling = true;
            _title.Text = AppFoodText.Platform(c.Platform) + " — " + AppFoodText.ConnState(c.ConnState);
            _guide.Text = provider.Guide ?? "";
            _enabled.Checked = c.Enabled;
            _warnMinutes.Text = (c.NewOrderWarnMinutes > 0 ? c.NewOrderWarnMinutes : AppFoodRules.DefaultWarnMinutes).ToString(CultureInfo.InvariantCulture);
            _accountName.Text = c.AccountName ?? "";
            _merchantId.Text = c.MerchantId ?? "";
            _clientId.Text = c.ClientId ?? "";
            _clientSecret.Text = "";
            _clientSecret.Placeholder = string.IsNullOrEmpty(c.ClientSecret)
                ? EInvoiceConfigRules.SecretEmptyPlaceholder
                : EInvoiceConfigRules.SecretSavedPlaceholder;
            _pollSeconds.Text = AppFoodSyncRules.ClampPollSeconds(c.PollSeconds).ToString(CultureInfo.InvariantCulture);
            _autoAccept.Checked = c.AutoAccept;
            _autoAcceptSeconds.Text = AppFoodSyncRules.ClampAutoAcceptSeconds(c.AutoAcceptSeconds).ToString(CultureInfo.InvariantCulture);
            _autoAcceptSeconds.Enabled = c.AutoAccept;

            ShowExtraFields(provider, c);
            SetModeChecked(c.Automatic && c.Enabled && provider.Supported);
            _filling = false;

            _dirty = false;
            _testOk = c.Automatic && c.Enabled && provider.Supported ? (bool?)true : null;
            _testResult.Text = _testOk == true
                ? "Đã kiểm tra khi lưu."
                : (!string.IsNullOrEmpty(c.LastError) ? "Lỗi gần nhất: " + c.LastError : "");
            UpdateModeControls();
            PaintTestResult(ThemeManager.Current);
        }

        private void ShowExtraFields(IAppFoodProvider provider, AppFoodConnection c)
        {
            IList<AppFoodProviderField> defs = provider == null || provider.Fields == null
                ? new List<AppFoodProviderField>()
                : provider.Fields;
            for (int i = 0; i < _extraFields.Count; i++)
            {
                FieldRow row = _extraFields[i];
                AppFoodProviderField f = i < defs.Count ? defs[i] : null;
                row.Field = f;
                row.Caption.Visible = f != null;
                row.Box.Visible = f != null;
                if (f == null)
                    continue;
                row.Caption.Text = f.Label + (f.Required ? " *" : "");
                row.Box.IsPassword = f.Secret;
                if (f.Secret)
                {
                    row.Box.Text = "";
                    row.Box.Placeholder = string.IsNullOrEmpty(c.Get(f.Key))
                        ? (string.IsNullOrEmpty(f.Placeholder) ? EInvoiceConfigRules.SecretEmptyPlaceholder : f.Placeholder)
                        : EInvoiceConfigRules.SecretSavedPlaceholder;
                }
                else
                {
                    row.Box.Placeholder = f.Placeholder ?? "";
                    row.Box.Text = c.Get(f.Key) ?? "";
                }
            }
            int shift = (int)((MaxExtraFields - Math.Min(defs.Count, MaxExtraFields)) * 40 * _scale);
            foreach (KeyValuePair<Control, int> kv in _belowTops)
                kv.Key.Top = kv.Value - shift;
        }

        private AppFoodConnection ReadForm()
        {
            var c = new AppFoodConnection
            {
                Platform = _current.Platform,
                StoreId = SelectedStoreId(),
                Enabled = _enabled.Checked,
                Automatic = _modeAuto.Checked,
                NewOrderWarnMinutes = ParseInt(_warnMinutes.Text, 0),
                AccountName = (_accountName.Text ?? "").Trim(),
                MerchantId = (_merchantId.Text ?? "").Trim(),
                ClientId = (_clientId.Text ?? "").Trim(),
                ClientSecret = string.IsNullOrEmpty(_clientSecret.Text) ? (_current.ClientSecret ?? "") : _clientSecret.Text.Trim(),
                PollSeconds = ParseInt(_pollSeconds.Text, 0),
                AutoAccept = _autoAccept.Checked,
                AutoAcceptSeconds = ParseInt(_autoAcceptSeconds.Text, 0)
            };
            foreach (FieldRow row in _extraFields)
            {
                if (row.Field == null)
                    continue;
                string v = (row.Box.Text ?? "").Trim();
                if (v.Length == 0 && row.Field.Secret)
                    v = _current.Get(row.Field.Key) ?? "";
                c.Settings[row.Field.Key] = v;
            }
            return c;
        }

        private void OnModeChanged()
        {
            if (_filling)
                return;
            _dirty = true;
            UpdateModeControls();
        }

        private void SetModeChecked(bool auto)
        {
            bool was = _filling;
            _filling = true;
            _modeAuto.Checked = auto;
            _modeManual.Checked = !auto;
            _filling = was;
        }

        private void UpdateModeControls()
        {
            if (_current == null)
                return;
            IAppFoodProvider provider = AppFoodProviderRegistry.Get(_current.Platform);
            string reason = null;
            if (!provider.Supported)
                reason = "Chưa hỗ trợ — chờ tài liệu API của hãng.";
            else if (!_enabled.Checked)
                reason = "Phải bật nền tảng trước khi chọn chế độ Tự động.";
            else if (_testOk != true)
                reason = "Bấm Kiểm tra kết nối thành công sau lần sửa cuối để bật Tự động.";

            bool canAuto = reason == null;
            _modeAuto.Enabled = canAuto && !_busy;
            if (!canAuto && _modeAuto.Checked)
                SetModeChecked(false);

            _modeNote.Text = _modeAuto.Checked
                ? "Luồng nền tự hỏi đơn theo chu kỳ và đồng bộ trạng thái hai chiều với hãng."
                : (reason ?? "Thu ngân nhập đơn thủ công ở tab Đơn hàng.");
            _toolTip.SetToolTip(_modeAuto, reason ?? "");
            _toolTip.SetToolTip(_modePanel, reason ?? "");
            _btnTest.Enabled = !_busy && provider.Supported;
        }

        private void DoTest()
        {
            if (_current == null || _busy)
                return;
            AppFoodConnection cfg = ReadForm();
            SetBusy(true, "Đang kiểm tra kết nối…");
            AppFoodUi.RunAsync(this, () => _service.TestConnection(cfg), (res, error) =>
            {
                SetBusy(false, null);
                _testOk = error == null && res != null && res.Kind == AppFoodCallKind.Success;
                if (error != null)
                    _testResult.Text = error;
                else if (res != null && res.Kind == AppFoodCallKind.Success)
                    _testResult.Text = !string.IsNullOrEmpty(res.StoreName) ? ("Kết nối thành công: " + res.StoreName) : (res.Message ?? "Kết nối thành công.");
                else
                    _testResult.Text = res == null ? "Không kết nối được." : (res.Message ?? "Không kết nối được.");
                UpdateModeControls();
                PaintTestResult(ThemeManager.Current);
            });
        }

        private void DoSave()
        {
            if (_current == null || _busy)
                return;
            AppFoodConnection c = ReadForm();
            if (!c.Enabled && !_connections.Exists(x => x.Platform != c.Platform && x.Enabled))
            {
                Msg.Warning(FindForm(), "Phải bật ít nhất một hãng.");
                return;
            }
            AppFoodResult res = _service.SaveConnection(c, _testOk == true);
            if (!res.Ok)
            {
                Msg.Warning(FindForm(), AppFoodText.Platform(c.Platform) + ": " + res.Message);
                return;
            }
            AppFoodUi.SoundEnabled = _sound.Checked;
            _dirty = false;
            LoadConnections(true);
            Msg.Info(FindForm(), "Đã lưu cấu hình " + AppFoodText.Platform(c.Platform) + ".");
        }

        private void SetBusy(bool busy, string statusText)
        {
            _busy = busy;
            UseWaitCursor = busy;
            _grid.Enabled = !busy;
            _store.Enabled = !busy;
            foreach (FlatButton b in _buttons)
                b.Enabled = !busy;
            if (statusText != null)
            {
                _testOk = null;
                _testResult.Text = statusText;
                PaintTestResult(ThemeManager.Current);
            }
            UpdateModeControls();
        }

        private void PaintGridRows(ThemeTokens t)
        {
            DateTime now = DateTime.Now;
            foreach (DataGridViewRow row in _grid.Rows)
            {
                var c = row.Tag as AppFoodConnection;
                if (c == null)
                    continue;
                Color stateColor = t.TextMuted;
                if (c.ConnState == AppFoodConnState.Disconnected || c.ConnState == AppFoodConnState.AuthError)
                    stateColor = t.Danger;
                else if (c.ConnState == AppFoodConnState.Running)
                    stateColor = AppFoodSyncRules.ComputeChipLevel(c, now) == AppFoodChipLevel.Yellow ? t.Warning : t.Success;
                row.Cells[3].Style.ForeColor = stateColor;
            }
        }

        private void PaintTestResult(ThemeTokens t)
        {
            _testResult.ForeColor = _testOk == true ? t.Success : _testOk == false ? t.Danger : t.TextMuted;
        }

        private static int ParseInt(string text, int fallback)
        {
            int v;
            return int.TryParse((text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        internal InputBox ClientSecretBoxForTest { get { return _clientSecret; } }
        internal FlatButton SaveButtonForTest { get { return _btnSave; } }
    }
}
