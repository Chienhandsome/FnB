using System;
using System.Globalization;

namespace Kazuko_FnB.Domain
{
    /// <summary>Hằng số và thông báo chuẩn cho chế độ bán tại quầy (Kivaro Trà Sữa đợt 4, nghiep-vu.md §7).</summary>
    public static class CounterOrderConstants
    {
        public const string MissingCounterArea = "Chưa có khu vực Tại quầy trong dữ liệu.";
        public const string KitchenErrorBeforePayPrompt = "Chưa in được cho bếp. Vẫn thanh toán?";
        public const string KitchenCancelErrorBeforePayPrompt = "Chưa báo hủy được cho bếp. Vẫn thanh toán?";
        public const string CounterMenuId = "milk-tea.counter";
        public const string CounterMenuTitle = "Bán tại quầy";

        public static string FullCounterMessage(int seatCount)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "Đang có {0} đơn chờ, hãy thanh toán bớt.", Math.Max(0, seatCount));
        }
    }

    /// <summary>Một đơn chưa thanh toán tại quầy hiển thị trong danh sách "Đơn đang chờ".</summary>
    public sealed class CounterOpenOrder
    {
        public string BillId { get; set; }
        public string TableId { get; set; }
        public string TableName { get; set; }
        public string BillName { get; set; }
        /// <summary>Số đơn gọi khách dạng "#027", dùng chung cách định dạng với tem ly.</summary>
        public string OrderNo { get; set; }
        public DateTime OpenedAt { get; set; }
        /// <summary>Số ly trà sữa trong đơn, không tính bánh và món thường.</summary>
        public decimal CupCount { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
