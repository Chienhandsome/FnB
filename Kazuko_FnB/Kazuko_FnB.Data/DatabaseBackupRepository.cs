using System;
using System.IO;
using System.Threading;
using FirebirdSql.Data.FirebirdClient;
using FirebirdSql.Data.Services;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Thực thi sao lưu (FbBackup) và khôi phục (FbRestore) cơ sở dữ liệu Firebird 2.5 embedded
    /// qua FirebirdSql.Data.Services (không dùng gbak.exe).
    /// </summary>
    public sealed class DatabaseBackupRepository
    {
        private const int BackupWaitAttempts = 50;
        private const int BackupWaitIntervalMs = 200;
        private const int RestoreVerifyAttempts = 15;
        private const int RestoreVerifyIntervalMs = 200;
        private const int FileOpRetryAttempts = 5;
        private const int FileOpRetryIntervalMs = 100;
        private const int TempDeleteAttempts = 10;
        private const int DefaultBackupFileLength = 2048;
        private const int DefaultRestorePageSize = 4096;

        /// <summary>
        /// Sao lưu cơ sở dữ liệu nguồn sang tệp .gbk.
        /// Chờ tối đa 10 giây (kiểm mỗi 200 ms) sau Execute tới khi tệp tồn tại và dung lượng &gt; 0.
        /// </summary>
        public void Backup(string sourceDatabasePath, string backupFilePath)
        {
            if (string.IsNullOrWhiteSpace(sourceDatabasePath))
                throw new ArgumentException("Thiếu đường dẫn cơ sở dữ liệu nguồn.", "sourceDatabasePath");
            if (string.IsNullOrWhiteSpace(backupFilePath))
                throw new ArgumentException("Thiếu đường dẫn tệp sao lưu.", "backupFilePath");

            string fullSource = Path.GetFullPath(sourceDatabasePath);
            string fullBackup = Path.GetFullPath(backupFilePath);

            if (KazukoConnection.IsServed(fullSource))
                BackupThroughService(fullSource, fullBackup);
            else
                ExecuteBackup(fullSource, fullBackup);
        }

        /// <summary>
        /// Dịch vụ chạy bằng tài khoản Windows ít quyền nên chỉ ghi được trong thư mục dữ liệu: ghi ở đó trước,
        /// rồi app chép sang nơi người dùng chọn. Chép xong mới đổi tên, để không có bản sao lưu dở mang tên thật.
        /// </summary>
        private static void BackupThroughService(string fullSource, string fullBackup)
        {
            string staged = StagedPath(fullSource);
            string partial = fullBackup + ".dang-chep";
            try
            {
                ExecuteBackup(fullSource, staged);
                File.Copy(staged, partial, true);
                if (File.Exists(fullBackup))
                    File.Delete(fullBackup);
                File.Move(partial, fullBackup);
            }
            finally
            {
                TryDeleteTempFile(staged);
                TryDeleteTempFile(partial);
            }
        }

        private static string StagedPath(string databasePath)
        {
            return Path.Combine(Path.GetDirectoryName(databasePath) ?? "",
                "~kivaro-" + Guid.NewGuid().ToString("N").Substring(0, 12) + ".gbk");
        }

        private static void ExecuteBackup(string fullSource, string fullBackup)
        {
            try
            {
                var backup = new FbBackup();
                backup.ConnectionString = KazukoConnection.BuildServiceConnectionString(fullSource);
                backup.BackupFiles.Add(new FbBackupFile(fullBackup, DefaultBackupFileLength));
                backup.Verbose = true; // Verbose=true làm Execute() chờ dịch vụ chạy xong (false thì trả về ngay, tệp chưa ghi xong)
                backup.Options = FbBackupFlags.IgnoreLimbo;
                backup.Execute();
            }
            catch (FbException ex)
            {
                throw DataAccessException.From(ex);
            }

            if (!WaitForNonEmptyFile(fullBackup))
                throw new DataAccessException("Không tạo được tệp sao lưu (tệp trống hoặc chưa tồn tại sau khi thực hiện).", null);
        }

        /// <summary>
        /// Khôi phục tệp sao lưu .gbk sang tệp cơ sở dữ liệu đích .fdb bằng FbRestoreFlags.Create.
        /// Khi overwrite = true (đích đã tồn tại): khôi phục ra tệp tạm cùng thư mục, kiểm mở được mới thay đích;
        /// lỗi ở bất kỳ bước nào sẽ xóa tệp tạm và giữ nguyên tệp đích cũ.
        /// </summary>
        public void Restore(string backupFilePath, string targetDatabasePath, bool overwrite)
        {
            if (string.IsNullOrWhiteSpace(backupFilePath))
                throw new ArgumentException("Thiếu đường dẫn tệp sao lưu.", "backupFilePath");
            if (string.IsNullOrWhiteSpace(targetDatabasePath))
                throw new ArgumentException("Thiếu đường dẫn tệp khôi phục.", "targetDatabasePath");

            string fullBackup = Path.GetFullPath(backupFilePath);
            string fullTarget = Path.GetFullPath(targetDatabasePath);

            if (!overwrite)
            {
                ExecuteRestoreCreate(fullBackup, fullTarget);
                VerifyCanOpen(fullTarget);
                return;
            }

            string tempPath = fullTarget + ".restoring-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
            try
            {
                ExecuteRestoreCreate(fullBackup, tempPath);
                VerifyCanOpen(tempPath);
                ReplaceTargetFile(tempPath, fullTarget);
            }
            catch (DataAccessException)
            {
                TryDeleteTempFile(tempPath);
                throw;
            }
            catch (Exception ex)
            {
                TryDeleteTempFile(tempPath);
                throw DataAccessException.From(ex);
            }
        }

        private static void ExecuteRestoreCreate(string fullBackup, string fullOutput)
        {
            if (!KazukoConnection.IsServed(fullOutput))
            {
                RunRestore(fullBackup, fullOutput);
                return;
            }
            // Dịch vụ không đọc được nơi người dùng để bản sao lưu: chép vào thư mục dữ liệu trước.
            string staged = StagedPath(fullOutput);
            try
            {
                File.Copy(fullBackup, staged, true);
                RunRestore(staged, fullOutput);
            }
            finally
            {
                TryDeleteTempFile(staged);
            }
        }

        private static void RunRestore(string fullBackup, string fullOutput)
        {
            try
            {
                var restore = new FbRestore();
                restore.ConnectionString = KazukoConnection.BuildServiceConnectionString(fullOutput);
                restore.BackupFiles.Add(new FbBackupFile(fullBackup, DefaultBackupFileLength));
                restore.Verbose = true; // như sao lưu: phải chờ khôi phục xong rồi mới kiểm mở
                restore.PageSize = DefaultRestorePageSize;
                restore.Options = FbRestoreFlags.Create;
                restore.Execute();
            }
            catch (FbException ex)
            {
                throw DataAccessException.From(ex);
            }
        }

        private static void ReplaceTargetFile(string tempPath, string fullTarget)
        {
            KazukoConnection.ReleaseIdle();
            Exception lastError = null;
            for (int i = 0; i < FileOpRetryAttempts; i++)
            {
                try
                {
                    if (File.Exists(fullTarget))
                        File.Replace(tempPath, fullTarget, null, true);
                    else
                        File.Move(tempPath, fullTarget);
                    return;
                }
                catch (IOException ex)
                {
                    lastError = ex;
                    Thread.Sleep(FileOpRetryIntervalMs);
                }
                catch (UnauthorizedAccessException ex)
                {
                    lastError = ex;
                    Thread.Sleep(FileOpRetryIntervalMs);
                }
            }

            string msg = lastError != null && !string.IsNullOrWhiteSpace(lastError.Message)
                ? "Không thể thay thế tệp đích (tệp có thể đang được sử dụng): " + UserError.Text(lastError)
                : "Không thể thay thế tệp đích (tệp có thể đang được sử dụng).";
            throw new DataAccessException(msg, lastError);
        }

        private static void TryDeleteTempFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return;
            for (int i = 0; i < TempDeleteAttempts; i++)
            {
                try
                {
                    if (!File.Exists(path))
                        return;
                    File.Delete(path);
                    return;
                }
                catch (IOException)
                {
                    Thread.Sleep(FileOpRetryIntervalMs);
                }
                catch (UnauthorizedAccessException)
                {
                    return;
                }
            }
        }

        private static bool WaitForNonEmptyFile(string filePath)
        {
            for (int i = 0; i < BackupWaitAttempts; i++)
            {
                if (File.Exists(filePath))
                {
                    try
                    {
                        if (new FileInfo(filePath).Length > 0)
                            return true;
                    }
                    catch (IOException)
                    {
                    }
                }
                Thread.Sleep(BackupWaitIntervalMs);
            }
            return false;
        }

        private static void VerifyCanOpen(string databasePath)
        {
            Exception lastError = null;
            for (int i = 0; i < RestoreVerifyAttempts; i++)
            {
                if (File.Exists(databasePath))
                {
                    try
                    {
                        using (FbConnection conn = KazukoConnection.OpenOnce(databasePath))
                        {
                            return;
                        }
                    }
                    catch (DataAccessException ex)
                    {
                        lastError = ex;
                    }
                    catch (IOException ex)
                    {
                        lastError = ex;
                    }
                }
                Thread.Sleep(RestoreVerifyIntervalMs);
            }

            string msg = lastError != null && !string.IsNullOrWhiteSpace(lastError.Message)
                ? lastError.Message
                : "Không mở được cơ sở dữ liệu sau khi khôi phục.";
            throw new DataAccessException(msg, lastError);
        }
    }
}
