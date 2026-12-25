using System;
using System.Collections.Generic;
using System.Diagnostics;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Đăng nhập theo đúng quy tắc app gốc:
    /// - Tìm SUSER theo USERNAME, phải có đúng 1 dòng, mật khẩu so trực tiếp (app gốc lưu chữ thường).
    /// - ISADMIN = 1 là admin; không phải admin thì cần quyền chức năng "Đăng nhập" (SFUNCTION.ID = '1') khác Locked.
    /// Cố ý KHÔNG làm lại "mật khẩu chủ" ẩn của app gốc. Không ghi gì vào DB.
    /// </summary>
    public sealed class LoginService
    {
        public const string LoginFunctionId = "1";

        public LoginResult Login(string databasePath, string userName, string password)
        {
            try
            {
                string blocked = ClientGate.Check(databasePath);
                if (blocked != null)
                    return Fail(LoginResultCode.DatabaseError, blocked);
                var repo = new UserRepository(databasePath);
                string typedUser = (userName ?? "").Trim();
                List<UserRecord> users = repo.FindByUserName(userName ?? "");
                if (users.Count != 1 ||
                    !string.Equals(users[0].Password ?? "", password ?? "", StringComparison.Ordinal))
                {
                    string failedUserId = users.Count == 1 ? (users[0].Id ?? "") : "";
                    TryLogLogin(databasePath, typedUser, failedUserId, AuditText.LoginWrongPassword(typedUser));
                    return Fail(LoginResultCode.WrongCredentials, "Sai tên tài khoản hoặc mật khẩu.");
                }

                UserRecord u = users[0];
                string account = !string.IsNullOrEmpty(u.UserName) ? u.UserName : typedUser;
                if (!u.IsAdmin && repo.GetFunctionMode(u.Id, LoginFunctionId) == RoleModes.Locked)
                {
                    TryLogLogin(databasePath, account, u.Id, AuditText.LoginRejected(account, "tài khoản bị khóa quyền đăng nhập"));
                    return Fail(LoginResultCode.NoLoginPermission, "Bạn không có quyền đăng nhập.");
                }

                // Cùng luật với StoreService.RefreshSessionStores (danh-muc-cua-hang/nghiep-vu.md §3).
                List<StoreRecord> stores = new StoreRepository(databasePath).LoadSessionStores(u.Id, u.IsAdmin);
                string groupName = repo.GetGroupName(u.GroupId);
                TryLogLogin(databasePath, account, u.Id, AuditText.LoginSucceeded());
                return new LoginResult
                {
                    Code = LoginResultCode.Ok,
                    Session = new UserSession
                    {
                        UserId = u.Id,
                        UserName = u.UserName,
                        DisplayName = string.IsNullOrWhiteSpace(u.Name) ? u.UserName : u.Name,
                        IsAdmin = u.IsAdmin,
                        RoleText = u.IsAdmin ? "Quản trị viên"
                            : !string.IsNullOrWhiteSpace(groupName) ? groupName : "Nhân viên",
                        DatabasePath = databasePath,
                        Stores = stores,
                        CurrentStore = stores.Count > 0 ? stores[0] : null,
                        CurrentWarehouseId = stores.Count > 0 ? stores[0].DefaultWarehouseId : null,
                        Permissions = repo.GetFunctionPermissions(u.Id, u.IsAdmin)
                    }
                };
            }
            catch (DataAccessException ex)
            {
                return Fail(LoginResultCode.DatabaseError, "Không mở được dữ liệu: " + UserError.Text(ex));
            }
        }

        private static LoginResult Fail(LoginResultCode code, string message)
        {
            return new LoginResult { Code = code, Message = message };
        }

        // Lưu vết riêng: đăng nhập chỉ đọc DB (không có transaction ghi nghiệp vụ);
        // lỗi khi ghi lưu vết không được làm hỏng đăng nhập (Q2, nghiep-vu.md §3).
        private static void TryLogLogin(string databasePath, string account, string userId, string note)
        {
            if (string.IsNullOrEmpty(databasePath))
                return;
            try
            {
                string acc = account ?? "";
                string uid = userId ?? "";
                var logger = new ActivityLogger(databasePath, acc, uid);
                logger.WriteBatch(new[]
                {
                    new ActivityLogRequest
                    {
                        FunctionName = AuditText.FuncLogin,
                        Kind = ActivityKind.Khac,
                        BillId = uid,
                        TableName = AuditText.Clip(acc),
                        Note = AuditText.Clip(note),
                        Account = acc,
                        UserId = uid,
                        Device = Environment.MachineName
                    }
                });
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("Không ghi được lưu vết đăng nhập: " + ex.Message);
            }
        }
    }
}
