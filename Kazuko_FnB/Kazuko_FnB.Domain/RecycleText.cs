namespace Kazuko_FnB.Domain
{
    /// <summary>Chữ thùng rác danh mục đúng app gốc (docs/specs/thung-rac-danh-muc.md §3, §6).</summary>
    public static class RecycleText
    {
        /// <summary>Nút cuối cây nhóm của danh mục có cây.</summary>
        public const string TrashNodeTitle = "Thùng rác";

        public const string RestoreMenu = "Khôi phục";
        public const string PermanentDeleteMenu = "Xóa vĩnh viễn";

        /// <summary>Hỏi khi bấm Xóa ở danh sách thường (đưa vào thùng rác).</summary>
        public static string MoveConfirm(int count)
        {
            return "Bạn có muốn chuyển (" + count + ") dữ liệu đang chọn tới thùng rác không?\n" +
                   "Lưu ý: Dữ liệu chưa bị xóa ra khỏi hệ thống, để xóa hẳn ra khỏi hệ thống bạn bấm Shift + Delete";
        }

        /// <summary>Hỏi khi Shift+Delete, hoặc Xóa khi đang ở thùng rác.</summary>
        public static string PermanentConfirm(int count)
        {
            return "Bạn có muốn xóa (" + count + ") dữ liệu đang chọn vĩnh viễn khỏi hệ thống không?";
        }

        public static string RestoreConfirm(int count)
        {
            return "Bạn có muốn khôi phục (" + count + ") dữ liệu được chọn không?";
        }

        /// <summary>Khôi phục bị chặn vì đã có bản đang dùng trùng tên/mã.</summary>
        public static string RestoreDuplicate(string kind, string name)
        {
            return "Không khôi phục được " + kind + " '" + (name ?? "") + "' vì đã có " + kind + " trùng tên hoặc mã đang dùng.";
        }

        /// <summary>Chỉ quản trị được xóa vĩnh viễn (spec §3, chưa xác minh quyền của gốc).</summary>
        public const string PermanentDeleteAdminOnly = "Chỉ tài khoản quản trị được xóa vĩnh viễn.";
    }
}
