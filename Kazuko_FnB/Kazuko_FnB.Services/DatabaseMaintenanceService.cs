using System;
using System.IO;
using System.Threading;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.Services
{
    /// <summary>Kết quả thực thi thao tác bảo trì CSDL (Tạo mới, Sao lưu, Phục hồi).</summary>
    public sealed class DatabaseOperationResult
    {
        public bool Success { get; private set; }
        public string Message { get; private set; }
        public string OutputPath { get; private set; }

        public static DatabaseOperationResult Ok(string message, string outputPath)
        {
            return new DatabaseOperationResult { Success = true, Message = message, OutputPath = outputPath };
        }

        public static DatabaseOperationResult Fail(string message)
        {
            return new DatabaseOperationResult { Success = false, Message = message };
        }
    }

    /// <summary>
    /// Luật nghiệp vụ cho menu Hệ thống ▸ Cơ sở dữ liệu (Tạo mới, Sao lưu, Phục hồi):
    /// tự thêm phần mở rộng, chặn khôi phục đè CSDL đang mở, dọn tệp dở dang khi lỗi, và thông báo chuẩn.
    /// </summary>
    public sealed class DatabaseMaintenanceService
    {
        /// <summary>Thư mục mở sẵn khi tạo CSDL mới: thư mục data mặc định (%ProgramData%\KAZUKO FnB\Data).</summary>
        public static string NewDatabaseInitialDirectory
        {
            get { return AppPaths.DefaultDataDirectory; }
        }

        /// <summary>
        /// Tạo thư mục data mặc định nếu chưa có (cấp quyền cho Users), rồi trả về nó nếu dùng được; không được thì rỗng
        /// để hộp thoại dùng mặc định Windows (không chặn người dùng chọn nơi khác).
        /// </summary>
        public static string PrepareNewDatabaseInitialDirectory()
        {
            try
            {
                AppPaths.EnsureDefaultDataDirectory();
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            return ResolveInitialDirectory(NewDatabaseInitialDirectory);
        }
        public const string DatabaseFileFilter = "Database file (*.fdb)|*.fdb";
        public const string BackupFileFilter = "Database backup file (*.gbk)|*.gbk";

        public static readonly string CreateSuccessMessage =
            "Cơ sở dữ liệu đã được tạo thành công, bạn có chuyển kết nối sang cơ sở dữ liệu mới để sử dụng"
            + Environment.NewLine
            + "Hệ thống chưa đặt mật khẩu cho tài khoản Admin (mật khẩu để trống)."
            + Environment.NewLine
            + "Để đảm bảo an toàn, sau khi đăng nhập bạn cần thay đổi mật khẩu cho tài khoản Admin.";

        public const string BackupWarningText = "Chú ý: Bạn chỉ có thể sao lưu khi ứng dụng chạy trên máy chủ";
        public const string BackupSuccessMessage = "Quá trình sao lưu cơ sở dữ liệu đã hoàn tất!";

        public const string RestoreWarningText = "Chú ý: Bạn chỉ có thể khôi phục khi ứng dụng chạy trên máy chủ";
        public const string RestoreSuccessMessage = "Quá trình khôi phục cơ sở dữ liệu đã hoàn tất!";
        public const string RestoreSameAsActiveError = "Không được khôi phục đè lên cơ sở dữ liệu đang sử dụng, hãy chọn tên file khác.";
        public const string RestoreOverwriteConfirmMessage = "File đã tồn tại, bạn có muốn ghi đè không?";

        private readonly DatabaseService _databaseService;
        private readonly DatabaseBackupRepository _backupRepo;

        public DatabaseMaintenanceService()
            : this(new DatabaseService(), new DatabaseBackupRepository())
        {
        }

        public DatabaseMaintenanceService(DatabaseService databaseService, DatabaseBackupRepository backupRepo)
        {
            _databaseService = databaseService ?? new DatabaseService();
            _backupRepo = backupRepo ?? new DatabaseBackupRepository();
        }

        /// <summary>Tự thêm đuôi tệp (.fdb hoặc .gbk) nếu người dùng gõ thiếu.</summary>
        public static string EnsureExtension(string path, string extension)
        {
            if (string.IsNullOrWhiteSpace(path))
                return "";
            string trimmed = path.Trim();
            if (string.IsNullOrEmpty(extension))
                return trimmed;
            string dotExt = extension.StartsWith(".", StringComparison.Ordinal) ? extension : "." + extension;
            if (!trimmed.EndsWith(dotExt, StringComparison.OrdinalIgnoreCase))
                trimmed += dotExt;
            return trimmed;
        }

        /// <summary>So sánh hai đường dẫn tuyệt đối không phân biệt hoa thường.</summary>
        public static bool PathsEqual(string pathA, string pathB)
        {
            if (string.IsNullOrWhiteSpace(pathA) || string.IsNullOrWhiteSpace(pathB))
                return false;
            try
            {
                string fullA = Path.GetFullPath(pathA.Trim()).TrimEnd('\\', '/');
                string fullB = Path.GetFullPath(pathB.Trim()).TrimEnd('\\', '/');
                return string.Equals(fullA, fullB, StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (PathTooLongException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
        }

        /// <summary>Trả về thư mục khởi đầu nếu tồn tại; ngược lại rỗng để hộp thoại dùng mặc định Windows.</summary>
        public static string ResolveInitialDirectory(string preferred)
        {
            return !string.IsNullOrWhiteSpace(preferred) && Directory.Exists(preferred) ? preferred : "";
        }

        /// <summary>Rút gọn lỗi Firebird/IO thành chuỗi ngắn dễ đọc (một dòng).</summary>
        public static string ShortErrorMessage(string prefix, Exception ex)
        {
            Exception actual = UnwrapException(ex);
            string detail = actual != null ? (actual.Message ?? "") : "";
            string firstLine = "";
            if (!string.IsNullOrWhiteSpace(detail))
            {
                string[] lines = detail.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lines.Length; i++)
                {
                    string candidate = lines[i].Trim();
                    if (candidate.Length > 0)
                    {
                        firstLine = candidate;
                        break;
                    }
                }
            }
            if (firstLine.Length > 180)
                firstLine = firstLine.Substring(0, 177) + "...";
            if (string.IsNullOrEmpty(firstLine))
                return prefix + ".";
            return prefix + ": " + firstLine;
        }

        /// <summary>Tạo mới CSDL từ TEMPLATE.FDB (không ghi đè tệp đã có, không đổi kết nối hiện tại).</summary>
        public DatabaseOperationResult CreateNewDatabase(string rawTargetPath)
        {
            string target = EnsureExtension(rawTargetPath, ".fdb");
            if (string.IsNullOrWhiteSpace(target))
                return DatabaseOperationResult.Fail("Chưa chọn tên tệp cơ sở dữ liệu.");

            string fullTarget;
            try
            {
                fullTarget = Path.GetFullPath(target);
            }
            catch (Exception ex)
            {
                return DatabaseOperationResult.Fail(ShortErrorMessage("Đường dẫn tệp không hợp lệ", ex));
            }

            string err = _databaseService.CreateFromTemplate(fullTarget);
            if (err != null)
                return DatabaseOperationResult.Fail(err);
            string warning = _databaseService.LastWarning;
            return DatabaseOperationResult.Ok(
                string.IsNullOrEmpty(warning) ? CreateSuccessMessage : CreateSuccessMessage + Environment.NewLine + warning,
                fullTarget);
        }

        /// <summary>Sao lưu CSDL đang mở ra tệp .gbk (hoặc đường dẫn tệp tạm chính xác khi ensureGbkExtension = false).</summary>
        public DatabaseOperationResult Backup(string sourceDatabasePath, string rawBackupPath, bool ensureGbkExtension = true)
        {
            if (string.IsNullOrWhiteSpace(sourceDatabasePath) || !File.Exists(sourceDatabasePath))
                return DatabaseOperationResult.Fail("Không tìm thấy cơ sở dữ liệu đang sử dụng để sao lưu.");

            string target = ensureGbkExtension
                ? EnsureExtension(rawBackupPath, ".gbk")
                : (rawBackupPath == null ? "" : rawBackupPath.Trim());
            if (string.IsNullOrWhiteSpace(target))
                return DatabaseOperationResult.Fail("Chưa chọn tệp đích để sao lưu.");

            string fullSource;
            string fullTarget;
            try
            {
                fullSource = Path.GetFullPath(sourceDatabasePath.Trim());
                fullTarget = Path.GetFullPath(target);
            }
            catch (Exception ex)
            {
                return DatabaseOperationResult.Fail(ShortErrorMessage("Đường dẫn tệp sao lưu không hợp lệ", ex));
            }

            string targetDir = Path.GetDirectoryName(fullTarget);
            if (string.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir))
                return DatabaseOperationResult.Fail("Không thể sao lưu: thư mục đích không tồn tại.");

            try
            {
                _backupRepo.Backup(fullSource, fullTarget);
                // Sao lưu tay thì kèm luôn file HĐĐT; sao lưu tự động (tệp tạm) gọi BackupEInvoiceCompanion sau khi đổi tên.
                string note = ensureGbkExtension ? BackupEInvoiceCompanion(fullSource, fullTarget) : null;
                return DatabaseOperationResult.Ok(WithNote(BackupSuccessMessage, note), fullTarget);
            }
            catch (Exception ex)
            {
                return DatabaseOperationResult.Fail(ShortErrorMessage("Sao lưu cơ sở dữ liệu không thành công", ex));
            }
        }

        /// <summary>
        /// Kiểm tra tệp khôi phục đích trước khi hỏi ghi đè hoặc chạy FbRestore.
        /// Trả null nếu hợp lệ (kèm đường dẫn chuẩn hóa và cờ targetAlreadyExists); ngược lại trả thông báo lỗi.
        /// </summary>
        public string ValidateRestoreTarget(
            string rawTargetPath,
            string activeDatabasePath,
            out string normalizedTargetPath,
            out bool targetAlreadyExists)
        {
            normalizedTargetPath = "";
            targetAlreadyExists = false;

            string target = EnsureExtension(rawTargetPath, ".fdb");
            if (string.IsNullOrWhiteSpace(target))
                return "Chưa chọn tệp khôi phục.";

            try
            {
                normalizedTargetPath = Path.GetFullPath(target);
            }
            catch (Exception ex)
            {
                return ShortErrorMessage("Đường dẫn tệp khôi phục không hợp lệ", ex);
            }

            if (PathsEqual(normalizedTargetPath, activeDatabasePath))
                return RestoreSameAsActiveError;

            string targetDir = Path.GetDirectoryName(normalizedTargetPath);
            if (string.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir))
                return "Không thể khôi phục: thư mục đích không tồn tại.";

            targetAlreadyExists = File.Exists(normalizedTargetPath);
            return null;
        }

        /// <summary>
        /// Khôi phục tệp .gbk ra tệp .fdb.
        /// Chặn đích trùng CSDL đang mở; nếu tạo mới mà lỗi thì xóa tệp đích dở dang.
        /// </summary>
        public DatabaseOperationResult Restore(
            string rawBackupPath,
            string rawTargetPath,
            string activeDatabasePath,
            bool allowOverwrite)
        {
            if (string.IsNullOrWhiteSpace(rawBackupPath))
                return DatabaseOperationResult.Fail("Chưa chọn tệp sao lưu.");

            string fullBackup;
            try
            {
                fullBackup = Path.GetFullPath(rawBackupPath.Trim());
            }
            catch (Exception ex)
            {
                return DatabaseOperationResult.Fail(ShortErrorMessage("Đường dẫn tệp sao lưu không hợp lệ", ex));
            }

            if (!File.Exists(fullBackup))
                return DatabaseOperationResult.Fail("Không tìm thấy tệp sao lưu đã chọn.");

            string fullTarget;
            bool targetExistedBefore;
            string validationError = ValidateRestoreTarget(rawTargetPath, activeDatabasePath, out fullTarget, out targetExistedBefore);
            if (validationError != null)
                return DatabaseOperationResult.Fail(validationError);

            if (targetExistedBefore && !allowOverwrite)
                return DatabaseOperationResult.Fail(RestoreOverwriteConfirmMessage);

            try
            {
                _backupRepo.Restore(fullBackup, fullTarget, targetExistedBefore);
                string note = AppFoodBackupCompanion.Join(
                    AppFoodBackupCompanion.Join(
                        EInvoiceBackupCompanion.Restore(_backupRepo, fullBackup, fullTarget),
                        AppFoodBackupCompanion.Restore(_backupRepo, fullBackup, fullTarget)),
                    KitchenStationBackupCompanion.Restore(_backupRepo, fullBackup, fullTarget));
                return DatabaseOperationResult.Ok(WithNote(RestoreSuccessMessage, note), fullTarget);
            }
            catch (Exception ex)
            {
                // Chỉ xóa tệp đích dở dang nếu chính lần khôi phục này tạo mới; nếu đã chọn ghi đè thì tệp đích cũ được giữ nguyên.
                if (!targetExistedBefore)
                    TryDeletePartialFile(fullTarget);
                return DatabaseOperationResult.Fail(ShortErrorMessage("Khôi phục cơ sở dữ liệu không thành công", ex));
            }
        }

        /// <summary>Sao lưu các file kèm (HĐĐT, AppFood, Trạm chế biến) theo bản sao lưu chính đã có tên cuối (dùng cho sao lưu tự động).</summary>
        public string BackupEInvoiceCompanion(string sourceDatabasePath, string mainBackupPath)
        {
            return AppFoodBackupCompanion.Join(
                AppFoodBackupCompanion.Join(
                    EInvoiceBackupCompanion.Backup(_backupRepo, sourceDatabasePath, mainBackupPath),
                    AppFoodBackupCompanion.Backup(_backupRepo, sourceDatabasePath, mainBackupPath)),
                KitchenStationBackupCompanion.Backup(_backupRepo, sourceDatabasePath, mainBackupPath));
        }

        private static string WithNote(string message, string note)
        {
            return string.IsNullOrEmpty(note) ? message : message + Environment.NewLine + note;
        }

        private static Exception UnwrapException(Exception ex)
        {
            Exception cur = ex;
            var agg = cur as AggregateException;
            if (agg != null)
            {
                AggregateException flat = agg.Flatten();
                if (flat.InnerExceptions.Count > 0)
                    cur = flat.InnerExceptions[0];
            }
            return cur;
        }

        private static void TryDeletePartialFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return;
            for (int i = 0; i < 10; i++)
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
                    Thread.Sleep(100);
                }
                catch (UnauthorizedAccessException)
                {
                    return;
                }
            }
        }
    }
}
