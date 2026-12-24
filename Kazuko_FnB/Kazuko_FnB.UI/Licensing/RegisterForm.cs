using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Màn "Đăng ký sử dụng Kivaro" cho cả desktop và cảm ứng (docs/specs/theo-kivaro/giao-dien.md §1–§3):
    /// khai báo, chờ kích hoạt, đã kích hoạt, dán key. Bản cảm ứng trải hết màn hình, chữ to, có bàn phím ảo.
    /// </summary>
    internal sealed partial class RegisterForm : BaseForm, IScreenPreview
    {
        private enum View { Declare, Status, PasteKey }

        private readonly bool _touch, _fromLock;
        private readonly Font _titleFont, _labelFont, _textFont, _smallFont, _headingFont, _codeFont, _buttonFont;
        private readonly Panel _header = new Panel { BackColor = KivaroPalette.Brand };
        private readonly PictureBox _headerIcon = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom };
        private readonly Label _title = new Label { Text = "Đăng ký sử dụng Kivaro", UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly KivaroButton _haveKey, _second, _primary, _copy;
        private readonly Label _intro, _error, _heading, _detail, _codeLabel, _keyLabel;
        private readonly TextBox _code, _keyBox;
        private readonly TouchQwertyKeyboard _keyboard;
        private readonly Timer _closeTimer = new Timer { Interval = 3000 };
        private TextBox _typing;
        private Action _secondAction, _primaryAction;
        private View _view, _viewBeforePaste;
        private bool _waitingCounted, _built;

        public RegisterForm(bool touch, bool fromLock)
        {
            _touch = touch;
            _fromLock = fromLock;
            float f = touch ? 1.3f : 1f;
            Text = "Đăng ký";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = touch ? FormStartPosition.Manual : FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            KeyPreview = true;
            DoubleBuffered = true;
            BackColor = KivaroPalette.Page;
            _titleFont = AppFonts.Bold(13f * f);
            _labelFont = AppFonts.Bold(8.5f * f);
            _textFont = AppFonts.Light(11f * f);
            _smallFont = AppFonts.Light(8.75f * f);
            _headingFont = AppFonts.Bold(14.5f * f);
            _codeFont = new Font(FontFamily.GenericMonospace, 11f * f, FontStyle.Bold);
            _buttonFont = AppFonts.Bold(9.5f * f);

            _title.Font = _titleFont;
            _title.ForeColor = KivaroPalette.HeaderText;
            _headerIcon.Image = IconCatalog.Named("key");
            _header.Controls.Add(_headerIcon);
            _header.Controls.Add(_title);
            Controls.Add(_header);

            _intro = AddLabel(_smallFont, KivaroPalette.BodyText);
            BuildFields();
            _heading = AddLabel(_headingFont, KivaroPalette.GoodText);
            _detail = AddLabel(AppFontsDetail(f), KivaroPalette.BodyText);
            _keyLabel = AddLabel(_labelFont, KivaroPalette.LabelText, "Dán key Kivaro gửi vào đây");
            _keyBox = new TextBox { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Font = _textFont, BorderStyle = BorderStyle.FixedSingle };
            TrackTyping(_keyBox);
            Controls.Add(_keyBox);
            _codeLabel = AddLabel(_labelFont, KivaroPalette.LabelText, "Mã máy (đọc cho Kivaro khi cần hỗ trợ)");
            _code = new TextBox { ReadOnly = true, Font = _codeFont, BackColor = KivaroPalette.ReadOnlyBack, BorderStyle = BorderStyle.FixedSingle, Text = KivaroKey.MachineCode() };
            Controls.Add(_code);
            _copy = AddButton("Sao chép", "document", false, CopyCode);
            _error = AddLabel(_labelFont, KivaroPalette.ErrorText);
            _haveKey = AddButton("Tôi đã có key", null, false, OpenPasteKey);
            _second = AddButton("Để sau", null, false, delegate { if (_secondAction != null) _secondAction(); });
            _primary = AddButton("Gửi", null, true, delegate { if (_primaryAction != null) _primaryAction(); });

            if (touch)
            {
                _keyboard = new TouchQwertyKeyboard { Visible = false };
                _keyboard.AttachTarget(delegate { return _typing; });
                _keyboard.CloseRequested += delegate { _keyboard.Visible = false; };
                Controls.Add(_keyboard);
                Bounds = Screen.PrimaryScreen.Bounds;
            }
            _closeTimer.Tick += delegate { _closeTimer.Stop(); Close(); };
            _built = true;
            LicenseMonitor.StateChanged += OnStateChanged;
            ShowForState();
        }

        private Font _detailFont;

        private Font AppFontsDetail(float f)
        {
            return _detailFont = AppFonts.Light(10f * f);
        }

        private Label AddLabel(Font font, Color color, string text = "")
        {
            var l = new Label { Font = font, ForeColor = color, Text = text, UseMnemonic = false, AutoSize = false };
            Controls.Add(l);
            return l;
        }

        private KivaroButton AddButton(string text, string icon, bool primary, Action click)
        {
            var b = new KivaroButton { Text = text, Primary = primary, Font = _buttonFont, Icon = icon == null ? null : IconCatalog.Named(icon) };
            b.Click += delegate { click(); };
            Controls.Add(b);
            return b;
        }

        /// <summary>Ô đang gõ là đích của bàn phím ảo (chỉ có ở bản cảm ứng).</summary>
        private void TrackTyping(TextBox box)
        {
            box.Enter += delegate { ShowKeyboardFor(box); };
            box.Click += delegate { ShowKeyboardFor(box); };
        }

        private void ShowKeyboardFor(TextBox box)
        {
            _typing = box;
            if (_keyboard != null && _view != View.Status)
                _keyboard.Visible = true;
        }

        // ------------------------------------------------------------------ trạng thái

        private void ShowForState()
        {
            KeyInfo key = LicenseGate.Current;
            if (key != null && key.Valid)
                ShowActivated(key);
            else if (LicenseUi.Key.Registered)
                ShowWaiting();
            else
                ShowDeclare(false);
        }

        private void OnStateChanged(object sender, EventArgs e)
        {
            if (IsDisposed || _sending)
                return;
            KeyInfo key = LicenseGate.Current;
            bool valid = key != null && key.Valid;
            if (_view == View.Status || (valid && _view == View.Declare && !_editing))
                ShowForState();
        }

        private void ShowActivated(KeyInfo key)
        {
            SetView(View.Status, false);
            _heading.Text = "Đã kích hoạt";
            _heading.ForeColor = KivaroPalette.GoodText;
            string detail = string.IsNullOrWhiteSpace(key.Customer) ? "" : "Cửa hàng: " + key.Customer + "\r\n";
            if (key.ExpiresUtc.HasValue)
                detail += "Dùng tới " + DateTime.SpecifyKind(key.ExpiresUtc.Value, DateTimeKind.Utc).ToLocalTime()
                    .ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            _detail.Text = detail;
            SetButtons(null, null, "Đóng", Close);
            // Mở từ màn khóa thì khách không phải bấm gì: hiện kết quả vài giây rồi tự vào lại.
            if (_fromLock)
                _closeTimer.Start();
        }

        private void ShowWaiting()
        {
            SetView(View.Status, true);
            int days = LicenseGate.State == AppLicenseState.Trial ? LicenseGate.TrialDaysLeft : 0;
            bool usable = days > 0;
            _heading.Text = usable ? "Đã gửi, dùng thử được ngay" : "Đang chờ Kivaro kích hoạt";
            _heading.ForeColor = usable ? KivaroPalette.GoodText : KivaroPalette.WaitText;
            _detail.Text = usable
                ? "Còn " + days + " ngày dùng thử, cứ bán hàng bình thường. Khi Kivaro kích hoạt, phần mềm tự chuyển sang bản chính thức."
                : "Kivaro đã nhận thông tin cửa hàng. Khi được kích hoạt, phần mềm tự mở khóa, không cần làm gì thêm.";
            SetButtons("Sửa thông tin", delegate { ShowDeclare(true); }, usable ? "Vào dùng ngay" : "Đóng", Close);
        }

        private void OpenPasteKey()
        {
            _viewBeforePaste = _view;
            SetView(View.PasteKey, false);
            _keyBox.Text = "";
            SetButtons("Đóng", LeavePasteKey, "Kích hoạt", ActivatePastedKey);
            _keyBox.Focus();
        }

        private void LeavePasteKey()
        {
            if (_viewBeforePaste == View.Declare)
                ShowDeclareButtons();
            else
                ShowForState();
        }

        private void ActivatePastedKey()
        {
            KeyInfo info = LicenseUi.Key.Install(_keyBox.Text);
            if (!info.Valid)
            {
                SetError(string.IsNullOrWhiteSpace(info.Reason) ? "Key không đúng. Kiểm tra lại đã chép đủ chưa." : info.Reason);
                _keyBox.Focus();
                return;
            }
            LicenseGate.Refresh();
            ShowForState();
        }

        private void CopyCode()
        {
            try
            {
                Clipboard.SetText(_code.Text);
                _copy.Text = "Đã chép";
            }
            catch (ExternalException)
            {
                // Chương trình khác đang giữ bộ nhớ tạm: chọn sẵn chữ để khách tự chép.
                _code.Focus();
                _code.SelectAll();
            }
        }

        private void SetView(View view, bool waiting)
        {
            _view = view;
            _closeTimer.Stop();
            SetError("");
            _copy.Text = "Sao chép";
            if (waiting != _waitingCounted)
            {
                _waitingCounted = waiting;
                LicenseMonitor.AddWaitingScreen(waiting ? 1 : -1);
            }
            bool declare = view == View.Declare, status = view == View.Status, paste = view == View.PasteKey;
            ShowTaxHint();
            foreach (Field f in _fields)
                f.Label.Visible = f.Box.Visible = declare;
            _note.Visible = declare;
            _heading.Visible = _detail.Visible = status;
            _keyLabel.Visible = _keyBox.Visible = paste;
            _codeLabel.Visible = _code.Visible = _copy.Visible = !declare;
            _haveKey.Visible = !paste;
            if (_keyboard != null)
                _keyboard.Visible = !status;
            ResizeForView();
            PerformLayout();
        }

        private void SetButtons(string second, Action secondAction, string primary, Action primaryAction)
        {
            _second.Visible = second != null;
            _second.Text = second ?? "";
            _secondAction = secondAction;
            _primary.Text = primary;
            _primary.Icon = null;
            _primary.Enabled = true;
            _primaryAction = primaryAction;
            PerformLayout();
        }

        private void SetError(string text)
        {
            _error.Text = text ?? "";
        }

        protected override void ApplyFormTheme()
        {
            // Màu cố định của Kivaro, không theo bảng màu đang chọn.
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Escape && _view == View.PasteKey)
            {
                LeavePasteKey();
                return true;
            }
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }
            return base.ProcessDialogKey(keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                LicenseMonitor.StateChanged -= OnStateChanged;
                if (_waitingCounted)
                    LicenseMonitor.AddWaitingScreen(-1);
                _waitingCounted = false;
                _closeTimer.Dispose();
                _lookupTimer.Dispose();
                if (_lookup != null)
                    _lookup.Cancel();
            }
            base.Dispose(disposing);
            if (disposing)
            {
                foreach (Font font in new[] { _titleFont, _labelFont, _textFont, _smallFont, _headingFont, _codeFont, _buttonFont, _detailFont })
                    font.Dispose();
            }
        }
    }
}
