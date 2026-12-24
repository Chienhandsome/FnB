using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Data;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Hộp thông báo thống nhất (tiêu đề như app gốc: Cảnh báo, Xác nhận, Thông báo; vẽ theo theme).</summary>
    internal static class Msg
    {
        /// <summary>Selftest bật cờ này: hộp thông báo không hiện (trả mặc định) để chạy không bị chặn; vẫn đếm số lần gọi.</summary>
        internal static bool SilentForTest = false; // chỉ selftest (bản Debug) gán
        internal static int CallsForTest;
        internal static string LastTextForTest;

        /// <summary>
        /// Điểm cắm thay thế hộp thông báo (chế độ cảm ứng gắn TouchMessageBox);
        /// null = dùng hộp desktop ThemedMessageDialog.
        /// </summary>
        internal static Func<IWin32Window, string, string, MessageBoxButtons, MessageBoxIcon, MessageBoxDefaultButton, DialogResult> CustomOpenHandler;

        public static void Warning(IWin32Window owner, string text)
        {
            CallsForTest++;
            LastTextForTest = text;
            if (SilentForTest)
                return;
            Open(owner, text, "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static void Info(IWin32Window owner, string text)
        {
            CallsForTest++;
            LastTextForTest = text;
            if (SilentForTest)
                return;
            Open(owner, text, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void Error(IWin32Window owner, string text)
        {
            CallsForTest++;
            LastTextForTest = text;
            if (SilentForTest)
                return;
            Open(owner, text, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        /// <summary>Hỏi Có/Không/Hủy (mặc định Có). Selftest im lặng trả Hủy (ở lại).</summary>
        public static DialogResult YesNoCancel(IWin32Window owner, string text)
        {
            return Show(owner, text, "Xác nhận", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button1);
        }

        /// <summary>Hỏi Yes/No (mặc định No).</summary>
        public static bool Confirm(IWin32Window owner, string text)
        {
            return Show(owner, text, "Xác nhận", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        /// <summary>
        /// Hộp tự chọn tiêu đề, bộ nút, biểu tượng, nút mặc định. Selftest im lặng trả Hủy nếu có nút Hủy,
        /// Không nếu là Có/Không, còn lại OK.
        /// </summary>
        public static DialogResult Show(IWin32Window owner, string text, string caption, MessageBoxButtons buttons,
            MessageBoxIcon icon, MessageBoxDefaultButton defaultButton)
        {
            CallsForTest++;
            LastTextForTest = text;
            if (SilentForTest)
                return buttons == MessageBoxButtons.YesNoCancel ? DialogResult.Cancel
                    : buttons == MessageBoxButtons.YesNo ? DialogResult.No : DialogResult.OK;
            return Open(owner, text, caption, buttons, icon, defaultButton);
        }

        private static DialogResult Open(IWin32Window owner, string text, string caption, MessageBoxButtons buttons,
            MessageBoxIcon icon, MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Button1)
        {
            if (buttons == MessageBoxButtons.OK && text == LicenseGate.BlockedMessage && AppSession.Current != null)
            {
                // Màn khóa đã nói lý do và có nút Đăng ký, không hiện thêm hộp báo.
                LicenseMonitor.OnServiceBlocked();
                return DialogResult.OK;
            }
            // Đã xác nhận Thoát ở màn khóa: các câu hỏi khi đóng cửa sổ tự trả lời "bỏ thay đổi", không hỏi lại từng màn.
            if (LicenseMonitor.ExitRequested)
                return buttons == MessageBoxButtons.YesNoCancel ? DialogResult.No
                    : buttons == MessageBoxButtons.YesNo ? DialogResult.Yes : DialogResult.OK;
            Func<IWin32Window, string, string, MessageBoxButtons, MessageBoxIcon, MessageBoxDefaultButton, DialogResult> handler = CustomOpenHandler;
            if (handler != null)
                return handler(owner, text, caption, buttons, icon, defaultButton);
            return ThemedMessageDialog.ShowBox(owner, text, caption, buttons, icon, defaultButton);
        }
    }
}
