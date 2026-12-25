using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Điều phối chức năng "Xóa dữ liệu" (docs/specs/xoa-du-lieu.md §7):
    /// kiểm quyền admin &amp; mật khẩu đăng nhập tại tầng Services/Data, đếm số bản ghi từng mục,
    /// bắt buộc sao lưu bằng DatabaseMaintenanceService (lỗi thì dừng, không đổi DB),
    /// xóa trong MỘT giao dịch và ghi 1 dòng lưu vết sau khi xóa.
    /// </summary>
    public sealed class DataWipeService
    {
        private readonly UserSession _session;
        private readonly DataWipeRepository _repo;
        private readonly DatabaseMaintenanceService _maintenance;
        private readonly Func<string, string, DatabaseOperationResult> _backupExecutor;
        private readonly string _appBaseDirectory;

        public DataWipeService(UserSession session)
            : this(session, null, null, null)
        {
        }

        public DataWipeService(
            UserSession session,
            DatabaseMaintenanceService maintenance,
            Func<string, string, DatabaseOperationResult> backupExecutor,
            string appBaseDirectory = null)
        {
            _session = session;
            _maintenance = maintenance ?? new DatabaseMaintenanceService();
            _backupExecutor = backupExecutor ?? ((src, dst) => _maintenance.Backup(src, dst, true));
            _appBaseDirectory = string.IsNullOrWhiteSpace(appBaseDirectory)
                ? AppPaths.DefaultRoot
                : appBaseDirectory.Trim();
            if (_session != null && !string.IsNullOrWhiteSpace(_session.DatabasePath))
                _repo = new DataWipeRepository(_session.DatabasePath);
        }

        /// <summary>Chỉ tài khoản quản trị mới được sử dụng chức năng này.</summary>
        public bool CanRun
        {
            get { return _session != null && _session.IsAdmin && !string.IsNullOrWhiteSpace(_session.DatabasePath); }
        }

        /// <summary>Xác định đường dẫn tệp sao lưu .gbk trước khi xóa (ưu tiên đường dẫn chỉ định, mặc định thư mục sao lưu).</summary>
        public string ResolveBackupPath(string explicitBackupPath, DateTime now)
        {
            if (!string.IsNullOrWhiteSpace(explicitBackupPath))
                return DatabaseMaintenanceService.EnsureExtension(explicitBackupPath, ".gbk");

            bool isDefaultDir;
            string dir = AutoBackupService.ResolveBackupDirectory(SystemConfig.DuongDanSaoLuu, _appBaseDirectory, out isDefaultDir);
            return Path.Combine(dir, DataWipeRules.BuildBackupFileName(now));
        }

        /// <summary>
        /// Kiểm quyền admin, xác thực mật khẩu người đang đăng nhập và đếm số bản ghi từng mục trước khi hỏi xác nhận.
        /// Không thay đổi dữ liệu và không sao lưu ở bước này.
        /// </summary>
        public DataWipePreviewResult Preview(DataWipeRequest request)
        {
            bool unauthorized;
            string err = SharedShop.ServerOnly(_session);
            if (err != null)
                unauthorized = false;
            else
                err = DataWipeRules.ValidateRequest(_session, request, out unauthorized);
            if (err != null)
            {
                return new DataWipePreviewResult
                {
                    Ok = false,
                    ErrorMessage = err,
                    IsUnauthorized = unauthorized
                };
            }

            bool wrongPwd;
            UserRecord currentUser;
            err = VerifyAdminAndPassword(request.Password, out unauthorized, out wrongPwd, out currentUser);
            if (err != null)
            {
                return new DataWipePreviewResult
                {
                    Ok = false,
                    ErrorMessage = err,
                    IsUnauthorized = unauthorized,
                    IsWrongPassword = wrongPwd
                };
            }

            List<DataWipeTarget> targets = DataWipeRules.NormalizeTargets(request.Targets);
            try
            {
                List<DataWipeItemCount> counts = _repo.CountTargets(targets, request.CutoffDate, request.DeleteAll);
                int totalParent = 0;
                int totalChild = 0;
                for (int i = 0; i < counts.Count; i++)
                {
                    totalParent += counts[i].ParentCount;
                    totalChild += counts[i].ChildCount;
                }
                return new DataWipePreviewResult
                {
                    Ok = true,
                    Counts = counts,
                    TotalParentRows = totalParent,
                    TotalChildRows = totalChild
                };
            }
            catch (DataAccessException ex)
            {
                return new DataWipePreviewResult
                {
                    Ok = false,
                    ErrorMessage = "Không đếm được dữ liệu cần xóa: " + UserError.Text(ex)
                };
            }
        }

        /// <summary>
        /// Thực hiện đầy đủ thứ tự bắt buộc: kiểm quyền admin, kiểm mật khẩu đăng nhập, sao lưu CSDL
        /// (lỗi thì dừng ngay), xóa toàn bộ mục đã chọn trong MỘT giao dịch và ghi lưu vết sau khi xóa.
        /// </summary>
        public DataWipeResult Execute(DataWipeRequest request, Action<string> onProgress = null)
        {
            bool unauthorized;
            string err = SharedShop.ServerOnly(_session);
            if (err != null)
                unauthorized = false;
            else
                err = DataWipeRules.ValidateRequest(_session, request, out unauthorized);
            if (err != null)
            {
                return new DataWipeResult
                {
                    Ok = false,
                    Message = err,
                    IsUnauthorized = unauthorized
                };
            }

            bool wrongPwd;
            UserRecord currentUser;
            err = VerifyAdminAndPassword(request.Password, out unauthorized, out wrongPwd, out currentUser);
            if (err != null)
            {
                return new DataWipeResult
                {
                    Ok = false,
                    Message = err,
                    IsUnauthorized = unauthorized,
                    IsWrongPassword = wrongPwd
                };
            }

            bool hasExplicitBackup = !string.IsNullOrWhiteSpace(request.BackupFilePath);
            string backupPath;
            try
            {
                backupPath = Path.GetFullPath(ResolveBackupPath(request.BackupFilePath, DateTime.Now));
                string backupDir = Path.GetDirectoryName(backupPath);
                if (!string.IsNullOrEmpty(backupDir) && !Directory.Exists(backupDir))
                {
                    bool isDefaultDir;
                    string configuredDir = Path.GetFullPath(
                        AutoBackupService.ResolveBackupDirectory(SystemConfig.DuongDanSaoLuu, _appBaseDirectory, out isDefaultDir));
                    if (!hasExplicitBackup || DatabaseMaintenanceService.PathsEqual(backupDir, configuredDir))
                        AppPaths.EnsureDirectory(backupDir);
                }
            }
            catch (Exception ex)
            {
                return new DataWipeResult
                {
                    Ok = false,
                    BackupFailed = true,
                    Message = DatabaseMaintenanceService.ShortErrorMessage("Không chuẩn bị được thư mục sao lưu trước khi xóa", ex)
                };
            }

            if (onProgress != null)
                onProgress("Đang sao lưu cơ sở dữ liệu trước khi xóa...");

            DatabaseOperationResult backupResult;
            try
            {
                backupResult = _backupExecutor(_session.DatabasePath, backupPath);
            }
            catch (Exception ex)
            {
                backupResult = DatabaseOperationResult.Fail(
                    DatabaseMaintenanceService.ShortErrorMessage("Sao lưu cơ sở dữ liệu không thành công", ex));
            }

            if (backupResult == null || !backupResult.Success)
            {
                string bakErr = backupResult != null && !string.IsNullOrWhiteSpace(backupResult.Message)
                    ? backupResult.Message
                    : "Sao lưu cơ sở dữ liệu không thành công.";
                return new DataWipeResult
                {
                    Ok = false,
                    BackupFailed = true,
                    Message = bakErr + Environment.NewLine + "Đã hủy thao tác xóa, không có dữ liệu nào bị thay đổi."
                };
            }

            string finalBackupPath = !string.IsNullOrWhiteSpace(backupResult.OutputPath)
                ? backupResult.OutputPath
                : backupPath;

            if (onProgress != null)
                onProgress("Đang xóa dữ liệu đã chọn...");

            List<DataWipeTarget> targets = DataWipeRules.NormalizeTargets(request.Targets);
            ClientPause pause = null;
            try
            {
                pause = ClientPause.Begin(_session.DatabasePath, onProgress);
                List<DataWipeItemCount> deleted = _repo.ExecuteWipe(
                    targets,
                    request.CutoffDate,
                    request.DeleteAll,
                    counts => BuildAuditEntry(currentUser, request, counts));

                int totalParent = 0;
                int totalChild = 0;
                for (int i = 0; i < deleted.Count; i++)
                {
                    totalParent += deleted[i].ParentCount;
                    totalChild += deleted[i].ChildCount;
                }

                string doneMsg = string.Format(
                    CultureInfo.InvariantCulture,
                    "Đã xóa dữ liệu xong ({0}): {1} bản ghi chính{2}.{3}Tệp sao lưu trước khi xóa: {4}",
                    DataWipeRules.FormatScope(request.CutoffDate, request.DeleteAll),
                    totalParent.ToString("#,##0", CultureInfo.InvariantCulture),
                    totalChild > 0 ? " và " + totalChild.ToString("#,##0", CultureInfo.InvariantCulture) + " dòng chi tiết" : "",
                    Environment.NewLine,
                    finalBackupPath);

                return new DataWipeResult
                {
                    Ok = true,
                    Message = doneMsg,
                    BackupFilePath = finalBackupPath,
                    DeletedCounts = deleted,
                    TotalParentDeleted = totalParent,
                    TotalChildDeleted = totalChild
                };
            }
            catch (Exception ex)
            {
                return new DataWipeResult
                {
                    Ok = false,
                    BackupFilePath = finalBackupPath,
                    Message = DatabaseMaintenanceService.ShortErrorMessage("Xóa dữ liệu không thành công (đã hoàn tác toàn bộ)", ex)
                };
            }
            finally
            {
                if (pause != null)
                    pause.Dispose();
            }
        }

        private string VerifyAdminAndPassword(
            string enteredPassword,
            out bool isUnauthorized,
            out bool isWrongPassword,
            out UserRecord userRecord)
        {
            isUnauthorized = false;
            isWrongPassword = false;
            userRecord = null;

            if (_repo == null || _session == null || !_session.IsAdmin)
            {
                isUnauthorized = true;
                return DataWipeRules.AdminRequiredMessage;
            }

            try
            {
                userRecord = _repo.LoadCurrentUser(_session.UserId, _session.UserName);
            }
            catch (DataAccessException ex)
            {
                return "Không kiểm tra được tài khoản đăng nhập: " + UserError.Text(ex);
            }

            if (userRecord == null || !userRecord.IsAdmin)
            {
                isUnauthorized = true;
                return DataWipeRules.AdminRequiredMessage;
            }

            if (!DataWipeRules.MatchesLoginPassword(userRecord.Password, enteredPassword))
            {
                isWrongPassword = true;
                return string.IsNullOrEmpty(enteredPassword)
                    ? DataWipeRules.EmptyPasswordMessage
                    : DataWipeRules.WrongPasswordMessage;
            }

            return null;
        }

        private ActivityLogEntry BuildAuditEntry(
            UserRecord user,
            DataWipeRequest request,
            List<DataWipeItemCount> deletedCounts)
        {
            string rawAccount = user != null && !string.IsNullOrEmpty(user.UserName)
                ? user.UserName
                : AuditText.ResolveAccount(_session);
            string account = ActivityLogger.TruncateField(rawAccount, ActivityConstants.MaxAccountLength, "TAIKHOAN");
            string funcName = ActivityLogger.TruncateField(DataWipeCatalog.FunctionName, ActivityConstants.MaxFunctionLength, "CHUCNANG");
            string userId = user != null && !string.IsNullOrEmpty(user.Id)
                ? user.Id
                : AuditText.ResolveUserId(_session);

            return new ActivityLogEntry
            {
                Time = DateTime.MinValue,
                Date = DateTime.MinValue,
                BillId = "",
                TableName = "",
                FunctionName = funcName,
                KindValue = (int)ActivityKind.Khac,
                Note = DataWipeRules.BuildAuditNote(request.CutoffDate, request.DeleteAll, deletedCounts),
                Account = account,
                Device = AuditText.Clip(Environment.MachineName),
                ItemName = "",
                Quantity = 0m,
                UnitPrice = 0m,
                Amount = 0m,
                CreatedById = userId ?? ""
            };
        }
    }
}
