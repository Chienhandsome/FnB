using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.ServerMode;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    internal enum LockChoice { Exit, Unlocked, OtherData }

    /// <summary>
    /// Màn khóa (docs/specs/theo-kivaro/giao-dien.md §4): phủ kín các màn hình đang có cửa sổ của app, không đóng
    /// cửa sổ nào bên dưới. Nút X và Alt+F4 là Thoát; Esc không làm gì. Tự đóng khi nhận được key.
    /// </summary>
    internal sealed class LockForm : BaseForm, IScreenPreview
    {
        private readonly Label _reason = new Label { TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false };
        private readonly Label _message = new Label { TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false };
        private readonly KivaroButton[] _buttons;
        private readonly Font _reasonFont, _messageFont, _buttonFont;
        private readonly float _scale;
        private Rectangle _home;
        private bool _childOpen;

        /// <summary>Kết quả sau khi màn khóa đóng.</summary>
        public LockChoice Choice { get; private set; }

        public LockForm(bool touch)
        {
            _scale = touch ? 1.35f : 1f;
            Text = LicenseUi.ProductDisplayName;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = KivaroPalette.LockBack;
            CoverAppScreens();

            _reasonFont = AppFonts.Light(12f * _scale);
            _messageFont = AppFonts.Bold(13.5f * _scale);
            _buttonFont = AppFonts.Bold(11f * _scale);
            _reason.Font = _reasonFont;
            _reason.ForeColor = KivaroPalette.LockReason;
            _message.Font = _messageFont;
            _message.ForeColor = KivaroPalette.LockText;
            Controls.Add(_reason);
            Controls.Add(_message);
            // Máy con dùng key của máy chủ: đăng ký và xuất dữ liệu làm ở máy chủ.
            var buttons = new List<KivaroButton>();
            if (!LicenseUi.IsClient)
                buttons.Add(Button("Đăng ký", "key", true, OpenRegister));
            buttons.Add(Button("Chọn dữ liệu", "database", LicenseUi.IsClient, ChooseData));
            if (!LicenseUi.IsClient)
                buttons.Add(Button("Xuất dữ liệu", "export", false, ExportData));
            if (!LicenseUi.IsClient && !ServerModeStore.IsOn && (KazukoConnection.Link != null || Dialogs.ServerModeDialog.IsAvailable))
                buttons.Add(Button("Nối tới máy chủ", "link", false, JoinServer));
            buttons.Add(Button("Thoát", "cancel", false, Close));
            _buttons = buttons.ToArray();
            ShowTexts();
            LicenseMonitor.StateChanged += OnStateChanged;
        }

        private KivaroButton Button(string text, string icon, bool primary, Action click)
        {
            var b = new KivaroButton { Text = text, Icon = IconCatalog.Named(icon), Primary = primary, Font = _buttonFont };
            b.Click += delegate { click(); };
            Controls.Add(b);
            return b;
        }

        private void CoverAppScreens()
        {
            Form active = ActiveForm;
            Screen home = active != null ? Screen.FromControl(active) : Screen.PrimaryScreen;
            Rectangle all = home.Bounds;
            foreach (Form f in Application.OpenForms)
            {
                if (f.Visible && f.WindowState != FormWindowState.Minimized && f.Location.X > -10000)
                    all = Rectangle.Union(all, Screen.FromControl(f).Bounds);
            }
            Bounds = all;
            _home = new Rectangle(home.Bounds.X - all.X, home.Bounds.Y - all.Y, home.Bounds.Width, home.Bounds.Height);
        }

        private void OnStateChanged(object sender, EventArgs e)
        {
            ShowTexts();
        }

        private void ShowTexts()
        {
            string reason = LicenseGate.BlockReason;
            if (reason.Length > 0)
                _reason.Text = reason;
            _message.Text = "Quý khách vui lòng liên hệ Kivaro" + LicenseUi.ContactText() + " để được hỗ trợ!\r\n" +
                            "Xin cảm ơn Quý khách đã tin dùng " + LicenseUi.ProductDisplayName + "!";
        }

        protected override void ApplyFormTheme()
        {
            // Màu cố định của Kivaro, không theo bảng màu đang chọn.
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_buttons == null)
                return;
            float s = DeviceDpi / 96f * _scale;
            int width = Math.Min(_home.Width - (int)(24 * s), (int)(860 * s));
            int x = _home.X + (_home.Width - width) / 2;
            int y = _home.Y + (_home.Height - (int)(290 * s)) / 2;
            _reason.SetBounds(x, y, width, (int)(56 * s));
            _message.SetBounds(x, y + (int)(64 * s), width, (int)(100 * s));
            int gap = (int)(18 * s), h = (int)(46 * s);
            int fit = Math.Max(1, (width + gap) / ((int)(165 * s) + gap));
            int rows = (_buttons.Length + fit - 1) / fit;
            int perRow = (_buttons.Length + rows - 1) / rows;
            int bw = Math.Min((int)(190 * s), (width - gap * (perRow - 1)) / perRow);
            for (int i = 0; i < _buttons.Length; i++)
            {
                int row = i / perRow, inRow = Math.Min(perRow, _buttons.Length - row * perRow);
                int bx = _home.X + (_home.Width - bw * inRow - gap * (inRow - 1)) / 2;
                _buttons[i].SetBounds(bx + i % perRow * (bw + gap), y + (int)(200 * s) + row * (h + gap), bw, h);
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            _buttons[0].Focus();
        }

        /// <summary>Được phép dùng lại: đóng màn khóa. Đang mở màn con thì chờ màn con đóng.</summary>
        public void TryUnlock()
        {
            if (_childOpen || IsDisposed)
                return;
            Choice = LockChoice.Unlocked;
            Close();
        }

        /// <summary>Nút Thoát, X, Alt+F4: còn hộp đang mở bên dưới thì hỏi lại vì chữ đang nhập sẽ mất.</summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (Choice == LockChoice.Exit && e.CloseReason == CloseReason.UserClosing && (_childOpen || !ConfirmExit()))
                e.Cancel = true;
            base.OnFormClosing(e);
        }

        private bool ConfirmExit()
        {
            bool dialogOpen = false;
            foreach (Form f in Application.OpenForms)
                dialogOpen |= f != this && f.Modal;
            if (!dialogOpen)
                return true;
            _childOpen = true;
            try
            {
                return Msg.Confirm(this, "Chữ chưa lưu ở các màn đang mở sẽ mất. Thoát phần mềm?");
            }
            finally
            {
                _childOpen = false;
            }
        }

        private void RunChild(Action open)
        {
            if (_childOpen)
                return;
            _childOpen = true;
            try
            {
                open();
            }
            finally
            {
                _childOpen = false;
            }
            if (Choice != LockChoice.OtherData && !LicenseGate.IsBlocked)
                TryUnlock();
        }

        private void OpenRegister()
        {
            RunChild(delegate { LicenseMonitor.ShowRegister(this, true); });
        }

        private void ExportData()
        {
            RunChild(delegate
            {
                string db = LicenseMonitor.Settings == null ? "" : LicenseMonitor.Settings.DatabasePath;
                if (!Data.DataLocation.CanTryOpen(db))
                {
                    Msg.Warning(this, "Chưa có dữ liệu để xuất. Hãy bấm Chọn dữ liệu trước.");
                    return;
                }
                using (var form = new ExportDataForm(LicenseMonitor.IsTouch, db))
                    form.ShowDialog(this);
            });
        }

        private void ChooseData()
        {
            RunChild(delegate
            {
                AppSettings settings = LicenseMonitor.Settings;
                if (settings == null)
                    return;
                using (var dlg = new OpenFileDialog
                {
                    Title = "Chọn dữ liệu",
                    Filter = "Dữ liệu Firebird (*.fdb)|*.fdb|Tất cả tệp (*.*)|*.*"
                })
                {
                    string dir = SafeDirectory(settings.DatabasePath);
                    if (dir != null)
                        dlg.InitialDirectory = dir;
                    if (dlg.ShowDialog(this) != DialogResult.OK)
                        return;
                    if (!Msg.Confirm(this, "Phần mềm sẽ mở lại với dữ liệu vừa chọn và đăng nhập lại.\nChữ chưa lưu ở các màn đang mở sẽ mất. Tiếp tục?"))
                        return;
                    if (!SaveDatabasePath(settings, dlg.FileName))
                        return;
                }
                Choice = LockChoice.OtherData;
                Close();
            });
        }

        /// <summary>Máy hết dùng thử vẫn làm máy con được: lúc đó dùng key của máy chủ.</summary>
        private void JoinServer()
        {
            RunChild(delegate
            {
                AppSettings settings = LicenseMonitor.Settings;
                if (settings == null)
                    return;
                if (KazukoConnection.Link != null)
                {
                    if (!Msg.Confirm(this, "Máy này đã ghép với máy chủ " + KazukoConnection.Link.MachineName
                        + ". Phần mềm sẽ mở lại và dùng dữ liệu của máy chủ. Tiếp tục?"))
                        return;
                }
                else
                    using (var dlg = new Dialogs.JoinServerDialog())
                        if (dlg.ShowDialog(this) != DialogResult.OK)
                            return;
                settings.UseServer = true;
                try
                {
                    settings.Save();
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    settings.UseServer = false;
                    Msg.Error(this, "Chưa lưu được lựa chọn dữ liệu trên máy này. Hãy thử lại.");
                    return;
                }
                Choice = LockChoice.OtherData;
                Close();
            });
        }

        private bool SaveDatabasePath(AppSettings settings, string path)
        {
            string oldPath = settings.DatabasePath;
            bool oldServer = settings.UseServer;
            try
            {
                settings.DatabasePath = path;
                settings.UseServer = false;
                settings.Save();
                return true;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            settings.DatabasePath = oldPath;
            settings.UseServer = oldServer;
            Msg.Error(this, "Chưa lưu được lựa chọn dữ liệu trên máy này. Hãy thử lại.");
            return false;
        }

        private static string SafeDirectory(string file)
        {
            try
            {
                string dir = Path.GetDirectoryName(file ?? "");
                return Directory.Exists(dir) ? dir : null;
            }
            catch (ArgumentException) { return null; }
            catch (PathTooLongException) { return null; }
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            return keyData == Keys.Escape || base.ProcessDialogKey(keyData);
        }

        /// <summary>--render-screen: "size=1366x768", "reason=…".</summary>
        public void Preview(string option)
        {
            Size size;
            if (Touch.TouchModeRunner.ParsePreviewSize(option, out size))
            {
                _home = new Rectangle(Point.Empty, size);
                Size = size;
            }
            else if (option.StartsWith("reason=", StringComparison.Ordinal))
                _reason.Text = option.Substring(7);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                LicenseMonitor.StateChanged -= OnStateChanged;
            base.Dispose(disposing);
            if (disposing)
            {
                _reasonFont.Dispose();
                _messageFont.Dispose();
                _buttonFont.Dispose();
            }
        }
    }
}
