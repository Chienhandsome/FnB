using System;
using System.Globalization;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Luật thuần của chức năng Xuất lại định lượng (docs/specs/xuat-lai-dinh-luong.md): kiểm tra ngày, từ xác nhận, định dạng chuỗi và cắt độ dài cột.</summary>
    public static class MaterialRegenRules
    {
        /// <summary>Khoảng ngày mặc định khi mở màn: từ ngày đầu tháng đến ngày cuối tháng hiện tại.</summary>
        public static void DefaultDateRange(DateTime today, out DateTime fromDate, out DateTime toDate)
        {
            DateTime d = today.Date;
            fromDate = new DateTime(d.Year, d.Month, 1);
            toDate = new DateTime(d.Year, d.Month, DateTime.DaysInMonth(d.Year, d.Month));
        }

        /// <summary>Kiểm tra khoảng ngày bắt buộc (T1): cả hai không được trống và Từ ngày không sau Đến ngày.</summary>
        public static string ValidateDateRange(DateTime? fromDate, DateTime? toDate)
        {
            if (!fromDate.HasValue || !toDate.HasValue)
                return MaterialRegenConstants.DateRequired;
            if (fromDate.Value.Date > toDate.Value.Date)
                return MaterialRegenConstants.DateRangeInvalid;
            return null;
        }

        /// <summary>Câu hỏi xác nhận Có/Không (mặc định Không) nêu khoảng ngày trước khi xuất lại định lượng.</summary>
        public static string BuildConfirmQuestion(DateTime fromDate, DateTime toDate)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "Sẽ xóa và sinh lại dòng xuất vật tư của hóa đơn từ {0:dd/MM/yyyy} đến {1:dd/MM/yyyy}. Thao tác này thay đổi tồn kho và giá vốn, không hoàn tác được. Tiếp tục?",
                fromDate.Date,
                toDate.Date);
        }

        /// <summary>Cắt chuỗi cho vừa cột DB có giới hạn độ dài.</summary>
        public static string Clip(string text, int maxLength)
        {
            string s = text ?? "";
            if (maxLength <= 0 || s.Length <= maxLength)
                return s;
            return s.Substring(0, maxLength);
        }

        /// <summary>Nội dung ghi vào TLUUVET.NOTE (cắt tối đa 255 ký tự): khoảng ngày, số hóa đơn, số dòng xóa và sinh lại.</summary>
        public static string BuildActivityNote(
            DateTime fromDate,
            DateTime toDate,
            string storeName,
            int billCount,
            int deletedLines,
            int insertedLines,
            int negativeStockCount)
        {
            var sb = new StringBuilder();
            sb.Append("Cập nhật xuất lại định lượng ");
            sb.Append(fromDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
            sb.Append(" - ");
            sb.Append(toDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
            if (!string.IsNullOrWhiteSpace(storeName))
            {
                sb.Append(" (");
                sb.Append(storeName.Trim());
                sb.Append(")");
            }
            sb.Append(": ");
            sb.Append(billCount).Append(" hóa đơn, xóa ").Append(deletedLines)
              .Append(" dòng, sinh lại ").Append(insertedLines).Append(" dòng");
            if (negativeStockCount > 0)
                sb.Append(", tồn âm ").Append(negativeStockCount).Append(" mặt hàng");
            sb.Append(".");
            return Clip(sb.ToString(), MaterialRegenConstants.MaxNoteLength);
        }

        /// <summary>Định dạng đồng hồ chạy theo kiểu app gốc: "Thời gian: N phút M giây".</summary>
        public static string FormatElapsed(TimeSpan elapsed)
        {
            if (elapsed < TimeSpan.Zero)
                elapsed = TimeSpan.Zero;
            return string.Format(
                CultureInfo.InvariantCulture,
                "Thời gian: {0} phút {1} giây",
                (int)elapsed.TotalMinutes,
                elapsed.Seconds);
        }

        /// <summary>Chuỗi thông báo khi Thực hiện xong: dòng gốc + dòng tồn âm (nếu có) + cảnh báo giá vốn (nếu có).</summary>
        public static string BuildResultMessage(MaterialRegenResult result)
        {
            if (result == null)
                return "";
            if (!result.Ok)
                return result.Message ?? "";

            var sb = new StringBuilder();
            sb.Append(MaterialRegenConstants.DoneMessage);

            if (result.SkippedBillCount > 0)
            {
                sb.Append("\r\nBỏ qua ")
                  .Append(result.SkippedBillCount)
                  .Append(" hóa đơn chưa từng trừ nguyên liệu. Muốn trừ cả các hóa đơn này, tích ô \"")
                  .Append(MaterialRegenConstants.IncludeNeverExportedLabel)
                  .Append("\" rồi chạy lại.");
            }

            if (result.NegativeStockProductCount > 0)
            {
                sb.Append("\r\nCó ")
                  .Append(result.NegativeStockProductCount)
                  .Append(" mặt hàng tồn âm, hãy kiểm tra kho.");
            }

            if (!string.IsNullOrEmpty(result.CostWarning))
                sb.Append("\r\n").Append(result.CostWarning);

            return sb.ToString();
        }
    }
}
