using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Kazuko_FnB.Services
{
    /// <summary>Thông tin đọc từ mã QR trên CCCD gắn chip (quet-cccd-nhan-vien.md §1).</summary>
    public sealed class IdCardQrInfo
    {
        public string Number { get; set; }
        public string FullName { get; set; }
        public DateTime BirthDate { get; set; }
        /// <summary>1 nam, 0 nữ, null không rõ.</summary>
        public int? Gender { get; set; }
        public string Address { get; set; }
        public DateTime IssueDate { get; set; }
    }

    /// <summary>
    /// Đọc chuỗi QR CCCD: "SốCCCD|SốCMNDcũ|Họ tên|NgàySinh ddMMyyyy|Giới tính|Địa chỉ|NgàyCấp ddMMyyyy"
    /// (7 trường, CMND cũ có thể rỗng). Không ghi chuỗi ra log (§3).
    /// </summary>
    public static class IdCardQrParser
    {
        public const string InvalidMessage = "Mã QR không phải CCCD";
        public const string InvalidNumberMessage = "Số CCCD phải có 12 chữ số";

        private static readonly Regex Number12 = new Regex(@"^\d{12}$", RegexOptions.CultureInvariant);

        /// <summary>Số CCCD rỗng hoặc đúng 12 chữ số (sau khi cắt khoảng trắng).</summary>
        public static bool IsValidNumber(string number)
        {
            string v = (number ?? "").Trim();
            return v.Length == 0 || Number12.IsMatch(v);
        }

        public static bool TryParse(string raw, out IdCardQrInfo info)
        {
            info = null;
            if (string.IsNullOrWhiteSpace(raw))
                return false;
            string[] parts = raw.Trim().Trim('\r', '\n').Split('|');
            if (parts.Length < 7)
                return false;

            string number = parts[0].Trim();
            if (!Number12.IsMatch(number))
                return false;
            DateTime birth, issue;
            if (!TryDate(parts[3], out birth) || !TryDate(parts[6], out issue))
                return false;
            string name = parts[2].Trim();
            if (name.Length == 0)
                return false;

            info = new IdCardQrInfo
            {
                Number = number,
                FullName = name,
                BirthDate = birth,
                Gender = ParseGender(parts[4]),
                Address = parts[5].Trim(),
                IssueDate = issue
            };
            return true;
        }

        public static int? ParseGender(string text)
        {
            string v = (text ?? "").Trim();
            if (string.Equals(v, "Nam", StringComparison.OrdinalIgnoreCase))
                return 1;
            if (string.Equals(v, "Nữ", StringComparison.OrdinalIgnoreCase) || string.Equals(v, "Nu", StringComparison.OrdinalIgnoreCase))
                return 0;
            return null;
        }

        private static bool TryDate(string text, out DateTime value)
        {
            return DateTime.TryParseExact((text ?? "").Trim(), "ddMMyyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out value);
        }
    }
}
