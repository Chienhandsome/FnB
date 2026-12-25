using System;
using System.IO;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.Services.MilkTea
{
    /// <summary>
    /// Sao lưu/phục hồi tệp trà sữa đi kèm (docs/specs/kivaro-tra-sua/nghiep-vu.md §1), cùng quy tắc với AppFood/Trạm bếp:
    /// <c>X.gbk</c> kèm <c>X_TRASUA.gbk</c>; phục hồi ra <c>&lt;đích&gt;_TRASUA.FDB</c>.
    /// Lỗi ở tệp kèm không làm hỏng kết quả sao lưu/phục hồi CSDL chính: trả lời nhắn để nối vào thông báo.
    /// </summary>
    public static class MilkTeaBackupCompanion
    {
        public static string Backup(DatabaseBackupRepository repo, string sourceDatabasePath, string mainBackupPath)
        {
            try
            {
                string src = MilkTeaStore.PathFor(sourceDatabasePath);
                if (!File.Exists(src))
                    return null;
                string target = MilkTeaStore.BackupPathFor(mainBackupPath);
                repo.Backup(src, target);
                return "Đã sao lưu kèm file trà sữa: " + target;
            }
            catch (Exception ex)
            {
                return DatabaseMaintenanceService.ShortErrorMessage("Không sao lưu được file trà sữa", ex);
            }
        }

        public static string Restore(DatabaseBackupRepository repo, string mainBackupPath, string targetDatabasePath)
        {
            try
            {
                string src = MilkTeaStore.BackupPathFor(mainBackupPath);
                if (!File.Exists(src))
                    return null;
                string target = MilkTeaStore.PathFor(targetDatabasePath);
                repo.Restore(src, target, File.Exists(target));
                MilkTeaStore.ResetUpgradeCache(targetDatabasePath);
                return "Đã khôi phục kèm file trà sữa: " + target;
            }
            catch (Exception ex)
            {
                return DatabaseMaintenanceService.ShortErrorMessage("Không khôi phục được file trà sữa", ex);
            }
        }

        public static void DeleteFor(string mainBackupPath)
        {
            try
            {
                string p = MilkTeaStore.BackupPathFor(mainBackupPath);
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
