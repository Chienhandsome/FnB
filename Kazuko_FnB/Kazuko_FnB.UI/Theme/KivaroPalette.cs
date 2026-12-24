using System.Drawing;

namespace Kazuko_FnB.Theme
{
    /// <summary>
    /// Màu cố định của các màn Đăng ký và Khóa, giống nhau ở mọi phần mềm Kivaro nên không theo bảng màu
    /// đang chọn (docs/specs/theo-kivaro/giao-dien.md §1, §4; ảnh mẫu Chiến gửi 24/12/2026).
    /// </summary>
    public static class KivaroPalette
    {
        public static readonly Color Brand = Color.FromArgb(133, 206, 209);
        public static readonly Color HeaderText = Color.White;
        public static readonly Color Page = Color.White;
        public static readonly Color FrameBorder = Color.FromArgb(150, 190, 192);

        public static readonly Color LabelText = Color.FromArgb(44, 74, 78);
        public static readonly Color BodyText = Color.FromArgb(70, 80, 88);
        public static readonly Color ErrorText = Color.FromArgb(184, 28, 28);
        public static readonly Color GoodText = Color.FromArgb(30, 122, 62);
        public static readonly Color WaitText = Color.FromArgb(182, 98, 28);
        public static readonly Color ReadOnlyBack = Color.FromArgb(240, 249, 250);

        public static readonly Color ButtonBack = Color.FromArgb(231, 238, 237);
        public static readonly Color ButtonBorder = Color.FromArgb(160, 178, 178);
        public static readonly Color PrimaryBack = Color.FromArgb(139, 200, 203);
        public static readonly Color PrimaryBorder = Color.FromArgb(82, 148, 152);
        public static readonly Color ButtonText = Color.FromArgb(24, 32, 36);

        public static readonly Color LockBack = Color.FromArgb(26, 22, 15);
        public static readonly Color LockReason = Color.FromArgb(240, 178, 120);
        public static readonly Color LockText = Color.White;
    }
}
