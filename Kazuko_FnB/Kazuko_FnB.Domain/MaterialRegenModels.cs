using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Hằng số và thông báo của chức năng Xuất lại định lượng (docs/specs/don-gian-gia-von-dinh-luong.md).</summary>
    public static class MaterialRegenConstants
    {
        /// <summary>Tên chức năng/menu và tên quyền (SFUNCTION).</summary>
        public const string FunctionName = "Xuất lại định lượng";

        public const string DialogTitle = "XUẤT LẠI ĐỊNH LƯỢNG";
        public const string DialogDescription =
            "Chức năng xuất lại định lượng sử dụng khi bạn thiết lập định lượng sau và muốn xuất lại định lượng của các phiếu cũ theo cấu hình định lượng mới.";

        public const int ActiveStatus = 30;
        public const int SaleOrderLoai = 0;
        public const int PaidFlagValue = 30;
        public const int MaterialExportFlag = 30;
        public const int MaxNoteLength = 255;

        public const string NoViewPermission = "Bạn không có quyền xem chức năng xuất lại định lượng.";
        public const string NoPermission = "Bạn không có quyền xuất lại định lượng.";
        public const string ViewOnlyNote = "Bạn chỉ có quyền xem.";
        public const string DateRequired = "Vui lòng chọn đầy đủ Từ ngày và Đến ngày.";
        public const string DateRangeInvalid = "Từ ngày không được sau Đến ngày.";
        public const string WrongPassword = "Mật khẩu không đúng, mời bạn nhập lại";
        public const string DoneMessage = "Đã sinh lại phiếu xuất định lượng";
        public const string IncludeNeverExportedLabel = "Trừ cả hóa đơn chưa từng trừ nguyên liệu (bán lúc chưa có phần Kho)";
        public const string ErrorPrefix = "Có lỗi xảy ra trong quá trình xuất lại định lượng";
        public const string CostRecalcFailedWarning =
            "Đã xuất lại định lượng nhưng chưa tính lại được giá vốn, hãy chạy Tính lại giá vốn.";
        public const string CloseWhileRunningWarning =
            "Đang xuất lại định lượng, vui lòng chờ hoàn tất trước khi đóng.";
    }

    /// <summary>Tham số đầu vào cho Thực hiện Xuất lại định lượng.</summary>
    public sealed class MaterialRegenRequest
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        /// <summary>ID cửa hàng được chọn; rỗng/null = mọi cửa hàng trong phạm vi người dùng (admin = tất cả).</summary>
        public string StoreId { get; set; }
        /// <summary>Tên cửa hàng hiển thị (dùng cho lưu vết; cắt tối đa 255 ký tự khi ghi).</summary>
        public string StoreName { get; set; }
        /// <summary>Trừ cả hóa đơn chưa từng trừ nguyên liệu. Chỉ có nghĩa với key bán theo gói; mặc định bỏ qua các hóa đơn đó.</summary>
        public bool IncludeNeverExported { get; set; }
    }

    /// <summary>Kết quả Xem trước (chỉ đọc, không ghi gì vào CSDL).</summary>
    public sealed class MaterialRegenPreview
    {
        public bool Ok { get; set; }
        public string ErrorMessage { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int EligibleBillCount { get; set; }
        public int ExistingExportLineCount { get; set; }
        public int NewExportLineCount { get; set; }
        /// <summary>Hóa đơn có món cần nguyên liệu mà chưa từng trừ (bán lúc gói chưa có Kho).</summary>
        public int NeverExportedBillCount { get; set; }

        public static MaterialRegenPreview Fail(string message)
        {
            return new MaterialRegenPreview { Ok = false, ErrorMessage = message };
        }
    }

    /// <summary>Kết quả Thực hiện Xuất lại định lượng.</summary>
    public sealed class MaterialRegenResult
    {
        public MaterialRegenResult()
        {
            NegativeStockSampleNames = new List<string>();
        }

        public bool Ok { get; set; }
        public string Message { get; set; }
        /// <summary>Cảnh báo khi bước tính lại giá vốn sau commit bị lỗi (không làm mất kết quả đã ghi).</summary>
        public string CostWarning { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int ProcessedBillCount { get; set; }
        public int DeletedLineCount { get; set; }
        public int InsertedLineCount { get; set; }
        /// <summary>Số hóa đơn bỏ qua vì chưa từng trừ nguyên liệu.</summary>
        public int SkippedBillCount { get; set; }
        /// <summary>Số mặt hàng (phân biệt theo DMATHANGID) có tồn kho âm sau khi xuất lại.</summary>
        public int NegativeStockProductCount { get; set; }
        public List<string> NegativeStockSampleNames { get; private set; }

        public static MaterialRegenResult Fail(string message)
        {
            return new MaterialRegenResult { Ok = false, Message = message };
        }
    }
}
