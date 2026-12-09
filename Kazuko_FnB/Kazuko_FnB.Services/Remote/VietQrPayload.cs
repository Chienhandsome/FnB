using System;
using System.Globalization;
using System.Text;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Bộ dựng chuỗi payload VietQR theo chuẩn EMVCo Merchant-Presented Mode / NAPAS IBFT 2.0 (spec order-tu-xa Q1):
    /// Mỗi trường dạng TLV: ID (2 ký tự) + Độ dài (2 chữ số thập phân) + Giá trị ASCII.
    /// - 00: "01" (Payload Format Indicator)
    /// - 01: "12" (Point of Initiation Method — QR động có sẵn số tiền)
    /// - 38: Merchant Account Information (NAPAS):
    ///       + 00: "A000000727" (GUID NAPAS)
    ///       + 01: { 00: &lt;BIN 6 số&gt;, 01: &lt;Số tài khoản ≤ 19 ký tự&gt; }
    ///       + 02: "QRIBFTTA" (chuyển khoản nhanh 24/7 tới số tài khoản)
    /// - 53: "704" (đơn vị tiền tệ VND theo ISO 4217)
    /// - 54: Số tiền nguyên VND (làm tròn lên đồng, không dấu phân cách, không phần lẻ)
    /// - 58: "VN" (mã quốc gia)
    /// - 62: Additional Data Field Template (nếu có nội dung):
    ///       + 08: Nội dung chuyển khoản (bỏ dấu tiếng Việt, chỉ giữ A-Z a-z 0-9 và khoảng trắng, tối đa 25 ký tự)
    /// - 63: CRC16-CCITT-FALSE (đa thức 0x1021, khởi tạo 0xFFFF, không đảo bit, không XOR cuối)
    ///       tính trên toàn bộ chuỗi kể cả tiền tố "6304", ghi 4 ký tự hex viết HOA.
    ///
    /// Ví dụ (BIN = "970436", STK = "0123456789", số tiền = 1000, nội dung = "TEST"):
    ///   000201 010212 38540010A00000072701240006970436011001234567890208QRIBFTTA
    ///   5303704 54041000 5802VN 62080804TEST 6304&lt;CRC4&gt;
    /// </summary>
    public static class VietQrPayload
    {
        private const string NapasGuid = "A000000727";
        private const string ServiceCodeAccount = "QRIBFTTA";
        private const string CurrencyVnd = "704";
        private const string CountryVn = "VN";
        public const int MaxContentLength = 25;

        public static string Build(string bin, string accountNo, decimal amount, string content)
        {
            string cleanBin = (bin ?? "").Trim();
            string cleanAcc = (accountNo ?? "").Trim();

            if (!VietQrAccountConfig.IsValidBin(cleanBin))
                throw new ArgumentException("Mã ngân hàng (BIN) phải gồm đúng 6 chữ số.", "bin");
            if (!VietQrAccountConfig.IsValidAccountNo(cleanAcc))
                throw new ArgumentException("Số tài khoản chỉ gồm chữ cái/chữ số và tối đa 19 ký tự.", "accountNo");

            long amountVnd = RoundUpVnd(amount);
            if (amountVnd <= 0)
                throw new ArgumentOutOfRangeException("amount", "Số tiền chuyển khoản phải lớn hơn 0.");

            string amountStr = amountVnd.ToString(CultureInfo.InvariantCulture);
            string safeContent = SanitizeContent(content);

            string beneficiary = Tlv("00", cleanBin) + Tlv("01", cleanAcc);
            string tag38Inner = Tlv("00", NapasGuid)
                + Tlv("01", beneficiary)
                + Tlv("02", ServiceCodeAccount);

            var sb = new StringBuilder(160);
            sb.Append(Tlv("00", "01"));
            sb.Append(Tlv("01", "12"));
            sb.Append(Tlv("38", tag38Inner));
            sb.Append(Tlv("53", CurrencyVnd));
            sb.Append(Tlv("54", amountStr));
            sb.Append(Tlv("58", CountryVn));
            if (safeContent.Length > 0)
                sb.Append(Tlv("62", Tlv("08", safeContent)));
            sb.Append("6304");

            string withoutCrc = sb.ToString();
            ushort crc = ComputeCrc16CcittFalse(withoutCrc);
            return withoutCrc + crc.ToString("X4", CultureInfo.InvariantCulture);
        }

        public static long RoundUpVnd(decimal amount)
        {
            if (amount <= 0m)
                return 0L;
            return (long)Math.Ceiling(amount);
        }

        /// <summary>
        /// Chuẩn hóa nội dung chuyển khoản: bỏ dấu tiếng Việt, đổi đ/Đ -> d/D,
        /// chỉ giữ A-Z a-z 0-9 và khoảng trắng, tối đa 25 ký tự.
        /// </summary>
        public static string SanitizeContent(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "";

            string decomposed = raw.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(MaxContentLength);
            bool lastWasSpace = true;

            for (int i = 0; i < decomposed.Length && sb.Length < MaxContentLength; i++)
            {
                char ch = decomposed[i];
                UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark)
                    continue;

                if (ch == 'đ') ch = 'd';
                else if (ch == 'Đ') ch = 'D';

                if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9'))
                {
                    sb.Append(ch);
                    lastWasSpace = false;
                }
                else if (ch == ' ' || ch == '\t' || ch == '-' || ch == '_')
                {
                    if (!lastWasSpace && sb.Length < MaxContentLength)
                    {
                        sb.Append(' ');
                        lastWasSpace = true;
                    }
                }
            }

            return sb.ToString().Trim();
        }

        /// <summary>
        /// Tính CRC16-CCITT-FALSE (đa thức 0x1021, khởi tạo 0xFFFF, không đảo bit, không XOR cuối).
        /// Vector kiểm chuẩn: "123456789" -> 0x29B1.
        /// </summary>
        public static ushort ComputeCrc16CcittFalse(string asciiData)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(asciiData ?? "");
            ushort crc = 0xFFFF;
            for (int i = 0; i < bytes.Length; i++)
            {
                crc ^= (ushort)(bytes[i] << 8);
                for (int bit = 0; bit < 8; bit++)
                {
                    if ((crc & 0x8000) != 0)
                        crc = (ushort)((crc << 1) ^ 0x1021);
                    else
                        crc = (ushort)(crc << 1);
                }
            }
            return crc;
        }

        private static string Tlv(string id, string value)
        {
            string v = value ?? "";
            if (v.Length > 99)
                throw new ArgumentException("Trường VietQR " + id + " vượt quá 99 ký tự.");
            return id + v.Length.ToString("00", CultureInfo.InvariantCulture) + v;
        }
    }
}
