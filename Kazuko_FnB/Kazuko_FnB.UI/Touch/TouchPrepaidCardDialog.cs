using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp nhập mã thẻ trả trước bản cảm ứng (Mốc 2, gọi từ màn G8 Thanh toán):
    /// ô nhập mã + bàn phím QWERTY tự vẽ ("Đóng" trên bàn phím = Hủy bỏ), nút ĐỒNG Ý / HỦY BỎ.
    /// Kiểm mã qua validator (TableService.ValidatePrepaidCardCode) và hiện đúng thông báo lỗi của service/desktop.
    /// Hỗ trợ IScreenPreview cho id "cam-ung-the-tra-truoc" và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchPrepaidCardDialog : BaseForm, IScreenPreview
    {
        internal static Func<Func<string, PrepaidCardInfo>, PrepaidCardInfo> PromptOverrideForTest { get; set; }

        private readonly Func<string, PrepaidCardInfo> _validator;
        private readonly bool _built;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = "NHẬP MÃ THẺ TRẢ TRƯỚC" };
        private readonly Label _lblPrompt = new Label { Text = "Quẹt hoặc nhập mã thẻ trả trước để kiểm tra số dư:" };
        private readonly TextBox _txtCode = new TextBox { MaxLength = 255 };
        private readonly Label _lblError = new Label();
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard();
        private readonly TouchButton _btnOk = new TouchButton { Text = "ĐỒNG Ý" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };

        private readonly Font _titleFont;
        private readonly Font _bodyFont;
        private readonly Font _inputFont;
        private readonly Font _btnFont;

        public PrepaidCardInfo SelectedCard { get; private set; }
        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }

        internal TextBox CodeBoxForTest { get { return _txtCode; } }
        internal Label ErrorLabelForTest { get { return _lblError; } }
        internal TouchQwertyKeyboard KeyboardForTest { get { return _keyboard; } }
        internal TouchButton OkButtonForTest { get { return _btnOk; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }

        public TouchPrepaidCardDialog(Func<string, PrepaidCardInfo> validator)
        {
            _validator = validator;

            Text = "THẺ TRẢ TRƯỚC";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.DialogBackground;

            float s = DeviceDpi / 96f;
            Size = new Size(Math.Min(1366, (int)(780 * s)), Math.Min(700, (int)(510 * s)));

            _titleFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _bodyFont = TouchPalette.CreateBodyFont(0.5f, FontStyle.Regular);
            _inputFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);

            BuildControls();
            _built = true;
            PerformLayout();
        }

        public static PrepaidCardInfo Ask(
            IWin32Window owner,
            Func<string, PrepaidCardInfo> validator,
            bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(validator);
            if (suppressPopup)
                return null;
            using (var dlg = new TouchPrepaidCardDialog(validator))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.SelectedCard : null;
            }
        }

        public static TouchPrepaidCardDialog CreateForPreview()
        {
            var dlg = new TouchPrepaidCardDialog(code => new PrepaidCardInfo { Error = ServicePaymentConstants.PrepaidNotFound(code) });
            dlg.SuppressPopup = true;
            dlg.WindowState = FormWindowState.Normal;
            return dlg;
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

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);

            _lblPrompt.Font = _bodyFont;
            _lblPrompt.ForeColor = TouchPalette.TextDark;
            _lblPrompt.BackColor = TouchPalette.DialogBackground;
            _lblPrompt.TextAlign = ContentAlignment.MiddleLeft;
            _lblPrompt.AutoEllipsis = true;

            _txtCode.Font = _inputFont;
            _txtCode.BackColor = TouchPalette.InputSurface;
            _txtCode.ForeColor = TouchPalette.TextDark;

            _lblError.Font = _bodyFont;
            _lblError.ForeColor = TouchPalette.TotalHighlightFore;
            _lblError.BackColor = TouchPalette.DialogBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;
            _lblError.AutoEllipsis = true;

            _keyboard.AttachTarget(() => _txtCode);
            // Phím "Đóng" trên bàn phím ảo = Hủy bỏ (không phải đồng ý).
            _keyboard.CloseRequested += delegate { DialogResult = DialogResult.Cancel; Close(); };

            _btnOk.Font = _btnFont;
            _btnOk.FillColor = TouchPalette.NumpadOkBack;
            _btnOk.ForeColor = TouchPalette.TextLight;
            _btnOk.BorderColor = TouchPalette.ButtonLightBorder;
            _btnOk.CornerRadius = 8;
            _btnOk.Click += delegate { TryAccept(); };

            _btnCancel.Font = _btnFont;
            _btnCancel.FillColor = TouchPalette.NumpadCancelBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.BorderColor = TouchPalette.ButtonLightBorder;
            _btnCancel.CornerRadius = 8;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _header, _lblPrompt, _txtCode, _lblError, _keyboard, _btnOk, _btnCancel
            });
            Shown += delegate { _txtCode.Focus(); };
        }

        private void TryAccept()
        {
            string code = (_txtCode.Text ?? "").Trim();
            if (code.Length == 0)
            {
                ShowError(ServicePaymentConstants.PrepaidCodeEmpty);
                _txtCode.Focus();
                return;
            }
            PrepaidCardInfo info = _validator != null ? _validator(code) : null;
            if (info == null || !info.IsValid)
            {
                string err = info != null && !string.IsNullOrEmpty(info.Error)
                    ? info.Error
                    : ServicePaymentConstants.PrepaidNotFound(code);
                ShowError(err);
                _txtCode.SelectAll();
                _txtCode.Focus();
                return;
            }
            SelectedCard = info;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void ShowError(string message)
        {
            _lblError.Text = message ?? "";
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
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
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 280 || h < 240)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(8, (int)(12 * s));
            int gap = Math.Max(6, (int)(8 * s));
            int headerH = Math.Max(40, (int)(48 * s));
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(60, w - pad * 2), headerH);

            int y = headerH + pad;
            int cw = Math.Max(120, w - pad * 2);
            int promptH = Math.Max(22, (int)(26 * s));
            _lblPrompt.SetBounds(pad, y, cw, promptH);
            y += promptH + (int)(4 * s);

            int boxH = Math.Max(34, (int)(42 * s));
            _txtCode.SetBounds(pad, y, cw, boxH);
            y += boxH + (int)(4 * s);

            int errH = Math.Max(22, (int)(24 * s));
            _lblError.SetBounds(pad, y, cw, errH);
            y += errH + (int)(6 * s);

            int bottomH = Math.Max(46, (int)(52 * s));
            int by = h - pad - bottomH;
            int kbH = Math.Max(120, by - y - gap);
            _keyboard.SetBounds(pad, y, cw, kbH);

            int bw = (cw - gap) / 2;
            _btnOk.SetBounds(pad, by, bw, bottomH);
            _btnCancel.SetBounds(pad + bw + gap, by, cw - bw - gap, bottomH);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.PayHeaderBack, 2f))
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
}
