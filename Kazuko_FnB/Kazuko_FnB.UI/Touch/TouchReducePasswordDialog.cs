using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp nhập mật khẩu giảm đồ bản cảm ứng (cùng luật với ReducePasswordDialog, docs/specs/mat-khau-giam-do):
    /// ô che ký tự, bàn phím số cảm ứng + nút chuyển bàn phím chữ QWERTY khi mật khẩu có chữ.
    /// Sai thì báo ngay trên hộp, xóa ô và giữ hộp mở; không ghi mật khẩu vào log/thông báo.
    /// </summary>
    internal sealed class TouchReducePasswordDialog : BaseForm
    {
        internal static Func<string> PromptOverrideForTest { get; set; }

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblSubtitle = new Label();
        private readonly Label _lblPrompt = new Label { Text = "Mời bạn nhập mật khẩu để tiếp tục:" };
        private readonly TextBox _txtPass = new TextBox { UseSystemPasswordChar = true };
        private readonly TouchButton _btnModeToggle = new TouchButton { Text = "ABC" };
        private readonly Label _lblError = new Label();
        private readonly Panel _keypadPanel = new Panel();
        private readonly List<TouchButton> _keypadButtons = new List<TouchButton>();
        private readonly Dictionary<string, TouchButton> _keypadMap = new Dictionary<string, TouchButton>(StringComparer.Ordinal);
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard { Visible = false };
        private readonly TouchButton _btnOk = new TouchButton { Text = "Chấp nhận" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "Thoát" };

        private readonly Font _titleFont;
        private readonly Font _subFont;
        private readonly Font _inputFont;
        private readonly Font _keyFont;

        private bool _qwertyMode;

        public string EnteredPassword { get; private set; }
        public bool Accepted { get; private set; }
        internal TextBox PasswordBoxForTest { get { return _txtPass; } }
        internal Label ErrorLabelForTest { get { return _lblError; } }
        internal TouchButton OkButtonForTest { get { return _btnOk; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal TouchButton ModeToggleForTest { get { return _btnModeToggle; } }
        internal TouchButton KeyForTest(string k) { TouchButton b; return _keypadMap.TryGetValue(k, out b) ? b : null; }

        public TouchReducePasswordDialog(string subtitle)
        {
            Text = "XÁC NHẬN QUYỀN";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.DialogBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(480 * s), (int)(540 * s));

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _subFont = TouchPalette.CreateBodyFont(0.5f, FontStyle.Regular);
            _inputFont = TouchPalette.CreateHeadingFont(5f, FontStyle.Bold);
            _keyFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);

            BuildControls(subtitle ?? "");
            _built = true;
            PerformLayout();
        }

        // BaseForm đặt AutoScaleMode gọi OnLayout khi bàn phím chưa được tạo; chỉ xếp bố cục sau khi dựng xong.
        private readonly bool _built;

        /// <summary>
        /// Hỏi mật khẩu giảm đồ nếu cấu hình NhapMatKhauGiamDo bật.
        /// True = tiếp tục (password = null khi không bật); false = hủy hoặc câu trả lời test sai (gọi warn).
        /// </summary>
        public static bool TryObtain(IWin32Window owner, string subtitle, bool suppressPopup, Action<string> warn, out string password)
        {
            password = null;
            if (!TableService.RequiresReducePassword)
                return true;

            Func<string> testHook = PromptOverrideForTest ?? ReducePasswordDialog.AnswerForTest;
            if (testHook != null)
            {
                string answer = testHook();
                if (answer == null)
                    return false;
                if (!TableService.IsReducePasswordAccepted(answer))
                {
                    if (warn != null)
                        warn(ServiceOrderConstants.WrongReducePassword);
                    return false;
                }
                password = answer;
                return true;
            }
            if (suppressPopup)
                return false;

            using (var dlg = new TouchReducePasswordDialog(subtitle))
            {
                if (dlg.ShowDialog(owner) != DialogResult.OK)
                    return false;
                password = dlg.EnteredPassword;
                return true;
            }
        }

        private void BuildControls(string subtitle)
        {
            _header.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.Text = "XÁC NHẬN QUYỀN";
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;

            _lblSubtitle.Text = subtitle;
            _lblSubtitle.Font = _subFont;
            _lblSubtitle.ForeColor = TouchPalette.TextLight;
            _lblSubtitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblSubtitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblSubtitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);
            _header.Controls.Add(_lblSubtitle);

            _lblPrompt.Font = _subFont;
            _lblPrompt.ForeColor = TouchPalette.TextDark;
            _lblPrompt.BackColor = TouchPalette.DialogBackground;
            _lblPrompt.TextAlign = ContentAlignment.MiddleLeft;

            _txtPass.Font = _inputFont;
            _txtPass.BackColor = TouchPalette.InputSurface;
            _txtPass.ForeColor = TouchPalette.TextDark;

            _btnModeToggle.Font = _subFont;
            _btnModeToggle.FillColor = TouchPalette.PrimaryButtonBack;
            _btnModeToggle.ForeColor = TouchPalette.TextLight;
            _btnModeToggle.PreventFocus = true;
            _btnModeToggle.Click += delegate { ToggleKeyboardMode(); };

            _lblError.Font = _subFont;
            _lblError.ForeColor = TouchPalette.TotalHighlightFore;
            _lblError.BackColor = TouchPalette.DialogBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;

            _keypadPanel.BackColor = TouchPalette.DialogBackground;
            // Thứ tự bàn phím số giống goc-ban-phim-so.jpg: 1 2 3 / 4 5 6 / 7 8 9 / 0 ⌫ Xóa hết
            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "⌫", "Xóa hết" };
            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i];
                bool isWarn = k == "⌫" || k == "Xóa hết";
                var btn = new TouchButton
                {
                    Text = k,
                    Font = k == "Xóa hết" ? _subFont : _keyFont,
                    FillColor = isWarn ? TouchPalette.NumpadBackspaceBack : TouchPalette.NumpadKeyBack,
                    ForeColor = TouchPalette.TextLight,
                    PreventFocus = true
                };
                string captured = k;
                btn.Click += delegate { PressKeypad(captured); };
                _keypadButtons.Add(btn);
                _keypadMap[k] = btn;
                _keypadPanel.Controls.Add(btn);
            }

            _keyboard.AttachTarget(() => _txtPass);
            _keyboard.CloseRequested += delegate { ToggleKeyboardMode(); };

            _btnOk.Font = _titleFont;
            _btnOk.FillColor = TouchPalette.SuccessButtonBack;
            _btnOk.ForeColor = TouchPalette.TextLight;
            _btnOk.Click += delegate { TryAccept(); };

            _btnCancel.Font = _titleFont;
            _btnCancel.FillColor = TouchPalette.DangerButtonBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _header, _lblPrompt, _txtPass, _btnModeToggle, _lblError,
                _keypadPanel, _keyboard, _btnOk, _btnCancel
            });

            Shown += delegate { _txtPass.Focus(); };
        }

        private void ToggleKeyboardMode()
        {
            _qwertyMode = !_qwertyMode;
            _btnModeToggle.Text = _qwertyMode ? "123" : "ABC";
            _keypadPanel.Visible = !_qwertyMode;
            _keyboard.Visible = _qwertyMode;
            float s = DeviceDpi / 96f;
            int targetW = (int)((_qwertyMode ? 760 : 480) * s);
            if (Width != targetW)
            {
                int dx = (targetW - Width) / 2;
                SetBounds(Math.Max(0, Left - dx), Top, targetW, Height);
            }
            PerformLayout();
        }

        private void PressKeypad(string key)
        {
            _lblError.Text = "";
            if (key == "Xóa hết")
            {
                _txtPass.Clear();
                return;
            }
            if (key == "⌫")
            {
                if (_txtPass.SelectionLength == 0 && _txtPass.SelectionStart > 0)
                    _txtPass.Select(_txtPass.SelectionStart - 1, 1);
                _txtPass.SelectedText = "";
                return;
            }
            _txtPass.SelectedText = key;
        }

        private void TryAccept()
        {
            if (TableService.IsReducePasswordAccepted(_txtPass.Text))
            {
                EnteredPassword = _txtPass.Text;
                Accepted = true;
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            _lblError.Text = ServiceOrderConstants.WrongReducePassword;
            _txtPass.Clear();
            _txtPass.Focus();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
            else if (e.KeyCode == Keys.Enter)
            {
                TryAccept();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 240 || h < 240)
                return;

            int pad = (int)(12 * s);
            int gap = (int)(8 * s);
            int headerH = (int)(58 * s);
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, (int)(6 * s), w - pad * 2, (int)(26 * s));
            _lblSubtitle.SetBounds(pad, (int)(32 * s), w - pad * 2, (int)(22 * s));

            int y = headerH + pad;
            int cw = w - pad * 2;
            _lblPrompt.SetBounds(pad, y, cw, (int)(24 * s));
            y += (int)(26 * s);

            int inputH = (int)(44 * s);
            int toggleW = (int)(74 * s);
            _txtPass.SetBounds(pad, y, Math.Max(80, cw - toggleW - gap), inputH);
            _btnModeToggle.SetBounds(pad + cw - toggleW, y, toggleW, inputH);
            y += inputH + (int)(4 * s);

            int errH = (int)(24 * s);
            _lblError.SetBounds(pad, y, cw, errH);
            y += errH + (int)(6 * s);

            int bottomH = (int)(52 * s);
            int areaH = Math.Max(160, h - y - bottomH - pad * 2);
            _keypadPanel.SetBounds(pad, y, cw, areaH);
            _keyboard.SetBounds(pad, y, cw, areaH);

            float krh = (areaH - gap * 3) / 4f;
            float kcw = (cw - gap * 2) / 3f;
            for (int r = 0; r < 4; r++)
            {
                int ry1 = (int)Math.Round(r * (krh + gap));
                int ry2 = r == 3 ? areaH : (int)Math.Round(r * (krh + gap) + krh);
                for (int c = 0; c < 3; c++)
                {
                    int rx1 = (int)Math.Round(c * (kcw + gap));
                    int rx2 = c == 2 ? cw : (int)Math.Round(c * (kcw + gap) + kcw);
                    _keypadButtons[r * 3 + c].SetBounds(rx1, ry1, Math.Max(20, rx2 - rx1), Math.Max(24, ry2 - ry1));
                }
            }

            int by = h - pad - bottomH;
            int bw = (cw - gap) / 2;
            _btnOk.SetBounds(pad, by, bw, bottomH);
            _btnCancel.SetBounds(pad + bw + gap, by, cw - bw - gap, bottomH);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.DialogHeaderBackground, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _subFont.Dispose();
                _inputFont.Dispose();
                _keyFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
