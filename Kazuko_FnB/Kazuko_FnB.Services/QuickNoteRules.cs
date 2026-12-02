using System;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Quy tắc thuần túy cho chức năng Ghi chú nhanh (docs/specs/ghi-chu-nhanh.md):
    /// định dạng chèn giờ, chèn đường kẻ ngang, kiểm tra ghi chú rỗng, điều hướng i/N và chỉ số sau khi xóa.
    /// </summary>
    public static class QuickNoteRules
    {
        /// <summary>
        /// Chuỗi chèn giờ tại con trỏ (Q3): "&lt;tên người dùng&gt; &lt;dd/MM/yyyy hh:mm tt&gt; viết: ".
        /// Dùng văn hóa máy hiện tại nếu <paramref name="culture"/> là null.
        /// </summary>
        public static string FormatTimestampInsert(string userName, DateTime timestamp, CultureInfo culture = null)
        {
            CultureInfo c = culture ?? CultureInfo.CurrentCulture;
            string user = (userName ?? "").Trim();
            string timeText = timestamp.ToString("dd/MM/yyyy hh:mm tt", c);
            return string.IsNullOrEmpty(user)
                ? timeText + " viết: "
                : user + " " + timeText + " viết: ";
        }

        /// <summary>Tạo đoạn chèn đường kẻ ngang trên một dòng riêng tại vị trí con trỏ.</summary>
        public static string BuildHorizontalRuleInsert(string textBeforeCaret)
        {
            bool needLeadingNewline = !string.IsNullOrEmpty(textBeforeCaret)
                && !textBeforeCaret.EndsWith("\n", StringComparison.Ordinal)
                && !textBeforeCaret.EndsWith("\r", StringComparison.Ordinal);
            return (needLeadingNewline ? "\n" : "") + QuickNoteConstants.HorizontalRule + "\n";
        }

        /// <summary>Ghi chú coi là rỗng khi văn bản sau khi bỏ khoảng trắng bị rỗng và không có định dạng danh sách.</summary>
        public static bool IsNoteEmpty(string plainText, bool hasListFormat)
        {
            if (hasListFormat)
                return false;
            return string.IsNullOrWhiteSpace(plainText);
        }

        /// <summary>Kiểm tra chuỗi RTF có chứa định dạng danh sách gạch đầu dòng hay không.</summary>
        public static bool ContainsBulletRtf(string rtf)
        {
            if (string.IsNullOrEmpty(rtf))
                return false;
            return rtf.IndexOf("\\pnlvlblt", StringComparison.Ordinal) >= 0
                || rtf.IndexOf("\\pntext", StringComparison.Ordinal) >= 0;
        }

        /// <summary>Nhãn "i/N" hiển thị trên thanh công cụ (chỉ số 1-based).</summary>
        public static string FormatPageIndicator(int zeroBasedIndex, int totalCount)
        {
            if (totalCount <= 0 || zeroBasedIndex < 0)
                return "0/0";
            return (zeroBasedIndex + 1) + "/" + totalCount;
        }

        /// <summary>Mũi tên "trước" chỉ bật khi không đứng ở ghi chú đầu.</summary>
        public static bool CanGoPrevious(int zeroBasedIndex)
        {
            return zeroBasedIndex > 0;
        }

        /// <summary>
        /// Mũi tên "sau": luôn bật khi chưa ở ghi chú cuối; khi ở ghi chú cuối chỉ bật nếu ghi chú đó không rỗng (Q1).
        /// </summary>
        public static bool CanGoNext(int zeroBasedIndex, int totalCount, bool currentIsEmpty)
        {
            if (totalCount <= 0 || zeroBasedIndex < 0)
                return false;
            if (zeroBasedIndex < totalCount - 1)
                return true;
            return !currentIsEmpty;
        }

        /// <summary>Chỉ số ghi chú kế tiếp sau khi xóa: nếu xóa ghi chú cuối thì lùi về ghi chú còn lại gần nhất.</summary>
        public static int IndexAfterDelete(int deletedIndex, int remainingCount)
        {
            if (remainingCount <= 0)
                return -1;
            if (deletedIndex < 0)
                return 0;
            return deletedIndex >= remainingCount ? remainingCount - 1 : deletedIndex;
        }
    }
}
