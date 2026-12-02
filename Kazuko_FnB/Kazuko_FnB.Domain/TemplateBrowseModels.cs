using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Một mẫu in trong danh sách xem (chỉ ID và tên; không đọc nội dung mẫu).</summary>
    public sealed class TemplateRow
    {
        public string Id { get; set; }
        public string Name { get; set; }
    }

    /// <summary>
    /// Thư mục mẫu in của tab "Mẫu hóa đơn" (cấu hình hệ thống). Không có bảng thư mục riêng: thư mục suy ra từ mẫu đang dùng
    /// (xem docs/specs/mau-hoa-don.md §3).
    /// </summary>
    public sealed class TemplateFolderRow
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public List<TemplateRow> Templates { get; set; }
    }
}
