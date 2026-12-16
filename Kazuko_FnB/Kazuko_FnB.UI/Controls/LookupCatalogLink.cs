using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Liên kết danh mục gắn vào <see cref="LookupCombo"/> để bật thanh chân bốn nút
    /// Thêm / Sửa / Tải / Danh mục trong danh sách xổ (docs/specs/icon-menu-o-nhap-nut-combo).
    /// </summary>
    internal sealed class LookupCatalogLink
    {
        public LookupCatalogLink()
        {
            CanAdd = true;
            CanEdit = true;
            CanView = true;
        }

        /// <summary>Tên danh mục dùng cho tooltip (ví dụ: "Nhóm mặt hàng").</summary>
        public string CatalogName { get; set; }

        /// <summary>
        /// Khóa danh mục dùng chung (ví dụ: "DNHOMMATHANG") để đồng bộ nạp lại các combo cùng danh mục
        /// trong cùng dialog sau khi Thêm, Sửa hoặc đóng Danh mục.
        /// </summary>
        public string CatalogKey { get; set; }

        /// <summary>Hàm nạp lại danh sách mục từ repository/service.</summary>
        public Func<IList<LookupItem>> LoadItems { get; set; }

        /// <summary>Hàm mở dialog Thêm mới (chủ là dialog chứa combo); trả về Id mục vừa lưu hoặc null nếu hủy.</summary>
        public Func<IWin32Window, string> OpenAdd { get; set; }

        /// <summary>Hàm mở dialog Sửa cho mục đang chọn theo Id (modal, chủ là dialog chứa combo).</summary>
        public Action<IWin32Window, string> OpenEdit { get; set; }

        /// <summary>Hàm mở màn danh mục dạng dialog (chủ là dialog chứa combo).</summary>
        public Action<IWin32Window> OpenCatalog { get; set; }

        /// <summary>Quyền Thêm trên danh mục đích (dùng khi <see cref="CanAddEvaluator"/> là null).</summary>
        public bool CanAdd { get; set; }

        /// <summary>Quyền Sửa trên danh mục đích (dùng khi <see cref="CanEditEvaluator"/> là null).</summary>
        public bool CanEdit { get; set; }

        /// <summary>Quyền Xem trên danh mục đích (dùng khi <see cref="CanViewEvaluator"/> là null).</summary>
        public bool CanView { get; set; }

        /// <summary>Hàm đánh giá lại quyền Thêm lúc xổ danh sách (ưu tiên hơn <see cref="CanAdd"/> nếu khác null).</summary>
        public Func<bool> CanAddEvaluator { get; set; }

        /// <summary>Hàm đánh giá lại quyền Sửa lúc xổ danh sách (ưu tiên hơn <see cref="CanEdit"/> nếu khác null).</summary>
        public Func<bool> CanEditEvaluator { get; set; }

        /// <summary>Hàm đánh giá lại quyền Xem lúc xổ danh sách (ưu tiên hơn <see cref="CanView"/> nếu khác null).</summary>
        public Func<bool> CanViewEvaluator { get; set; }

        /// <summary>Mục nào sửa được (null = mọi mục); dùng cho mục tổng hợp không phải bản ghi, vd. "Tất cả các kho".</summary>
        public Func<string, bool> CanEditItem { get; set; }

        public bool IsEditableItem(string id)
        {
            return CanEditItem == null || CanEditItem(id);
        }

        public bool ResolveCanAdd()
        {
            return CanAddEvaluator != null ? CanAddEvaluator() : CanAdd;
        }

        public bool ResolveCanEdit()
        {
            return CanEditEvaluator != null ? CanEditEvaluator() : CanEdit;
        }

        public bool ResolveCanView()
        {
            return CanViewEvaluator != null ? CanViewEvaluator() : CanView;
        }
    }
}
