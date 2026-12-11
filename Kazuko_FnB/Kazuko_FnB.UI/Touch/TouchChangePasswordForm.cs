using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Đổi mật khẩu bản cảm ứng (docs/specs/pos-cam-ung/man-dot-2.md §2).</summary>
    internal sealed class TouchChangePasswordForm : TouchFormShell
    {
        private readonly UserSession _session;
        private readonly TextBox _old;
        private readonly TextBox _new;
        private readonly TextBox _again;

        public TouchChangePasswordForm(UserSession session)
            : base("ĐỔI MẬT KHẨU CHO TÀI KHOẢN: " + (session.UserName ?? "").ToUpper(), true)
        {
            _session = session;
            AddMessage("Để thay đổi mật khẩu, mời bạn nhập mật khẩu cũ");
            _old = AddField("MẬT KHẨU CŨ:", true);
            _new = AddField("MẬT KHẨU MỚI:", true);
            _again = AddField("NHẬP LẠI:", true);
            AddButton("HỦY BỎ", TouchPalette.NumpadCancelBack, Close);
            AddButton("ĐỒNG Ý", TouchPalette.NumpadOkBack, Save);
            FinishBuild();
        }

        private void Save()
        {
            switch (PasswordChangeAction.TryChange(this, _session, _old.Text, _new.Text, _again.Text))
            {
                case PasswordChangeResult.Done:
                    DialogResult = DialogResult.OK;
                    Close();
                    break;
                case PasswordChangeResult.FocusOld:
                    FocusField(_old);
                    break;
                case PasswordChangeResult.FocusNew:
                    FocusField(_new);
                    break;
                case PasswordChangeResult.FocusAgain:
                    FocusField(_again);
                    break;
            }
        }
    }
}
