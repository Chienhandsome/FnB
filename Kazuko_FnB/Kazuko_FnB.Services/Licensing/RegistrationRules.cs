using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Lỗi của một ô khai báo: tên ô (khóa gửi máy chủ) và câu hiện cho khách.</summary>
    public sealed class RegistrationError
    {
        public string Field { get; private set; }
        public string Message { get; private set; }

        public RegistrationError(string field, string message)
        {
            Field = field;
            Message = message;
        }
    }

    /// <summary>Luật của màn khai báo Kivaro (docs/specs/theo-kivaro/nghiep-vu.md §6, KV §7).</summary>
    public static class RegistrationRules
    {
        public const string Tax = "tax", Shop = "shop", Address = "address", Province = "province",
                            Phone = "phone", Contact = "contact", Email = "email", MachineName = "name";
        public const string DefaultMachineName = "Quầy chính";

        /// <summary>34 tỉnh, thành phố: gửi đúng từng chữ như KV §7.</summary>
        public static readonly string[] Provinces =
        {
            "TP. Hồ Chí Minh", "Hà Nội", "Đà Nẵng", "Hải Phòng", "Cần Thơ", "Huế", "An Giang", "Bắc Ninh", "Cà Mau",
            "Cao Bằng", "Đắk Lắk", "Điện Biên", "Đồng Nai", "Đồng Tháp", "Gia Lai", "Hà Tĩnh", "Hưng Yên", "Khánh Hòa",
            "Lai Châu", "Lạng Sơn", "Lào Cai", "Lâm Đồng", "Nghệ An", "Ninh Bình", "Phú Thọ", "Quảng Ngãi", "Quảng Ninh",
            "Quảng Trị", "Sơn La", "Tây Ninh", "Thái Nguyên", "Thanh Hóa", "Tuyên Quang", "Vĩnh Long"
        };

        public static int MaxLength(string field)
        {
            switch (field)
            {
                case Tax: return 20; // chừa chỗ cho dấu gạch, khoảng trắng; số thật kiểm ở Validate
                case Shop: return 80;
                case Address: return 160;
                case Phone: return 15;
                case Contact: return 60;
                case Email: return 80;
                case MachineName: return 40;
                default: return 100;
            }
        }

        /// <summary>Bỏ dấu gạch và khoảng trắng khách gõ trong mã số thuế.</summary>
        public static string NormalizeTax(string text)
        {
            return new string((text ?? "").Where(c => c != '-' && !char.IsWhiteSpace(c)).ToArray());
        }

        public static bool IsTaxComplete(string normalized)
        {
            string v = normalized ?? "";
            return (v.Length == 10 || v.Length == 12 || v.Length == 13) && v.All(IsDigit);
        }

        private static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        /// <summary>Chuẩn hóa điều khách gõ trước khi kiểm và gửi.</summary>
        public static Dictionary<string, string> Normalize(IDictionary<string, string> raw)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string f in new[] { Tax, Shop, Address, Province, Phone, Contact, Email, MachineName })
            {
                string v;
                raw.TryGetValue(f, out v);
                d[f] = (v ?? "").Trim();
            }
            d[Tax] = NormalizeTax(d[Tax]);
            d[Phone] = new string(d[Phone].Where(c => !char.IsWhiteSpace(c) && c != '.' && c != '-').ToArray());
            return d;
        }

        /// <summary>Lỗi đầu tiên theo thứ tự ô; null = đủ điều kiện gửi. Nhận dữ liệu đã qua <see cref="Normalize"/>.</summary>
        public static RegistrationError Validate(IDictionary<string, string> info)
        {
            if (!IsTaxComplete(info[Tax]))
                return new RegistrationError(Tax, "Mã số thuế chưa đúng, phải có 10, 12 hoặc 13 số.");
            if (info[Shop].Length == 0)
                return new RegistrationError(Shop, "Chưa nhập tên cửa hàng.");
            if (info[Address].Length == 0)
                return new RegistrationError(Address, "Chưa nhập địa chỉ.");
            if (Array.IndexOf(Provinces, info[Province]) < 0)
                return new RegistrationError(Province, "Chưa chọn tỉnh, thành phố.");
            string phone = info[Phone];
            if (phone.Length < 9 || phone.Length > 11 || phone[0] != '0' || !phone.All(IsDigit))
                return new RegistrationError(Phone, "Số điện thoại chưa đúng, phải bắt đầu bằng 0 và có 9 đến 11 số.");
            foreach (string f in new[] { Shop, Address, Contact, Email, MachineName })
            {
                if (info[f].Length > MaxLength(f))
                    return new RegistrationError(f, "Nội dung quá dài, tối đa " + MaxLength(f) + " ký tự.");
            }
            return null;
        }

        /// <summary>
        /// Tách địa chỉ tra được theo mã số thuế thành phần số nhà, đường, phường xã và tỉnh (một trong 34 tên).
        /// Không khớp tên nào thì tỉnh rỗng, địa chỉ giữ nguyên.
        /// </summary>
        public static void SplitAddress(string full, out string address, out string province)
        {
            address = (full ?? "").Trim();
            province = "";
            var parts = address.Split(',').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
            if (parts.Count > 0 && Plain(parts[parts.Count - 1]) == "viet nam")
                parts.RemoveAt(parts.Count - 1);
            if (parts.Count == 0)
                return;
            string hit = MatchProvince(parts[parts.Count - 1]);
            if (hit.Length == 0)
                return;
            province = hit;
            parts.RemoveAt(parts.Count - 1);
            address = string.Join(", ", parts);
        }

        /// <summary>Tên tỉnh đúng chữ KV từ cách viết khác (TP Hồ Chí Minh, Tỉnh Đắk Lắk, Thanh Hoá); rỗng nếu không khớp.</summary>
        public static string MatchProvince(string text)
        {
            string key = StripPrefix(Plain(text));
            foreach (string p in Provinces)
            {
                if (StripPrefix(Plain(p)) == key)
                    return p;
            }
            return "";
        }

        private static string StripPrefix(string plain)
        {
            foreach (string prefix in new[] { "thanh pho ", "tinh ", "tp. ", "tp.", "tp " })
            {
                if (plain.StartsWith(prefix, StringComparison.Ordinal))
                    return plain.Substring(prefix.Length).Trim();
            }
            return plain;
        }

        /// <summary>Chữ thường, không dấu, một khoảng trắng giữa các từ.</summary>
        private static string Plain(string text)
        {
            var sb = new StringBuilder();
            foreach (char c in (text ?? "").Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c == 'đ' ? 'd' : c);
            }
            return string.Join(" ", sb.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }
    }

    /// <summary>Nhắc hạn key (docs/specs/theo-kivaro/giao-dien.md §5): từ 7 ngày trở xuống.</summary>
    public static class LicenseExpiry
    {
        public const int NoticeDays = 7;

        /// <summary>Số ngày lịch tới ngày hết hạn (giờ máy); null nếu key không hợp lệ.</summary>
        public static int? DaysLeft(KeyInfo key, DateTime today)
        {
            if (key == null || !key.Valid || !key.ExpiresUtc.HasValue)
                return null;
            DateTime end = DateTime.SpecifyKind(key.ExpiresUtc.Value, DateTimeKind.Utc).ToLocalTime().Date;
            return Math.Max(0, (end - today.Date).Days);
        }

        /// <summary>Câu ngắn cho Trang chủ và hộp nhắc; null khi chưa tới lúc nhắc.</summary>
        public static string Notice(KeyInfo key, DateTime today)
        {
            int? days = DaysLeft(key, today);
            if (!days.HasValue || days.Value > NoticeDays)
                return null;
            string end = today.Date.AddDays(days.Value).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            return days.Value == 0
                ? "Hôm nay (" + end + ") là ngày cuối dùng " + AppBrand.Name + "."
                : AppBrand.Name + " còn " + days.Value + " ngày sử dụng, tới " + end + ".";
        }
    }
}
