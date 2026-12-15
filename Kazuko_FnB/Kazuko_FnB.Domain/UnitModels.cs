namespace Kazuko_FnB.Domain
{
    /// <summary>Một đơn vị tính (DDONVITINH), spec docs/specs/danh-muc-don-vi-tinh.md.</summary>
    public sealed class UnitRow
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Note { get; set; }
        /// <summary>Ảnh (icon) trong thư viện SIMAGE; null nếu không có.</summary>
        public string ImageId { get; set; }
    }

    /// <summary>Chữ danh mục Đơn vị tính đúng app gốc (bằng chứng 15/12, spec §3).</summary>
    public static class UnitText
    {
        public const string TableName = "DDONVITINH";
        public const string Kind = "Đơn vị tính";
        public const string NameEmpty = "Trường \"Tên đơn vị tính\" không được trống!";
        public const string Gone = "Đơn vị tính không còn tồn tại.";

        public static string NameDuplicate(string name)
        {
            return "Đơn vị tính '" + (name ?? "") + "' đã tồn tại trong hệ thống!";
        }

        public static string MoveConfirm(string name)
        {
            return "Bạn có muốn chuyển Đơn vị tính '" + (name ?? "") + "' tới thùng rác không?";
        }

        public static string RestoreConfirm(string name)
        {
            return "Bạn có muốn khôi phục Đơn vị tính '" + (name ?? "") + "' không?";
        }

        public static string PermanentConfirm(string name)
        {
            return "Bạn có muốn xóa Đơn vị tính '" + (name ?? "") + "' vĩnh viễn khỏi hệ thống không?";
        }

        public static string Blocked(string name, int count)
        {
            return "Không thể xóa Đơn vị tính '" + (name ?? "") + "' vì còn " + count + " liên kết tới Đơn vị tính này.";
        }
    }
}
