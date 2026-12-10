using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Hằng số nghiệp vụ cho màn Thống kê cảm ứng (POS cảm ứng mốc 2).</summary>
    public static class TouchStatsConstants
    {
        public const int SaleOrderLoai = 0;
        public const int ActiveStatus = 30;
        public const int PaidFlagValue = 30;
        public const string SelectBillFirstMessage = "MỜI BẠN CHỌN HÓA ĐƠN TRƯỚC";
    }

    /// <summary>Một hóa đơn bán đã thanh toán (TDONHANG LOAI = 0, STATUS = 30, DATHANHTOAN = 30) trên màn Thống kê cảm ứng.</summary>
    public sealed class TouchStatsBillRow
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public DateTime Ngay { get; set; }
        public string Note { get; set; }
        public DateTime? BatDau { get; set; }
        public DateTime? KetThuc { get; set; }
        public DateTime? GioThanhToan { get; set; }
        public int SoKhach { get; set; }

        public decimal TienHang { get; set; }
        public decimal TienHangChuaGiam { get; set; }
        public decimal GiamGiaMatHang { get; set; }
        public decimal TienGiamGia { get; set; }
        public decimal TileGiamGia { get; set; }
        public decimal TienGiamGiaTong { get; set; }
        public decimal TienThue { get; set; }
        public decimal TileThue { get; set; }
        public decimal PhiDichVu { get; set; }
        public decimal PhiVanChuyen { get; set; }
        public decimal TongCong { get; set; }

        public decimal KhachDua { get; set; }
        public decimal TraLai { get; set; }
        public decimal TienThanhToan { get; set; }
        public int LoaiThanhToan { get; set; }
        public int ConNo { get; set; }
        public decimal CongNo { get; set; }
        public decimal Voucher { get; set; }
        public decimal TheTraTruoc { get; set; }
        public decimal TruTichLuy { get; set; }
        public decimal TienMat { get; set; }
        public decimal ChuyenKhoan { get; set; }
        public decimal The { get; set; }

        public string TableId { get; set; }
        public string TableName { get; set; }
        public string CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerCode { get; set; }
        public string CustomerAddress { get; set; }
        public string CustomerPhone { get; set; }
    }

    /// <summary>Một phiếu thu/chi (TTHUCHI STATUS = 30) của người dùng trong ngày trên màn Thống kê cảm ứng.</summary>
    public sealed class TouchStatsCashFlowRow
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public DateTime Ngay { get; set; }
        public string ObjectName { get; set; }
        public string Description { get; set; }
        public decimal Thu { get; set; }
        public decimal Chi { get; set; }
    }

    /// <summary>Một dòng mặt hàng bán đã gộp nhóm (GROUP BY đơn vị tính, mã hàng, mã sẵn có, % giảm, đơn giá, tên hàng).</summary>
    public sealed class TouchStatsItemRow
    {
        public string UnitName { get; set; }
        public string ProductCode { get; set; }
        public string Barcode { get; set; }
        public decimal DiscountRate { get; set; }
        public decimal UnitPrice { get; set; }
        public string ItemName { get; set; }
        public decimal Quantity { get; set; }
        public decimal Amount { get; set; }
    }

    /// <summary>Các số tổng hiển thị trên thanh đầu màn Thống kê cảm ứng và truyền làm tham số in Báo cáo kết ca.</summary>
    public sealed class TouchStatsSummary
    {
        public decimal TienMat { get; set; }
        public decimal ChuyenKhoan { get; set; }
        public decimal TruTichLuy { get; set; }
        public decimal Voucher { get; set; }
        public decimal The { get; set; }
        public decimal TheTraTruoc { get; set; }
        public decimal CongNo { get; set; }
        public decimal TienThanhToan { get; set; }
        public decimal TongThu { get; set; }
        public decimal TongChi { get; set; }
        /// <summary>THU CHI = TongThu - TongChi.</summary>
        public decimal ThuChi { get; set; }
        /// <summary>TỔNG = TienMat + The + ChuyenKhoan + TongThu - TongChi (gốc không cộng voucher, thẻ trả trước, trừ tích lũy, công nợ).</summary>
        public decimal Tong { get; set; }
    }

    /// <summary>Trọn bộ dữ liệu đọc cho một ngày và một tài khoản trên màn Thống kê cảm ứng.</summary>
    public sealed class TouchStatsData
    {
        public DateTime SelectedDate { get; set; }
        public List<TouchStatsBillRow> Bills { get; set; }
        public List<TouchStatsCashFlowRow> CashFlows { get; set; }
        public List<TouchStatsItemRow> Items { get; set; }
        public TouchStatsSummary Summary { get; set; }

        public TouchStatsData()
        {
            Bills = new List<TouchStatsBillRow>();
            CashFlows = new List<TouchStatsCashFlowRow>();
            Items = new List<TouchStatsItemRow>();
            Summary = new TouchStatsSummary();
        }
    }
}
