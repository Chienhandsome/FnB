using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.Services
{
    /// <summary>Cấu hình đầu vào cho dịch vụ tự động sao lưu dữ liệu khi đăng nhập.</summary>
    public sealed class AutoBackupConfig
    {
        public bool Enabled { get; set; }
        public int IntervalDays { get; set; }
        public string CustomDirectory { get; set; }
        public bool IsLocalDatabase { get; set; }

        public AutoBackupConfig()
        {
            IsLocalDatabase = true;
            CustomDirectory = "";
        }
    }

    /// <summary>Mô tả một tệp trong thư mục sao lưu dùng cho hàm thuần quyết định dọn tệp cũ.</summary>
    public sealed class AutoBackupFileEntry
    {
        public string FullPath { get; set; }
        public string FileName { get; set; }
        public DateTime LastWriteTimeUtc { get; set; }
    }

    /// <summary>Kết quả lập kế hoạch thuần của <see cref="AutoBackupService.Plan"/>.</summary>
    public sealed class AutoBackupPlan
    {
        public bool ShouldRun { get; set; }
        public string SkipReason { get; set; }
        public int EffectiveDays { get; set; }
        public string TargetDirectory { get; set; }
        public bool IsDefaultDirectory { get; set; }
        public string TargetFileName { get; set; }
        public string TargetFilePath { get; set; }
    }

    public enum AutoBackupRunStatus
    {
        Skipped = 0,
        Succeeded = 1,
        Failed = 2
    }

    /// <summary>Kết quả một lượt thực thi tự động sao lưu.</summary>
    public sealed class AutoBackupRunResult
    {
        public AutoBackupRunStatus Status { get; set; }
        public string BackupPath { get; set; }
        public string Message { get; set; }
        public int DeletedOldCount { get; set; }
    }

    /// <summary>
    /// Tự động sao lưu CSDL khi đăng nhập (docs/specs/sao-luu-tu-dong.md):
    /// - Phần quyết định thuần tách riêng (<see cref="Plan"/>, <see cref="SelectFilesToDelete"/>, <see cref="IsAutoBackupFileName"/>).
    /// - Thực thi bằng <see cref="DatabaseMaintenanceService.Backup"/> ra tệp tạm rồi đổi tên nguyên tử sang <c>bak_MM_dd_yyyy.gbk</c>.
    /// - Chỉ dọn tệp đúng mẫu <c>bak_dd_dd_dddd.gbk</c> trong thư mục mặc định <c>Data\Backup\</c> sau khi bản mới thành công (giữ 29 bản mới nhất).
    /// </summary>
    public sealed class AutoBackupService
    {
        public const int MaxIntervalDays = 30;
        public const int MaxRetainedDefaultBackups = 29;
        private const int FileOpRetryAttempts = 5;
        private const int FileOpRetryIntervalMs = 100;

        private readonly DatabaseMaintenanceService _maintenance;
        private readonly string _appBaseDirectory;

        public AutoBackupService(
            DatabaseMaintenanceService maintenance = null,
            string appBaseDirectory = null)
        {
            _maintenance = maintenance ?? new DatabaseMaintenanceService();
            _appBaseDirectory = string.IsNullOrWhiteSpace(appBaseDirectory)
                ? AppPaths.DefaultRoot
                : appBaseDirectory.Trim();
        }

        public string AppBaseDirectory
        {
            get { return _appBaseDirectory; }
        }

        /// <summary>Đọc cấu hình tự động sao lưu từ <see cref="SystemConfig"/>.</summary>
        public static AutoBackupConfig ReadSystemConfig(bool isLocalDatabase = true)
        {
            return new AutoBackupConfig
            {
                Enabled = SystemConfig.TuDongSaoLuuDuLieu,
                IntervalDays = SystemConfig.SoNgaySaoLuu,
                CustomDirectory = SystemConfig.DuongDanSaoLuu ?? "",
                IsLocalDatabase = isLocalDatabase
            };
        }

        /// <summary>Kiểm tra CSDL hiện tại có chạy cục bộ trên máy này (embedded hoặc localhost) hay không.</summary>
        public static bool IsLocalDatabase(bool useServer, string serverHost, string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || Data.DataLocation.IsRemotePath(databasePath))
                return false;
            if (!useServer)
                return true;
            string host = (serverHost ?? "").Trim();
            if (host.Length == 0)
                return true;
            return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
                || string.Equals(host, "127.0.0.1", StringComparison.Ordinal)
                || string.Equals(host, "::1", StringComparison.Ordinal)
                || string.Equals(host, Environment.MachineName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Ép số ngày sao lưu về khoảng 0..30 (nhỏ hơn hoặc bằng 0 coi là tắt).</summary>
        public static int ClampIntervalDays(int rawDays)
        {
            if (rawDays <= 0)
                return 0;
            return rawDays > MaxIntervalDays ? MaxIntervalDays : rawDays;
        }

        /// <summary>Tên tệp sao lưu chuẩn: <c>bak_MM_dd_yyyy.gbk</c>.</summary>
        public static string FormatBackupFileName(DateTime date)
        {
            return "bak_" + date.Date.ToString("MM_dd_yyyy", CultureInfo.InvariantCulture) + ".gbk";
        }

        /// <summary>Kiểm tra tên tệp khớp chính xác mẫu <c>bak_dd_dd_dddd.gbk</c> (không phân biệt hoa/thường).</summary>
        public static bool IsAutoBackupFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || fileName.Length != 18)
                return false;
            if (!fileName.StartsWith("bak_", StringComparison.OrdinalIgnoreCase))
                return false;
            if (!fileName.EndsWith(".gbk", StringComparison.OrdinalIgnoreCase))
                return false;
            return IsDigit(fileName[4]) && IsDigit(fileName[5])
                && fileName[6] == '_'
                && IsDigit(fileName[7]) && IsDigit(fileName[8])
                && fileName[9] == '_'
                && IsDigit(fileName[10]) && IsDigit(fileName[11])
                && IsDigit(fileName[12]) && IsDigit(fileName[13]);
        }

        /// <summary>Xác định thư mục sao lưu (thêm dấu <c>\</c> cuối nếu thiếu; rỗng thì <c>&lt;gốc&gt;\Data\Backup\</c>; gốc mặc định là <see cref="AppPaths.DefaultRoot"/> = %ProgramData%\Kivaro FnB).</summary>
        public static string ResolveBackupDirectory(
            string customDirectory,
            string appBaseDirectory,
            out bool isDefaultDirectory)
        {
            string custom = (customDirectory ?? "").Trim();
            if (custom.Length > 0)
            {
                isDefaultDirectory = false;
                return EnsureTrailingBackslash(custom);
            }
            isDefaultDirectory = true;
            string baseDir = string.IsNullOrWhiteSpace(appBaseDirectory)
                ? AppPaths.DefaultRoot
                : appBaseDirectory.Trim();
            return EnsureTrailingBackslash(Path.Combine(baseDir, "Data", "Backup"));
        }

        /// <summary>
        /// Hàm thuần quyết định có đến hạn sao lưu hôm nay hay không từ cấu hình, danh sách tệp hiện có và ngày hôm nay.
        /// Không đụng đĩa hay CSDL.
        /// </summary>
        public static AutoBackupPlan Plan(
            AutoBackupConfig config,
            IEnumerable<string> existingFileNames,
            DateTime today,
            string appBaseDirectory)
        {
            if (config == null || !config.Enabled)
            {
                return new AutoBackupPlan { ShouldRun = false, SkipReason = "Tự động sao lưu đang tắt." };
            }
            if (!config.IsLocalDatabase)
            {
                return new AutoBackupPlan { ShouldRun = false, SkipReason = "CSDL không nằm trên máy này." };
            }

            int days = ClampIntervalDays(config.IntervalDays);
            if (days <= 0)
            {
                return new AutoBackupPlan { ShouldRun = false, SkipReason = "Số ngày sao lưu bằng 0." };
            }

            bool isDefault;
            string targetDir = ResolveBackupDirectory(config.CustomDirectory, appBaseDirectory, out isDefault);
            DateTime day = today.Date;
            string targetFileName = FormatBackupFileName(day);
            string targetPath = Path.Combine(targetDir, targetFileName);

            var existingSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (existingFileNames != null)
            {
                foreach (string name in existingFileNames)
                {
                    if (string.IsNullOrWhiteSpace(name))
                        continue;
                    existingSet.Add(Path.GetFileName(name.Trim()));
                }
            }

            for (int i = 0; i < days; i++)
            {
                string recentName = FormatBackupFileName(day.AddDays(-i));
                if (existingSet.Contains(recentName))
                {
                    return new AutoBackupPlan
                    {
                        ShouldRun = false,
                        SkipReason = "Chưa đến hạn sao lưu.",
                        EffectiveDays = days,
                        TargetDirectory = targetDir,
                        IsDefaultDirectory = isDefault,
                        TargetFileName = targetFileName,
                        TargetFilePath = targetPath
                    };
                }
            }

            return new AutoBackupPlan
            {
                ShouldRun = true,
                EffectiveDays = days,
                TargetDirectory = targetDir,
                IsDefaultDirectory = isDefault,
                TargetFileName = targetFileName,
                TargetFilePath = targetPath
            };
        }

        /// <summary>
        /// Hàm thuần chọn danh sách đường dẫn tệp cũ cần xóa:
        /// - Chỉ áp dụng khi <paramref name="isDefaultDirectory"/> = true (không bao giờ xóa ở thư mục người dùng tự chọn).
        /// - Chỉ xét tệp khớp đúng mẫu <c>bak_dd_dd_dddd.gbk</c>.
        /// - Giữ lại <paramref name="keepCount"/> tệp mới nhất theo thời gian ghi (<see cref="AutoBackupFileEntry.LastWriteTimeUtc"/>).
        /// </summary>
        public static List<string> SelectFilesToDelete(
            IEnumerable<AutoBackupFileEntry> files,
            bool isDefaultDirectory,
            int keepCount = MaxRetainedDefaultBackups)
        {
            var toDelete = new List<string>();
            if (!isDefaultDirectory || files == null || keepCount < 0)
                return toDelete;

            var matched = new List<AutoBackupFileEntry>();
            foreach (AutoBackupFileEntry entry in files)
            {
                if (entry == null)
                    continue;
                string name = !string.IsNullOrEmpty(entry.FileName)
                    ? entry.FileName
                    : (string.IsNullOrEmpty(entry.FullPath) ? "" : Path.GetFileName(entry.FullPath));
                if (IsAutoBackupFileName(name))
                    matched.Add(entry);
            }

            if (matched.Count <= keepCount)
                return toDelete;

            matched.Sort(delegate (AutoBackupFileEntry a, AutoBackupFileEntry b)
            {
                int cmp = b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc);
                if (cmp != 0)
                    return cmp;
                return string.Compare(b.FileName ?? "", a.FileName ?? "", StringComparison.OrdinalIgnoreCase);
            });

            for (int i = keepCount; i < matched.Count; i++)
            {
                string p = !string.IsNullOrEmpty(matched[i].FullPath) ? matched[i].FullPath : matched[i].FileName;
                if (!string.IsNullOrEmpty(p))
                    toDelete.Add(p);
            }
            return toDelete;
        }

        /// <summary>
        /// Thực hiện kiểm tra hạn, sao lưu ra tệp tạm rồi đổi tên thành <c>bak_MM_dd_yyyy.gbk</c>,
        /// và dọn tệp cũ trong thư mục mặc định sau khi thành công. Không bao giờ ném ngoại lệ ra ngoài.
        /// </summary>
        public AutoBackupRunResult RunIfDue(
            string sourceDatabasePath,
            AutoBackupConfig config,
            DateTime today,
            Action<string> onProgress = null)
        {
            if (SharedShop.ServerOnly(sourceDatabasePath) != null)
                return Skipped(SharedShop.ServerOnlyMessage);
            if (config == null || !config.Enabled || !config.IsLocalDatabase || ClampIntervalDays(config.IntervalDays) <= 0)
                return Skipped(Plan(config, null, today, _appBaseDirectory).SkipReason);

            bool isDefaultDir;
            string rawTargetDir = ResolveBackupDirectory(config.CustomDirectory, _appBaseDirectory, out isDefaultDir);

            string fullDir;
            try { fullDir = Path.GetFullPath(rawTargetDir); }
            catch (Exception ex) { return Failed(ex); }

            string[] existingNames = null;
            if (Directory.Exists(fullDir))
            {
                try { existingNames = Directory.GetFiles(fullDir); }
                catch (Exception ex) { return Failed(ex); }
            }

            AutoBackupPlan plan = Plan(config, existingNames, today, _appBaseDirectory);
            if (!plan.ShouldRun)
                return Skipped(plan.SkipReason);

            if (onProgress != null)
                onProgress("Đang sao lưu tự động...");

            try { AppPaths.EnsureDirectory(fullDir); }
            catch (Exception ex) { return Failed(ex); }

            string finalPath = Path.Combine(fullDir, plan.TargetFileName);
            string tempPath = Path.Combine(fullDir, plan.TargetFileName + ".tmp-" + Guid.NewGuid().ToString("N").Substring(0, 8));

            DatabaseOperationResult bakRes;
            try { bakRes = _maintenance.Backup(sourceDatabasePath, tempPath, false); }
            catch (Exception ex)
            {
                TryDeleteFile(tempPath);
                return Failed(ex);
            }

            if (!bakRes.Success)
            {
                TryDeleteFile(tempPath);
                return Failed(string.IsNullOrWhiteSpace(bakRes.Message) ? "Sao lưu tự động không thành công." : bakRes.Message);
            }

            try { MoveTempToFinal(tempPath, finalPath); }
            catch (Exception ex)
            {
                TryDeleteFile(tempPath);
                return Failed(ex);
            }

            string einvoiceNote = _maintenance.BackupEInvoiceCompanion(sourceDatabasePath, finalPath);
            int deletedCount = plan.IsDefaultDirectory ? CleanupOldDefaultBackups(fullDir) : 0;
            return new AutoBackupRunResult
            {
                Status = AutoBackupRunStatus.Succeeded,
                BackupPath = finalPath,
                Message = "Đã sao lưu: " + finalPath + (string.IsNullOrEmpty(einvoiceNote) ? "" : Environment.NewLine + einvoiceNote),
                DeletedOldCount = deletedCount
            };
        }

        private static AutoBackupRunResult Skipped(string reason)
        {
            return new AutoBackupRunResult { Status = AutoBackupRunStatus.Skipped, Message = reason ?? "" };
        }

        private static AutoBackupRunResult Failed(Exception ex)
        {
            return Failed(DatabaseMaintenanceService.ShortErrorMessage("Sao lưu tự động lỗi", ex));
        }

        private static AutoBackupRunResult Failed(string message)
        {
            return new AutoBackupRunResult { Status = AutoBackupRunStatus.Failed, Message = message ?? "" };
        }

        private static int CleanupOldDefaultBackups(string defaultDir)
        {
            int deleted = 0;
            try
            {
                string[] paths = Directory.GetFiles(defaultDir);
                var entries = new List<AutoBackupFileEntry>(paths.Length);
                for (int i = 0; i < paths.Length; i++)
                {
                    string p = paths[i];
                    string name = Path.GetFileName(p);
                    if (!IsAutoBackupFileName(name))
                        continue;
                    entries.Add(new AutoBackupFileEntry
                    {
                        FullPath = p,
                        FileName = name,
                        LastWriteTimeUtc = File.GetLastWriteTimeUtc(p)
                    });
                }

                List<string> obsolete = SelectFilesToDelete(entries, true, MaxRetainedDefaultBackups);
                for (int i = 0; i < obsolete.Count; i++)
                {
                    if (TryDeleteFile(obsolete[i]))
                    {
                        deleted++;
                        EInvoiceBackupCompanion.DeleteFor(obsolete[i]);
                        AppFoodBackupCompanion.DeleteFor(obsolete[i]);
                        KitchenStationBackupCompanion.DeleteFor(obsolete[i]);
                        ClientBackupCompanion.DeleteFor(obsolete[i]);
                        MilkTeaBackupCompanion.DeleteFor(obsolete[i]);
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return deleted;
        }

        private static void MoveTempToFinal(string tempPath, string finalPath)
        {
            Exception lastError = null;
            for (int i = 0; i < FileOpRetryAttempts; i++)
            {
                try
                {
                    if (File.Exists(finalPath))
                        File.Replace(tempPath, finalPath, null, true);
                    else
                        File.Move(tempPath, finalPath);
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
            throw lastError ?? new IOException("Không thể đổi tên tệp sao lưu tạm sang tệp đích.");
        }

        private static bool TryDeleteFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return false;
            for (int i = 0; i < FileOpRetryAttempts; i++)
            {
                try
                {
                    if (!File.Exists(path))
                        return true;
                    File.Delete(path);
                    return true;
                }
                catch (IOException)
                {
                    Thread.Sleep(FileOpRetryIntervalMs);
                }
                catch (UnauthorizedAccessException)
                {
                    return false;
                }
            }
            return false;
        }

        private static string EnsureTrailingBackslash(string dir)
        {
            if (string.IsNullOrEmpty(dir))
                return "";
            if (dir.EndsWith("\\", StringComparison.Ordinal) || dir.EndsWith("/", StringComparison.Ordinal))
                return dir;
            return dir + Path.DirectorySeparatorChar;
        }

        private static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }
    }
}
