using System;

namespace Kazuko_FnB.Services
{
    /// <summary>Mật khẩu giảm đồ (docs/specs/mat-khau-giam-do/nghiep-vu.md §1, §2, §4).</summary>
    public partial class TableService
    {
        public static bool RequiresReducePassword
        {
            get { return SystemConfig.NhapMatKhauGiamDo; }
        }

        /// <summary>
        /// Cấu hình tắt thì luôn qua. Bật thì so y nguyên với PasswordGiamDo (phân biệt hoa thường, không cắt khoảng trắng).
        /// Null = chưa nhập nên không qua, kể cả khi mật khẩu cấu hình đang rỗng.
        /// </summary>
        public static bool IsReducePasswordAccepted(string input)
        {
            if (!RequiresReducePassword)
                return true;
            return input != null && string.Equals(input, SystemConfig.PasswordGiamDo ?? "", StringComparison.Ordinal);
        }
    }
}
