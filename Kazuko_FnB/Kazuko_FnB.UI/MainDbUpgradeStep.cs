using System;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Bước nâng cấp CSDL sau khi đăng nhập, trước khi mở MainForm (nang-cap-csdl-va-du-lieu-pos-tap.md §2):
    /// CSDL còn thiếu cột mới thì tự sao lưu rồi mới thêm cột. Sao lưu lỗi thì không nâng cấp và báo
    /// (theo-kivaro/bo-cai.md §3); lần đăng nhập sau thử lại.
    /// </summary>
    internal static class MainDbUpgradeStep
    {
        internal const string BackupFailedMessage =
            "Chưa nâng cấp dữ liệu vì không sao lưu được. Phần mềm vẫn dùng được, một số ô mới tạm ẩn.";

        internal static void Run(UserSession session)
        {
            if (session == null || string.IsNullOrWhiteSpace(session.DatabasePath) || SharedShop.ServerOnly(session) != null)
                return;

            bool needs;
            try
            {
                needs = MainDbUpgrade.NeedsUpgrade(session.DatabasePath);
            }
            catch (Exception ex)
            {
                Msg.Warning(null, "Không kiểm tra được cấu trúc CSDL: " + UserError.Text(ex));
                return;
            }
            if (!needs)
                return;

            DatabaseOperationResult backup = SafetyBackup.Run(session.DatabasePath, SafetyBackup.BeforeUpgrade);
            if (!backup.Success)
            {
                Msg.Warning(null, BackupFailedMessage + Environment.NewLine + backup.Message);
                return;
            }

            MainDbUpgradeResult r;
            try
            {
                using (ClientPause.Begin(session.DatabasePath))
                    r = MainDbUpgrade.EnsureColumns(session.DatabasePath);
            }
            catch (DataAccessException ex)
            {
                Msg.Warning(null, "Chưa nâng cấp được dữ liệu. " + UserError.Text(ex));
                return;
            }
            if (!string.IsNullOrEmpty(r.ErrorMessage))
                Msg.Warning(null, r.ErrorMessage);
        }
    }
}
