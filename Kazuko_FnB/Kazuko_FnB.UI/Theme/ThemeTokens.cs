using System.Drawing;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.Theme
{
    /// <summary>
    /// Một bảng màu = một bộ token. Màn hình nghiệp vụ đọc màu từ đây,
    /// không hard-code màu trực tiếp.
    /// </summary>
    public sealed class ThemeTokens
    {
        public string Name { get; set; }

        // Thông tin hiển thị trên thẻ ở màn "Giao diện chương trình".
        public string Tag { get; set; }
        public string Audience { get; set; }
        public string Description { get; set; }

        public Color Background { get; set; }
        public Color Surface { get; set; }
        public Color Text { get; set; }
        public Color TextMuted { get; set; }
        public Color Primary { get; set; }
        public Color OnPrimary { get; set; }
        public Color Accent { get; set; }
        public Color Border { get; set; }
        public Color Danger { get; set; }
        /// <summary>Cảnh báo mức vừa (cam hổ phách), tách khỏi Danger (đỏ) và Accent (mỗi bảng màu một kiểu).</summary>
        public Color Warning { get; set; }
        public Color Success { get; set; }
        public Color Info { get; set; }

        // Màu nút theo việc (spec style-v8 V8-1) và nền ô bắt buộc / nút Đóng (V8-2, §4).
        // Bảng màu không khai thì lấy màu suy ra (getter), để bảng màu tạo tay vẫn chạy.
        private Color _roleAdd, _roleEdit, _roleExcel, _rolePrint, _neutral, _requiredFill, _gridInputFill, _gridEditingFill;

        /// <summary>Nút Thêm / Tạo mới. Mặc định = <see cref="Success"/>.</summary>
        public Color RoleAdd
        {
            get { return _roleAdd.IsEmpty ? Success : _roleAdd; }
            set { _roleAdd = value; }
        }

        /// <summary>Nút Chỉnh sửa. Mặc định = <see cref="Info"/>.</summary>
        public Color RoleEdit
        {
            get { return _roleEdit.IsEmpty ? Info : _roleEdit; }
            set { _roleEdit = value; }
        }

        /// <summary>Nút Thêm excel / Xuất excel / Nhập excel (xanh rêu). Mặc định = Success tối hơn.</summary>
        public Color RoleExcel
        {
            get { return _roleExcel.IsEmpty ? Color.FromArgb(Success.R * 4 / 5, Success.G * 4 / 5, Success.B * 4 / 5) : _roleExcel; }
            set { _roleExcel = value; }
        }

        /// <summary>Nút In / Xem in (tím). Mặc định = <see cref="Accent"/>.</summary>
        public Color RolePrint
        {
            get { return _rolePrint.IsEmpty ? Accent : _rolePrint; }
            set { _rolePrint = value; }
        }

        /// <summary>Nút Đóng / Hủy (xám, chữ trắng). Mặc định = <see cref="TextMuted"/>.</summary>
        public Color Neutral
        {
            get { return _neutral.IsEmpty ? TextMuted : _neutral; }
            set { _neutral = value; }
        }

        /// <summary>Nền ô bắt buộc (vàng kem nhạt). Mặc định = <see cref="Surface"/>.</summary>
        public Color RequiredFill
        {
            get { return _requiredFill.IsEmpty ? Surface : _requiredFill; }
            set { _requiredFill = value; }
        }

        /// <summary>Nền ô sửa được trên lưới (phân biệt với ô chỉ đọc). Mặc định = pha Surface về Primary 12%.</summary>
        public Color GridInputFill
        {
            get
            {
                if (!_gridInputFill.IsEmpty)
                    return _gridInputFill;
                return Color.FromArgb(
                    (int)(Surface.R + (Primary.R - Surface.R) * 0.12f),
                    (int)(Surface.G + (Primary.G - Surface.G) * 0.12f),
                    (int)(Surface.B + (Primary.B - Surface.B) * 0.12f));
            }
            set { _gridInputFill = value; }
        }

        /// <summary>Nền ô đang gõ trên lưới (sáng hơn <see cref="GridInputFill"/>). Mặc định = trắng.</summary>
        public Color GridEditingFill
        {
            get { return _gridEditingFill.IsEmpty ? Color.White : _gridEditingFill; }
            set { _gridEditingFill = value; }
        }
    }
}
