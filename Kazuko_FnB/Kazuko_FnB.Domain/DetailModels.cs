using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Kiểu hiển thị của một cột trên lưới tab liên quan (pane dưới lưới danh mục).</summary>
    public enum DetailKind
    {
        Text,
        Money,
        Date,
        DateTime,
        Bool
    }

    /// <summary>Một cột của lưới tab liên quan: tên cột trong kết quả truy vấn + tiêu đề + kiểu hiển thị.</summary>
    public sealed class DetailColumn
    {
        public string Field { get; set; }
        public string Header { get; set; }
        public DetailKind Kind { get; set; }
        public int Width { get; set; }
        /// <summary>Cột thật của bảng đang hiện.</summary>
        public string SourceColumn { get; set; }
        /// <summary>Bảng được trỏ tới nếu là cột tham chiếu (hiện tên thay cho ID).</summary>
        public string RefTable { get; set; }
        /// <summary>Cột lấy ở bảng được trỏ tới (NAME hoặc CODE).</summary>
        public string RefField { get; set; }
    }

    /// <summary>
    /// Một tab liên quan dưới lưới (như No1TreeGrid.LoadReferences của app gốc): tab = một bảng trỏ tới bảng đang
    /// xem qua khóa ngoại (SCOLUMN.REFTABLEID), tiêu đề lấy từ SFORM (FORMTYPE = 0, kèm LOAI) hoặc từ
    /// STABLEDESC.DESCRIPTION khi không có form.
    /// </summary>
    public sealed class DetailTab
    {
        public string Title { get; set; }
        /// <summary>Bảng hiện trên lưới.</summary>
        public string TableName { get; set; }
        /// <summary>ID của bảng trỏ tới bảng đang xem (dùng cho cấu hình ẩn tab, đổi tên tab).</summary>
        public string TableId { get; set; }
        /// <summary>Cột khóa ngoại trỏ tới dòng đang chọn (vd. DBANID, TDATHANGID).</summary>
        public string KeyColumn { get; set; }
        /// <summary>Các cột khóa ngoại khác cùng trỏ tới bảng đang xem (ghép bằng OR).</summary>
        public List<string> ExtraKeyColumns { get; set; }
        /// <summary>
        /// Bảng con chứa khóa ngoại khi lưới hiện bảng cha của nó (lọc bằng EXISTS); null nếu khóa nằm ngay trên
        /// bảng đang hiện.
        /// </summary>
        public string LinkTable { get; set; }
        /// <summary>LOAI của form tạo ra tab; -1 = không lọc theo LOAI.</summary>
        public int Loai { get; set; }
        public List<DetailColumn> Columns { get; set; }
    }

    /// <summary>Quyền và phạm vi dữ liệu của người đang xem tab.</summary>
    public sealed class DetailAccess
    {
        public bool IsAdmin { get; set; }
        public string UserId { get; set; }
        /// <summary>Cửa hàng của phiên; rỗng thì đọc TNGUOIDUNGTHEOCUAHANG theo UserId.</summary>
        public List<string> StoreIds { get; set; }
        /// <summary>Có quyền Xem trên chức năng (SFUNCTION.NAME)?</summary>
        public Func<string, bool> CanView { get; set; }

        public static DetailAccess Full()
        {
            return new DetailAccess { IsAdmin = true, StoreIds = new List<string>(), CanView = name => true };
        }
    }

    /// <summary>Tham chiếu tới bản ghi gốc của một dòng trên lưới chỉ-xem (dùng cho hộp Thuộc tính).</summary>
    public sealed class DetailRecordRef
    {
        public string TableName { get; set; }
        public string DisplayTypeName { get; set; }
        public string RecordId { get; set; }
    }

    /// <summary>Thông tin khởi tạo và sửa đổi gần nhất của một bản ghi (hộp Thuộc tính).</summary>
    public sealed class RecordAuditInfo
    {
        public string DisplayTypeName { get; set; }
        public DateTime? TimeCreated { get; set; }
        public string UserCreatedName { get; set; }
        public DateTime? TimeModified { get; set; }
        public string UserModifiedName { get; set; }
    }
}
