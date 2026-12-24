using System.Globalization;

namespace Kazuko_FnB.Domain
{
    /// <summary>
    /// Văn hóa hiển thị chung: tiếng Việt cho ngày, so chữ, viết hoa; số theo khuôn Kivaro (12,000.5: phẩy ngăn nghìn,
    /// chấm thập phân), không phụ thuộc cài đặt vùng của Windows.
    /// </summary>
    public static class AppCulture
    {
        public static readonly CultureInfo Vi = Create(new CultureInfo("vi-VN"));

        /// <summary>Đổi dấu số của luồng hiện tại và các luồng tạo sau; ngày giờ giữ theo máy.</summary>
        public static void ApplyToProcess()
        {
            CultureInfo c = Create(CultureInfo.CurrentCulture);
            CultureInfo.CurrentCulture = c;
            CultureInfo.DefaultThreadCurrentCulture = c;
        }

        private static CultureInfo Create(CultureInfo source)
        {
            var c = (CultureInfo)source.Clone();
            NumberFormatInfo n = c.NumberFormat;
            n.NumberGroupSeparator = n.CurrencyGroupSeparator = n.PercentGroupSeparator = ",";
            n.NumberDecimalSeparator = n.CurrencyDecimalSeparator = n.PercentDecimalSeparator = ".";
            n.NumberGroupSizes = n.CurrencyGroupSizes = n.PercentGroupSizes = new[] { 3 };
            return CultureInfo.ReadOnly(c);
        }
    }
}
