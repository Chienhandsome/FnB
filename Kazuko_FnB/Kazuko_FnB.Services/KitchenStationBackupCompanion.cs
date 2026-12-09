using System;
using System.IO;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Sao lưu/phục hồi file trạm chế biến đi kèm (docs/specs/tram-che-bien/nghiep-vu.md §1), cùng quy tắc với HĐĐT/AppFood:
    /// <c>X.gbk</c> kèm <c>X_TRAM.gbk</c>; phục hồi ra <c>&lt;đích&gt;_TRAM.FDB</c>.
    /// Lỗi ở file kèm không làm hỏng kết quả sao lưu/phục hồi CSDL chính: trả lời nhắn để nối vào thông báo.
    /// </summary>
    public static class KitchenStationBackupCompanion
    {
        public static string Backup(DatabaseBackupRepository repo, string sourceDatabasePath, string mainBackupPath)
        {
            try
            {
                string src = KitchenStationStore.PathFor(sourceDatabasePath);
                if (!File.Exists(src))
                    return null;
                string target = KitchenStationStore.BackupPathFor(mainBackupPath);
                repo.Backup(src, target);
                return "Đã sao lưu kèm file trạm chế biến: " + target;
            }
            catch (Exception ex)
            {
                return DatabaseMaintenanceService.ShortErrorMessage("Không sao lưu được file trạm chế biến", ex);
            }
        }

        public static string Restore(DatabaseBackupRepository repo, string mainBackupPath, string targetDatabasePath)
        {
            try
            {
                string src = KitchenStationStore.BackupPathFor(mainBackupPath);
                if (!File.Exists(src))
                    return null;
                string target = KitchenStationStore.PathFor(targetDatabasePath);
                repo.Restore(src, target, File.Exists(target));
                KitchenStationStore.ResetUpgradeCache(targetDatabasePath);
                return "Đã khôi phục kèm file trạm chế biến: " + target;
            }
            catch (Exception ex)
            {
                return DatabaseMaintenanceService.ShortErrorMessage("Không khôi phục được file trạm chế biến", ex);
            }
        }

        public static void DeleteFor(string mainBackupPath)
        {
            try
            {
                string p = KitchenStationStore.BackupPathFor(mainBackupPath);
                if (File.Exists(p))
                    File.Delete(p);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
