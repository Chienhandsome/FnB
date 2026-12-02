using System;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Khóa mật khẩu nhà phát triển cho tab "Mẫu hóa đơn" (docs/specs/mau-hoa-don.md §2). Mật khẩu cố định trong code, không sửa được:
    /// mã chỉ giữ giá trị băm SHA-256 (có muối), không có chuỗi mật khẩu rõ. Trạng thái mở khóa chỉ giữ trong bộ nhớ và gắn với
    /// đúng đối tượng phiên đăng nhập: đăng xuất/đăng nhập lại (phiên mới) hoặc tắt app thì khóa lại.
    /// </summary>
    public static class DeveloperGate
    {
        private const string Salt = "KZ.MauHoaDon.v1|";
        private const string PasswordHash = "da810ff89625d9b99930820b6e44a677ca518c5bdbe98d36fafdde70c24bed97";

        private static UserSession _unlockedFor;

        public static bool IsUnlocked(UserSession session)
        {
            return session != null && ReferenceEquals(_unlockedFor, session);
        }

        /// <summary>Đúng mật khẩu thì mở khóa cho phiên này và trả true; sai thì không đổi gì.</summary>
        public static bool TryUnlock(UserSession session, string password)
        {
            if (session == null || !Verify(password))
                return false;
            _unlockedFor = session;
            return true;
        }

        public static bool Verify(string password)
        {
            string actual = Hash(password ?? "");
            // So sánh thời gian không phụ thuộc vị trí khác biệt.
            int diff = actual.Length ^ PasswordHash.Length;
            for (int i = 0; i < actual.Length && i < PasswordHash.Length; i++)
                diff |= actual[i] ^ PasswordHash[i];
            return diff == 0;
        }

        /// <summary>Dành cho selftest (selftest không chứa mật khẩu thật).</summary>
        public static void UnlockForTest(UserSession session)
        {
            _unlockedFor = session;
        }

        public static void Lock()
        {
            _unlockedFor = null;
        }

        private static string Hash(string password)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(Salt + password));
                var sb = new StringBuilder(h.Length * 2);
                foreach (byte b in h)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
