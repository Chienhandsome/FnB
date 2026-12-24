using System;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Tên hiển thị ở cột trái tab Báo cáo: chữ thường dễ đọc thay cho IN HOA trong SREPORT. Chỉ đổi cách hiện,
    /// không đổi dữ liệu; tên đã có chữ thường (người dùng tự đặt) giữ nguyên.
    /// </summary>
    internal static class ReportDisplayName
    {
        private const string GroupPrefix = "Báo cáo ";
        private static readonly string[] Acronyms = { "NVKD", "VAT" };
        private static readonly CultureInfo Vietnamese = AppCulture.Vi;

        public static string Report(string name)
        {
            if (string.IsNullOrEmpty(name) || name != name.ToUpper(Vietnamese))
                return name ?? "";
            string s = name.ToLower(Vietnamese).Replace("hsd", "hạn sử dụng");
            foreach (string a in Acronyms)
                s = s.Replace(a.ToLower(Vietnamese), a);
            return Capitalize(s);
        }

        /// <summary>Tên nhóm: bỏ thêm chữ "Báo cáo" lặp lại ở đầu.</summary>
        public static string Folder(string name)
        {
            string s = Report(name);
            return s.StartsWith(GroupPrefix, StringComparison.Ordinal) && s.Length > GroupPrefix.Length
                ? Capitalize(s.Substring(GroupPrefix.Length))
                : s;
        }

        private static string Capitalize(string s)
        {
            return s.Length == 0 ? s : char.ToUpper(s[0], Vietnamese) + s.Substring(1);
        }
    }
}
