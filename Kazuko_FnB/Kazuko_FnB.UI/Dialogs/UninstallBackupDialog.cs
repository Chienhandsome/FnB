using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hỏi tài khoản quản trị của CSDL đang dùng rồi sao lưu trước khi gỡ phần mềm (theo-kivaro/bo-cai.md §4).
    /// Trình gỡ chạy "Kazuko_FnB.exe --truoc-khi-go" và chỉ gỡ tiếp khi mã thoát là 0.
    /// </summary>
    internal sealed class UninstallBackupDialog : ThemedDialog
    {
        internal const string CommandFlag = "--truoc-khi-go";
        private const int ExitContinue = 0;
        private const int ExitStop = 3;

        private readonly string _databasePath;
        private readonly TextBox _user = new TextBox();
        private readonly TextBox _password = new TextBox { UseSystemPasswordChar = true };

        internal UninstallBackupDialog(string databasePath, string userName)
            : base("Gỡ " + AppBrand.Name, "Nhập tài khoản quản trị để sao lưu dữ liệu rồi gỡ", 520, 300)
        {
            _databasePath = databasePath;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            float s = Dpi;

            CancelButton = AddButton("Đóng", null, delegate { Close(); });
            AcceptButton = AddButton("Sao lưu và gỡ", "primary", delegate { BackupAndContinue(); });

            int left = (int)(16 * s), x = left + (int)(130 * s), w = ClientSize.Width - x - (int)(40 * s);
            Body.Controls.Add(new Label
            {
                Text = "Dữ liệu: " + databasePath,
                AutoSize = false,
                AutoEllipsis = true,
                Left = left,
                Top = (int)(8 * s),
                Width = ClientSize.Width - left - (int)(40 * s),
                Height = (int)(28 * s),
                Tag = "muted"
            });
            AddRow("Tài khoản", _user, left, x, (int)(48 * s), w, s);
            AddRow("Mật khẩu", _password, left, x, (int)(90 * s), w, s);
            _user.Text = string.IsNullOrWhiteSpace(userName) ? "admin" : userName;
            Shown += delegate
            {
                TopMost = true; // trình gỡ đang ở trước: kéo hộp này lên
                Activate();
                TopMost = false;
                _password.Focus();
            };
        }

        /// <summary>Mã thoát cho trình gỡ. Không có tệp CSDL trên máy này thì không hỏi.</summary>
        internal static int RunBeforeUninstall(AppSettings settings)
        {
            string path = (settings.DatabasePath ?? "").Trim();
            if (path.Length == 0 || !File.Exists(path))
                return RemoveServer();
            using (var dialog = new UninstallBackupDialog(path, settings.UserName))
                return dialog.ShowDialog() == DialogResult.OK ? RemoveServer() : ExitStop;
        }

        /// <summary>Máy đang là máy chủ thì gỡ dịch vụ và luật tường lửa trước (hỏi quyền quản trị); chưa gỡ được thì dừng.</summary>
        private static int RemoveServer()
        {
            ServerModeResult result = new ServerModeService().RemoveForUninstall();
            if (result.Success)
                return ExitContinue;
            Msg.Warning(null, "Chưa gỡ phần mềm. " + result.Message);
            return ExitStop;
        }

        private void AddRow(string label, TextBox box, int left, int x, int y, int w, float s)
        {
            Body.Controls.Add(new Label
            {
                Text = label,
                AutoSize = false,
                Left = left,
                Top = y,
                Width = x - left - (int)(10 * s),
                Height = (int)(40 * s),
                TextAlign = ContentAlignment.MiddleLeft
            });
            box.SetBounds(x, y + (int)(6 * s), w, (int)(28 * s));
            Body.Controls.Add(box);
        }

        private void BackupAndContinue()
        {
            UseWaitCursor = true;
            Update();
            string error = TryBackup();
            UseWaitCursor = false;
            if (error != null)
            {
                Msg.Warning(this, error);
                _password.Focus();
                _password.SelectAll();
                return;
            }
            DialogResult = DialogResult.OK;
        }

        /// <summary>null = đã sao lưu xong; ngược lại là câu báo.</summary>
        private string TryBackup()
        {
            LoginResult login = new LoginService().Login(_databasePath, _user.Text, _password.Text);
            if (!login.Success)
                return login.Message;
            if (!login.Session.IsAdmin)
                return "Tài khoản này không phải quản trị viên.";
            DatabaseOperationResult backup = SafetyBackup.Run(_databasePath, SafetyBackup.BeforeUninstall);
            return backup.Success ? null : "Chưa gỡ vì không sao lưu được. " + backup.Message;
        }
    }
}
