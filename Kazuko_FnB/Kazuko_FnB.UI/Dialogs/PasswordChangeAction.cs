using System;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    internal enum PasswordChangeResult
    {
        Done,
        Stay,
        FocusOld,
        FocusNew,
        FocusAgain
    }

    /// <summary>Kiểm và ghi mật khẩu mới; dùng chung cho hộp desktop và màn cảm ứng.</summary>
    internal static class PasswordChangeAction
    {
        public static PasswordChangeResult TryChange(IWin32Window owner, UserSession session, string oldText, string newText, string againText)
        {
            try
            {
                var repo = new UserAdminRepository(session.DatabasePath);
                PasswordCheck c = PasswordPolicy.Check(repo.GetPassword(session.UserId), oldText, newText, againText);
                switch (c)
                {
                    case PasswordCheck.WrongOld:
                        Msg.Warning(owner, PasswordPolicy.Message(c));
                        return PasswordChangeResult.FocusOld;
                    case PasswordCheck.Mismatch:
                        Msg.Warning(owner, PasswordPolicy.Message(c));
                        return PasswordChangeResult.FocusAgain;
                    case PasswordCheck.SameAsOld:
                        Msg.Warning(owner, PasswordPolicy.Message(c));
                        return PasswordChangeResult.FocusNew;
                    case PasswordCheck.EmptyNeedsConfirm:
                        if (!Msg.Confirm(owner, PasswordPolicy.Message(c)))
                            return PasswordChangeResult.Stay;
                        break;
                }
                repo.SetPassword(session.UserId, newText, AppSession.UserId,
                    AuditText.PasswordChangedEntries(session, session.UserId, session.UserName));
            }
            catch (DataAccessException ex)
            {
                Msg.Error(owner, "Không ghi được dữ liệu: " + UserError.Text(ex));
                return PasswordChangeResult.Stay;
            }

            // Mật khẩu ghi nhớ trên máy này (nếu có) phải theo mật khẩu mới, nếu không lần mở sau tự đăng nhập sẽ thất bại.
            try
            {
                AppSettings st = AppSettings.Load();
                if (st.RememberLogin && string.Equals(st.UserName, session.UserName, StringComparison.OrdinalIgnoreCase))
                {
                    st.SetPassword(newText);
                    st.Save();
                }
            }
            catch (Exception)
            {
                // Không lưu được cài đặt cục bộ không ảnh hưởng việc đã đổi mật khẩu.
            }
            Msg.Info(owner, "Đã đổi mật khẩu thành công.");
            return PasswordChangeResult.Done;
        }
    }
}
