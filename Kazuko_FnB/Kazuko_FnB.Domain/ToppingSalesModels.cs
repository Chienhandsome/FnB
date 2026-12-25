using System;

namespace Kazuko_FnB.Domain
{
    /// <summary>Hằng số định danh và thông báo cho báo cáo "Topping đã bán" (Kivaro Trà Sữa đợt 4).</summary>
    public static class ToppingSalesConstants
    {
        public const string ReportId = "milk-tea.report.topping-sales";
        public const string MenuId = "milk-tea.report.topping-sales";
        public const string Title = "Topping đã bán";
        public const string NoPermissionMessage = "Bạn không có quyền xem báo cáo này.";
    }

    /// <summary>Dòng thô đọc từ CSDL: một dòng con topping ghép với dòng cha tương ứng trên cùng hóa đơn đã thanh toán.</summary>
    public sealed class ToppingSalesRawRow
    {
        public string ToppingId { get; set; }
        public string ToppingName { get; set; }
        public string ParentLineId { get; set; }
        /// <summary>SLXUAT - SLNHAP của dòng con topping (âm nếu là dòng trả ly).</summary>
        public decimal ChildNetQty { get; set; }
        /// <summary>SLXUAT - SLNHAP của dòng cha chứa topping (âm nếu là dòng trả ly).</summary>
        public decimal ParentNetQty { get; set; }
    }

    /// <summary>Một dòng đã tổng hợp trên báo cáo "Topping đã bán" (không có cột tiền).</summary>
    public sealed class ToppingSalesRow
    {
        public string ToppingId { get; set; }
        public string ToppingName { get; set; }
        /// <summary>Tổng số phần topping đã bán (đã trừ dòng trả ly).</summary>
        public decimal PortionCount { get; set; }
        /// <summary>Tổng số ly có chọn topping này (mỗi topping tính 1 lần cho mỗi dòng cha, đã trừ dòng trả ly).</summary>
        public decimal CupCount { get; set; }
    }

    /// <summary>Tổng chân bảng của báo cáo "Topping đã bán".</summary>
    public sealed class ToppingSalesSummary
    {
        public int ToppingKindCount { get; set; }
        public decimal TotalPortions { get; set; }
        public decimal TotalCups { get; set; }
    }
}
