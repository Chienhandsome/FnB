using System.Drawing;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Màu do người dùng chọn và lưu trong dữ liệu (số nguyên ARGB, vd. DLOAIPHONG.MAUCHU/MAUNEN), không phải màu giao diện.
    /// ARGB 0 (hoặc alpha 0) nghĩa là chưa đặt: dùng màu thay thế.
    /// </summary>
    internal static class DataColor
    {
        public static Color FromArgbOr(int argb, int fallbackArgb)
        {
            Color c = Color.FromArgb(argb);
            return argb == 0 || c.A == 0 ? Color.FromArgb(fallbackArgb) : c;
        }
    }
}
