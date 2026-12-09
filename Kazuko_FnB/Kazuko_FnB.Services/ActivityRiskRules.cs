using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Quy tắc thuần xếp mức độ rủi ro cho từng dòng lưu vết (docs/specs/luu-vet-mo-rong/nghiep-vu.md §2.2),
    /// tên hiển thị và bộ lọc theo mức độ. Không truy cập DB, không ném lỗi với null hay PHANLOAI ngoài 0–16.
    /// </summary>
    public static class ActivityRiskRules
    {
        private static readonly HashSet<string> NoticeFunctionNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "cấu hình",
            "cấu hình toàn hệ thống",
            "phân quyền",
            "người dùng và phân quyền",
            "quản lý người sử dụng",
            "tài khoản",
            "tài khoản người dùng",
            // Đăng nhập order từ xa bằng điện thoại (Chiến chốt 09/12: Lưu ý).
            "order từ xa"
        };

        private static readonly string LoginFunctionNorm = "đăng nhập";
        private static readonly string LoginSuccessNoteNorm = "đăng nhập thành công";
        private static readonly string BillAdjustFunctionNorm = ActivityConstants.FuncDieuChinhHoaDon.ToLowerInvariant();
        private static readonly string DeleteAllNoteNorm = ActivityConstants.DeleteAllNotePrefix.ToLowerInvariant();

        /// <summary>
        /// Xếp mức độ theo đúng thứ tự ưu tiên ở nghiep-vu.md §2.2 (gặp luật đầu tiên khớp thì dừng).
        /// So đầu câu không phân biệt hoa thường, bỏ khoảng trắng đầu, giữ nguyên dấu tiếng Việt (KHÔNG bỏ dấu).
        /// </summary>
        public static ActivityRiskLevel Classify(int phanLoai, string chucNang, string note)
        {
            string funcNorm = (chucNang ?? "").Trim().ToLowerInvariant();
            string noteNorm = (note ?? "").TrimStart().ToLowerInvariant();

            // 1. Nghiêm trọng (Critical)
            if (phanLoai == (int)ActivityKind.HuyBill)
                return ActivityRiskLevel.Critical;
            if (phanLoai == (int)ActivityKind.Khac && StartsWithAny(noteNorm, "xóa", "xoá", "hủy", "huỷ"))
                return ActivityRiskLevel.Critical;
            if (string.Equals(funcNorm, BillAdjustFunctionNorm, StringComparison.Ordinal))
                return ActivityRiskLevel.Critical;
            if (noteNorm.StartsWith(DeleteAllNoteNorm, StringComparison.Ordinal))
                return ActivityRiskLevel.Critical;

            // 2. Cảnh báo (Warning)
            if (phanLoai == (int)ActivityKind.XoaMon
                || phanLoai == (int)ActivityKind.GiamMon
                || phanLoai == (int)ActivityKind.DoiGiaBan
                || phanLoai == (int)ActivityKind.DatGiamGiaMatHang)
            {
                return ActivityRiskLevel.Warning;
            }
            // Đổi giá bán mặt hàng trong danh mục ảnh hưởng mọi bill sau (Chiến chốt 09/12): Cảnh báo, xét trước luật "Khác + đổi…".
            if (phanLoai == (int)ActivityKind.Khac && noteNorm.StartsWith("đổi giá bán", StringComparison.Ordinal))
                return ActivityRiskLevel.Warning;

            // 3. Lưu ý (Notice)
            if (phanLoai == (int)ActivityKind.ChuyenBan
                || phanLoai == (int)ActivityKind.GopBan
                || phanLoai == (int)ActivityKind.ChuyenMatHang
                || phanLoai == (int)ActivityKind.TraDo)
            {
                return ActivityRiskLevel.Notice;
            }
            if (phanLoai == (int)ActivityKind.Khac && StartsWithAny(noteNorm, "sửa", "cập nhật", "đổi"))
                return ActivityRiskLevel.Notice;
            if (IsNoticeFunction(funcNorm, noteNorm))
                return ActivityRiskLevel.Notice;

            // 4. Bình thường (Normal)
            return ActivityRiskLevel.Normal;
        }

        public static ActivityRiskLevel Classify(ActivityLogEntry entry)
        {
            if (entry == null)
                return ActivityRiskLevel.Normal;
            return Classify(entry.KindValue, entry.FunctionName, entry.Note);
        }

        /// <summary>Tên hiển thị của mức độ trên cột "Mức độ" và chú thích (Normal trả chuỗi rỗng).</summary>
        public static string DisplayName(ActivityRiskLevel level)
        {
            switch (level)
            {
                case ActivityRiskLevel.Critical:
                    return "Nghiêm trọng";
                case ActivityRiskLevel.Warning:
                    return "Cảnh báo";
                case ActivityRiskLevel.Notice:
                    return "Lưu ý";
                default:
                    return "";
            }
        }

        /// <summary>Kiểm tra dòng có đạt mức lọc tối thiểu <paramref name="minLevel"/> hay không.</summary>
        public static bool PassesLevelFilter(ActivityRiskLevel level, ActivityRiskLevel minLevel)
        {
            return (int)level >= (int)minLevel;
        }

        /// <summary>Kiểm tra dòng có đạt mức lọc tối thiểu (null = tất cả) hay không.</summary>
        public static bool PassesLevelFilter(ActivityRiskLevel level, ActivityRiskLevel? minLevel)
        {
            return !minLevel.HasValue || (int)level >= (int)minLevel.Value;
        }

        /// <summary>True với các dòng mức Lưu ý trở lên (đếm M cảnh báo ở chân màn và nút "Chỉ dòng cảnh báo").</summary>
        public static bool IsAlertLevel(ActivityRiskLevel level)
        {
            return level >= ActivityRiskLevel.Notice;
        }

        /// <summary>
        /// Dòng Bình thường mang tính "tạo mới / thành công" (thêm món, "Thêm mới …", đăng nhập thành công)
        /// để màn Lưu vết tô chữ xanh lá; không đổi mức độ, không ảnh hưởng bộ lọc.
        /// </summary>
        public static bool IsPositive(ActivityLogEntry entry)
        {
            if (entry == null || entry.RiskLevel != ActivityRiskLevel.Normal)
                return false;
            if (entry.KindValue == (int)ActivityKind.ThemMon)
                return true;
            string noteNorm = (entry.Note ?? "").TrimStart().ToLowerInvariant();
            return StartsWithAny(noteNorm, "thêm mới", LoginSuccessNoteNorm);
        }

        private static bool IsNoticeFunction(string funcNorm, string noteNorm)
        {
            if (funcNorm.Length == 0)
                return false;
            if (NoticeFunctionNames.Contains(funcNorm))
                return true;
            // Q2 (nghiem-thu.md §4): đăng nhập thành công = Bình thường, thất bại / khác = Lưu ý.
            if (string.Equals(funcNorm, LoginFunctionNorm, StringComparison.Ordinal))
                return !noteNorm.StartsWith(LoginSuccessNoteNorm, StringComparison.Ordinal);
            return false;
        }

        private static bool StartsWithAny(string text, params string[] prefixes)
        {
            if (string.IsNullOrEmpty(text))
                return false;
            for (int i = 0; i < prefixes.Length; i++)
            {
                if (text.StartsWith(prefixes[i], StringComparison.Ordinal))
                    return true;
            }
            return false;
        }
    }
}
