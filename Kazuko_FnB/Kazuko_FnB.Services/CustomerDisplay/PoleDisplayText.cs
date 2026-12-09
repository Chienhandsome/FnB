using System;
using System.Globalization;
using System.Text;

namespace Kazuko_FnB.Services.CustomerDisplay
{
    /// <summary>
    /// Hàm thuần chuẩn hóa chuỗi và tạo byte ghi ra cây hiển thị giá cổng COM (1 dòng và 2 dòng)
    /// đúng đặc tả docs/specs/man-hinh-phu/nghiep-vu.md §6. Không phụ thuộc SerialPort hay WinForms.
    /// </summary>
    public static class PoleDisplayText
    {
        public const int TwoLineBaudRate = 9600;
        public const int OneLineBaudRate = 2400;
        public const int TwoLineMaxFirstLineLength = 19;
        public const int OneLineWidth = 8;
        public const byte ClearScreenByte = 0x0C; // ký tự 12 (FF)
        public const byte CarriageReturnByte = 0x0D; // CR
        public const byte EscByte = 0x1B;
        public const byte AtByte = 0x40; // '@'

        /// <summary>
        /// Bỏ dấu tiếng Việt (FormD + bỏ NonSpacingMark + đ/Đ -> d/D) và chỉ giữ ASCII in được (0x20..0x7E).
        /// </summary>
        public static string RemoveDiacriticsAscii(string input)
        {
            if (string.IsNullOrEmpty(input))
                return "";

            string decomposed = input.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            for (int i = 0; i < decomposed.Length; i++)
            {
                char ch = decomposed[i];
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
                    continue;
                if (ch == 'đ') ch = 'd';
                else if (ch == 'Đ') ch = 'D';

                if (ch >= 0x20 && ch <= 0x7E)
                    sb.Append(ch);
            }
            return sb.ToString();
        }

        /// <summary>Chuẩn hóa dòng 1 cây 2 dòng: bỏ dấu, IN HOA, cắt tối đa 19 ký tự.</summary>
        public static string FormatFirstLine(string raw)
        {
            string clean = RemoveDiacriticsAscii(raw ?? "").Trim().ToUpperInvariant();
            if (clean.Length > TwoLineMaxFirstLineLength)
                clean = clean.Substring(0, TwoLineMaxFirstLineLength);
            return clean;
        }

        /// <summary>Định dạng số lượng cho dòng 2: bỏ số 0 thừa (vd 2.00 -> "2", 1.50 -> "1.5").</summary>
        public static string FormatQuantity(decimal quantity)
        {
            decimal rounded = Math.Round(quantity, 2, MidpointRounding.AwayFromZero);
            if (rounded == 0m)
                return "0";
            if (rounded == Math.Truncate(rounded))
                return rounded.ToString("0", CultureInfo.InvariantCulture);
            return rounded.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>Định dạng số tiền dấu chấm ngăn nghìn (vd 35000 -> "35.000").</summary>
        public static string FormatAmount(decimal amount)
        {
            return CustomerDisplaySnapshotBuilder.FormatVnd(amount);
        }

        /// <summary>Tạo dòng 2 khi thêm món trên cây 2 dòng: "SLxGiá=Tiền" (vd "2x35.000=70.000").</summary>
        public static string FormatItemSecondLine(decimal quantity, decimal unitPrice, decimal amount)
        {
            return FormatQuantity(quantity) + "x" + FormatAmount(unitPrice) + "=" + FormatAmount(amount);
        }

        /// <summary>
        /// Tạo mảng byte cho cây 2 dòng: ký tự 12 (xóa màn) + dòng 1 (IN HOA, ≤ 19 ký tự) + CR + dòng 2.
        /// </summary>
        public static byte[] BuildTwoLineBytes(string line1, string line2)
        {
            string l1 = FormatFirstLine(line1);
            string l2 = RemoveDiacriticsAscii(line2 ?? "").Trim();

            byte[] b1 = Encoding.ASCII.GetBytes(l1);
            byte[] b2 = Encoding.ASCII.GetBytes(l2);
            var payload = new byte[1 + b1.Length + 1 + b2.Length];
            int pos = 0;
            payload[pos++] = ClearScreenByte;
            Buffer.BlockCopy(b1, 0, payload, pos, b1.Length);
            pos += b1.Length;
            payload[pos++] = CarriageReturnByte;
            Buffer.BlockCopy(b2, 0, payload, pos, b2.Length);
            return payload;
        }

        public static byte[] BuildTwoLineItemBytes(string itemName, decimal quantity, decimal unitPrice, decimal amount)
        {
            return BuildTwoLineBytes(itemName, FormatItemSecondLine(quantity, unitPrice, amount));
        }

        public static byte[] BuildTwoLinePaymentBytes(decimal totalAmount)
        {
            return BuildTwoLineBytes("THANH TOAN", FormatAmount(totalAmount));
        }

        public static byte[] BuildTwoLineTestBytes()
        {
            return BuildTwoLineBytes("KAZUKO", FormatAmount(123456m));
        }

        /// <summary>
        /// Chuỗi 8 ký tự cho cây 1 dòng: tổng tiền dấu chấm ngăn nghìn, căn phải đủ 8 ký tự;
        /// quá 8 ký tự thì lấy 8 ký tự đầu (giữ nguyên hành vi app gốc — nghiep-vu §6).
        /// </summary>
        public static string FormatOneLineText(decimal totalAmount)
        {
            string formatted = FormatAmount(totalAmount);
            if (formatted.Length > OneLineWidth)
                return formatted.Substring(0, OneLineWidth);
            return formatted.PadLeft(OneLineWidth, ' ');
        }

        /// <summary>Tạo mảng byte cho cây 1 dòng: ESC @ (0x1B 0x40) + chuỗi 8 ký tự căn phải.</summary>
        public static byte[] BuildOneLineBytes(decimal totalAmount)
        {
            byte[] textBytes = Encoding.ASCII.GetBytes(FormatOneLineText(totalAmount));
            var payload = new byte[2 + textBytes.Length];
            payload[0] = EscByte;
            payload[1] = AtByte;
            Buffer.BlockCopy(textBytes, 0, payload, 2, textBytes.Length);
            return payload;
        }

        public static byte[] BuildOneLineTestBytes()
        {
            return BuildOneLineBytes(123456m);
        }
    }
}
