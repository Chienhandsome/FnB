using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Bảng "nhãn → icon" riêng cho menu chuột phải (<see cref="Kazuko_FnB.UI.Controls.ThemedContextMenu"/>, kể cả menu con),
    /// không dùng chung luật của menu chính (<see cref="IconCatalog"/>). Icon là PNG trong Assets\icons, lấy qua
    /// <see cref="IconCatalog.Named"/>. Nhãn không khớp luật nào thì <see cref="ForItem"/> trả null và bộ vẽ menu rơi về
    /// ô glyph mặc định.
    /// Thứ tự quan trọng: mẫu dài/cụ thể đứng trước mẫu ngắn (vd. "xuất dữ liệu excel" trước "xuất",
    /// "chuyển thùng rác" trước "chuyển", "xóa vĩnh viễn" trước "xóa"). Mẫu bắt đầu bằng '^' chỉ khớp ở đầu nhãn, theo
    /// nguyên từ ("^in" khớp "In danh sách", "In…", không khớp "Tìm kiếm").
    /// </summary>
    public static class ContextMenuIcons
    {
        private static KeyValuePair<string, string> P(string key, string icon)
        {
            return new KeyValuePair<string, string>(key, icon);
        }

        private static readonly KeyValuePair<string, string>[] Rules =
        {
            // Xuất / nhập Excel (trước "xuất", "nhập")
            P("xuất dữ liệu excel", "export"), P("xuất ra excel", "export"), P("xuất excel", "export"),
            P("nhập dữ liệu excel", "import"), P("nhập từ excel", "import"), P("nhập excel", "import"),

            // Khôi phục / thùng rác / xóa (khôi phục trước thùng rác; thùng rác trước xóa, chuyển)
            P("khôi phục", "undo"), P("phục hồi", "undo"), P("hoàn tác", "undo"),
            P("chuyển thùng rác", "empty_trash"), P("thùng rác", "empty_trash"),
            P("xóa vĩnh viễn", "delete_row"), P("xóa", "delete_row"), P("hủy", "delete_row"),

            // Thanh toán, công nợ
            P("thanh toán", "paid"), P("tt chung", "paid"), P("trả nợ", "paid"), P("thu nợ", "paid"),
            P("thu tiền", "paid"), P("tạm ứng", "paid"),

            // Sơ đồ bàn
            P("chuyển bàn", "in_transit"), P("chuyển kho", "in_transit"), P("chuyển", "in_transit"),
            P("gộp", "link"), P("tách", "expand"), P("mở bàn", "approve"),
            P("trả món", "undo"), P("gọi món", "plus"),

            // Khay hệ thống, đóng
            P("mở lại", "expand"), P("mở rộng", "expand"), P("thu gọn", "collapse"),
            P("thoát", "cancel"), P("đóng", "cancel"),

            // Thêm, sửa, sao chép, làm mới
            P("thêm", "plus"), P("tạo", "plus"),
            P("chỉnh sửa", "view_details"), P("sửa", "view_details"), P("đổi tên", "view_details"),
            P("sao chép", "document"), P("nhân bản", "document"),
            P("làm mới", "refresh"), P("tải lại", "refresh"), P("refresh", "refresh"),

            // Xuất, nhập, in ("đăng nhập" trước "nhập")
            P("đăng nhập", "key"), P("xuất", "export"), P("nhập", "import"),
            P("^in", "print"), P("máy in", "print"),

            // Sắp xếp, lọc, tìm, cột
            P("sắp xếp", "alphabetical_sorting_az"), P("lọc", "filled_filter"),
            P("tìm kiếm", "search"), P("tìm", "search"),
            P("cột hiển thị", "add_column"), P("hiển thị", "add_column"), P("tự động dãn", "expand"),
            P("thuộc tính", "info"), P("thông tin", "info"), P("chi tiết", "view_details"),

            // Lưu, duyệt, khóa
            P("lưu", "ok"), P("đồng ý", "ok"), P("duyệt", "approve"), P("xác nhận", "approve"),
            P("mở khóa", "key"), P("khóa", "key"), P("đổi mật khẩu", "key"),

            // Chấm công (PayrollView): "Xóa chấm công" đã bị "xóa" bắt ở trên
            P("đi làm", "approve"), P("nghỉ không phép", "cancel"), P("nghỉ có phép", "calendar"), P("nghỉ", "calendar"),
            P("chấm công", "overtime"), P("làm thêm", "overtime"), P("tăng ca", "overtime"),

            // Ngày, khoảng ngày, lịch, đặt phòng/bàn
            P("số ngày xem", "calendar"), P(" ngày", "calendar"), P("hôm nay", "calendar"), P("hôm qua", "calendar"),
            P("tuần", "calendar"), P("tháng", "calendar"), P("quý", "calendar"),
            P("năm nay", "calendar"), P("năm ngoái", "calendar"),
            P("đặt phòng", "calendar"), P("đặt bàn", "calendar"), P("đặt trước", "calendar"),

            // Khác
            P("cập nhật", "synchronize"), P("tặng", "like"), P("đặt giá trị", "settings"), P("biểu tượng", "gallery"),
            P("lịch sử", "timeline"), P("thống kê", "statistics"), P("báo cáo", "statistics"),
            P("cấu hình", "settings"), P("cài đặt", "settings"), P("tùy chỉnh", "settings"),
            P("ảnh", "gallery")
        };

        /// <summary>Tên icon (không đuôi) cho nhãn menu chuột phải; null nếu không khớp luật nào.</summary>
        public static string NameFor(string label)
        {
            string t = Normalize(label);
            if (t.Length == 0)
                return null;
            foreach (KeyValuePair<string, string> r in Rules)
            {
                if (Matches(t, r.Key))
                    return r.Value;
            }
            return null;
        }

        /// <summary>Icon PNG cho nhãn menu chuột phải; null nếu nhãn không khớp hoặc thiếu file ảnh.</summary>
        public static Image ForItem(string label)
        {
            string name = NameFor(label);
            return name == null ? null : IconCatalog.Named(name);
        }

        private static bool Matches(string text, string key)
        {
            if (key[0] == '^')
            {
                string word = key.Substring(1);
                return text == word || text.StartsWith(word + " ", StringComparison.Ordinal);
            }
            return text.IndexOf(key, StringComparison.Ordinal) >= 0;
        }

        /// <summary>Chữ thường, bỏ ký tự gạch phím tắt (&amp;), bỏ dấu ba chấm và mũi tên ở cuối.</summary>
        private static string Normalize(string label)
        {
            if (string.IsNullOrEmpty(label))
                return "";
            var sb = new StringBuilder(label.Length);
            foreach (char c in label)
            {
                if (c != '&')
                    sb.Append(c);
            }
            string t = sb.ToString().Trim().ToLowerInvariant();
            int end = t.Length;
            while (end > 0 && IsTrailing(t[end - 1]))
                end--;
            return t.Substring(0, end);
        }

        private static bool IsTrailing(char c)
        {
            return c == '.' || c == '\u2026' || c == ' ' || c == '\u25B8' || c == '\u25BE' || c == '\u25BC' || c == '\u25BA';
        }
    }
}
