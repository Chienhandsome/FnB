using System;
using System.Globalization;
using System.IO;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Bản sao lưu tự làm trước việc khó quay lại: nâng cấp cột CSDL, gỡ phần mềm (theo-kivaro/bo-cai.md §3, §4).
    /// Luôn ghi vào Data\Backup mặc định, tên tệp không trùng mẫu bak_* nên việc dọn bản sao lưu tự động không xóa.
    /// </summary>
    public static class SafetyBackup
    {
        public const string BeforeUpgrade = "truoc-nang-cap";
        public const string BeforeUninstall = "truoc-khi-go";

        /// <summary>Sao lưu CSDL và các tệp kèm. Lỗi thì trả Fail và không để lại tệp dở dang.</summary>
        public static DatabaseOperationResult Run(string databasePath, string reason)
        {
            string target;
            try
            {
                string dir = Path.Combine(AppPaths.DefaultDataDirectory, "Backup");
                AppPaths.EnsureDirectory(dir);
                target = Path.Combine(dir, FileName(reason, DateTime.Now));
            }
            catch (Exception ex)
            {
                return DatabaseOperationResult.Fail(
                    DatabaseMaintenanceService.ShortErrorMessage("Không tạo được thư mục sao lưu", ex));
            }

            DatabaseOperationResult r = new DatabaseMaintenanceService().Backup(databasePath, target);
            if (!r.Success)
                TryDelete(target);
            return r;
        }

        public static string FileName(string reason, DateTime now)
        {
            return reason + "_" + now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture) + ".gbk";
        }

        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // Tệp dở dang còn bị giữ: để lại, không che lỗi sao lưu.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
