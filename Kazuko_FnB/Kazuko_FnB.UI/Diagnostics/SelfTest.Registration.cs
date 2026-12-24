using System;
using System.Collections.Generic;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>Luật khai báo và nhắc hạn (docs/specs/theo-kivaro/nghiep-vu.md §6, giao-dien.md §5).</summary>
    public static partial class SelfTest
    {
        private static void RegistrationTests()
        {
            var ok = RegistrationRules.Normalize(new Dictionary<string, string>
            {
                { "tax", " 0300588569-001 " }, { "shop", " Quán A " }, { "address", "10 Tân Trào" },
                { "province", "TP. Hồ Chí Minh" }, { "phone", "0900 000.123" }, { "name", "Quầy chính" }
            });
            Check("Khai báo: chuẩn hóa mã số thuế và điện thoại, đủ ô thì gửi được",
                ok["tax"] == "0300588569001" && ok["shop"] == "Quán A" && ok["phone"] == "0900000123"
                && RegistrationRules.Validate(ok) == null);

            Check("Khai báo: chặn đúng ô sai",
                BadField(ok, "tax", "123") == "tax" && BadField(ok, "tax", "03005885690") == "tax"
                && BadField(ok, "shop", "") == "shop" && BadField(ok, "address", "") == "address"
                && BadField(ok, "province", "Sài Gòn") == "province" && BadField(ok, "phone", "900000123") == "phone"
                && BadField(ok, "phone", "01234567") == "phone" && BadField(ok, "email", new string('a', 81)) == "email");

            string address, province;
            RegistrationRules.SplitAddress("10 Tân Trào, Phường Tân Mỹ, TP Hồ Chí Minh, Việt Nam", out address, out province);
            bool split = address == "10 Tân Trào, Phường Tân Mỹ" && province == "TP. Hồ Chí Minh";
            RegistrationRules.SplitAddress("Số 1, Tỉnh Bình Dương", out address, out province);
            Check("Khai báo: tách tỉnh từ địa chỉ, tỉnh lạ thì để trống",
                split && address == "Số 1, Tỉnh Bình Dương" && province == ""
                && RegistrationRules.MatchProvince("Tỉnh Thanh Hoá") == "Thanh Hóa"
                && RegistrationRules.MatchProvince("Thành phố Huế") == "Huế" && RegistrationRules.Provinces.Length == 34);

            DateTime today = new DateTime(2026, 12, 24);
            Func<int, KeyInfo> key = days => new KeyInfo { Valid = true, ExpiresUtc = today.AddDays(days).AddHours(12).ToUniversalTime() };
            Check("Nhắc hạn: 8 ngày chưa nhắc, 7 ngày và hôm cuối có nhắc",
                LicenseExpiry.Notice(key(8), today) == null && LicenseExpiry.Notice(key(7), today) != null
                && LicenseExpiry.Notice(key(0), today).StartsWith("Hôm nay", StringComparison.Ordinal)
                && LicenseExpiry.Notice(new KeyInfo(), today) == null);
        }

        private static void ShopInfoTests()
        {
            Check("Đổ cấu hình: chỉ đè ô trống hoặc chữ mẫu",
                ShopInfoFiller.IsReplaceable("CompanyName", " ") && ShopInfoFiller.IsReplaceable("CompanyName", "(TÊN CÔNG TY)")
                && !ShopInfoFiller.IsReplaceable("CompanyName", "Quán A") && !ShopInfoFiller.IsReplaceable("CompanyPhone", "(TÊN CÔNG TY)"));
        }

        private static string BadField(IDictionary<string, string> good, string field, string value)
        {
            var d = new Dictionary<string, string>(good);
            d[field] = value;
            RegistrationError e = RegistrationRules.Validate(d);
            return e == null ? "" : e.Field;
        }
    }
}
