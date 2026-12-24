using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Timer = System.Windows.Forms.Timer;

namespace Kazuko_FnB.UI
{
    /// <summary>Phần khai báo: các ô, tra mã số thuế, kiểm và gửi (docs/specs/theo-kivaro/nghiep-vu.md §6).</summary>
    internal sealed partial class RegisterForm
    {
        private sealed class Field
        {
            public string Name;
            public Label Label;
            public Control Box;
            /// <summary>Chữ do tra mã số thuế điền; khách sửa khác đi thì không đè nữa.</summary>
            public string AutoText = "";
        }

        private readonly List<Field> _fields = new List<Field>();
        private readonly Timer _lookupTimer = new Timer { Interval = 600 };
        private Label _taxHint, _note;
        private CancellationTokenSource _lookup;
        private string _lookedUp = "";
        private bool _sending, _editing, _filling;

        private void BuildFields()
        {
            AddField(RegistrationRules.Tax, "Mã số thuế (10, 12 hoặc 13 số)");
            AddField(RegistrationRules.Shop, "Tên cửa hàng");
            AddField(RegistrationRules.Address, "Địa chỉ (số nhà, đường, phường xã)");
            AddField(RegistrationRules.Province, "Tỉnh, thành phố");
            AddField(RegistrationRules.Phone, "Số điện thoại");
            AddField(RegistrationRules.Contact, "Người liên hệ (không bắt buộc)");
            AddField(RegistrationRules.Email, "Email (không bắt buộc)");
            AddField(RegistrationRules.MachineName, "Tên máy này");
            _taxHint = AddLabel(_smallFont, KivaroPalette.BodyText);
            _note = AddLabel(_smallFont, KivaroPalette.BodyText, "Kivaro chỉ dùng thông tin này để kích hoạt, thu tiền và hỗ trợ cửa hàng.");
            _taxHint.TextChanged += delegate { ShowTaxHint(); };
            Box(RegistrationRules.Tax).TextChanged += delegate { OnTaxTyped(); };
            _lookupTimer.Tick += delegate { _lookupTimer.Stop(); LookupTax(); };
        }

        /// <summary>Bản cảm ứng thiếu chỗ nên kết quả tra và dòng giới thiệu dùng chung một dòng.</summary>
        private void ShowTaxHint()
        {
            _taxHint.Visible = _view == View.Declare && _taxHint.Text.Length > 0;
            _intro.Visible = _view == View.Declare && !(_touch && _taxHint.Text.Length > 0);
        }

        private void AddField(string name, string caption)
        {
            var f = new Field { Name = name, Label = AddLabel(_labelFont, KivaroPalette.LabelText, caption) };
            if (name == RegistrationRules.Province)
            {
                var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = _textFont, MaxDropDownItems = 12 };
                combo.Items.AddRange(RegistrationRules.Provinces);
                f.Box = combo;
            }
            else
            {
                var box = new TextBox { Font = _textFont, MaxLength = RegistrationRules.MaxLength(name), BorderStyle = BorderStyle.FixedSingle };
                TrackTyping(box);
                f.Box = box;
            }
            Controls.Add(f.Box);
            _fields.Add(f);
        }

        private Field Find(string name)
        {
            return _fields.Find(f => f.Name == name);
        }

        private Control Box(string name)
        {
            return Find(name).Box;
        }

        private void SetValue(string name, string value)
        {
            Control box = Box(name);
            var combo = box as ComboBox;
            if (combo != null)
                combo.SelectedIndex = combo.Items.IndexOf(value ?? "");
            else
                box.Text = value ?? "";
        }

        // ------------------------------------------------------------------ mở màn

        private void ShowDeclare(bool editing)
        {
            _editing = editing;
            _filling = true;
            KivaroKey key = LicenseUi.Key;
            foreach (Field f in _fields)
                SetValue(f.Name, key.Sent(f.Name));
            if (Box(RegistrationRules.MachineName).Text.Length == 0)
                SetValue(RegistrationRules.MachineName, RegistrationRules.DefaultMachineName);
            _filling = false;
            _lookedUp = RegistrationRules.NormalizeTax(Box(RegistrationRules.Tax).Text);
            _taxHint.Text = "";
            ShowDeclareButtons();
        }

        /// <summary>Về phần khai báo mà giữ nguyên chữ đã gõ (quay lại từ phần dán key).</summary>
        private void ShowDeclareButtons()
        {
            SetView(View.Declare, false);
            int days = LicenseGate.State == AppLicenseState.Trial ? LicenseGate.TrialDaysLeft : 0;
            _intro.Text = days > 0
                ? "Dùng thử được ngay, còn " + days + " ngày, không cần đợi duyệt. Điền thông tin một lần để Kivaro kích hoạt bản chính thức."
                : "Điền thông tin một lần để Kivaro kích hoạt bản chính thức.";
            SetButtons("Để sau", delegate
            {
                if (_editing)
                    ShowForState();
                else
                    Close();
            }, "Gửi", Submit);
            _primary.Icon = IconCatalog.Named("key");
            _primary.Enabled = !_sending;
            Box(RegistrationRules.Tax).Focus();
        }

        // ------------------------------------------------------------------ tra mã số thuế

        private void OnTaxTyped()
        {
            _lookupTimer.Stop();
            if (_filling)
                return;
            if (_lookup != null)
                _lookup.Cancel();
            _taxHint.Text = "";
            string tax = RegistrationRules.NormalizeTax(Box(RegistrationRules.Tax).Text);
            if (tax != _lookedUp && RegistrationRules.IsTaxComplete(tax))
                _lookupTimer.Start();
        }

        private async void LookupTax()
        {
            string tax = RegistrationRules.NormalizeTax(Box(RegistrationRules.Tax).Text);
            var cancel = _lookup = new CancellationTokenSource();
            _taxHint.Text = "Đang tra mã số thuế...";
            TaxCodeLookupResult r;
            try
            {
                r = await TaxCodeLookupService.LookupExactAsync(tax, cancel.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            // Khách đã gõ mã khác hoặc đóng màn trong lúc chờ.
            if (IsDisposed || cancel.IsCancellationRequested)
                return;
            _lookedUp = r.ConnectionFailed ? "" : tax;
            if (!r.Found)
            {
                _taxHint.Text = "Không tra được mã số thuế này. Mời nhập các ô bên dưới.";
                return;
            }
            string address, province;
            RegistrationRules.SplitAddress(r.Address, out address, out province);
            AutoFill(RegistrationRules.Shop, r.Name);
            AutoFill(RegistrationRules.Address, address);
            AutoFill(RegistrationRules.Province, province);
            _taxHint.Text = "Đã điền theo mã số thuế. Xem lại rồi thêm số điện thoại.";
        }

        private void AutoFill(string name, string value)
        {
            Field f = Find(name);
            string current = f.Box.Text.Trim();
            if (current.Length > 0 && current != f.AutoText)
                return;
            string v = (value ?? "").Trim();
            int max = RegistrationRules.MaxLength(name);
            if (v.Length > max)
                v = v.Substring(0, max).Trim();
            SetValue(name, v);
            f.AutoText = v;
        }

        // ------------------------------------------------------------------ gửi

        private async void Submit()
        {
            if (_sending)
                return;
            var raw = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (Field f in _fields)
                raw[f.Name] = f.Box.Text;
            Dictionary<string, string> info = RegistrationRules.Normalize(raw);
            RegistrationError error = RegistrationRules.Validate(info);
            if (error != null)
            {
                SetError(error.Message);
                Box(error.Field).Focus();
                return;
            }
            if (!LicenseMonitor.NetworkAllowed)
            {
                SetError("Bản chạy thử của lập trình viên: đặt KIVARO_KEY_URL trước khi gửi.");
                return;
            }
            _sending = true;
            SetError("");
            _primary.Enabled = false;
            _primary.Text = "Đang gửi...";
            ServerReply reply;
            try
            {
                reply = await Task.Run(delegate
                {
                    ServerReply r = LicenseUi.Key.Register(info);
                    LicenseGate.Refresh();
                    if (r.Ok)
                        LicenseUi.FillShopInfo(true);
                    return r;
                });
            }
            finally
            {
                _sending = false;
            }
            if (IsDisposed)
                return;
            if (reply.Ok && (reply.Status != "UNKNOWN"))
            {
                ShowForState();
                return;
            }
            string message = reply.Ok ? "Kivaro chưa nhận được thông tin. Hãy bấm Gửi lại." : reply.Message;
            if (_view == View.Declare)
            {
                ShowDeclareButtons();
                SetError(message);
            }
        }
    }
}
