using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    public enum MenuAction
    {
        OpenTab,
        Logout,
        Exit
    }

    /// <summary>Một mục menu / nút thanh công cụ / lối tắt, dựng từ SMENU và các mục cố định.</summary>
    public sealed class MenuNode
    {
        public MenuNode()
        {
            Children = new List<MenuNode>();
        }

        public string Id { get; set; }
        /// <summary>Tên hiển thị (đã bỏ '&amp;' của DB và đổi chữ HOA thành chữ thường đầu câu).</summary>
        public string Title { get; set; }
        /// <summary>Tên gốc trong DB, giữ để đối chiếu.</summary>
        public string RawName { get; set; }
        public string SortOrder { get; set; }
        public string ParentId { get; set; }
        public List<MenuNode> Children { get; private set; }
        public bool IsSeparator { get; set; }
        public bool Hidden { get; set; }
        /// <summary>SFUNCTION.ID kiểm quyền (từ SMENU.SFUNCTIONID); rỗng = không kiểm.</summary>
        public string FunctionId { get; set; }
        /// <summary>Tên SFUNCTION kiểm quyền cho mục cố định trong mã; rỗng = không kiểm.</summary>
        public string FunctionName { get; set; }
        /// <summary>Mã phím tắt dạng số (giá trị <c>System.Windows.Forms.Keys</c>), 0 = không có; UI tự đổi sang Keys.</summary>
        public int Shortcut { get; set; }
        public bool InToolbar { get; set; }
        public int ToolbarIndex { get; set; }
        public string ToolbarTitle { get; set; }
        /// <summary>Tên đầy đủ khi Title đã được rút gọn để hiển thị (vd. nút thanh công cụ); dùng cho tooltip và chọn icon.</summary>
        public string FullTitle { get; set; }
        public MenuAction Action { get; set; }
        /// <summary>SMENU.STABLEDESCID: bảng nhập liệu dựng màn danh mục chung; rỗng nếu mục này không dựa vào bảng.</summary>
        public string StableDescId { get; set; }
        /// <summary>SMENU.SFORMID: form gắn với mục menu (vd. Danh mục phiếu thu / chi); rỗng nếu không gắn form.</summary>
        public string FormId { get; set; }
        /// <summary>SMENU.OPERATION: 0 = mở danh mục thường; số khác = thao tác riêng (vd. 7 = gửi tin nhắn).</summary>
        public int Operation { get; set; }
        /// <summary>SMENU.LOAI: với phiếu thu/chi, 0 = phiếu thu, 1 = phiếu chi.</summary>
        public int Loai { get; set; }
        /// <summary>SMENU.VISIBLECONFIGID: ID cấu hình trong SCONFIG quyết định hiện (INTVALUE = 30) hay ẩn menu; rỗng = không lọc.</summary>
        public string VisibleConfigId { get; set; }
        /// <summary>SREPORT.ID của mục báo cáo lá trong cây menu Báo cáo; rỗng nếu không phải mục báo cáo từ SREPORT.</summary>
        public string ReportId { get; set; }

        public bool IsLeaf
        {
            get { return Children.Count == 0; }
        }
    }

    /// <summary>Nhóm thẻ trên màn "Truy cập nhanh".</summary>
    public sealed class QuickGroup
    {
        public QuickGroup()
        {
            Items = new List<MenuNode>();
        }

        public string Title { get; set; }
        public string Glyph { get; set; }
        /// <summary>Số cột các hàng trong thẻ; 0 hoặc 1 = một cột.</summary>
        public int Columns { get; set; }
        public List<MenuNode> Items { get; private set; }
    }

    public sealed class MenuModel
    {
        public MenuModel()
        {
            Roots = new List<MenuNode>();
            Toolbar = new List<MenuNode>();
            QuickGroups = new List<QuickGroup>();
        }

        public List<MenuNode> Roots { get; private set; }
        public List<MenuNode> Toolbar { get; private set; }
        public List<QuickGroup> QuickGroups { get; private set; }
    }
}
