using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp nhập chữ bản cảm ứng (lý do xóa món, lý do hủy hóa đơn): ô nhập + bàn phím QWERTY tự vẽ,
    /// nút Đồng ý / Hủy bỏ; hỗ trợ kiểm bắt buộc nhập và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchTextPromptDialog : BaseForm, IScreenPreview
    {
        internal static Func<string, string, string> PromptOverrideForTest { get; set; }

        private readonly bool _required;
        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblPrompt = new Label();
        private readonly TextBox _txtInput = new TextBox { MaxLength = LineNoteService.MaxNameLength };
        private readonly Label _lblError = new Label();
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard();
        private readonly TouchButton _btnOk = new TouchButton { Text = "Đồng ý" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "Hủy bỏ" };

        private readonly Font _titleFont;
        private readonly Font _bodyFont;
        private readonly Font _inputFont;
        private readonly Font _btnFont;

        public string Result { get; private set; }
        internal Label TitleLabelForTest { get { return _lblTitle; } }
        internal TextBox InputBoxForTest { get { return _txtInput; } }
        internal Label ErrorLabelForTest { get { return _lblError; } }
        internal TouchButton OkButtonForTest { get { return _btnOk; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal TouchQwertyKeyboard KeyboardForTest { get { return _keyboard; } }

        public TouchTextPromptDialog(string title, string prompt, string initial, bool required)
        {
            _required = required;

            Text = title ?? "NHẬP THÔNG TIN";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.DialogBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(780 * s), (int)(500 * s));

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _bodyFont = TouchPalette.CreateBodyFont(0.5f, FontStyle.Regular);
            _inputFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);

            BuildControls(title ?? "NHẬP THÔNG TIN", prompt ?? "", initial ?? "");
        }

        public static string Ask(
            IWin32Window owner,
            string title,
            string prompt,
            string initial,
            bool required,
            bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(title, prompt);
            if (suppressPopup)
                return null;
            using (var dlg = new TouchTextPromptDialog(title, prompt, initial, required))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Result : null;
            }
        }

        public static TouchTextPromptDialog CreateNoteInputForPreview()
        {
            return new TouchTextPromptDialog("NHẬP GHI CHÚ", "Để trống và bấm Đồng ý để xóa ghi chú", "", false);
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
        }

        private void BuildControls(string title, string prompt, string initial)
        {
            _header.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.Text = title;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _header.Controls.Add(_lblTitle);

            _lblPrompt.Text = prompt;
            _lblPrompt.Font = _bodyFont;
            _lblPrompt.ForeColor = TouchPalette.TextDark;
            _lblPrompt.BackColor = TouchPalette.DialogBackground;
            _lblPrompt.TextAlign = ContentAlignment.MiddleLeft;
            _lblPrompt.AutoEllipsis = true;

            _txtInput.Text = initial;
            _txtInput.Font = _inputFont;
            _txtInput.BackColor = TouchPalette.InputSurface;
            _txtInput.ForeColor = TouchPalette.TextDark;

            _lblError.Font = _bodyFont;
            _lblError.ForeColor = TouchPalette.TotalHighlightFore;
            _lblError.BackColor = TouchPalette.DialogBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;

            _keyboard.AttachTarget(() => _txtInput);
            _keyboard.CloseRequested += delegate { DialogResult = DialogResult.Cancel; Close(); };

            _btnOk.Font = _btnFont;
            _btnOk.FillColor = TouchPalette.SuccessButtonBack;
            _btnOk.ForeColor = TouchPalette.TextLight;
            _btnOk.Click += delegate { TryConfirm(); };

            _btnCancel.Font = _btnFont;
            _btnCancel.FillColor = TouchPalette.NeutralButtonBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _header, _lblPrompt, _txtInput, _lblError, _keyboard, _btnOk, _btnCancel
            });
            Shown += delegate { _txtInput.Focus(); };
        }

        private void TryConfirm()
        {
            if (_required && string.IsNullOrWhiteSpace(_txtInput.Text))
            {
                _lblError.Text = "Vui lòng nhập nội dung trước khi đồng ý.";
                _txtInput.Focus();
                return;
            }
            Result = (_txtInput.Text ?? "").Trim();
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
                TryConfirm();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 260 || h < 220)
                return;

            int pad = (int)(12 * s);
            int gap = (int)(8 * s);
            int headerH = (int)(48 * s);
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, 0, w - pad * 2, headerH);

            int y = headerH + pad;
            int cw = w - pad * 2;
            _lblPrompt.SetBounds(pad, y, cw, (int)(26 * s));
            y += (int)(28 * s);

            int boxH = (int)(42 * s);
            _txtInput.SetBounds(pad, y, cw, boxH);
            y += boxH + (int)(4 * s);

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
                _bodyFont.Dispose();
                _inputFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>Hộp xác nhận Có / Không nút to bản cảm ứng (xóa món, hủy hóa đơn).</summary>
    internal sealed class TouchConfirmDialog : BaseForm
    {
        internal static Func<string, string, bool> ConfirmOverrideForTest { get; set; }

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblMessage = new Label();
        private readonly TouchButton _btnYes = new TouchButton { Text = "Có" };
        private readonly TouchButton _btnNo = new TouchButton { Text = "Không" };

        private readonly Font _titleFont;
        private readonly Font _msgFont;
        private readonly Font _btnFont;

        internal TouchButton YesButtonForTest { get { return _btnYes; } }
        internal TouchButton NoButtonForTest { get { return _btnNo; } }

        public TouchConfirmDialog(string title, string message)
        {
            Text = title ?? "XÁC NHẬN";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.DialogBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(480 * s), (int)(260 * s));

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _msgFont = TouchPalette.CreateBodyFont(2f, FontStyle.Regular);
            _btnFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);

            _header.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.Text = title ?? "XÁC NHẬN";
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _header.Controls.Add(_lblTitle);

            _lblMessage.Text = message ?? "";
            _lblMessage.Font = _msgFont;
            _lblMessage.ForeColor = TouchPalette.TextDark;
            _lblMessage.BackColor = TouchPalette.DialogBackground;
            _lblMessage.TextAlign = ContentAlignment.MiddleCenter;

            _btnYes.Font = _btnFont;
            _btnYes.FillColor = TouchPalette.SuccessButtonBack;
            _btnYes.ForeColor = TouchPalette.TextLight;
            _btnYes.Click += delegate { DialogResult = DialogResult.OK; Close(); };

            _btnNo.Font = _btnFont;
            _btnNo.FillColor = TouchPalette.NeutralButtonBack;
            _btnNo.ForeColor = TouchPalette.TextLight;
            _btnNo.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { _header, _lblMessage, _btnYes, _btnNo });
        }

        public static bool Ask(IWin32Window owner, string title, string message, bool suppressPopup = false)
        {
            if (ConfirmOverrideForTest != null)
                return ConfirmOverrideForTest(title, message);
            if (suppressPopup)
                return true;
            using (var dlg = new TouchConfirmDialog(title, message))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK;
            }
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
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 200 || h < 140)
                return;

            int pad = (int)(14 * s);
            int gap = (int)(10 * s);
            int headerH = (int)(48 * s);
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, 0, w - pad * 2, headerH);

            int btnH = (int)(54 * s);
            int cw = w - pad * 2;
            _lblMessage.SetBounds(pad, headerH + pad, cw, Math.Max(40, h - headerH - btnH - pad * 3));

            int by = h - pad - btnH;
            int bw = (cw - gap) / 2;
            _btnYes.SetBounds(pad, by, bw, btnH);
            _btnNo.SetBounds(pad + bw + gap, by, cw - bw - gap, btnH);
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
                _msgFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
