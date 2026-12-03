using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần chạy nền sao lưu tự động khi đăng nhập của <see cref="MainForm"/> (docs/specs/sao-luu-tu-dong.md):
    /// - Chỉ chạy khi được bật tường minh từ luồng đăng nhập thật (<see cref="EnableAutoBackupOnShown"/>) và không ở chế độ test (<c>SkipConfirm</c>).
    /// - Luồng nền không bao giờ đụng control trực tiếp; cập nhật thanh trạng thái qua <c>BeginInvoke</c> an toàn khi form đóng.
    /// - Đóng ứng dụng trong lúc đang sao lưu: chờ luồng sao lưu xong (không cắt ngang giữa chừng).
    /// </summary>
    internal sealed partial class MainForm
    {
        private Task<AutoBackupRunResult> _autoBackupTask;
        private string _autoBackupStatusText = "";
        private bool _autoBackupTriggered;

        private bool _isLocalDatabaseForAutoBackup = true;

        /// <summary>Chỉ bật = true ở vòng đăng nhập thật trong Program.cs; mặc định false để selftest / --render-* không chạy sao lưu.</summary>
        internal bool EnableAutoBackupOnShown { get; set; }

        /// <summary>Đánh dấu CSDL đang kết nối là cục bộ (embedded/localhost) để quyết định chạy sao lưu tự động.</summary>
        internal bool IsLocalDatabaseForAutoBackup
        {
            get { return _isLocalDatabaseForAutoBackup; }
            set { _isLocalDatabaseForAutoBackup = value; }
        }

        internal string AutoBackupStatusTextForTest { get { return _autoBackupStatusText; } }
        internal string StatusMiddleTextForTest { get { return _status.MiddleText; } }
        internal Task<AutoBackupRunResult> AutoBackupTaskForTest { get { return _autoBackupTask; } }

        private string BuildMiddleStatusText()
        {
            if (!string.IsNullOrEmpty(_autoBackupStatusText))
                return _autoBackupStatusText;
            return "Đăng ký bản quyền: Dùng thử, còn " +
                   TrialRules.DaysLeft(_installDate, DateTime.Today) + " ngày";
        }

        private void StartAutoBackupIfEligible()
        {
            if (_autoBackupTriggered || SkipConfirm || !EnableAutoBackupOnShown)
                return;
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return;

            _autoBackupTriggered = true;
            AutoBackupConfig cfg = AutoBackupService.ReadSystemConfig(IsLocalDatabaseForAutoBackup);
            StartAutoBackupBackground(new AutoBackupService(), cfg, DateTime.Today);
        }

        internal Task<AutoBackupRunResult> StartAutoBackupForTest(
            AutoBackupService service,
            AutoBackupConfig config,
            DateTime today)
        {
            _autoBackupTriggered = true;
            return StartAutoBackupBackground(service, config, today);
        }

        private Task<AutoBackupRunResult> StartAutoBackupBackground(
            AutoBackupService service,
            AutoBackupConfig config,
            DateTime today)
        {
            if (service == null || _session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return null;

            string dbPath = _session.DatabasePath;
            Task<AutoBackupRunResult> task = Task.Run(delegate
            {
                AutoBackupRunResult result = service.RunIfDue(
                    dbPath,
                    config,
                    today,
                    delegate (string progress) { PostAutoBackupStatus(progress); });

                if (result.Status == AutoBackupRunStatus.Succeeded)
                    PostAutoBackupStatus("Đã sao lưu: " + result.BackupPath);
                else if (result.Status == AutoBackupRunStatus.Failed)
                    PostAutoBackupStatus("Lỗi sao lưu: " + (result.Message ?? "không thành công."));
                return result;
            });

            _autoBackupTask = task;
            return task;
        }

        private void PostAutoBackupStatus(string text)
        {
            string safeText = text ?? "";
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || Disposing)
                        return;
                    _autoBackupStatusText = safeText;
                    UpdateStatus();
                });
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void WaitForAutoBackupOnClosing()
        {
            Task<AutoBackupRunResult> task = _autoBackupTask;
            if (task == null || task.IsCompleted)
                return;

            Cursor prevCursor = Cursor;
            try
            {
                Cursor = Cursors.WaitCursor;
                _autoBackupStatusText = "Đang chờ hoàn tất sao lưu tự động...";
                UpdateStatus();
                while (!task.IsCompleted)
                {
                    Application.DoEvents();
                    Thread.Sleep(25);
                }
            }
            finally
            {
                Cursor = prevCursor;
            }
        }
    }
}
