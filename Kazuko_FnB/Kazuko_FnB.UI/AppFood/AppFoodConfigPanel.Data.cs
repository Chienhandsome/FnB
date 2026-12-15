using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>Xử lý dữ liệu, thẻ 4 nền tảng, kiểm tra kết nối nền và lưu cấu hình cho <see cref="AppFoodConfigPanel"/>.</summary>
    internal sealed partial class AppFoodConfigPanel
    {
        private List<AppFoodConnection> _connections = new List<AppFoodConnection>();
        private AppFoodConnection _current;
        private int _selectedIndex = -1;
        private bool _filling;
        private bool _dirty;
        private bool? _testOk;
        private bool _busy;

        private void WireEvents()
        {
            _store.SelectedIndexChanged += delegate { if (!_filling) LoadConnections(true); };
            _sound.CheckedChanged += delegate
            {
                if (!_filling)
                    AppFoodUi.SoundEnabled = _sound.Checked;
            };
            _remindSeconds.TextChanged += delegate
            {
                if (_filling)
                    return;
                int v;
                if (TryParseNonNegativeInt(_remindSeconds.Text, out v))
                    AppFoodUi.RemindNewOrderSeconds = v;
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
            _receiveStore.SelectedIndexChanged += delegate { if (!_filling) _dirty = true; };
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

        private bool IsSharedStoreSelected()
        {
            return string.IsNullOrEmpty(SelectedStoreId());
        }

        private void UpdateReceiveStoreVisibility()
        {
            bool showReceive = _multiStore && IsSharedStoreSelected();
            _receiveStoreCap.Visible = showReceive;
            _receiveStoreFrame.Visible = showReceive;
            _accountName.Width = (int)((showReceive ? 220 : 400) * _scale);
        }

        private string SelectedReceiveStoreId()
        {
            if (!_multiStore || !IsSharedStoreSelected())
                return "";
            var opt = _receiveStore.SelectedItem as StoreOption;
            return opt == null ? "" : (opt.Id ?? "");
        }

        private void SelectReceiveStore(string storeId)
        {
            string target = (storeId ?? "").Trim();
            int idx = 0;
            for (int i = 0; i < _receiveStore.Items.Count; i++)
            {
                var opt = _receiveStore.Items[i] as StoreOption;
                if (opt != null && string.Equals(opt.Id ?? "", target, StringComparison.OrdinalIgnoreCase))
                {
                    idx = i;
                    break;
                }
            }
            if (_receiveStore.Items.Count > 0)
                _receiveStore.SelectedIndex = idx;
        }

        private void LoadConnections(bool keepPlatform)
        {
            AppFoodPlatform? keep = keepPlatform && _current != null ? (AppFoodPlatform?)_current.Platform : null;
            _connections = _service.LoadConnections(SelectedStoreId());
            UpdateReceiveStoreVisibility();

            _filling = true;
            RebuildCards();
            int selectIdx = 0;
            for (int i = 0; i < _connections.Count; i++)
            {
                if (keep.HasValue && _connections[i].Platform == keep.Value)
                {
                    selectIdx = i;
                    break;
                }
            }
            _selectedIndex = selectIdx;
            UpdateCardSelections();
            _filling = false;

            ShowConnection(_connections.Count > 0 ? _connections[selectIdx] : null);
        }

        private void SelectPlatformIndex(int idx)
        {
            if (_filling || _busy || idx < 0 || idx >= _connections.Count || idx == _selectedIndex)
                return;
            if (_dirty && _selectedIndex >= 0 && !Msg.Confirm(FindForm(), "Bỏ các thay đổi chưa lưu của nền tảng hiện tại?"))
                return;
            _selectedIndex = idx;
            UpdateCardSelections();
            ShowConnection(_connections[idx]);
        }

        private void TogglePlatformCard(int idx)
        {
            if (_filling || _busy || idx < 0 || idx >= _connections.Count)
                return;

            AppFoodConnection target = _connections[idx];
            bool nextEnabled = !target.Enabled;
            if (!nextEnabled && !_connections.Exists(x => x.Platform != target.Platform && x.Enabled))
            {
                Msg.Warning(FindForm(), "Phải bật ít nhất một hãng.");
                return;
            }

            if (idx == _selectedIndex && _dirty)
            {
                _enabled.Checked = nextEnabled;
                return;
            }

            string storeId = SelectedStoreId();
            var updated = new AppFoodConnection
            {
                Platform = target.Platform,
                StoreId = storeId,
                ReceiveStoreId = string.IsNullOrEmpty(storeId) ? (target.ReceiveStoreId ?? "") : "",
                Enabled = nextEnabled,
                Automatic = nextEnabled && target.Automatic,
                NewOrderWarnMinutes = target.NewOrderWarnMinutes > 0 ? target.NewOrderWarnMinutes : AppFoodRules.DefaultWarnMinutes,
                AccountName = target.AccountName ?? "",
                MerchantId = target.MerchantId ?? "",
                ClientId = target.ClientId ?? "",
                ClientSecret = target.ClientSecret ?? "",
                Settings = new Dictionary<string, string>(target.Settings ?? new Dictionary<string, string>(), StringComparer.Ordinal),
                PollSeconds = AppFoodSyncRules.ClampPollSeconds(target.PollSeconds),
                AutoAccept = target.AutoAccept,
                AutoAcceptSeconds = AppFoodSyncRules.ClampAutoAcceptSeconds(target.AutoAcceptSeconds)
            };

            AppFoodResult res = _service.SaveConnection(updated, updated.Automatic);
            if (!res.Ok)
            {
                Msg.Warning(FindForm(), AppFoodText.Platform(updated.Platform) + ": " + res.Message);
                return;
            }
            LoadConnections(true);
        }

        /// <summary>Cập nhật trạng thái kết nối trên các thẻ khi luồng nền báo đổi (không làm mất dữ liệu đang nhập).</summary>
        public void RefreshConnectionStates()
        {
            if (IsDisposed || _busy)
                return;
            try
            {
                List<AppFoodConnection> latest = _service.LoadConnections(SelectedStoreId());
                for (int i = 0; i < _cards.Count; i++)
                {
                    AppFoodConnection old = _cards[i].Connection;
                    if (old == null)
                        continue;
                    AppFoodConnection fresh = latest.FirstOrDefault(x => x.Platform == old.Platform);
                    if (fresh == null)
                        continue;
                    old.ConnState = fresh.ConnState;
                    old.LastError = fresh.LastError;
                    old.LastOkAt = fresh.LastOkAt;
                    old.DisconnectedSince = fresh.DisconnectedSince;
                    _cards[i].SetConnection(old);
                }
            }
            catch
            {
            }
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
            UpdateReceiveStoreVisibility();
            SelectReceiveStore(IsSharedStoreSelected() ? c.ReceiveStoreId : "");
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
            int shift = (int)((MaxExtraFields - Math.Min(defs.Count, MaxExtraFields)) * 36 * _scale);
            foreach (KeyValuePair<Control, int> kv in _belowTops)
                kv.Key.Top = kv.Value - shift;
            _right.AutoScroll = defs.Count > 0;
        }

        private AppFoodConnection ReadForm()
        {
            var c = new AppFoodConnection
            {
                Platform = _current.Platform,
                StoreId = SelectedStoreId(),
                ReceiveStoreId = SelectedReceiveStoreId(),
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
            int remindVal;
            if (!TryParseNonNegativeInt(_remindSeconds.Text, out remindVal))
            {
                Msg.Warning(FindForm(), "Nhắc lại đơn Mới (giây) phải là số nguyên không âm (0 = chỉ báo một lần).");
                return;
            }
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
            AppFoodUi.RemindNewOrderSeconds = remindVal;
            _dirty = false;
            LoadConnections(true);
            Msg.Info(FindForm(), "Đã lưu cấu hình " + AppFoodText.Platform(c.Platform) + ".");
        }

        private void SetBusy(bool busy, string statusText)
        {
            _busy = busy;
            UseWaitCursor = busy;
            _cardHost.Enabled = !busy;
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

        private void PaintTestResult(ThemeTokens t)
        {
            _testResult.ForeColor = _testOk == true ? t.Success : _testOk == false ? t.Danger : t.TextMuted;
        }

        private static int ParseInt(string text, int fallback)
        {
            int v;
            return int.TryParse((text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        private static bool TryParseNonNegativeInt(string text, out int value)
        {
            string s = (text ?? "").Trim();
            if (s.Length == 0)
            {
                value = 0;
                return true;
            }
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value >= 0;
        }
    }
}
