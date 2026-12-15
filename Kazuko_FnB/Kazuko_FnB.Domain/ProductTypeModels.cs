namespace Kazuko_FnB.Domain
{
    /// <summary>Một loại mặt hàng (DLOAIMATHANG), spec docs/specs/loai-mat-hang-khac.md.</summary>
    public sealed class ProductTypeRow
    {
        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>Ảnh (icon) trong thư viện SIMAGE; null nếu không có.</summary>
        public string ImageId { get; set; }
        public bool CanSell { get; set; }
        public bool HasStock { get; set; }
        public bool HasRecipe { get; set; }
        public string Note { get; set; }
    }

    /// <summary>Chữ danh mục Loại mặt hàng theo app gốc (spec docs/specs/loai-mat-hang-khac.md §1, §2).</summary>
    public static class ProductTypeText
    {
        public const string TableName = "DLOAIMATHANG";
        public const string StableDescId = "5e8762f9-c48d-4885-b647-425dbbfcb3fd";
        public const string Kind = "Loại mặt hàng";
        public const string CatalogTitle = "Loại mặt hàng";
        public const string CatalogSubtitle = "Cho phép bạn quản lý và chỉnh sửa danh mục loại mặt hàng";
        public const string NameEmpty = "Trường \"Tên loại mặt hàng\" không được trống!";
        public const string Gone = "Loại mặt hàng không còn tồn tại.";

        public static string NameDuplicate(string name)
        {
            return "Loại mặt hàng '" + (name ?? "") + "' đã tồn tại trong hệ thống!";
        }

        public static string MoveConfirm(string name)
        {
            return "Bạn có muốn chuyển Loại mặt hàng '" + (name ?? "") + "' tới thùng rác không?";
        }

        public static string RestoreConfirm(string name)
        {
            return "Bạn có muốn khôi phục Loại mặt hàng '" + (name ?? "") + "' không?";
        }

        public static string PermanentConfirm(string name)
        {
            return "Bạn có muốn xóa Loại mặt hàng '" + (name ?? "") + "' vĩnh viễn khỏi hệ thống không?";
        }

        public static string Blocked(string name, int count)
        {
            return "Không thể xóa Loại mặt hàng '" + (name ?? "") + "' vì còn " + count + " liên kết tới Loại mặt hàng này.";
        }
    }
}
