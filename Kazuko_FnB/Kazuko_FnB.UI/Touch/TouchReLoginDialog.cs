using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp đăng nhập xác thực quyền (NeedsReLogin / CanLogin) bản cảm ứng
    /// (cùng luật kiểm tài khoản &amp; SFUNCTION.ID với ServiceReLoginDialog của desktop).
    /// </summary>
    internal sealed class TouchReLoginDialog : BaseForm
    {
        internal static Func<string, string, UserSession> PromptOverrideForTest { get; set; }

        private readonly string _databasePath;
        private readonly string _requiredFunctionId;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblSubtitle = new Label();
        private readonly Label _lblUser = new Label { Text = "Tài khoản:" };
        private readonly TextBox _txtUser = new TextBox();
        private readonly Label _lblPass = new Label { Text = "Mật khẩu:" };
        private readonly TextBox _txtPass = new TextBox { UseSystemPasswordChar = true };
        private readonly Label _lblError = new Label();
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard();
        private readonly TouchButton _btnOk = new TouchButton { Text = "Xác nhận" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "Hủy bỏ" };

        private readonly Font _titleFont;
        private readonly Font _subFont;
        private readonly Font _inputFont;
        private readonly Font _btnFont;

        private TextBox _activeBox;

        public UserSession VerifiedSession { get; private set; }
        internal TextBox UserBoxForTest { get { return _txtUser; } }
        internal TextBox PassBoxForTest { get { return _txtPass; } }
        internal Label ErrorLabelForTest { get { return _lblError; } }
        internal TouchButton OkButtonForTest { get { return _btnOk; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal TouchQwertyKeyboard KeyboardForTest { get { return _keyboard; } }

        public TouchReLoginDialog(string databasePath, string requiredFunctionId, string actionTitle)
        {
            _databasePath = databasePath;
            _requiredFunctionId = requiredFunctionId;

            Text = "XÁC NHẬN QUYỀN";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.DialogBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(780 * s), (int)(520 * s));

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _subFont = TouchPalette.CreateBodyFont(0.5f, FontStyle.Regular);
            _inputFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);

            _activeBox = _txtUser;
            BuildControls("Đăng nhập tài khoản có quyền: " + (actionTitle ?? ""));
        }

        public static UserSession Ask(
            IWin32Window owner,
            string databasePath,
            string requiredFunctionId,
            string actionTitle,
            bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(requiredFunctionId, actionTitle);
            if (suppressPopup)
                return null;
            using (var dlg = new TouchReLoginDialog(databasePath, requiredFunctionId, actionTitle))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.VerifiedSession : null;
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

            foreach (Label l in new[] { _lblUser, _lblPass })
            {
                l.Font = _subFont;
                l.ForeColor = TouchPalette.TextDark;
                l.BackColor = TouchPalette.DialogBackground;
                l.TextAlign = ContentAlignment.MiddleLeft;
            }

            _txtUser.Font = _inputFont;
            _txtUser.BackColor = TouchPalette.ActiveInputBack;
            _txtUser.ForeColor = TouchPalette.TextDark;
            _txtUser.Enter += delegate { SetActiveBox(_txtUser); };
            _txtUser.MouseDown += delegate { SetActiveBox(_txtUser); };

            _txtPass.Font = _inputFont;
            _txtPass.BackColor = TouchPalette.InputSurface;
            _txtPass.ForeColor = TouchPalette.TextDark;
            _txtPass.Enter += delegate { SetActiveBox(_txtPass); };
            _txtPass.MouseDown += delegate { SetActiveBox(_txtPass); };

            _lblError.Font = _subFont;
            _lblError.ForeColor = TouchPalette.TotalHighlightFore;
            _lblError.BackColor = TouchPalette.DialogBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;

            _keyboard.AttachTarget(() => _activeBox ?? _txtUser);
            _keyboard.CloseRequested += delegate { DialogResult = DialogResult.Cancel; Close(); };

            _btnOk.Font = _btnFont;
            _btnOk.FillColor = TouchPalette.SuccessButtonBack;
            _btnOk.ForeColor = TouchPalette.TextLight;
            _btnOk.Click += delegate { TryVerify(); };

            _btnCancel.Font = _btnFont;
            _btnCancel.FillColor = TouchPalette.DangerButtonBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _header, _lblUser, _txtUser, _lblPass, _txtPass,
                _lblError, _keyboard, _btnOk, _btnCancel
            });

            Shown += delegate { _txtUser.Focus(); };
        }

        private void SetActiveBox(TextBox box)
        {
            _activeBox = box;
            _txtUser.BackColor = box == _txtUser ? TouchPalette.ActiveInputBack : TouchPalette.InputSurface;
            _txtPass.BackColor = box == _txtPass ? TouchPalette.ActiveInputBack : TouchPalette.InputSurface;
        }

        private void TryVerify()
        {
            _lblError.Text = "";
            LoginResult login = new LoginService().Login(_databasePath, (_txtUser.Text ?? "").Trim(), _txtPass.Text ?? "");
            if (!login.Success)
            {
                _lblError.Text = login.Message ?? "Đăng nhập không thành công.";
                _txtPass.Clear();
                SetActiveBox(_txtPass);
                _txtPass.Focus();
                return;
            }
            if (!TableService.HasFunction(login.Session, _requiredFunctionId))
            {
                _lblError.Text = ServiceOrderConstants.NoPermission;
                return;
            }
            VerifiedSession = login.Session;
            DialogResult = DialogResult.OK;
            Close();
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
                TryVerify();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 300 || h < 240)
                return;

            int pad = (int)(12 * s);
            int gap = (int)(8 * s);
            int headerH = (int)(58 * s);
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, (int)(6 * s), w - pad * 2, (int)(26 * s));
            _lblSubtitle.SetBounds(pad, (int)(32 * s), w - pad * 2, (int)(22 * s));

            int y = headerH + pad;
            int cw = w - pad * 2;
            int halfW = (cw - gap) / 2;
            int lblH = (int)(24 * s);
            int boxH = (int)(40 * s);

            _lblUser.SetBounds(pad, y, halfW, lblH);
            _lblPass.SetBounds(pad + halfW + gap, y, cw - halfW - gap, lblH);
            y += lblH + (int)(2 * s);

            _txtUser.SetBounds(pad, y, halfW, boxH);
            _txtPass.SetBounds(pad + halfW + gap, y, cw - halfW - gap, boxH);
            y += boxH + (int)(6 * s);

            int errH = (int)(24 * s);
            _lblError.SetBounds(pad, y, cw, errH);
            y += errH + (int)(6 * s);

            int bottomH = (int)(52 * s);
            int kbH = Math.Max(140, h - y - bottomH - pad * 2);
            _keyboard.SetBounds(pad, y, cw, kbH);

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
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
