using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>Thao tác kiểm tra kết nối, tự lấy dải ký hiệu, lưu và cập nhật trạng thái cho <see cref="EInvoiceConfigView"/>.</summary>
    internal sealed partial class EInvoiceConfigView
    {
        private sealed class TestBundle
        {
            public EInvoiceCallResult Test;
            public EInvoiceCallResult Symbols;
            public bool AutoFetchedSymbols;
        }

        private void DoTest()
        {
            if (_service == null || _busy)
                return;
            IEInvoiceProvider p = CurrentProvider();
            EInvoiceConnection c = ReadForm();
            string hash = EInvoiceConfigRules.ComputeCredentialsHash(c, p);
            SetBusy(true, "Đang kiểm tra…");
            EInvoiceUi.RunAsync(this, () =>
            {
                EInvoiceCallResult tr = _service.TestConnection(c);
                bool ok = tr != null && tr.Kind == EInvoiceCallKind.Success;
                string msg = tr == null || string.IsNullOrEmpty(tr.Message)
                    ? (ok ? "Kết nối thành công." : "Không kết nối được.")
                    : tr.Message;
                _service.RecordTestResult(c.StoreId, hash, ok, msg);
                var bundle = new TestBundle { Test = tr };
                if (ok && EInvoiceConfigRules.HasSymbolApi(p))
                {
                    bundle.AutoFetchedSymbols = true;
                    bundle.Symbols = _service.GetSymbols(c);
                }
                return bundle;
            }, (bundle, error) =>
            {
                bool ok = error == null && bundle != null && bundle.Test != null && bundle.Test.Kind == EInvoiceCallKind.Success;
                string msg = error ?? (bundle != null && bundle.Test != null && !string.IsNullOrEmpty(bundle.Test.Message)
                    ? bundle.Test.Message
                    : (ok ? "Kết nối thành công." : "Không kết nối được."));
                _testOk = ok;
                _lastTestAt = DateTime.Now;
                _lastTestMessage = msg;
                _testedHash = hash;
                _testResult.Text = msg;

                if (ok && bundle.AutoFetchedSymbols)
                    ApplyFetchedSymbols(bundle.Symbols, true);

                RefreshSelectedStoreItemAfterTest(hash, ok, msg);
                SetBusy(false, null);
                UpdateSymbolPlaceholders();
                UpdatePublishingAndModeControls();
                _toolTip.SetToolTip(_testResult, _testResult.Text);
                PaintTestResult(ThemeManager.Current);
            });
        }

        private void ApplyFetchedSymbols(EInvoiceCallResult symRes, bool fromAutoTest)
        {
            if (symRes == null || symRes.Kind != EInvoiceCallKind.Success || symRes.Symbols == null || symRes.Symbols.Count == 0)
            {
                string err = symRes == null || string.IsNullOrEmpty(symRes.Message)
                    ? "Không lấy được dải ký hiệu."
                    : symRes.Message;
                if (fromAutoTest)
                    _testResult.Text = (_lastTestMessage ?? "") + " — " + err;
                else
                    Msg.Warning(FindForm(), err);
                return;
            }
            var prev = _symbol.SelectedItem as EInvoiceSymbol;
            string prevId = prev == null ? null : prev.Id;
            _filling = true;
            _symbol.Items.Clear();
            int matchIdx = -1;
            for (int i = 0; i < symRes.Symbols.Count; i++)
            {
                EInvoiceSymbol s = symRes.Symbols[i];
                _symbol.Items.Add(s);
                if (prevId != null && string.Equals(s.Id, prevId, StringComparison.Ordinal))
                    matchIdx = i;
            }
            if (symRes.Symbols.Count == 1)
            {
                _symbol.SelectedIndex = 0;
                _templateCodeBox.Text = symRes.Symbols[0].TemplateCode ?? "";
                _symbolBox.Text = symRes.Symbols[0].Symbol ?? "";
            }
            else if (matchIdx >= 0)
            {
                _symbol.SelectedIndex = matchIdx;
            }
            else
            {
                _symbol.SelectedIndex = -1;
            }
            _filling = false;
            _dirty = true;
            if (symRes.Symbols.Count > 1 && _symbol.SelectedIndex < 0 && !Msg.SilentForTest && _symbol.Visible && _symbol.IsHandleCreated)
            {
                _symbol.Focus();
                _symbol.DroppedDown = true;
            }
        }

        private void RefreshSelectedStoreItemAfterTest(string testedHash, bool ok, string msg)
        {
            var item = _stores.SelectedItem as EInvoiceStoreItem;
            if (item == null || item.Connection == null)
                return;
            IEInvoiceProvider p = EInvoiceProviderRegistry.Find(item.Connection.ProviderCode);
            if (!string.Equals(EInvoiceConfigRules.ComputeCredentialsHash(item.Connection, p), testedHash, StringComparison.Ordinal))
                return;
            item.Connection.LastTestAt = _lastTestAt;
            item.Connection.LastTestOk = ok;
            item.Connection.LastTestMessage = msg;
            item.Connection.TestedHash = testedHash;
            item.State = EInvoiceConfigRules.GetState(item.Connection);
            item.StateText = EInvoiceConfigRules.GetStateText(item.Connection, item.State);
            item.ErrorTooltip = item.State == EInvoiceConfigState.TestError ? msg : "";
            _stores.Invalidate();
        }

        private void DoGetSymbols()
        {
            if (_service == null || _busy)
                return;
            EInvoiceConnection c = ReadForm();
            SetBusy(true, null);
            EInvoiceUi.RunAsync(this, () => _service.GetSymbols(c), (r, error) =>
            {
                SetBusy(false, null);
                if (error != null)
                {
                    Msg.Warning(FindForm(), error);
                    return;
                }
                ApplyFetchedSymbols(r, false);
                UpdatePublishingAndModeControls();
            });
        }

        private void DoSave()
        {
            if (_service == null || _busy)
                return;
            var store = _stores.SelectedItem as EInvoiceStoreItem;
            EInvoiceConnection old = store == null ? null : store.Connection;
            EInvoiceConnection c = ReadForm();
            IEInvoiceProvider p = CurrentProvider();
            bool testedOk = EInvoiceConfigRules.IsTestValidFor(c, p, _testOk, _testedHash);
            string err;
            try
            {
                if (c.IsActive
                    && c.Mode == EInvoiceIssueMode.Auto
                    && (old == null || old.Mode != EInvoiceIssueMode.Auto))
                {
                    err = _service.ValidateConnection(c, _session, testedOk);
                    if (err == null)
                    {
                        string storeName = store == null ? "" : store.Name;
                        if (!EInvoiceTextDialog.ConfirmAutoMode(FindForm(), storeName))
                            return;
                    }
                }
                else
                {
                    err = null;
                }
                if (err == null)
                    err = _service.SaveConnection(c, _session, testedOk);
            }
            catch (Exception ex)
            {
                err = "Không lưu được: " + UserError.Text(ex);
            }
            if (err != null)
            {
                Msg.Warning(FindForm(), err);
                return;
            }
            _dirty = false;
            LoadAll();
            Msg.Info(FindForm(), "Đã lưu cấu hình kết nối hóa đơn điện tử.");
        }

        private void OnModeChanged()
        {
            if (_filling)
                return;
            _dirty = true;
            UpdateModeControls();
        }

        private void UpdateSymbolPlaceholders()
        {
            IEInvoiceProvider p = CurrentProvider();
            EInvoiceConnection c = ReadForm();
            bool connected = EInvoiceConfigRules.IsTestValidFor(c, p, _testOk, _testedHash);
            _templateCodeBox.Placeholder = connected ? "Ví dụ: 1" : EInvoiceConfigRules.SymbolNotConnectedPlaceholder;
            _symbolBox.Placeholder = connected ? "Ví dụ: C26MAA" : EInvoiceConfigRules.SymbolNotConnectedPlaceholder;
        }

        private void UpdatePublishingAndModeControls()
        {
            IEInvoiceProvider p = CurrentProvider();
            EInvoiceConnection c = ReadForm();
            bool testValid = EInvoiceConfigRules.IsTestValidFor(c, p, _testOk, _testedHash);
            bool canPublish = EInvoiceConfigRules.CanEnablePublishing(c, p, testValid);
            _active.Enabled = !_busy && canPublish;
            if (!canPublish && _active.Checked)
            {
                bool was = _filling;
                _filling = true;
                _active.Checked = false;
                _filling = was;
            }
            string activeTip = !testValid
                ? "Cần Kiểm tra kết nối thành công cho thông tin hiện tại trước khi bật phát hành."
                : (!EInvoiceConfigRules.HasSymbolSelected(c, p) ? "Cần chọn hoặc nhập dải ký hiệu trước khi bật phát hành." : "");
            _toolTip.SetToolTip(_active, activeTip);
            UpdateModeControls();
        }

        private void UpdateModeControls()
        {
            string denyReason = EInvoiceAutoRules.CheckAutoAllowed(_active.Checked, CurrentProvider());
            bool allowAuto = denyReason == null;
            _modeAuto.Enabled = !_busy && allowAuto;
            if (!allowAuto && _modeAuto.Checked)
            {
                bool was = _filling;
                _filling = true;
                _modeManual.Checked = true;
                _filling = was;
            }
            _toolTip.SetToolTip(_modeAuto, denyReason ?? "");
            _toolTip.SetToolTip(_modeAutoNote, denyReason ?? "");
        }

        private void SetBusy(bool busy, string text)
        {
            _busy = busy;
            UseWaitCursor = busy;
            foreach (FlatButton b in _buttons)
                b.Enabled = !busy;
            _stores.Enabled = !busy;
            if (text != null)
            {
                _testOk = null;
                _testResult.Text = text;
                PaintTestResult(ThemeManager.Current);
            }
        }

        private void PaintTestResult(ThemeTokens t)
        {
            _testResult.ForeColor = _testOk == true ? t.Success : _testOk == false ? t.Danger : t.TextMuted;
        }

        /// <summary>Chỉ dùng cho --render-screen: "store=N" chọn dòng cửa hàng, "provider=N".</summary>
        internal void Preview(string option)
        {
            string[] parts = (option ?? "").Split(new[] { '=' }, 2);
            int n;
            if (parts.Length != 2 || !int.TryParse(parts[1], out n))
                return;
            if (parts[0] == "store" && n < _stores.Items.Count)
                _stores.SelectedIndex = n;
            if (parts[0] == "provider" && n < _provider.Items.Count)
                _provider.SelectedIndex = n;
        }

        // ------------------------------------------------------------------ Hỗ trợ selftest kiểm trên control thật

        internal bool IsBusyForTest { get { return _busy; } }
        internal int ContentBottomForTest { get { return _contentBottom; } }
        internal EInvoiceStoreListBox StoresForTest { get { return _stores; } }
        internal ComboBox ProviderComboForTest { get { return _provider; } }
        internal Label PlaceholderNoticeForTest { get { return _placeholderNotice; } }
        internal FlatButton TestButtonForTest { get { return _test; } }
        internal Label TestResultLabelForTest { get { return _testResult; } }
        internal ComboBox SymbolComboForTest { get { return _symbol; } }
        internal FlatButton GetSymbolsButtonForTest { get { return _getSymbols; } }
        internal InputBox TemplateCodeBoxForTest { get { return _templateCodeBox; } }
        internal InputBox SymbolBoxForTest { get { return _symbolBox; } }
        internal Label BkavSymbolNoteForTest { get { return _bkavSymbolNote; } }
        internal ThemedRadioButton BkavCreateOnlyForTest { get { return _bkavCreateOnly; } }
        internal ThemedRadioButton BkavCreateSignHsmForTest { get { return _bkavCreateSignHsm; } }
        internal Label MobifoneTypeLabelForTest { get { return _mobifoneTypeLabel; } }
        internal ThemedCheckBox ActiveCheckForTest { get { return _active; } }
        internal ThemedRadioButton ModeManualForTest { get { return _modeManual; } }
        internal ThemedRadioButton ModeAutoForTest { get { return _modeAuto; } }
        internal Label ModeManualNoteForTest { get { return _modeManualNote; } }
        internal Label ModeAutoNoteForTest { get { return _modeAutoNote; } }
        internal FlatButton SaveButtonForTest { get { return _save; } }
        internal FlatButton RevertButtonForTest { get { return _revert; } }

        internal InputBox FindFieldBoxForTest(string key)
        {
            foreach (FieldRow r in _fields)
                if (r.Field != null && string.Equals(r.Field.Key, key, StringComparison.Ordinal))
                    return r.Box;
            return null;
        }

        internal bool SelectProviderByCodeForTest(string code)
        {
            for (int i = 0; i < _provider.Items.Count; i++)
            {
                var it = _provider.Items[i] as Item;
                var p = it == null ? null : it.Value as IEInvoiceProvider;
                if (p != null && string.Equals(p.Code, code, StringComparison.OrdinalIgnoreCase))
                {
                    _provider.SelectedIndex = i;
                    return true;
                }
            }
            return false;
        }
    }
}
