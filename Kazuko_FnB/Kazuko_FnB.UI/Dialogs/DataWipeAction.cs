using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Trình tự xóa dữ liệu dùng chung cho hộp desktop và màn cảm ứng: đếm và kiểm tra, hỏi xác nhận (mặc định "Không"),
    /// sao lưu rồi xóa ở luồng nền, báo kết quả. Luật xóa nằm trong <see cref="DataWipeService"/>.
    /// </summary>
    internal static class DataWipeAction
    {
        public static void Run(
            Form owner,
            DataWipeService service,
            DataWipeRequest request,
            Action<bool, string> setBusy,
            Action<string> showStatus,
            Action wrongPassword,
            Action succeeded)
        {
            DataWipePreviewResult preview = service.Preview(request);
            if (!preview.Ok)
            {
                Msg.Warning(owner, preview.ErrorMessage);
                if (preview.IsWrongPassword)
                    wrongPassword();
                return;
            }

            string plannedBackup;
            try
            {
                plannedBackup = Path.GetFullPath(service.ResolveBackupPath(request.BackupFilePath, DateTime.Now));
            }
            catch (Exception ex)
            {
                Msg.Error(owner, DatabaseMaintenanceService.ShortErrorMessage("Đường dẫn sao lưu không hợp lệ", ex));
                return;
            }

            string confirm = DataWipeRules.BuildConfirmationMessage(request.CutoffDate, request.DeleteAll, preview.Counts, plannedBackup);
            DialogResult answer = Msg.Show(owner, confirm, "Xác nhận xóa dữ liệu",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
                return;

            request.BackupFilePath = plannedBackup;
            setBusy(true, "Đang sao lưu trước khi xóa...");

            Task.Run(delegate
            {
                return service.Execute(request, status => Post(owner, delegate { showStatus(status ?? ""); }));
            }).ContinueWith(delegate(Task<DataWipeResult> task)
            {
                DataWipeResult result = task.IsFaulted
                    ? new DataWipeResult
                    {
                        Ok = false,
                        Message = DatabaseMaintenanceService.ShortErrorMessage("Xóa dữ liệu không thành công", task.Exception)
                    }
                    : task.Result;
                Post(owner, delegate { Complete(owner, result, setBusy, wrongPassword, succeeded); });
            });
        }

        private static void Complete(Form owner, DataWipeResult result, Action<bool, string> setBusy, Action wrongPassword, Action succeeded)
        {
            setBusy(false, "");
            if (result != null && result.Ok)
            {
                Msg.Info(owner, result.Message);
                succeeded();
                return;
            }

            string error = result != null && !string.IsNullOrWhiteSpace(result.Message)
                ? result.Message
                : "Xóa dữ liệu không thành công.";
            Msg.Error(owner, error);
            if (result != null && result.IsWrongPassword)
                wrongPassword();
        }

        private static void Post(Control owner, Action action)
        {
            if (owner.IsDisposed)
                return;
            if (owner.IsHandleCreated)
            {
                try { owner.BeginInvoke(action); }
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) { }
                return;
            }
            action();
        }
    }
}
