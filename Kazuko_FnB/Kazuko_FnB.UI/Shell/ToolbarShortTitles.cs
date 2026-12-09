using System;
using System.Collections.Generic;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Nhãn rút gọn cho nút thanh công cụ (chỉ hiển thị; tên đầy đủ vẫn ở tooltip, menu và DB không đổi).
    /// Áp cho cả nút mặc định lẫn nút người dùng thêm qua "Tùy chỉnh". Tên không có trong bảng giữ nguyên.
    /// </summary>
    internal static class ToolbarShortTitles
    {
        private static readonly Dictionary<string, string> Map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Hoạt động, báo cáo
            { "Sử dụng dịch vụ", "Dịch vụ" },
            { "Quản lý bán hàng", "Quản lý" },
            { "Điều chỉnh hóa đơn", "Điều chỉnh" },
            { "Thống kê doanh thu", "Doanh thu" },
            { "Thống kê mặt hàng bán", "Mặt hàng" },
            { "Chi tiết hoạt động", "Hoạt động" },
            { "Chi tiết hoạt động ngày", "Hoạt động" },
            { "Tổng hợp KQKD", "KQKD" },
            { "Tổng hợp kết quả kinh doanh", "KQKD" },
            { "Lưu vết hoạt động", "Lưu vết" },
            { "Kiểm soát order", "Order" },
            { "Khách đặt hàng", "Đặt hàng" },
            { "Danh mục hóa đơn hủy", "HĐ hủy" },
            { "Thông báo sửa chữa", "Sửa chữa" },
            { "Danh sách HĐĐT", "HĐĐT" },

            // Danh mục
            { "Danh mục mặt hàng", "Hàng hóa" },
            { "Danh mục bảng giá", "Bảng giá" },
            { "Danh mục bàn khu vực", "Bàn" },
            { "Danh mục cửa hàng", "Cửa hàng" },
            { "Danh mục kho hàng", "Kho hàng" },
            { "Danh mục khách hàng", "Khách hàng" },
            { "Danh mục nhà cung cấp", "NCC" },
            { "Danh mục đợt khuyến mại", "Khuyến mại" },
            { "Danh mục voucher", "Voucher" },
            { "Danh mục thẻ trả trước", "Thẻ trả trước" },
            { "Danh mục loại phòng", "Loại phòng" },
            { "Danh mục mật khẩu wifi", "Wifi" },
            { "Khách hàng thân thiết", "Thân thiết" },
            { "Gửi tin nhắn tới khách hàng", "Tin nhắn" },

            // Kho
            { "Nhập hàng vào kho", "Nhập kho" },
            { "Kiểm kê kho", "Kiểm kê" },
            { "Tồn nhiều kho", "Nhiều kho" },
            { "Tồn kho ban đầu", "Tồn đầu" },
            { "Tính lại giá vốn", "Giá vốn" },
            { "Xuất lại định lượng", "Định lượng" },

            // Công nợ, quỹ
            { "Công nợ khách hàng", "Nợ KH" },
            { "Công nợ nhà cung cấp", "Nợ NCC" },
            { "Công nợ khách hàng ban đầu", "Nợ KH đầu" },
            { "Công nợ khách hàng ban đâu", "Nợ KH đầu" },   // DB gốc viết sai dấu
            { "Công nợ nhà cung cấp ban đầu", "Nợ NCC đầu" },
            { "Tạo phiếu thu", "Phiếu thu" },
            { "Tạo phiếu chi", "Phiếu chi" },
            { "Danh mục phiếu thu", "DS phiếu thu" },
            { "Danh mục phiếu chi", "DS phiếu chi" },
            { "Danh mục lý do thu chi", "Lý do thu chi" },
            { "Danh mục tài khoản ngân hàng", "Ngân hàng" },

            // Nhân sự
            { "Danh mục nhân viên", "Nhân viên" },
            { "Danh mục ca làm việc", "Ca làm" },
            { "Tạm ứng lương", "Tạm ứng" },

            // Quản trị
            { "Cấu hình máy in", "Máy in" },
            { "Cấu hình máy in hóa đơn theo khu vực", "Máy in" },
            { "Thiết kế giao diện màn cảm ứng", "Màn cảm ứng" },
            { "Nhập dữ liệu từ hệ thống cũ", "Nhập dữ liệu" },
            { "Đăng ký bản quyền máy tính bảng", "Bản quyền" }
        };

        /// <summary>Nhãn ngắn của <paramref name="title"/>; không có trong bảng thì trả nguyên tên.</summary>
        public static string Get(string title)
        {
            string key = (title ?? "").Trim();
            string shortTitle;
            return Map.TryGetValue(key, out shortTitle) ? shortTitle : title;
        }
    }
}
