using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Dòng con của mặt hàng combo POS (đọc từ DDINHLUONG) để tách khi in chế biến đơn AppFood (§3.2).</summary>
    public sealed class AppFoodComboChild
    {
        public string ProductId { get; set; }
        public string ItemName { get; set; }
        public string UnitId { get; set; }
        public string UnitName { get; set; }
        public string DrinkTypeId { get; set; }
        public string GroupId { get; set; }
        /// <summary>Số lượng món con trên 1 đơn vị combo.</summary>
        public decimal Quantity { get; set; }
    }

    /// <summary>Một đơn tóm tắt đọc từ _APPFOOD.FDB (AF_DONHANG + AF_DONCHITIET) để tổng hợp tab Báo cáo (§3.4).</summary>
    public sealed class AppFoodReportOrderRow
    {
        public AppFoodPlatform Platform { get; set; }
        public AppFoodStatus Status { get; set; }
        /// <summary>AF_DONHANG.TONGTHU (tổng tiền hãng thu hộ).</summary>
        public decimal CollectedTotal { get; set; }
        /// <summary>Tổng AF_DONCHITIET.SOLUONG của đơn.</summary>
        public decimal ItemQuantity { get; set; }
    }

    /// <summary>Một dòng bảng thống kê theo nền tảng trên tab Báo cáo AppFood (§3.4).</summary>
    public sealed class AppFoodPlatformReportRow
    {
        public AppFoodPlatform Platform { get; set; }
        public int TotalOrders { get; set; }
        public int CancelledOrders { get; set; }
        public decimal TotalItems { get; set; }
        public decimal CancelledItems { get; set; }
        public decimal CollectedTotal { get; set; }
        public decimal CancelRatePercent { get; set; }
    }

    /// <summary>Kết quả tổng hợp 4 ô tổng và bảng theo nền tảng trên tab Báo cáo AppFood (§3.4).</summary>
    public sealed class AppFoodReportSummary
    {
        public int TotalOrders { get; set; }
        public int CancelledOrders { get; set; }
        public decimal TotalCollected { get; set; }
        public decimal TotalItems { get; set; }
        public decimal CancelledItems { get; set; }
        public List<AppFoodPlatformReportRow> Platforms { get; set; }

        public AppFoodReportSummary()
        {
            Platforms = new List<AppFoodPlatformReportRow>();
        }
    }
}
