using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Luật nghiệp vụ thuần cho chức năng Xóa dữ liệu (docs/specs/xoa-du-lieu.md §7):
    /// kiểm tra đầu vào, chuẩn hóa danh sách mục, so khớp mật khẩu đăng nhập, dựng nội dung xác nhận và lưu vết.
    /// </summary>
    public static class DataWipeRules
    {
        public const string AdminRequiredMessage = "Chỉ tài khoản quản trị mới được thực hiện xóa dữ liệu.";
        public const string NoTargetSelectedMessage = "Mời bạn chọn ít nhất một mục dữ liệu cần xóa.";
        public const string MissingDateMessage = "Mời bạn chọn ngày mốc xóa dữ liệu hoặc tích \"Tất cả\".";
        public const string BackupRequiredMessage = "Bắt buộc sao lưu cơ sở dữ liệu trước khi xóa.";
        public const string EmptyPasswordMessage = "Mời bạn nhập mật khẩu đăng nhập.";
        public const string WrongPasswordMessage = "Mật khẩu đăng nhập không đúng.";

        /// <summary>Kiểm tra quyền phiên và đầu vào yêu cầu xóa dữ liệu; trả null nếu hợp lệ.</summary>
        public static string ValidateRequest(UserSession session, DataWipeRequest request, out bool isUnauthorized)
        {
            isUnauthorized = false;
            if (session == null || !session.IsAdmin)
            {
                isUnauthorized = true;
                return AdminRequiredMessage;
            }
            if (string.IsNullOrWhiteSpace(session.DatabasePath))
                return "Chưa xác định được đường dẫn cơ sở dữ liệu đang sử dụng.";
            if (request == null)
                return "Thiếu thông tin yêu cầu xóa dữ liệu.";
            if (!request.BackupBeforeWipe)
                return BackupRequiredMessage;
            if (request.Targets == null || request.Targets.Count == 0)
                return NoTargetSelectedMessage;
            if (!request.DeleteAll && !request.CutoffDate.HasValue)
                return MissingDateMessage;
            return null;
        }

        /// <summary>Loại trùng và sắp các mục xóa theo đúng thứ tự 19 mục trong spec.</summary>
        public static List<DataWipeTarget> NormalizeTargets(IEnumerable<DataWipeTarget> targets)
        {
            var set = new HashSet<DataWipeTarget>();
            if (targets != null)
            {
                foreach (DataWipeTarget t in targets)
                    set.Add(t);
            }

            var ordered = new List<DataWipeTarget>(set.Count);
            for (int i = 0; i < DataWipeCatalog.OrderedTargets.Length; i++)
            {
                DataWipeTarget target = DataWipeCatalog.OrderedTargets[i].Target;
                if (set.Contains(target))
                    ordered.Add(target);
            }
            return ordered;
        }

        /// <summary>So khớp mật khẩu theo đúng cách đăng nhập hiện có (LoginService: so chuỗi phân biệt hoa thường).</summary>
        public static bool MatchesLoginPassword(string dbPassword, string enteredPassword)
        {
            return string.Equals(dbPassword ?? "", enteredPassword ?? "", StringComparison.Ordinal);
        }

        /// <summary>Tên tệp sao lưu tự động trước khi xóa (không trùng mẫu bak_MM_dd_yyyy.gbk để không bị dọn mất).</summary>
        public static string BuildBackupFileName(DateTime now)
        {
            return "bak_xoa_" + now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".gbk";
        }

        /// <summary>Chuỗi mô tả mốc xóa để hiện trong hộp xác nhận, thông báo và lưu vết.</summary>
        public static string FormatScope(DateTime? cutoffDate, bool deleteAll)
        {
            if (deleteAll)
                return "tất cả";
            return cutoffDate.HasValue
                ? "trước ngày " + cutoffDate.Value.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                : "(chưa chọn ngày)";
        }

        /// <summary>Dựng thông điệp cảnh báo và bảng đếm số bản ghi từng mục trước khi xác nhận xóa.</summary>
        public static string BuildConfirmationMessage(
            DateTime? cutoffDate,
            bool deleteAll,
            IList<DataWipeItemCount> counts,
            string plannedBackupPath)
        {
            var sb = new StringBuilder();
            sb.Append("Phạm vi xóa: ");
            sb.AppendLine(deleteAll
                ? "TẤT CẢ dữ liệu của các mục đã chọn."
                : "Dữ liệu có ngày trước " + (cutoffDate.HasValue ? cutoffDate.Value.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "") + " (giữ nguyên đúng ngày chọn).");
            sb.AppendLine();
            sb.AppendLine("Số bản ghi dự kiến xóa:");

            int totalParent = 0;
            int totalChild = 0;
            if (counts != null)
            {
                for (int i = 0; i < counts.Count; i++)
                {
                    DataWipeItemCount c = counts[i];
                    totalParent += c.ParentCount;
                    totalChild += c.ChildCount;
                    sb.Append("• ");
                    sb.Append(c.Label);
                    sb.Append(": ");
                    sb.Append(c.ParentCount.ToString("#,##0", CultureInfo.InvariantCulture));
                    sb.Append(" bản ghi");
                    if (c.ChildCount > 0)
                    {
                        sb.Append(" (kèm ");
                        sb.Append(c.ChildCount.ToString("#,##0", CultureInfo.InvariantCulture));
                        sb.Append(" dòng chi tiết)");
                    }
                    sb.AppendLine();
                }
            }

            sb.AppendLine();
            sb.Append("Tổng cộng: ");
            sb.Append(totalParent.ToString("#,##0", CultureInfo.InvariantCulture));
            sb.Append(" bản ghi chính");
            if (totalChild > 0)
            {
                sb.Append(" và ");
                sb.Append(totalChild.ToString("#,##0", CultureInfo.InvariantCulture));
                sb.Append(" dòng chi tiết");
            }
            sb.AppendLine(".");
            sb.AppendLine();
            sb.AppendLine("CẢNH BÁO: Tồn kho, quỹ tiền và công nợ sẽ thay đổi theo dữ liệu bị xóa. Mục hóa đơn nhà hàng xóa cả hóa đơn chưa thanh toán (bàn đang có khách). Thao tác này không thể hoàn tác.");
            if (!string.IsNullOrWhiteSpace(plannedBackupPath))
            {
                sb.Append("Hệ thống sẽ sao lưu trước vào: ");
                sb.AppendLine(plannedBackupPath);
            }
            sb.AppendLine();
            sb.Append("Bạn có chắc chắn muốn tiếp tục xóa dữ liệu không?");
            return sb.ToString();
        }

        /// <summary>
        /// Dựng câu lưu vết TLUUVET.NOTE (bắt đầu bằng "Xóa dữ liệu" để ActivityRiskRules xếp mức Nghiêm trọng,
        /// cắt gọn vừa giới hạn VARCHAR(255), không chứa mật khẩu).
        /// </summary>
        public static string BuildAuditNote(
            DateTime? cutoffDate,
            bool deleteAll,
            IList<DataWipeItemCount> deletedCounts)
        {
            int totalParent = 0;
            int totalChild = 0;
            var parts = new List<string>();
            if (deletedCounts != null)
            {
                for (int i = 0; i < deletedCounts.Count; i++)
                {
                    DataWipeItemCount c = deletedCounts[i];
                    totalParent += c.ParentCount;
                    totalChild += c.ChildCount;
                    parts.Add(string.Format(
                        CultureInfo.InvariantCulture,
                        "{0}: {1}",
                        DataWipeCatalog.ShortLabelOf(c.Target),
                        c.ParentCount));
                }
            }

            string scope = FormatScope(cutoffDate, deleteAll);
            string prefix = string.Format(
                CultureInfo.InvariantCulture,
                "Xóa dữ liệu ({0}): {1} bản ghi",
                scope,
                totalParent);
            if (totalChild > 0)
                prefix += string.Format(CultureInfo.InvariantCulture, " (+{0} chi tiết)", totalChild);

            if (parts.Count == 0)
                return ClipWithEllipsis(prefix, AuditText.MaxTextLength);

            string full = prefix + " [" + string.Join(", ", parts.ToArray()) + "]";
            return ClipWithEllipsis(full, AuditText.MaxTextLength);
        }

        private static string ClipWithEllipsis(string text, int maxLength)
        {
            string s = text ?? "";
            if (s.Length <= maxLength)
                return s;
            if (maxLength <= 3)
                return s.Substring(0, maxLength);
            return s.Substring(0, maxLength - 3) + "...";
        }
    }
}
