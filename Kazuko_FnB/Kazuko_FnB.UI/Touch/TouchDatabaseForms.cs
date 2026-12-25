using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Phần chung của sao lưu và phục hồi: chạy nền, khóa nút, không cho đóng khi đang chạy.</summary>
    internal abstract class TouchDatabaseForm : TouchFormShell, IBusyForm
    {
        protected readonly DatabaseMaintenanceService Service = new DatabaseMaintenanceService();
        private readonly ProgressBar _progress = new ProgressBar { Style = ProgressBarStyle.Marquee, Visible = false, Dock = DockStyle.Bottom };
        private TouchButton _btnClose;
        private TouchButton _btnExecute;
        private bool _busy;
        public bool IsBusy { get { return _busy; } }

        protected TouchDatabaseForm(string title, bool withKeyboard = false) : base(title, withKeyboard)
        {
        }

        protected virtual string ExecuteText
        {
            get { return "THỰC HIỆN"; }
        }

        protected void FinishDatabaseForm()
        {
            _btnClose = AddButton("THOÁT", TouchPalette.NumpadCancelBack, Close);
            _btnExecute = AddButton(ExecuteText, TouchPalette.NumpadOkBack, Execute);
            _progress.Height = (int)(24 * DeviceDpi / 96f);
            Controls.Add(_progress);
            FinishBuild();
        }

        protected abstract void Execute();

        /// <summary>Chọn tệp bằng hộp của Windows; trả null khi hủy.</summary>
        protected string PickFile(FileDialog dialog, string title, string filter, string current)
        {
            using (dialog)
            {
                dialog.Title = title;
                dialog.Filter = filter;
                if (!string.IsNullOrEmpty(current))
                {
                    string dir = Path.GetDirectoryName(current);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                        dialog.InitialDirectory = dir;
                    dialog.FileName = Path.GetFileName(current);
                }
                return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
            }
        }

        protected void Run(Func<DatabaseOperationResult> work, string failureText, Action<DatabaseOperationResult> succeeded = null)
        {
            if (_busy)
                return;
            SetBusy(true);
            Task.Run(work).ContinueWith(delegate(Task<DatabaseOperationResult> task)
            {
                DatabaseOperationResult result = task.IsFaulted
                    ? DatabaseOperationResult.Fail(DatabaseMaintenanceService.ShortErrorMessage(failureText, task.Exception))
                    : task.Result;
                SetBusy(false);
                if (!result.Success)
                {
                    Msg.Error(this, result.Message);
                    return;
                }
                Msg.Info(this, result.Message);
                if (succeeded != null)
                    succeeded(result);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            UseWaitCursor = busy;
            _progress.Visible = busy;
            _btnClose.Enabled = !busy;
            _btnExecute.Enabled = !busy;
            SetPickersEnabled(!busy);
        }

        protected abstract void SetPickersEnabled(bool enabled);

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }
    }

    /// <summary>Sao lưu CSDL bản cảm ứng (docs/specs/pos-cam-ung/man-dot-2.md §5).</summary>
    internal sealed class TouchBackupForm : TouchDatabaseForm
    {
        private readonly UserSession _session;
        private readonly TouchButton _pick;
        private readonly TextBox _target;

        public TouchBackupForm(UserSession session) : base("SAO LƯU CƠ SỞ DỮ LIỆU")
        {
            _session = session;
            AddMessage(DatabaseMaintenanceService.BackupWarningText, true);
            _pick = CreateSideButton("CHỌN FILE", PickTarget);
            _target = AddField("SAO LƯU TỚI", readOnly: true, side: _pick);
            FinishDatabaseForm();
        }

        private void PickTarget()
        {
            string chosen = PickFile(new SaveFileDialog { DefaultExt = "gbk", AddExtension = true, OverwritePrompt = true },
                "Chọn tệp sao lưu cơ sở dữ liệu", DatabaseMaintenanceService.BackupFileFilter, _target.Text);
            if (!string.IsNullOrWhiteSpace(chosen))
                _target.Text = DatabaseMaintenanceService.EnsureExtension(chosen, ".gbk");
        }

        protected override void Execute()
        {
            string source = _session.DatabasePath;
            string target = _target.Text;
            if (string.IsNullOrWhiteSpace(target))
            {
                Msg.Warning(this, "Mời bạn chọn tệp sao lưu.");
                return;
            }
            Run(delegate { return Service.Backup(source, target); }, "Sao lưu cơ sở dữ liệu không thành công");
        }

        protected override void SetPickersEnabled(bool enabled)
        {
            _pick.Enabled = enabled;
        }
    }

    /// <summary>Tạo mới CSDL bản cảm ứng (docs/specs/pos-cam-ung/man-dot-4.md §3). Không đè tệp có sẵn, không tự chuyển kết nối.</summary>
    internal sealed class TouchNewDatabaseForm : TouchDatabaseForm
    {
        private readonly TouchButton _pick;
        private readonly TextBox _target;

        public TouchNewDatabaseForm() : base("TẠO MỚI CƠ SỞ DỮ LIỆU", true)
        {
            _pick = CreateSideButton("CHỌN FILE", PickTarget);
            _target = AddField("TỆP MỚI", side: _pick);
            string folder = DatabaseMaintenanceService.PrepareNewDatabaseInitialDirectory();
            if (!string.IsNullOrEmpty(folder))
                _target.Text = folder.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            _target.SelectionStart = _target.Text.Length;
            FinishDatabaseForm();
        }

        protected override string ExecuteText
        {
            get { return "TẠO MỚI"; }
        }

        private void PickTarget()
        {
            string chosen;
            using (SaveFileDialog dialog = NewDatabaseAction.CreateSaveDialog())
                chosen = dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
            if (!string.IsNullOrWhiteSpace(chosen))
                _target.Text = DatabaseMaintenanceService.EnsureExtension(chosen, ".fdb");
        }

        protected override void Execute()
        {
            string target = _target.Text.Trim();
            if (target.Length == 0 || target.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
            {
                Msg.Warning(this, "Chưa chọn tên tệp cơ sở dữ liệu.");
                return;
            }
            Run(delegate { return Service.CreateNewDatabase(target); }, "Tạo mới cơ sở dữ liệu không thành công");
        }

        protected override void SetPickersEnabled(bool enabled)
        {
            _pick.Enabled = enabled;
            _target.ReadOnly = !enabled;
        }
    }

    /// <summary>Phục hồi CSDL bản cảm ứng (docs/specs/pos-cam-ung/man-dot-2.md §6).</summary>
    internal sealed class TouchRestoreForm : TouchDatabaseForm
    {
        private readonly UserSession _session;
        private readonly TouchButton _pickSource;
        private readonly TouchButton _pickTarget;
        private readonly TextBox _source;
        private readonly TextBox _target;

        public TouchRestoreForm(UserSession session) : base("PHỤC HỒI DỮ LIỆU")
        {
            _session = session;
            AddMessage(DatabaseMaintenanceService.RestoreWarningText, true);
            _pickSource = CreateSideButton("CHỌN FILE", PickSource);
            _source = AddField("TỆP SAO LƯU", readOnly: true, side: _pickSource);
            _pickTarget = CreateSideButton("CHỌN FILE", PickTarget);
            _target = AddField("TỆP KHÔI PHỤC", readOnly: true, side: _pickTarget);
            FinishDatabaseForm();
        }

        private void PickSource()
        {
            string chosen = PickFile(new OpenFileDialog { CheckFileExists = true },
                "Chọn tệp sao lưu (.gbk)", DatabaseMaintenanceService.BackupFileFilter, _source.Text);
            if (!string.IsNullOrWhiteSpace(chosen))
                _source.Text = chosen.Trim();
        }

        private void PickTarget()
        {
            // Câu hỏi ghi đè do màn này tự hỏi khi bấm Thực hiện, sau khi chặn đích trùng CSDL đang mở.
            string chosen = PickFile(new SaveFileDialog { DefaultExt = "fdb", AddExtension = true, OverwritePrompt = false },
                "Chọn tệp cơ sở dữ liệu khôi phục (.fdb)", DatabaseMaintenanceService.DatabaseFileFilter, _target.Text);
            if (!string.IsNullOrWhiteSpace(chosen))
                _target.Text = DatabaseMaintenanceService.EnsureExtension(chosen, ".fdb");
        }

        protected override void Execute()
        {
            string source = _source.Text.Trim();
            if (source.Length == 0 || string.IsNullOrWhiteSpace(_target.Text))
            {
                Msg.Warning(this, "Mời bạn chọn tệp sao lưu và tệp khôi phục.");
                return;
            }
            string active = _session.DatabasePath;
            string target;
            bool exists;
            string error = Service.ValidateRestoreTarget(_target.Text, active, out target, out exists);
            if (error != null)
            {
                Msg.Warning(this, error);
                return;
            }
            // Msg.Confirm mặc định "Không".
            if (exists && !Msg.Confirm(this, DatabaseMaintenanceService.RestoreOverwriteConfirmMessage))
                return;
            bool? move = SharedShopUi.AskMoveAfterRestore(this, _session);
            if (move == null)
                return;
            Run(delegate { return Service.Restore(source, target, active, exists, move.Value); }, "Khôi phục cơ sở dữ liệu không thành công",
                delegate(DatabaseOperationResult r)
                {
                    if (move.Value)
                        SharedShopUi.SwitchTo(r.OutputPath);
                });
        }

        protected override void SetPickersEnabled(bool enabled)
        {
            _pickSource.Enabled = enabled;
            _pickTarget.Enabled = enabled;
        }
    }
}
