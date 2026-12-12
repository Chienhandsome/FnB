namespace Kazuko_FnB.Domain
{
    /// <summary>
    /// Số liệu 5 ô thống kê ở màn Truy cập nhanh (docs/specs/o-thong-ke-trang-chu/).
    /// Giá trị null = chưa có / đọc lỗi (ô hiện "—").
    /// </summary>
    public sealed class HomeStats
    {
        /// <summary>Σ TONGCONG bill đã thanh toán hôm nay của cửa hàng đang đăng nhập.</summary>
        public decimal? Revenue { get; set; }

        /// <summary>Số bill đã thanh toán hôm nay (cùng điều kiện với doanh thu).</summary>
        public int? OrderCount { get; set; }

        /// <summary>Số bàn có bill chưa thanh toán.</summary>
        public int? ServingTables { get; set; }

        /// <summary>Tổng số bàn đang dùng (DBAN và DKHUVUC STATUS = 30).</summary>
        public int? TotalTables { get; set; }

        /// <summary>Số mặt hàng có tồn tối thiểu &gt; 0 và tồn ≤ tồn tối thiểu (kho của cửa hàng đang đăng nhập).</summary>
        public int? LowStockCount { get; set; }

        /// <summary>Σ nợ của các khách đang nợ (&gt; 0), toàn hệ thống.</summary>
        public decimal? CustomerDebt { get; set; }

        /// <summary>Phiên không gắn cửa hàng (admin chưa gắn): 3 ô theo cửa hàng không có số, ô ghi "Chưa gắn cửa hàng".</summary>
        public bool NoStore { get; set; }
    }
}
