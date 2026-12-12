using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Hệ thống ▸ Đổi mật khẩu đăng nhập cho tài khoản đang đăng nhập.</summary>
    internal sealed class ChangePasswordDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly TextBox _old = new TextBox { UseSystemPasswordChar = true };
        private readonly TextBox _new = new TextBox { UseSystemPasswordChar = true };
        private readonly TextBox _again = new TextBox { UseSystemPasswordChar = true };

        public ChangePasswordDialog(UserSession session)
            : base("Đổi mật khẩu", "Đổi mật khẩu cho tài khoản: " + session.UserName, 520, 340)
        {
            _session = session;
            float s = Dpi;

            CancelButton = AddButton("Thoát", null, delegate { Close(); });
            AcceptButton = AddButton("Ghi dữ liệu", "primary", delegate { DoSave(); });

            var help = new Label
            {
                Text = "Để thay đổi mật khẩu, mời bạn nhập mật khẩu cũ, điền mật khẩu mới và nhắc lại mật khẩu mới một lần nữa",
                AutoSize = false,
                Left = Margin16(s), // tọa độ tuyệt đối không theo Body.Padding: tự chừa lề như các hộp khác
                Top = (int)(4 * s),
                Width = ClientSize.Width - Margin16(s) - (int)(40 * s),
                Height = (int)(48 * s),
                Tag = "muted"
            };
            Body.Controls.Add(help);
            int x = Margin16(s) + (int)(150 * s), w = ClientSize.Width - x - (int)(40 * s), y = (int)(64 * s), rowH = (int)(40 * s);
            Add("Mật khẩu cũ", _old, x, ref y, rowH, w, s);
            Add("Mật khẩu mới", _new, x, ref y, rowH, w, s);
            Add("Nhập lại", _again, x, ref y, rowH, w, s);
            Shown += delegate { _old.Focus(); };
        }

        private static int Margin16(float s)
        {
            return (int)(16 * s);
        }

        private void Add(string label, TextBox box, int x, ref int y, int rowH, int w, float s)
        {
            Body.Controls.Add(new Label { Text = label, AutoSize = false, Left = Margin16(s), Top = y, Width = x - Margin16(s) - (int)(10 * s), Height = rowH, TextAlign = ContentAlignment.MiddleLeft });
            box.SetBounds(x, y + (int)(6 * s), w, (int)(28 * s));
            Body.Controls.Add(box);
            y += rowH;
        }

        private void DoSave()
        {
            switch (PasswordChangeAction.TryChange(this, _session, _old.Text, _new.Text, _again.Text))
            {
                case PasswordChangeResult.Done:
                    DialogResult = DialogResult.OK;
                    Close();
                    break;
                case PasswordChangeResult.FocusOld:
                    FocusBox(_old);
                    break;
                case PasswordChangeResult.FocusNew:
                    FocusBox(_new);
                    break;
                case PasswordChangeResult.FocusAgain:
                    FocusBox(_again);
                    break;
            }
        }

        private static void FocusBox(TextBox box)
        {
            box.Focus();
            box.SelectAll();
        }
    }
}
