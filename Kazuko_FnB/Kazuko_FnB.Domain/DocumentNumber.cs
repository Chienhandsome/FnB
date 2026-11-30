using System;
using System.Globalization;

namespace Kazuko_FnB.Domain
{
    /// <summary>Kết quả kiểm tra một mẫu số phiếu NOTEMPLATE (thuần, dùng cho hộp cấu hình và repository).</summary>
    public sealed class DocumentNumberValidation
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }
        public string InfoText { get; set; }
        public int StarCount { get; set; }
        public int MaxSequence { get; set; }
    }

    /// <summary>
    /// Mẫu số phiếu đã phân tích cho một ngày cụ thể theo thuật toán GenSoHoaDon (docs/specs/so-phieu.md B.1):
    /// thay (yyyy)/(yy)/(MM)/(dd) theo ngày phiếu; chỉ nhóm (*…*) đầu tiên là phần số (1..9 sao), nhóm sau giữ nguyên chữ.
    /// </summary>
    public sealed class DocumentNumberPattern
    {
        public string RawTemplate { get; internal set; }
        public string RawPrefix { get; internal set; }
        public string RawSuffix { get; internal set; }
        public int StarCount { get; internal set; }
        public int MaxSequence { get; internal set; }
        public bool HasYear { get; internal set; }
        public bool HasMonth { get; internal set; }
        public bool HasDay { get; internal set; }
        public DateTime Date { get; internal set; }
        public string Prefix { get; internal set; }
        public string Suffix { get; internal set; }

        /// <summary>Độ dài bắt buộc của số phiếu khớp mẫu (= độ dài mẫu sau khi thay token ngày trừ 2 ký tự ngoặc).</summary>
        public int ExpectedLength
        {
            get { return Prefix.Length + StarCount + Suffix.Length; }
        }

        /// <summary>Dòng thông tin "Có … chuỗi từ … đến …" giữ nguyên token ngày chưa thay.</summary>
        public string InfoText
        {
            get { return DocumentNumber.BuildInfoLine(RawPrefix, StarCount, RawSuffix); }
        }

        /// <summary>Dựng số phiếu từ số thứ tự (đệm 0 đủ StarCount chữ số). Ném InvalidOperationException khi vượt 10^N - 1.</summary>
        public string FormatSequence(int sequence)
        {
            if (sequence < 1 || sequence > MaxSequence)
                throw new InvalidOperationException(DocumentNumber.ExhaustedMessage(RawTemplate));
            string digits = sequence.ToString(CultureInfo.InvariantCulture).PadLeft(StarCount, '0');
            return Prefix + digits + Suffix;
        }

        /// <summary>
        /// Trích phần số thứ tự của một chuỗi khớp mẫu (đúng độ dài, đúng tiền tố, đúng hậu tố, giữa toàn chữ số 0..9).
        /// Trả -1 nếu không khớp.
        /// </summary>
        public int ExtractSequence(string value, bool ignoreCase = false)
        {
            if (string.IsNullOrEmpty(value) || value.Length != ExpectedLength)
                return -1;
            StringComparison cmp = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (Prefix.Length > 0 && !value.StartsWith(Prefix, cmp))
                return -1;
            if (Suffix.Length > 0 && !value.EndsWith(Suffix, cmp))
                return -1;

            int start = Prefix.Length;
            for (int i = 0; i < StarCount; i++)
            {
                char ch = value[start + i];
                if (ch < '0' || ch > '9')
                    return -1;
            }

            int seq;
            return int.TryParse(value.Substring(start, StarCount), NumberStyles.None, CultureInfo.InvariantCulture, out seq)
                ? seq
                : -1;
        }
    }

    /// <summary>
    /// Phân tích, kiểm tra và sinh số chứng từ theo mẫu NOTEMPLATE (docs/specs/so-phieu.md B.1–B.2).
    /// Thuần (không đụng DB) để kiểm thử được.
    /// </summary>
    public static class DocumentNumber
    {
        public const int MaxStarCount = 9;
        public const int MaxTemplateLength = 36;

        public const string MissingPlaceholderError = "Mặt nạ cần phải chứa chuỗi biến đổi (*)";
        public const string StarLengthExceededError = "(*) có độ dài tối đa là 9";
        public const string TemplateTooLongError = "Mẫu số phiếu có độ dài tối đa là 36 ký tự";
        public const string ChangeNoticeText = "Phiếu cũ giữ nguyên số, phiếu mới bắt đầu lại từ 00…01 theo mẫu mới";

        public static string ExhaustedMessage(string template)
        {
            return "Đã hết số của mẫu " + (template ?? "") + ", đổi mẫu có nhiều chữ số hơn";
        }

        /// <summary>Kiểm tra cú pháp mẫu NOTEMPLATE và trả lý do lỗi đúng chữ gốc hoặc dòng thông tin dải số.</summary>
        public static DocumentNumberValidation Validate(string template)
        {
            string rawPrefix, rawSuffix, error;
            int stars;
            if (!TrySplitRaw(template, out rawPrefix, out stars, out rawSuffix, out error))
            {
                return new DocumentNumberValidation
                {
                    IsValid = false,
                    ErrorMessage = error,
                    InfoText = "",
                    StarCount = 0,
                    MaxSequence = 0
                };
            }

            int maxSeq = MaxSequenceFor(stars);
            return new DocumentNumberValidation
            {
                IsValid = true,
                ErrorMessage = null,
                InfoText = BuildInfoLine(rawPrefix, stars, rawSuffix),
                StarCount = stars,
                MaxSequence = maxSeq
            };
        }

        /// <summary>Phân tích mẫu NOTEMPLATE theo ngày của phiếu; trả false kèm lý do khi mẫu không hợp lệ.</summary>
        public static bool TryParse(string template, DateTime date, out DocumentNumberPattern pattern, out string error)
        {
            pattern = null;
            string rawPrefix, rawSuffix;
            int stars;
            if (!TrySplitRaw(template, out rawPrefix, out stars, out rawSuffix, out error))
                return false;

            DateTime d = date.Date;
            pattern = new DocumentNumberPattern
            {
                RawTemplate = template,
                RawPrefix = rawPrefix,
                RawSuffix = rawSuffix,
                StarCount = stars,
                MaxSequence = MaxSequenceFor(stars),
                HasYear = template.IndexOf("(yy)", StringComparison.Ordinal) >= 0
                    || template.IndexOf("(yyyy)", StringComparison.Ordinal) >= 0,
                HasMonth = template.IndexOf("(MM)", StringComparison.Ordinal) >= 0,
                HasDay = template.IndexOf("(dd)", StringComparison.Ordinal) >= 0,
                Date = d,
                Prefix = ReplaceDateTokens(rawPrefix, d),
                Suffix = ReplaceDateTokens(rawSuffix, d)
            };
            error = null;
            return true;
        }

        /// <summary>Phân tích mẫu NOTEMPLATE theo ngày phiếu; ném InvalidOperationException khi mẫu sai.</summary>
        public static DocumentNumberPattern Parse(string template, DateTime date)
        {
            DocumentNumberPattern pattern;
            string error;
            if (!TryParse(template, date, out pattern, out error))
                throw new InvalidOperationException(error);
            return pattern;
        }

        /// <summary>Dòng thông tin "Có … chuỗi từ … đến …" giữ nguyên token ngày chưa thay; chuỗi rỗng nếu mẫu sai.</summary>
        public static string InfoLine(string template)
        {
            DocumentNumberValidation v = Validate(template);
            return v.IsValid ? v.InfoText : "";
        }

        /// <summary>Thay các token ngày (yyyy), (yy), (MM), (dd) theo ngày chứng từ.</summary>
        public static string ReplaceDateTokens(string text, DateTime date)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            return text
                .Replace("(yyyy)", date.ToString("yyyy", CultureInfo.InvariantCulture))
                .Replace("(yy)", date.ToString("yy", CultureInfo.InvariantCulture))
                .Replace("(MM)", date.ToString("MM", CultureInfo.InvariantCulture))
                .Replace("(dd)", date.ToString("dd", CultureInfo.InvariantCulture));
        }

        public static int MaxSequenceFor(int starCount)
        {
            if (starCount <= 0 || starCount > MaxStarCount)
                return 0;
            int max = 0;
            for (int i = 0; i < starCount; i++)
                max = max * 10 + 9;
            return max;
        }

        internal static string BuildInfoLine(string rawPrefix, int starCount, string rawSuffix)
        {
            int maxSeq = MaxSequenceFor(starCount);
            string minDigits = "1".PadLeft(starCount, '0');
            string maxDigits = new string('9', starCount);
            return string.Format(
                CultureInfo.InvariantCulture,
                "Có {0} chuỗi từ {1}{2}{3} đến {1}{4}{3}",
                maxSeq,
                rawPrefix ?? "",
                minDigits,
                rawSuffix ?? "",
                maxDigits);
        }

        /// <summary>Định dạng số từ mẫu với ngày của phiếu và số thứ tự cho trước.</summary>
        public static string Format(string template, DateTime date, int sequence)
        {
            DocumentNumberPattern pattern = Parse(template, date);
            return pattern.FormatSequence(sequence);
        }

        /// <summary>Phần cố định đứng trước nhóm (*…*) đầu tiên sau khi thay token ngày theo ngày phiếu.</summary>
        public static string LiteralPrefix(string template, DateTime date)
        {
            if (string.IsNullOrEmpty(template))
                return "";
            DocumentNumberPattern pattern;
            string ignored;
            if (TryParse(template, date, out pattern, out ignored))
                return pattern.Prefix;
            string s = ReplaceDateTokens(template, date);
            int star = s.IndexOf('*');
            if (star < 0)
                return s;
            if (star > 0 && s[star - 1] == '(')
                return s.Substring(0, star - 1);
            return s.Substring(0, star);
        }

        /// <summary>Số chữ số của nhóm (*…*) đầu tiên (0 nếu mẫu không hợp lệ).</summary>
        public static int StarCount(string template)
        {
            DocumentNumberValidation v = Validate(template);
            return v.IsValid ? v.StarCount : 0;
        }

        /// <summary>
        /// Số thứ tự ở cuối tên (phần số sau tiền tố); -1 nếu tên không khớp tiền tố hoặc không kết thúc bằng số.
        /// Giữ lại cho các selftest và chỗ gọi cũ không có hậu tố.
        /// </summary>
        public static int ExtractSequence(string name, string prefix)
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(prefix)
                || !name.StartsWith(prefix, StringComparison.Ordinal))
                return -1;
            int end = name.Length;
            int start = end;
            while (start > prefix.Length && char.IsDigit(name[start - 1]))
                start--;
            if (start == end)
                return -1;
            int seq;
            return int.TryParse(name.Substring(start, end - start), NumberStyles.None, CultureInfo.InvariantCulture, out seq) ? seq : -1;
        }

        /// <summary>Số thứ tự tiếp theo sau số lớn nhất đã dùng (1 nếu chưa có số nào khớp).</summary>
        public static int NextSequence(string[] existingNames, string prefix)
        {
            int max = 0;
            if (existingNames != null)
            {
                foreach (string n in existingNames)
                {
                    int seq = ExtractSequence(n, prefix);
                    if (seq > max)
                        max = seq;
                }
            }
            return max + 1;
        }

        private static bool TrySplitRaw(
            string template,
            out string rawPrefix,
            out int starCount,
            out string rawSuffix,
            out string error)
        {
            rawPrefix = "";
            rawSuffix = "";
            starCount = 0;

            if (string.IsNullOrEmpty(template))
            {
                error = MissingPlaceholderError;
                return false;
            }

            int openIdx = template.IndexOf("(*", StringComparison.Ordinal);
            int closeIdx = template.IndexOf("*)", StringComparison.Ordinal);
            if (openIdx < 0 || closeIdx <= openIdx)
            {
                error = MissingPlaceholderError;
                return false;
            }

            int stars = closeIdx - openIdx;
            for (int i = openIdx + 1; i <= closeIdx; i++)
            {
                if (template[i] != '*')
                {
                    error = MissingPlaceholderError;
                    return false;
                }
            }

            if (stars > MaxStarCount)
            {
                error = StarLengthExceededError;
                return false;
            }

            if (template.Length > MaxTemplateLength)
            {
                error = TemplateTooLongError;
                return false;
            }

            rawPrefix = template.Substring(0, openIdx);
            rawSuffix = template.Substring(closeIdx + 2);
            starCount = stars;
            error = null;
            return true;
        }
    }
}
