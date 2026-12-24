using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Xuất dữ liệu từ màn khóa (docs/specs/theo-kivaro/nghiep-vu.md §8): hỏi tài khoản quản trị rồi trả hết dữ liệu
    /// ra màn hình nền. Chạy nền, không đóng được giữa chừng.
    /// </summary>
    internal sealed class ExportDataForm : BaseForm, IBusyForm, IScreenPreview
    {
        private const int DesktopWidth = 560, DesktopHeight = 360;
        private readonly bool _touch;
        private readonly string _databasePath;
        private readonly Font _titleFont, _labelFont, _textFont, _buttonFont;
        private readonly Panel _header = new Panel { BackColor = KivaroPalette.Brand };
        private readonly Label _title, _intro, _userLabel, _passLabel, _status;
        private readonly TextBox _user, _pass;
        private readonly KivaroButton _export, _close;
        private readonly TouchQwertyKeyboard _keyboard;
        private TextBox _typing;
        private string _folder;
        private volatile bool _busy;

        public bool IsBusy { get { return _busy; } }

        public ExportDataForm(bool touch, string databasePath)
        {
            _touch = touch;
            _databasePath = databasePath ?? "";
            float f = touch ? 1.3f : 1f;
            Text = "Xuất dữ liệu";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = touch ? FormStartPosition.Manual : FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            KeyPreview = true;
            DoubleBuffered = true;
            BackColor = KivaroPalette.Page;
            _titleFont = AppFonts.Bold(13f * f);
            _labelFont = AppFonts.Bold(8.5f * f);
            _textFont = AppFonts.Light(11f * f);
            _buttonFont = AppFonts.Bold(9.5f * f);

            _title = new Label { Text = "Xuất dữ liệu", Font = _titleFont, ForeColor = KivaroPalette.HeaderText, TextAlign = ContentAlignment.MiddleLeft };
            _header.Controls.Add(_title);
            Controls.Add(_header);
            _intro = AddLabel(_labelFont, KivaroPalette.BodyText, "Đăng nhập tài khoản quản trị của dữ liệu " + Path.GetFileName(_databasePath) +
                                                                  " để lấy bản sao và các tệp Excel ra màn hình nền.");
            _userLabel = AddLabel(_labelFont, KivaroPalette.LabelText, "Tài khoản quản trị");
            _passLabel = AddLabel(_labelFont, KivaroPalette.LabelText, "Mật khẩu");
            _user = AddBox(false);
            _pass = AddBox(true);
            _status = AddLabel(_labelFont, KivaroPalette.BodyText, "");
            _export = AddButton("Xuất dữ liệu", true, StartOrOpenFolder);
            _close = AddButton("Đóng", false, Close);
            AcceptButton = _export;
            if (touch)
            {
                _keyboard = new TouchQwertyKeyboard();
                _keyboard.AttachTarget(delegate { return _typing; });
                _keyboard.CloseRequested += delegate { _keyboard.Visible = false; };
                Controls.Add(_keyboard);
                Bounds = Screen.PrimaryScreen.Bounds;
            }
            else
            {
                float s = DeviceDpi / 96f;
                Size = new Size((int)(DesktopWidth * s), (int)(DesktopHeight * s));
            }
        }

        private Label AddLabel(Font font, Color color, string text)
        {
            var l = new Label { Font = font, ForeColor = color, Text = text, UseMnemonic = false };
            Controls.Add(l);
            return l;
        }

        private TextBox AddBox(bool password)
        {
            var box = new TextBox { Font = _textFont, BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = password };
            box.Enter += delegate { ShowKeyboardFor(box); };
            box.Click += delegate { ShowKeyboardFor(box); };
            Controls.Add(box);
            return box;
        }

        private void ShowKeyboardFor(TextBox box)
        {
            _typing = box;
            if (_keyboard != null)
                _keyboard.Visible = true;
        }

        private KivaroButton AddButton(string text, bool primary, Action click)
        {
            var b = new KivaroButton { Text = text, Primary = primary, Font = _buttonFont };
            b.Click += delegate { click(); };
            Controls.Add(b);
            return b;
        }

        // ------------------------------------------------------------------ xuất

        private async void StartOrOpenFolder()
        {
            if (_busy)
                return;
            if (_folder != null)
            {
                Process.Start(_folder);
                return;
            }
            string user = _user.Text, pass = _pass.Text;
            SetBusy(true);
            ShowStatus("Đang kiểm tra tài khoản...", KivaroPalette.BodyText);
            string message = "";
            ShopDataExportResult result = null;
            try
            {
                result = await Task.Run(delegate
                {
                    UserSession admin = ShopDataExport.LoginAdmin(_databasePath, user, pass, out message);
                    return admin == null
                        ? null
                        : new ShopDataExport(admin, ExportExcelWriter.Write, ReportProgress)
                            .Run(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), DateTime.Now);
                });
            }
            catch (Exception ex)
            {
                message = DatabaseMaintenanceService.ShortErrorMessage("Không xuất được dữ liệu", ex);
            }
            SetBusy(false);
            if (IsDisposed)
                return;
            if (result == null)
            {
                ShowStatus(message, KivaroPalette.ErrorText);
                _pass.Focus();
                _pass.SelectAll();
                return;
            }
            _folder = result.Folder;
            _export.Text = "Mở thư mục";
            if (_keyboard != null)
                _keyboard.Visible = false;
            if (result.Errors.Count == 0)
                ShowStatus("Đã xuất đủ " + result.Done.Count + " tệp vào thư mục \"" + Path.GetFileName(_folder) + "\" trên màn hình nền.", KivaroPalette.GoodText);
            else
                ShowStatus("Chưa xuất đủ, còn lỗi ở: " + string.Join("; ", result.Errors), KivaroPalette.ErrorText);
            _user.Enabled = _pass.Enabled = false;
        }

        private void ReportProgress(string text)
        {
            try
            {
                BeginInvoke((Action)delegate { ShowStatus(text, KivaroPalette.BodyText); });
            }
            catch (InvalidOperationException)
            {
                // Màn đã đóng (tắt máy giữa chừng): không còn chỗ báo tiến độ.
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            if (IsDisposed)
                return;
            _user.Enabled = _pass.Enabled = _export.Enabled = _close.Enabled = !busy;
            UseWaitCursor = busy;
        }

        private void ShowStatus(string text, Color color)
        {
            _status.ForeColor = color;
            _status.Text = text;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy && e.CloseReason != CloseReason.WindowsShutDown)
                e.Cancel = true;
            base.OnFormClosing(e);
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData != Keys.Escape)
                return base.ProcessDialogKey(keyData);
            Close();
            return true;
        }

        // ------------------------------------------------------------------ bố cục

        protected override void ApplyFormTheme()
        {
            // Màu cố định của Kivaro, không theo bảng màu đang chọn.
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_close == null)
                return;
            float s = DeviceDpi / 96f * (_touch ? 1.2f : 1f);
            int w = Math.Min(ClientSize.Width - (int)(50 * s), (int)(760 * s)), left = (ClientSize.Width - w) / 2;
            int bottom = ClientSize.Height;
            if (_keyboard != null && _keyboard.Visible)
            {
                int kh = ClientSize.Height * 36 / 100;
                bottom -= kh + (int)(6 * s);
                _keyboard.SetBounds(left, bottom, w, kh);
            }
            _header.SetBounds(0, 0, ClientSize.Width, (int)(56 * s));
            _title.SetBounds((int)(24 * s), 0, ClientSize.Width - (int)(24 * s), _header.Height);
            int y = (int)(66 * s), half = (w - (int)(16 * s)) / 2;
            _intro.SetBounds(left, y, w, (int)(40 * s));
            y += (int)(48 * s);
            _userLabel.SetBounds(left, y, half, (int)(20 * s));
            _passLabel.SetBounds(left + w - half, y, half, (int)(20 * s));
            y += (int)(21 * s);
            _user.SetBounds(left, y, half, _user.Height);
            _pass.SetBounds(left + w - half, y, half, _pass.Height);
            y += _user.Height + (int)(12 * s);
            int bh = (int)((_touch ? 46 : 34) * s), by = bottom - bh - (int)(20 * s), bw = (int)(140 * s);
            _status.SetBounds(left, y, w, Math.Max(1, by - y - (int)(6 * s)));
            _export.SetBounds(left + w - bw, by, bw, bh);
            _close.SetBounds(_export.Left - bw - (int)(8 * s), by, bw, bh);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(KivaroPalette.FrameBorder))
                e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        /// <summary>--render-screen: size=1024x768, status=….</summary>
        public void Preview(string option)
        {
            Size size;
            if (TouchModeRunner.ParsePreviewSize(option, out size))
                Size = size;
            else if (option.StartsWith("status=", StringComparison.Ordinal))
                ShowStatus(option.Substring(7), KivaroPalette.ErrorText);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                foreach (Font font in new[] { _titleFont, _labelFont, _textFont, _buttonFont })
                    font.Dispose();
            }
        }
    }
}
