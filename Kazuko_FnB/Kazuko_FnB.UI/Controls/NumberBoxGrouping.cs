using System.Text;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Hàm chuỗi thuần cho <see cref="NumberBox"/> định dạng ngăn nghìn ngay lúc gõ (spec fb1412-sua-nho S5):
    /// trong ô đang sửa, ',' chỉ là dấu ngăn nghìn, '.' là dấu thập phân.
    /// </summary>
    internal static class NumberBoxGrouping
    {
        /// <summary>
        /// Đổi ',' nằm trong đoạn vừa chèn (gõ, dán) thành '.' (dán chuỗi vẫn theo luật cũ "phẩy gõ tay cũng là thập phân");
        /// dấu ',' có sẵn từ trước là dấu ngăn nghìn nên giữ. Độ dài chuỗi không đổi.
        /// </summary>
        public static string ConvertInsertedCommas(string before, string now)
        {
            before = before ?? "";
            now = now ?? "";
            int prefix = 0;
            int max = System.Math.Min(before.Length, now.Length);
            while (prefix < max && before[prefix] == now[prefix])
                prefix++;
            int suffix = 0;
            while (suffix < max - prefix && before[before.Length - 1 - suffix] == now[now.Length - 1 - suffix])
                suffix++;
            int insertedLen = now.Length - prefix - suffix;
            if (insertedLen <= 0 || now.IndexOf(',', prefix, insertedLen) < 0)
                return now;
            var sb = new StringBuilder(now);
            for (int i = prefix; i < prefix + insertedLen; i++)
                if (sb[i] == ',')
                    sb[i] = '.';
            return sb.ToString();
        }

        /// <summary>
        /// Bỏ mọi ',', rồi chèn ',' mỗi 3 chữ số ở phần nguyên (trước dấu '.' đầu tiên). Phần nguyên có ký tự lạ
        /// thì chỉ bỏ dấu phẩy, không nhóm (để luật đọc số cũ quyết định khi rời ô).
        /// </summary>
        public static string Group(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text ?? "";
            string s = text.Replace(",", "");
            string sign = "";
            if (s.StartsWith("-"))
            {
                sign = "-";
                s = s.Substring(1);
            }
            int point = s.IndexOf('.');
            string intPart = point >= 0 ? s.Substring(0, point) : s;
            string rest = point >= 0 ? s.Substring(point) : "";
            foreach (char c in intPart)
                if (c < '0' || c > '9')
                    return sign + s;
            var sb = new StringBuilder(intPart.Length + intPart.Length / 3);
            for (int i = 0; i < intPart.Length; i++)
            {
                if (i > 0 && (intPart.Length - i) % 3 == 0)
                    sb.Append(',');
                sb.Append(intPart[i]);
            }
            return sign + sb + rest;
        }

        /// <summary>Số ký tự không phải ',' nằm bên trái vị trí <paramref name="pos"/>.</summary>
        public static int CountNonCommas(string text, int pos)
        {
            int n = 0;
            for (int i = 0; i < pos && i < text.Length; i++)
                if (text[i] != ',')
                    n++;
            return n;
        }

        /// <summary>Vị trí nhỏ nhất có đúng <paramref name="nonCommas"/> ký tự không phải ',' bên trái.</summary>
        public static int PositionAfterNonCommas(string text, int nonCommas)
        {
            if (nonCommas <= 0)
                return 0;
            int n = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != ',')
                    n++;
                if (n == nonCommas)
                    return i + 1;
            }
            return text.Length;
        }
    }
}
