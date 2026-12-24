using System;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Bước nâng cấp CSDL sau khi đăng nhập, trước khi mở MainForm (nang-cap-csdl-va-du-lieu-pos-tap.md §1 mục 2, §2):
    /// CSDL còn thiếu cột mới thì hỏi sao lưu trước; Có → mở hộp Sao lưu sẵn có; rồi thêm cột (Có hay Không đều nâng cấp).
    /// </summary>
    internal static class MainDbUpgradeStep
    {
        internal const string AskBackupMessage = "CSDL này sẽ được nâng cấp để dùng với phần mềm mới. Sao lưu trước?";

        /// <param name="beforePrompt">Gọi trước khi hiện hộp hỏi/báo (đóng cửa sổ chờ TopMost của S1 để không che hộp).</param>
        internal static void Run(UserSession session, Action beforePrompt = null)
        {
            if (session == null || string.IsNullOrWhiteSpace(session.DatabasePath))
                return;

            bool needs;
            try
            {
                needs = MainDbUpgrade.NeedsUpgrade(session.DatabasePath);
            }
            catch (Exception ex)
            {
                if (beforePrompt != null)
                    beforePrompt();
                Msg.Warning(null, "Không kiểm tra được cấu trúc CSDL: " + UserError.Text(ex));
                return;
            }
            if (!needs)
                return;
            if (beforePrompt != null)
                beforePrompt();

            if (Msg.Confirm(null, AskBackupMessage))
            {
                using (var dlg = new BackupDatabaseDialog(session))
                    dlg.ShowDialog();
            }

            MainDbUpgradeResult r = MainDbUpgrade.EnsureColumns(session.DatabasePath);
            if (!string.IsNullOrEmpty(r.ErrorMessage))
                Msg.Warning(null, r.ErrorMessage);
        }
    }
}
