using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>Tải danh sách cửa hàng, ràng buộc sự kiện và đọc/ghi biểu mẫu cho <see cref="EInvoiceConfigView"/>.</summary>
    internal sealed partial class EInvoiceConfigView
    {
        private EInvoiceService _service;
        private bool _filling;
        private bool _dirty;
        private bool _busy;
        private bool? _testOk;
        private DateTime? _lastTestAt;
        private string _lastTestMessage;
        private string _testedHash;
        private int _lastIndex = -1;

        private void WireEvents()
        {
            _stores.SelectedIndexChanged += delegate { OnStoreChanged(); };
            _provider.SelectedIndexChanged += delegate
            {
                if (_filling)
                    return;
                IEInvoiceProvider p = CurrentProvider();
                var store = _stores.SelectedItem as EInvoiceStoreItem;
                EInvoiceConnection old = store != null && store.Connection != null && p != null && store.Connection.ProviderCode == p.Code
                    ? store.Connection : null;
                ShowFields(p, old);
                _filling = true;
                _symbol.Items.Clear();
                _templateCodeBox.Text = "";
                _symbolBox.Text = "";
                _filling = false;
                Touch();
                LayoutRight(p);
                UpdateSymbolPlaceholders();
                UpdatePublishingAndModeControls();
            };
            _symbol.SelectedIndexChanged += delegate
            {
                if (_filling)
                    return;
                var sym = _symbol.SelectedItem as EInvoiceSymbol;
                if (sym != null)
                {
                    _filling = true;
                    _templateCodeBox.Text = sym.TemplateCode ?? "";
                    _symbolBox.Text = sym.Symbol ?? "";
                    _filling = false;
                }
                _dirty = true;
                UpdatePublishingAndModeControls();
            };
            _templateCodeBox.TextChanged += delegate { OnManualSymbolTextChanged(); };
            _symbolBox.TextChanged += delegate { OnManualSymbolTextChanged(); };
            _tax.SelectedIndexChanged += delegate { if (!_filling) _dirty = true; };
            _bkavCreateOnly.CheckedChanged += delegate { if (!_filling) _dirty = true; };
            _bkavCreateSignHsm.CheckedChanged += delegate { if (!_filling) _dirty = true; };
            _active.CheckedChanged += delegate
            {
                if (_filling)
                    return;
                _dirty = true;
                if (!_active.Checked)
                    _modeManual.Checked = true;
                UpdateModeControls();
            };
            _modeManual.CheckedChanged += delegate { OnModeChanged(); };
            _modeAuto.CheckedChanged += delegate { OnModeChanged(); };
            foreach (FieldRow f in _fields)
                f.Box.TextChanged += delegate { if (!_filling) Touch(); };
            _test.Click += delegate { DoTest(); };
            _getSymbols.Click += delegate { DoGetSymbols(); };
            _save.Click += delegate { DoSave(); };
            _revert.Click += delegate { ShowStore(_stores.SelectedItem as EInvoiceStoreItem); };
        }

        private void OnManualSymbolTextChanged()
        {
            if (_filling)
                return;
            var sym = _symbol.SelectedItem as EInvoiceSymbol;
            if (sym != null)
            {
                string t = (_templateCodeBox.Text ?? "").Trim();
                string s = (_symbolBox.Text ?? "").Trim();
                if (!string.Equals(sym.TemplateCode ?? "", t, StringComparison.Ordinal)
                    || !string.Equals(sym.Symbol ?? "", s, StringComparison.Ordinal))
                {
                    _filling = true;
                    _symbol.SelectedIndex = -1;
                    _filling = false;
                }
            }
            _dirty = true;
            UpdatePublishingAndModeControls();
        }

        /// <summary>Đổi nhà cung cấp hoặc ô kết nối thì mất hiệu lực kiểm tra của thông tin cũ (§2.1).</summary>
        private void Touch()
        {
            _dirty = true;
            _testOk = null;
            _lastTestAt = null;
            _lastTestMessage = null;
            _testedHash = null;
            _testResult.Text = "";
            _toolTip.SetToolTip(_testResult, "");
            UpdateSymbolPlaceholders();
            UpdatePublishingAndModeControls();
            PaintTestResult(ThemeManager.Current);
        }

        private void LoadAll()
        {
            string keep = _stores.SelectedItem is EInvoiceStoreItem ? ((EInvoiceStoreItem)_stores.SelectedItem).Id : null;
            List<EInvoiceConnection> conns;
            try
            {
                if (_service == null)
                    _service = new EInvoiceService(_session.DatabasePath);
                conns = _service.LoadConnections();
            }
            catch (Exception ex)
            {
                conns = new List<EInvoiceConnection>();
                _testResult.Text = "Không mở được dữ liệu hóa đơn điện tử: " + UserError.Text(ex);
                _testOk = false;
            }
            var items = new List<EInvoiceStoreItem> { Make("", "Tất cả (dùng chung)", conns) };
            if (_session.Stores != null)
                foreach (StoreRecord st in _session.Stores)
                    items.Add(Make(st.Id, st.Name, conns));
            _filling = true;
            _stores.Items.Clear();
            foreach (EInvoiceStoreItem it in items)
                _stores.Items.Add(it);
            _filling = false;
            int idx = keep == null ? 0 : Math.Max(0, items.FindIndex(x => x.Id == keep));
            _lastIndex = -1;
            _stores.SelectedIndex = idx;
        }

        private static EInvoiceStoreItem Make(string id, string name, List<EInvoiceConnection> conns)
        {
            EInvoiceConnection c = conns.FirstOrDefault(x => string.Equals(x.StoreId ?? "", id, StringComparison.OrdinalIgnoreCase));
            EInvoiceConfigState state = EInvoiceConfigRules.GetState(c);
            return new EInvoiceStoreItem
            {
                Id = id,
                Name = name,
                Connection = c,
                State = state,
                StateText = EInvoiceConfigRules.GetStateText(c, state),
                ErrorTooltip = state == EInvoiceConfigState.TestError && c != null ? (c.LastTestMessage ?? "") : ""
            };
        }

        private void OnStoreChanged()
        {
            if (_filling || _stores.SelectedIndex == _lastIndex)
                return;
            if (_dirty && _lastIndex >= 0 && !Msg.Confirm(FindForm(), "Bỏ các thay đổi chưa lưu?"))
            {
                _filling = true;
                _stores.SelectedIndex = _lastIndex;
                _filling = false;
                return;
            }
            _lastIndex = _stores.SelectedIndex;
            ShowStore(_stores.SelectedItem as EInvoiceStoreItem);
        }

        private void ShowStore(EInvoiceStoreItem it)
        {
            if (it == null)
                return;
            EInvoiceConnection c = it.Connection;
            _filling = true;
            _provider.SelectedIndex = -1;
            if (c != null)
                _provider.SelectedItem = _provider.Items.Cast<Item>().FirstOrDefault(x => ((IEInvoiceProvider)x.Value).Code == c.ProviderCode);
            if (_provider.SelectedIndex < 0 && _provider.Items.Count > 0)
                _provider.SelectedIndex = 0;
            IEInvoiceProvider p = CurrentProvider();
            ShowFields(p, c);
            _symbol.Items.Clear();
            if (c != null && !string.IsNullOrEmpty(c.SymbolId))
            {
                _symbol.Items.Add(new EInvoiceSymbol { Id = c.SymbolId, Symbol = c.Symbol, TemplateCode = c.TemplateCode });
                _symbol.SelectedIndex = 0;
            }
            _templateCodeBox.Text = c == null ? "" : (c.TemplateCode ?? c.Get(EInvoiceProviderShared.KeyTemplateCode) ?? "");
            _symbolBox.Text = c == null ? "" : (c.Symbol ?? c.Get(EInvoiceProviderShared.KeySymbol) ?? "");
            string tax = c == null ? "8" : c.DefaultTaxCode;
            _tax.SelectedItem = _tax.Items.Cast<Item>().FirstOrDefault(x => (string)x.Value == tax);
            _active.Checked = c != null && c.IsActive;
            bool isAuto = c != null && c.IsActive && c.Mode == EInvoiceIssueMode.Auto;
            _modeAuto.Checked = isAuto;
            _modeManual.Checked = !isAuto;
            _filling = false;
            _dirty = false;

            string currentHash = c != null && p != null ? EInvoiceConfigRules.ComputeCredentialsHash(c, p) : "";
            if (c != null && !string.IsNullOrEmpty(c.TestedHash) && string.Equals(c.TestedHash, currentHash, StringComparison.Ordinal))
            {
                _testOk = c.LastTestOk;
                _lastTestAt = c.LastTestAt;
                _lastTestMessage = c.LastTestMessage;
                _testedHash = c.TestedHash;
                _testResult.Text = !string.IsNullOrEmpty(c.LastTestMessage)
                    ? c.LastTestMessage
                    : (c.LastTestOk == true ? "Kết nối thành công." : c.LastTestOk == false ? "Lỗi kết nối." : "");
            }
            else if (c != null && c.IsActive && c.LastTestOk == null)
            {
                _testOk = true;
                _lastTestAt = c.ModifiedAt;
                _lastTestMessage = "Đã kiểm tra khi lưu.";
                _testedHash = currentHash;
                _testResult.Text = _lastTestMessage;
            }
            else
            {
                _testOk = null;
                _lastTestAt = null;
                _lastTestMessage = null;
                _testedHash = null;
                _testResult.Text = "";
            }
            _toolTip.SetToolTip(_testResult, _testResult.Text);
            LayoutRight(p);
            UpdateSymbolPlaceholders();
            UpdatePublishingAndModeControls();
            PaintTestResult(ThemeManager.Current);
        }

        private IEInvoiceProvider CurrentProvider()
        {
            var it = _provider.SelectedItem as Item;
            return it == null ? null : (IEInvoiceProvider)it.Value;
        }

        private void ShowFields(IEInvoiceProvider p, EInvoiceConnection c)
        {
            bool was = _filling;
            _filling = true;
            bool sameProvider = c != null && p != null && string.Equals(c.ProviderCode, p.Code, StringComparison.Ordinal);
            List<EInvoiceProviderField> defs = p == null || !p.Supported
                ? new List<EInvoiceProviderField>()
                : p.Fields.Where(f => !EInvoiceConfigRules.IsDedicatedUiField(p, f.Key)).ToList();
            for (int i = 0; i < _fields.Count; i++)
            {
                FieldRow row = _fields[i];
                EInvoiceProviderField f = i < defs.Count ? defs[i] : null;
                row.Field = f;
                if (f == null)
                    continue;
                row.Caption.Text = f.Label + (f.Required ? " *" : "");
                row.Box.IsPassword = f.Secret;
                if (f.Secret)
                {
                    bool hasSaved = sameProvider && !string.IsNullOrEmpty(c.Get(f.Key));
                    row.Box.Text = "";
                    row.Box.Placeholder = hasSaved
                        ? EInvoiceConfigRules.SecretSavedPlaceholder
                        : EInvoiceConfigRules.SecretEmptyPlaceholder;
                }
                else
                {
                    row.Box.Placeholder = f.Placeholder ?? "";
                    row.Box.Text = sameProvider ? (c.Get(f.Key) ?? "") : "";
                    // Cấu hình mới: điền sẵn mã số thuế đã khai báo với Kivaro (theo-kivaro/nghiep-vu.md §7).
                    if (c == null && f.Key == UnsupportedEInvoiceProvider.KeyTaxCode)
                        row.Box.Text = ShopInfoFiller.ShopTaxCode(_session.DatabasePath);
                }
            }
            if (EInvoiceConfigRules.IsBkav(p))
            {
                bool autoSign = sameProvider && EInvoiceConfigRules.IsBkavCreateOnly(c);
                _bkavCreateOnly.Checked = autoSign;
                _bkavCreateSignHsm.Checked = !autoSign;
            }
            _filling = was;
        }

        private EInvoiceConnection ReadForm()
        {
            var store = _stores.SelectedItem as EInvoiceStoreItem;
            EInvoiceConnection old = store == null ? null : store.Connection;
            IEInvoiceProvider p = CurrentProvider();
            var c = new EInvoiceConnection
            {
                Id = old != null ? old.Id : null,
                StoreId = store == null ? "" : store.Id,
                ProviderCode = p == null ? null : p.Code,
                DefaultTaxCode = _tax.SelectedItem is Item ? (string)((Item)_tax.SelectedItem).Value : null,
                IsActive = _active.Checked,
                Mode = _modeAuto.Checked ? EInvoiceIssueMode.Auto : EInvoiceIssueMode.Manual,
                AutoSince = old != null ? old.AutoSince : null
            };
            bool sameProvider = old != null && p != null && old.ProviderCode == p.Code;
            foreach (FieldRow row in _fields)
            {
                if (row.Field == null)
                    continue;
                string v = row.Box.Text.Trim();
                // nghiep-vu §9 / hddt-appfood-kzpos §3.1: ô bí mật để trống khi lưu = giữ giá trị cũ.
                if (v.Length == 0 && row.Field.Secret && sameProvider)
                    v = old.Get(row.Field.Key) ?? "";
                c.Settings[row.Field.Key] = v;
            }
            if (EInvoiceConfigRules.IsBkav(p))
            {
                // BkavEInvoiceProvider: autoSign="có" = Tạo hóa đơn (Bkav tự ký), "không" = Tạo & ký HSM (lệnh 205).
                c.Settings[BkavEInvoiceProvider.KeyAutoSign] = _bkavCreateOnly.Checked ? "có" : "không";
            }
            else if (p != null && p.Supported)
            {
                string tmpl = (_templateCodeBox.Text ?? "").Trim();
                string symText = (_symbolBox.Text ?? "").Trim();
                var sym = _symbol.SelectedItem as EInvoiceSymbol;
                if (sym != null && string.Equals(sym.TemplateCode ?? "", tmpl, StringComparison.Ordinal)
                    && string.Equals(sym.Symbol ?? "", symText, StringComparison.Ordinal))
                {
                    c.SymbolId = sym.Id;
                    c.Symbol = sym.Symbol;
                    c.TemplateCode = sym.TemplateCode;
                }
                else if (tmpl.Length > 0 || symText.Length > 0)
                {
                    c.TemplateCode = tmpl;
                    c.Symbol = symText;
                    c.SymbolId = tmpl.Length > 0 && symText.Length > 0 ? (tmpl + "|" + symText) : null;
                }
                if (p.Fields.Any(f => f.Key == EInvoiceProviderShared.KeyTemplateCode))
                    c.Settings[EInvoiceProviderShared.KeyTemplateCode] = tmpl;
                if (p.Fields.Any(f => f.Key == EInvoiceProviderShared.KeySymbol))
                    c.Settings[EInvoiceProviderShared.KeySymbol] = symText;
            }
            string hash = p != null ? EInvoiceConfigRules.ComputeCredentialsHash(c, p) : "";
            if (!string.IsNullOrEmpty(_testedHash) && string.Equals(_testedHash, hash, StringComparison.Ordinal))
            {
                c.LastTestAt = _lastTestAt;
                c.LastTestOk = _testOk;
                c.LastTestMessage = _lastTestMessage;
                c.TestedHash = _testedHash;
            }
            return c;
        }
    }
}
