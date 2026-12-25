using System;
using System.IO;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>Sao lưu, phục hồi tệp danh sách máy con đi kèm CSDL chính: X.gbk kèm X_MAYCON.gbk.</summary>
    public static class ClientBackupCompanion
    {
        public static string Backup(DatabaseBackupRepository repo, string sourceDatabasePath, string mainBackupPath)
        {
            try
            {
                string src = ClientStore.PathFor(sourceDatabasePath);
                if (!File.Exists(src))
                    return null;
                string target = ClientStore.BackupPathFor(mainBackupPath);
                repo.Backup(src, target);
                return "Đã sao lưu kèm danh sách máy con: " + target;
            }
            catch (Exception ex)
            {
                return DatabaseMaintenanceService.ShortErrorMessage("Không sao lưu được danh sách máy con", ex);
            }
        }

        public static string Restore(DatabaseBackupRepository repo, string mainBackupPath, string targetDatabasePath)
        {
            try
            {
                string src = ClientStore.BackupPathFor(mainBackupPath);
                if (!File.Exists(src))
                    return null;
                string target = ClientStore.PathFor(targetDatabasePath);
                repo.Restore(src, target, File.Exists(target));
                return "Đã khôi phục kèm danh sách máy con: " + target;
            }
            catch (Exception ex)
            {
                return DatabaseMaintenanceService.ShortErrorMessage("Không khôi phục được danh sách máy con", ex);
            }
        }

        public static void DeleteFor(string mainBackupPath)
        {
            try
            {
                File.Delete(ClientStore.BackupPathFor(mainBackupPath));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
