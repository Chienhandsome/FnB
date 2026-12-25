using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Màn đăng nhập cảm ứng G1 (bố cục và màu đúng ảnh gốc):
    /// nền nâu đỏ đậm, banner đỏ góc trên phải, cột phải gồm Tài khoản + Mật khẩu (mỗi ô một nút bàn phím ảo),
    /// hai ô chọn tự vẽ có dấu X (TouchCheckBox), Đăng nhập, Nhập lại; góc dưới phải là phiên bản, CSDL và nút tắt hình nguồn.
    /// Mốc 1 chỉ có kiểu đăng nhập mật khẩu (không vẽ 3 nút chuyển chế độ).
    /// </summary>
    internal sealed class TouchLoginForm : BaseForm, IScreenPreview
    {
        private readonly AppSettings _settings;
        private readonly LoginService _login = new LoginService();

        private readonly Label _lblBanner = new Label();
        private readonly Label _lblUser = new Label();
        private readonly TextBox _txtUser = new TextBox();
        private readonly TouchButton _btnKbUser = new TouchButton { Glyph = TouchGlyphKind.Keyboard, PreventFocus = true };
        private readonly Label _lblPass = new Label();
        private readonly TextBox _txtPass = new TextBox { UseSystemPasswordChar = true };
        private readonly TouchButton _btnKbPass = new TouchButton { Glyph = TouchGlyphKind.Keyboard, PreventFocus = true };
        private readonly TouchCheckBox _chkRemember = new TouchCheckBox { Text = "Ghi nhớ mật khẩu" };
        private readonly TouchCheckBox _chkAuto = new TouchCheckBox { Text = "Tự động đăng nhập" };
        private readonly Label _lblError = new Label();
        private readonly TouchButton _btnLogin = new TouchButton { Text = "Đăng nhập" };
        private readonly TouchButton _btnReset = new TouchButton { Text = "Nhập lại" };

        private readonly Label _lblVersion = new Label();
        private readonly Label _lblDb = new Label();
        private readonly TouchButton _btnClose = new TouchButton { Glyph = TouchGlyphKind.Power, Text = "" };
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard { Visible = false };

        private readonly Font _bannerFont;
        private readonly Font _labelFont;
        private readonly Font _inputFont;
        private readonly Font _checkFont;
        private readonly Font _btnFont;
        private readonly Font _footerFont;

        private TextBox _activeBox;
        private bool _keyboardVisible;

        public UserSession Session { get; private set; }

        internal TextBox UserBoxForTest { get { return _txtUser; } }
        internal TextBox PassBoxForTest { get { return _txtPass; } }
        internal Label ErrorLabelForTest { get { return _lblError; } }
        internal Label VersionLabelForTest { get { return _lblVersion; } }
        internal Label DbLabelForTest { get { return _lblDb; } }
        internal TouchButton KeyboardButtonForTest { get { return _btnKbUser; } }
        internal TouchButton PassKeyboardButtonForTest { get { return _btnKbPass; } }
        internal TouchButton LoginButtonForTest { get { return _btnLogin; } }
        internal TouchButton ResetButtonForTest { get { return _btnReset; } }
        internal TouchButton CloseButtonForTest { get { return _btnClose; } }
        internal TouchCheckBox RememberCheckForTest { get { return _chkRemember; } }
        internal TouchCheckBox AutoLoginCheckForTest { get { return _chkAuto; } }
        internal TouchQwertyKeyboard KeyboardForTest { get { return _keyboard; } }

        public TouchLoginForm(AppSettings settings, string initialError)
        {
            _settings = settings ?? new AppSettings();

            Text = AppBrand.Name + " - Đăng nhập cảm ứng";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.LoginBackground;

            _bannerFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _labelFont = TouchPalette.CreateHeadingFont(0f, FontStyle.Bold);
            _inputFont = TouchPalette.CreateBodyFont(3f, FontStyle.Regular);
            _checkFont = TouchPalette.CreateHeadingFont(0.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1f, FontStyle.Bold);
            _footerFont = TouchPalette.CreateHeadingFont(0f, FontStyle.Bold);

            BuildControls();
            LoadFromSettings(initialError);
        }

        public static TouchLoginForm CreateForPreview(UserSession session)
        {
            var settings = new AppSettings
            {
                DatabasePath = session != null ? session.DatabasePath : "",
                UserName = session != null && !string.IsNullOrEmpty(session.UserName) ? session.UserName : "admin",
                RememberLogin = true,
                AutoLogin = false
            };
            var form = new TouchLoginForm(settings, null);
            form.WindowState = FormWindowState.Normal;
            form.Size = new Size(1366, 768);
            return form;
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
            }
            else if (string.Equals(option, "keyboard=1", StringComparison.OrdinalIgnoreCase))
            {
                ToggleKeyboard(true);
            }
        }

        private void BuildControls()
        {
            _lblBanner.Text = "MỜI BẠN NHẬP THÔNG TIN ĐỂ ĐĂNG NHẬP";
            _lblBanner.Font = _bannerFont;
            _lblBanner.ForeColor = TouchPalette.TextLight;
            _lblBanner.BackColor = TouchPalette.LoginBannerBack;
            _lblBanner.TextAlign = ContentAlignment.MiddleCenter;

            SetupFieldLabel(_lblUser, "TÀI KHOẢN");
            SetupFieldLabel(_lblPass, "MẬT KHẨU");

            _txtUser.Font = _inputFont;
            _txtUser.BackColor = TouchPalette.InputSurface;
            _txtUser.ForeColor = TouchPalette.TextDark;
            _txtUser.BorderStyle = BorderStyle.FixedSingle;
            _txtUser.Enter += delegate { _activeBox = _txtUser; };
            _txtUser.Click += delegate { _activeBox = _txtUser; };

            _txtPass.Font = _inputFont;
            _txtPass.BackColor = TouchPalette.InputSurface;
            _txtPass.ForeColor = TouchPalette.TextDark;
            _txtPass.BorderStyle = BorderStyle.FixedSingle;
            _txtPass.Enter += delegate { _activeBox = _txtPass; };
            _txtPass.Click += delegate { _activeBox = _txtPass; };
            _activeBox = _txtPass;

            SetupKbButton(_btnKbUser, _txtUser);
            SetupKbButton(_btnKbPass, _txtPass);

            _chkRemember.Font = _checkFont;
            _chkRemember.BackColor = TouchPalette.LoginBackground;
            _chkRemember.ForeColor = TouchPalette.TextLight;
            _chkRemember.CheckedChanged += delegate { if (!_chkRemember.Checked) _chkAuto.Checked = false; };

            _chkAuto.Font = _checkFont;
            _chkAuto.BackColor = TouchPalette.LoginBackground;
            _chkAuto.ForeColor = TouchPalette.TextLight;
            _chkAuto.CheckedChanged += delegate { if (_chkAuto.Checked) _chkRemember.Checked = true; };

            _lblError.Font = _labelFont;
            _lblError.ForeColor = TouchPalette.LoginErrorFore;
            _lblError.BackColor = TouchPalette.LoginBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;
            _lblError.AutoEllipsis = true;

            _btnLogin.Font = _btnFont;
            _btnLogin.FillColor = TouchPalette.LoginSubmitBack;
            _btnLogin.ForeColor = TouchPalette.TextLight;
            _btnLogin.Click += delegate { DoLogin(); };

            _btnReset.Font = _btnFont;
            _btnReset.FillColor = TouchPalette.LoginResetBack;
            _btnReset.ForeColor = TouchPalette.TextLight;
            _btnReset.Click += delegate { DoReset(); };

            SetupFooterLabel(_lblVersion, false);
            SetupFooterLabel(_lblDb, true);

            _btnClose.FillColor = TouchPalette.LoginPowerBack;
            _btnClose.ForeColor = TouchPalette.TextLight;
            _btnClose.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            _keyboard.AttachTarget(() => _activeBox ?? _txtPass);
            _keyboard.CloseRequested += delegate { ToggleKeyboard(false); };

            Controls.AddRange(new Control[]
            {
                _lblBanner, _lblUser, _txtUser, _btnKbUser, _lblPass, _txtPass, _btnKbPass,
                _chkRemember, _chkAuto, _lblError, _btnLogin, _btnReset,
                _lblVersion, _lblDb, _btnClose, _keyboard
            });
        }

        private void SetupFieldLabel(Label lbl, string text)
        {
            lbl.Text = text;
            lbl.Font = _labelFont;
            lbl.ForeColor = TouchPalette.TextLight;
            lbl.BackColor = TouchPalette.LoginBackground;
            lbl.TextAlign = ContentAlignment.MiddleRight;
        }

        private void SetupKbButton(TouchButton btn, TextBox target)
        {
            btn.FillColor = TouchPalette.LoginKbButtonBack;
            btn.ForeColor = TouchPalette.TextLight;
            btn.Click += delegate { ToggleKeyboardFor(target); };
        }

        private void SetupFooterLabel(Label lbl, bool autoEllipsis)
        {
            lbl.Font = _footerFont;
            lbl.ForeColor = TouchPalette.TextLight;
            lbl.BackColor = TouchPalette.LoginFooterPillBack;
            lbl.TextAlign = ContentAlignment.MiddleLeft;
            lbl.Padding = new Padding(8, 0, 8, 0);
            lbl.AutoEllipsis = autoEllipsis;
        }

        private void LoadFromSettings(string initialError)
        {
            _txtUser.Text = string.IsNullOrWhiteSpace(_settings.UserName) ? "" : _settings.UserName;
            _chkRemember.Checked = _settings.RememberLogin;
            _chkAuto.Checked = _settings.RememberLogin && _settings.AutoLogin;
            if (_settings.RememberLogin)
                _txtPass.Text = _settings.GetPassword() ?? "";

            string dbPath = (_settings.DatabasePath ?? "").Trim();
            if (_settings.UseServer && KazukoConnection.Link != null)
                dbPath = KazukoConnection.Link.Database;
            string dbDisplay = dbPath.Length > 0
                ? Path.GetFileNameWithoutExtension(dbPath).ToUpperInvariant()
                : "CHƯA CẤU HÌNH";
            _lblVersion.Text = "PHIÊN BẢN " + Application.ProductVersion;
            _lblDb.Text = "CƠ SỞ DỮ LIỆU: " + dbDisplay;

            string dbErr = TouchModeRunner.ValidateDatabaseSettings(_settings);
            if (!string.IsNullOrEmpty(initialError))
                _lblError.Text = initialError;
            else if (dbErr != null)
                _lblError.Text = dbErr;

            _activeBox = string.IsNullOrEmpty(_txtUser.Text) ? _txtUser : _txtPass;
        }

        private void ToggleKeyboardFor(TextBox target)
        {
            bool switching = _keyboardVisible && _activeBox != target;
            _activeBox = target;
            ActiveControl = target;
            if (switching)
                return;
            ToggleKeyboard(!_keyboardVisible);
        }

        private void ToggleKeyboard(bool? show = null)
        {
            bool next = show.HasValue ? show.Value : !_keyboardVisible;
            _keyboardVisible = next;
            _keyboard.Visible = next;
            PerformLayout();
            Invalidate();
        }

        private void DoReset()
        {
            _txtUser.Text = "";
            _txtPass.Text = "";
            _lblError.Text = "";
            _activeBox = _txtUser;
            ActiveControl = _txtUser;
        }

        private void DoLogin()
        {
            _lblError.Text = "";
            string dbErr = TouchModeRunner.ValidateDatabaseSettings(_settings);
            if (dbErr != null)
            {
                _lblError.Text = dbErr;
                return;
            }

            string user = (_txtUser.Text ?? "").Trim();
            if (user.Length == 0)
            {
                _lblError.Text = "Vui lòng nhập tên tài khoản.";
                _activeBox = _txtUser;
                ActiveControl = _txtUser;
                return;
            }

            KazukoConnection.Configure(_settings.FbUser, _settings.GetFbPassword());
            LoginResult result;
            Cursor = Cursors.WaitCursor;
            _btnLogin.Enabled = false;
            try
            {
                string dbPath;
                dbErr = SharedShopUi.FindDatabase(_settings, out dbPath);
                result = dbErr == null
                    ? _login.Login(dbPath, user, _txtPass.Text)
                    : new LoginResult { Code = LoginResultCode.DatabaseError, Message = dbErr };
            }
            finally
            {
                Cursor = Cursors.Default;
                _btnLogin.Enabled = true;
            }

            if (!result.Success)
            {
                _lblError.Text = result.Message;
                _activeBox = _txtPass;
                ActiveControl = _txtPass;
                _txtPass.SelectAll();
                return;
            }

            _settings.UserName = user;
            _settings.RememberLogin = _chkRemember.Checked;
            _settings.AutoLogin = _chkRemember.Checked && _chkAuto.Checked;
            _settings.SetPassword(_chkRemember.Checked ? _txtPass.Text : null);
            try { _settings.Save(); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            Session = result.Session;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                DoLogin();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Image logo = BrandLogo.White;
            float s = DeviceDpi / 96f;
            int left = Math.Max(14, (int)(20 * s)) * 2;
            int room = _lblBanner.Left - left * 2;
            if (logo == null || room < 200 * s || _keyboardVisible)
                return;
            int w = Math.Min(room, (int)(460 * s));
            int h = (int)(w * logo.Height / (float)logo.Width);
            int y = (ClientSize.Height - h) / 2 - (int)(30 * s);
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(logo, new Rectangle(left, y, w, h));
            TextRenderer.DrawText(e.Graphics, AppBrand.Slogan, _checkFont, new Rectangle(left, y + h + (int)(10 * s), room, (int)(36 * s)),
                TouchPalette.TextLight, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 400 || h < 300)
                return;

            float s = DeviceDpi / 96f;
            int margin = Math.Max(14, (int)(20 * s));
            int gap = Math.Max(8, (int)(10 * s));

            int bannerW = Math.Min(w - margin * 2, Math.Max(460, w * 40 / 100));
            int bannerH = Math.Max(36, (int)(40 * s));
            int rightEdge = w - margin;
            int colX = rightEdge - bannerW;

            _lblBanner.SetBounds(colX, margin, bannerW, bannerH);

            int lblW = Math.Max(110, (int)(126 * s));
            int kbW = Math.Max(48, (int)(54 * s));
            int inputX = colX + lblW + gap;
            int inputW = Math.Max(160, bannerW - lblW - kbW - gap * 2);
            int rowH = Math.Max(36, (int)(40 * s));

            int y = _lblBanner.Bottom + Math.Max(18, (int)(22 * s));
            _lblUser.SetBounds(colX, y, lblW, rowH);
            _txtUser.SetBounds(inputX, y + (rowH - _txtUser.Height) / 2, inputW, _txtUser.Height);
            _btnKbUser.SetBounds(inputX + inputW + gap, y, kbW, rowH);
            y += rowH + gap;

            _lblPass.SetBounds(colX, y, lblW, rowH);
            _txtPass.SetBounds(inputX, y + (rowH - _txtPass.Height) / 2, inputW, _txtPass.Height);
            _btnKbPass.SetBounds(inputX + inputW + gap, y, kbW, rowH);
            y += rowH + Math.Max(10, (int)(12 * s));

            int chkH = Math.Max(30, (int)(32 * s));
            int chkW = rightEdge - inputX;
            _chkRemember.SetBounds(inputX, y, chkW, chkH);
            y += chkH + Math.Max(4, (int)(6 * s));
            _chkAuto.SetBounds(inputX, y, chkW, chkH);
            y += chkH + Math.Max(4, (int)(6 * s));

            int errH = Math.Max(22, (int)(24 * s));
            _lblError.SetBounds(inputX, y, chkW, errH);
            y += errH + Math.Max(6, (int)(8 * s));

            int btnH = Math.Max(44, (int)(48 * s));
            int btnTotalW = rightEdge - inputX;
            int bw = (btnTotalW - gap) / 2;
            _btnLogin.SetBounds(inputX, y, bw, btnH);
            _btnReset.SetBounds(inputX + bw + gap, y, btnTotalW - bw - gap, btnH);

            // Góc dưới phải: phiên bản, CSDL và nút tắt hình nguồn
            int powerSize = Math.Max(58, (int)(64 * s));
            int powerX = rightEdge - powerSize;
            int powerY = h - margin - powerSize;
            _btnClose.SetBounds(powerX, powerY, powerSize, powerSize);

            int footW = Math.Max(260, powerX - colX - gap);
            int footRowH = (powerSize - 6) / 2;
            _lblVersion.SetBounds(colX, powerY, footW, footRowH);
            _lblDb.SetBounds(colX, powerY + footRowH + 6, footW, powerSize - footRowH - 6);

            // Bàn phím ảo: hiện gọn giữa khu vực nút Đăng nhập và khu vực chân trang
            if (_keyboardVisible)
            {
                int kbTop = _btnLogin.Bottom + gap;
                int availKbH = powerY - kbTop - gap;
                int kbH = Math.Max(120, Math.Min((int)(236 * s), availKbH));
                int kbPanelW = Math.Min(w - margin * 2, (int)(860 * s));
                _keyboard.SetBounds((w - kbPanelW) / 2, kbTop + Math.Max(0, (availKbH - kbH) / 2), kbPanelW, kbH);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bannerFont.Dispose();
                _labelFont.Dispose();
                _inputFont.Dispose();
                _checkFont.Dispose();
                _btnFont.Dispose();
                _footerFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
