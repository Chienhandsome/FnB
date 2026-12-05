using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp nhập mật khẩu giảm đồ (docs/specs/mat-khau-giam-do/giao-dien.md §1): ô che ký tự và bàn phím số cảm ứng.
    /// Sai thì báo, xóa ô và giữ hộp mở.
    /// </summary>
    internal sealed class ReducePasswordDialog : ThemedDialog
    {
        private const string DialogTitle = "Xác nhận quyền";
        private const string Prompt = "Mời bạn nhập mật khẩu để tiếp tục";
        private const string Backspace = "⌫";
        private const string ClearAll = "Xóa hết";

        /// <summary>Selftest/script: trả lời thay người dùng, null = bấm Thoát.</summary>
        internal static Func<string> AnswerForTest { get; set; }

        private readonly InputBox _input = new InputBox { IsPassword = true };

        private ReducePasswordDialog(string subtitle)
            : base(DialogTitle, subtitle, 360, 200)
        {
            float s = Dpi;
            CancelButton = AddButton("Thoát", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            AcceptButton = AddButton("Chấp nhận", "primary", delegate { TryAccept(); });
            FitBody(360, 306);

            var label = new Label { Text = Prompt, AutoSize = true, Location = new Point((int)(24 * s), (int)(14 * s)) };
            _input.SetBounds((int)(24 * s), (int)(40 * s), (int)(312 * s), (int)(40 * s));
            _input.TabIndex = 0;
            Body.Padding = new Padding(0);
            Body.Controls.Add(label);
            Body.Controls.Add(_input);
            BuildKeypad(s);
            Shown += delegate { FocusInput(); };
        }

        internal InputBox InputForTest { get { return _input; } }

        private void BuildKeypad(float s)
        {
            string[] keys = { "7", "8", "9", "4", "5", "6", "1", "2", "3", Backspace, "0", ClearAll };
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                var button = new FlatButton { Text = key, TabStop = false, Radius = (int)(7 * s) };
                button.SetBounds((int)((24 + (i % 3) * 106) * s), (int)((92 + (i / 3) * 52) * s), (int)(100 * s), (int)(46 * s));
                button.Click += delegate { Press(key); };
                Body.Controls.Add(button);
            }
        }

        private void Press(string key)
        {
            TextBox box = _input.Inner;
            if (key == ClearAll)
            {
                box.Clear();
            }
            else if (key == Backspace)
            {
                if (box.SelectionLength == 0 && box.SelectionStart > 0)
                    box.Select(box.SelectionStart - 1, 1);
                box.SelectedText = "";
            }
            else
            {
                box.SelectedText = key;
            }
            FocusInput();
        }

        // Trả tiêu điểm về ô nhập (giữ vị trí con trỏ) để Enter luôn là Chấp nhận.
        private void FocusInput()
        {
            TextBox box = _input.Inner;
            int start = box.SelectionStart;
            ActiveControl = _input;
            box.Focus();
            box.Select(start, 0);
        }

        private void TryAccept()
        {
            if (TableService.IsReducePasswordAccepted(_input.Text))
            {
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            Msg.Warning(this, ServiceOrderConstants.WrongReducePassword);
            _input.Inner.Clear();
            FocusInput();
        }

        /// <summary>
        /// Hỏi mật khẩu nếu cấu hình bật. True = làm tiếp (password null khi không phải hỏi);
        /// false = người dùng thoát hoặc câu trả lời thay (khi kiểm thử) sai, lúc đó warn được gọi.
        /// </summary>
        public static bool TryObtain(IWin32Window owner, string subtitle, bool suppressPopup, Action<string> warn, out string password)
        {
            password = null;
            if (!TableService.RequiresReducePassword)
                return true;
            if (AnswerForTest != null)
            {
                string answer = AnswerForTest();
                if (answer == null)
                    return false;
                if (!TableService.IsReducePasswordAccepted(answer))
                {
                    warn(ServiceOrderConstants.WrongReducePassword);
                    return false;
                }
                password = answer;
                return true;
            }
            if (suppressPopup)
                return false;
            using (var dialog = new ReducePasswordDialog(subtitle))
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK)
                    return false;
                password = dialog._input.Text;
                return true;
            }
        }

        /// <summary>Chỉ dùng cho --render-screen.</summary>
        internal static ReducePasswordDialog CreateForPreview()
        {
            return new ReducePasswordDialog("Xóa món: Trà đào cam sả");
        }
    }
}
