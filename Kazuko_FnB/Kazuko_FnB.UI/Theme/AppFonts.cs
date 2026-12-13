using System.Drawing;

namespace Kazuko_FnB.Theme
{
    /// <summary>
    /// Font chung của app (spec style-v8 V8-8): chữ thân dùng Segoe UI Semibold (đậm hơn Segoe UI thường, có sẵn trên Windows),
    /// chữ đậm dùng Segoe UI Bold. Màn hình không gọi new Font("Segoe UI", …) trực tiếp mà gọi các hàm ở đây.
    /// Mẫu in (Printing/), POS cảm ứng (Touch/) và Diagnostics/ không dùng lớp này.
    /// </summary>
    public static class AppFonts
    {
        public const string BodyFamily = "Segoe UI Semibold";
        public const string PlainFamily = "Segoe UI";

        /// <summary>Chữ thân (nhãn, ô nhập, lưới, nút, menu).</summary>
        public static Font Body(float size)
        {
            return new Font(BodyFamily, size);
        }

        /// <summary>Chữ đậm (tiêu đề, số tiền nổi bật, nút Xóa).</summary>
        public static Font Bold(float size)
        {
            return new Font(PlainFamily, size, FontStyle.Bold);
        }

        /// <summary>Chữ mảnh, chỉ cho chữ phụ cần nhẹ hơn chữ thân.</summary>
        public static Font Light(float size)
        {
            return new Font(PlainFamily, size);
        }
    }
}
