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
    internal sealed partial class EInvoiceConfigView
    {
        private sealed class StoreItem
        {
            public string Id;
            public string Name;
            public string State;
            public bool Active;
            public EInvoiceConnection Connection;

            public override string ToString()
            {
                return string.IsNullOrEmpty(State) ? Name : Name + " · " + State;
            }
        }

        private EInvoiceService _service;
        private bool _filling;
        private bool _dirty;
        private bool? _testOk;
        private int _lastIndex = -1;

        private void WireEvents()
        {
            _stores.SelectedIndexChanged += delegate { OnStoreChanged(); };
            _provider.SelectedIndexChanged += delegate
            {
                if (_filling)
                    return;
                ShowFields(CurrentProvider(), null);
                _symbol.Items.Clear();
                UpdateModeControls();
                Touch();
            };
            _symbol.SelectedIndexChanged += delegate { if (!_filling) _dirty = true; };
            _tax.SelectedIndexChanged += delegate { if (!_filling) _dirty = true; };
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
            _revert.Click += delegate { ShowStore(_stores.SelectedItem as StoreItem); };
        }

        /// <summary>Đổi nhà cung cấp hoặc ô kết nối thì phải kiểm tra lại (giao-dien §2).</summary>
        private void Touch()
        {
            _dirty = true;
            _testOk = null;
            _testResult.Text = "";
        }

        private void LoadAll()
        {
            string keep = _stores.SelectedItem is StoreItem ? ((StoreItem)_stores.SelectedItem).Id : null;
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
                _testResult.Text = "Không mở được dữ liệu hóa đơn điện tử: " + ex.Message;
                _testOk = false;
            }
            var items = new List<StoreItem> { Make("", "Tất cả (dùng chung)", conns) };
            if (_session.Stores != null)
                foreach (StoreRecord st in _session.Stores)
                    items.Add(Make(st.Id, st.Name, conns));
            _filling = true;
            _stores.Items.Clear();
            foreach (StoreItem it in items)
                _stores.Items.Add(it);
            _filling = false;
            int idx = keep == null ? 0 : Math.Max(0, items.FindIndex(x => x.Id == keep));
            _lastIndex = -1;
            _stores.SelectedIndex = idx;
        }

        private static StoreItem Make(string id, string name, List<EInvoiceConnection> conns)
        {
            EInvoiceConnection c = conns.FirstOrDefault(x => string.Equals(x.StoreId ?? "", id, StringComparison.OrdinalIgnoreCase));
            return new StoreItem
            {
                Id = id,
                Name = name,
                Connection = c,
                Active = c != null && c.IsActive,
                State = c == null
                    ? "Chưa cấu hình"
                    : EInvoiceProviderRegistry.NameOf(c.ProviderCode)
                        + (!c.IsActive ? " (tắt)" : c.Mode == EInvoiceIssueMode.Auto ? " · Tự động" : "")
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
            ShowStore(_stores.SelectedItem as StoreItem);
        }

        private void ShowStore(StoreItem it)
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
            ShowFields(CurrentProvider(), c);
            _symbol.Items.Clear();
            if (c != null && !string.IsNullOrEmpty(c.SymbolId))
            {
                _symbol.Items.Add(new EInvoiceSymbol { Id = c.SymbolId, Symbol = c.Symbol, TemplateCode = c.TemplateCode });
                _symbol.SelectedIndex = 0;
            }
            string tax = c == null ? "8" : c.DefaultTaxCode;
            _tax.SelectedItem = _tax.Items.Cast<Item>().FirstOrDefault(x => (string)x.Value == tax);
            _active.Checked = c != null && c.IsActive;
            bool isAuto = c != null && c.IsActive && c.Mode == EInvoiceIssueMode.Auto;
            _modeAuto.Checked = isAuto;
            _modeManual.Checked = !isAuto;
            _filling = false;
            _dirty = false;
            UpdateModeControls();
            // Kết nối đã lưu ở trạng thái Đang dùng thì đã từng kiểm tra thành công.
            _testOk = c != null && c.IsActive ? (bool?)true : null;
            _testResult.Text = _testOk == true ? "Đã kiểm tra khi lưu." : "";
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
            IList<EInvoiceProviderField> defs = p == null ? new List<EInvoiceProviderField>() : p.Fields;
            for (int i = 0; i < _fields.Count; i++)
            {
                FieldRow row = _fields[i];
                EInvoiceProviderField f = i < defs.Count ? defs[i] : null;
                row.Field = f;
                row.Caption.Visible = f != null;
                row.Box.Visible = f != null;
                if (f == null)
                    continue;
                row.Caption.Text = f.Label + (f.Required ? " *" : "");
                row.Box.IsPassword = f.Secret;
                row.Box.Text = c == null ? "" : (c.Get(f.Key) ?? "");
            }
            // Kéo phần dưới lên sát ô cuối cùng đang hiện, không để khoảng trống.
            int shift = (int)((MaxFields - Math.Min(defs.Count, MaxFields)) * 40 * _scale);
            foreach (KeyValuePair<Control, int> kv in _belowTops)
                kv.Key.Top = kv.Value - shift;
            _filling = was;
        }

        private EInvoiceConnection ReadForm()
        {
            var store = _stores.SelectedItem as StoreItem;
            IEInvoiceProvider p = CurrentProvider();
            var c = new EInvoiceConnection
            {
                Id = store != null && store.Connection != null ? store.Connection.Id : null,
                StoreId = store == null ? "" : store.Id,
                ProviderCode = p == null ? null : p.Code,
                DefaultTaxCode = _tax.SelectedItem is Item ? (string)((Item)_tax.SelectedItem).Value : null,
                IsActive = _active.Checked,
                Mode = _modeAuto.Checked ? EInvoiceIssueMode.Auto : EInvoiceIssueMode.Manual,
                AutoSince = store != null && store.Connection != null ? store.Connection.AutoSince : null
            };
            var sym = _symbol.SelectedItem as EInvoiceSymbol;
            if (sym != null)
            {
                c.SymbolId = sym.Id;
                c.Symbol = sym.Symbol;
                c.TemplateCode = sym.TemplateCode;
            }
            EInvoiceConnection old = store == null ? null : store.Connection;
            bool sameProvider = old != null && p != null && old.ProviderCode == p.Code;
            foreach (FieldRow row in _fields)
            {
                if (row.Field == null)
                    continue;
                string v = row.Box.Text.Trim();
                // nghiep-vu §9: ô bí mật để trống khi lưu = giữ giá trị cũ.
                if (v.Length == 0 && row.Field.Secret && sameProvider)
                    v = old.Get(row.Field.Key) ?? "";
                c.Settings[row.Field.Key] = v;
            }
            return c;
        }

        private void DoTest()
        {
            if (_service == null)
                return;
            EInvoiceConnection c = ReadForm();
            SetBusy(true, "Đang kiểm tra…");
            EInvoiceUi.RunAsync(this, () => _service.TestConnection(c), (r, error) =>
            {
                SetBusy(false, null);
                _testOk = error == null && r.Kind == EInvoiceCallKind.Success;
                _testResult.Text = error ?? (r.Message ?? (_testOk == true ? "Kết nối thành công." : "Không kết nối được."));
                PaintTestResult(ThemeManager.Current);
            });
        }

        private void DoGetSymbols()
        {
            if (_service == null)
                return;
            EInvoiceConnection c = ReadForm();
            SetBusy(true, "Đang lấy dải ký hiệu…");
            EInvoiceUi.RunAsync(this, () => _service.GetSymbols(c), (r, error) =>
            {
                SetBusy(false, null);
                if (error != null || r.Kind != EInvoiceCallKind.Success)
                {
                    Msg.Warning(FindForm(), error ?? r.Message ?? "Không lấy được dải ký hiệu.");
                    return;
                }
                _symbol.Items.Clear();
                if (r.Symbols != null)
                    foreach (EInvoiceSymbol sym in r.Symbols)
                        _symbol.Items.Add(sym);
                if (_symbol.Items.Count > 0)
                    _symbol.SelectedIndex = 0;
                _dirty = true;
            });
        }

        private void DoSave()
        {
            if (_service == null)
                return;
            var store = _stores.SelectedItem as StoreItem;
            EInvoiceConnection old = store == null ? null : store.Connection;
            EInvoiceConnection c = ReadForm();
            string err;
            try
            {
                err = _service.ValidateConnection(c, _session, _testOk == true);
                if (err == null
                    && c.IsActive
                    && c.Mode == EInvoiceIssueMode.Auto
                    && (old == null || old.Mode != EInvoiceIssueMode.Auto))
                {
                    string storeName = store == null ? "" : store.Name;
                    if (!EInvoiceTextDialog.ConfirmAutoMode(FindForm(), storeName))
                        return;
                }
                if (err == null)
                    err = _service.SaveConnection(c, _session, _testOk == true);
            }
            catch (Exception ex)
            {
                err = "Không lưu được: " + ex.Message;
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

        private void UpdateModeControls()
        {
            string denyReason = EInvoiceAutoRules.CheckAutoAllowed(_active.Checked, CurrentProvider());
            bool allowAuto = denyReason == null;
            _modeAuto.Enabled = allowAuto;
            if (!allowAuto && _modeAuto.Checked)
            {
                bool was = _filling;
                _filling = true;
                _modeManual.Checked = true;
                _filling = was;
            }
            _modeNote.Text = _modeAuto.Checked
                ? "Bill thanh toán xong tự xuất hóa đơn với người mua mặc định của bill. Chỉ áp dụng cho bill thanh toán từ lúc bật."
                : "Thu ngân bấm Xuất HĐĐT cho từng bill.";
            _toolTip.SetToolTip(_modeAuto, denyReason ?? "");
            _toolTip.SetToolTip(_modePanel, denyReason ?? "");
        }

        private void SetBusy(bool busy, string text)
        {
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
    }
}
