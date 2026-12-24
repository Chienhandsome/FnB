using System;
using System.Collections.Generic;
using System.Threading;

namespace Kazuko_FnB.Services
{
    /// <summary>Mã phần bán theo gói, viết đúng như dòng "features" trong key (docs/specs/ban-theo-goi).</summary>
    public static class FeaturePart
    {
        public const string Kho = "KHO";
        public const string CongNo = "CONGNO";
        public const string NhanSu = "NHANSU";
        public const string Hddt = "HDDT";
        public const string Bep = "BEP";
        public const string KhuyenMai = "KHUYENMAI";
        public const string TheTraTruoc = "THETRATRUOC";
        public const string ManPhu = "MANPHU";
        public const string Tv = "TV";
        public const string TichDiem = "TICHDIEM";
        public const string AppFood = "APPFOOD";

        internal static readonly string[] All =
        {
            Kho, CongNo, NhanSu, Hddt, Bep, KhuyenMai, TheTraTruoc, ManPhu, Tv, TichDiem, AppFood
        };
    }

    /// <summary>
    /// Nơi duy nhất trả lời "gói đang dùng có phần này không" (docs/specs/ban-theo-goi/phan-a-cach-lam.md §1).
    /// Key không ghi gói, chưa có key, đang dùng thử: đủ chức năng. Mọi mục Cơ bản không cần hỏi lớp này.
    /// </summary>
    public static class FeatureGate
    {
        public const string RequireMessage =
            "Chức năng này chưa có trong gói đang dùng. Liên hệ nơi bán phần mềm để nâng gói.";

        /// <summary>Danh sách phần vừa đổi. Bắn ở luồng nền: màn hình phải tự chuyển về luồng của mình.</summary>
        public static event EventHandler Changed;

        public static bool Has(string part)
        {
            return IsGranted(LicenseGate.GrantedParts, part);
        }

        /// <summary>Có đủ mọi phần trong danh sách; danh sách rỗng hoặc null là mục Cơ bản.</summary>
        public static bool HasAll(params string[] parts)
        {
            if (parts == null || parts.Length == 0)
                return true;
            HashSet<string> granted = LicenseGate.GrantedParts;
            foreach (string part in parts)
                if (!IsGranted(granted, part))
                    return false;
            return true;
        }

        private static bool IsGranted(HashSet<string> granted, string part)
        {
            return granted == null || string.IsNullOrEmpty(part) || granted.Contains(part);
        }

        /// <summary>Các phần key cho phép; null = đủ chức năng. Mã lạ bị bỏ qua.</summary>
        internal static HashSet<string> Resolve(KeyInfo key)
        {
            var granted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string part in FeaturePart.All)
                if (key == null || key.Allows(part))
                    granted.Add(part);
            return granted.Count == FeaturePart.All.Length ? null : granted;
        }

        internal static bool Same(HashSet<string> a, HashSet<string> b)
        {
            return a == null || b == null ? a == b : a.SetEquals(b);
        }

        /// <summary>Gọi khi LicenseGate đang giữ khóa nên phải bắn ở luồng khác.</summary>
        internal static void NotifyChanged()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                EventHandler h = Changed;
                if (h != null)
                    h(null, EventArgs.Empty);
            });
        }
    }
}
