using System;
using System.IO;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Sao lưu/phục hồi file AppFood đi kèm (docs/specs/appfood/nghiep-vu.md §7), cùng quy tắc với HĐĐT:
    /// <c>X.gbk</c> kèm <c>X_APPFOOD.gbk</c>; phục hồi ra <c>&lt;đích&gt;_APPFOOD.FDB</c>.
    /// Lỗi ở file kèm không làm hỏng kết quả sao lưu/phục hồi CSDL chính: trả lời nhắn để nối vào thông báo.
    /// </summary>
    public static class AppFoodBackupCompanion
    {
        public static string Backup(DatabaseBackupRepository repo, string sourceDatabasePath, string mainBackupPath)
        {
            try
            {
                string src = AppFoodStore.PathFor(sourceDatabasePath);
                if (!File.Exists(src))
                    return null;
                string target = AppFoodStore.BackupPathFor(mainBackupPath);
                repo.Backup(src, target);
                return "Đã sao lưu kèm file AppFood: " + target;
            }
            catch (Exception ex)
            {
                return DatabaseMaintenanceService.ShortErrorMessage("Không sao lưu được file AppFood", ex);
            }
        }

        public static string Restore(DatabaseBackupRepository repo, string mainBackupPath, string targetDatabasePath)
        {
            try
            {
                string src = AppFoodStore.BackupPathFor(mainBackupPath);
                if (!File.Exists(src))
                    return null;
                string target = AppFoodStore.PathFor(targetDatabasePath);
                repo.Restore(src, target, File.Exists(target));
                return "Đã khôi phục kèm file AppFood: " + target;
            }
            catch (Exception ex)
            {
                return DatabaseMaintenanceService.ShortErrorMessage("Không khôi phục được file AppFood", ex);
            }
        }

        public static void DeleteFor(string mainBackupPath)
        {
            try
            {
                string p = AppFoodStore.BackupPathFor(mainBackupPath);
                if (File.Exists(p))
                    File.Delete(p);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>Nối hai lời nhắn (null bị bỏ).</summary>
        public static string Join(string a, string b)
        {
            if (string.IsNullOrEmpty(a))
                return b;
            return string.IsNullOrEmpty(b) ? a : a + Environment.NewLine + b;
        }
    }
}
