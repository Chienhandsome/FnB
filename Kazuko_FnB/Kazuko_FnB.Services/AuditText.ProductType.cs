using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Lưu vết danh mục Loại mặt hàng.</summary>
    public static partial class AuditText
    {
        public const string FuncProductType = "Loại mặt hàng";

        public static List<ActivityLogEntry> ProductTypeSavedEntries(
            string databasePath, UserSession session, bool isNew, string typeId, string name)
        {
            string note = (isNew ? "Thêm mới loại mặt hàng: " : "Cập nhật loại mặt hàng: ") + (name ?? "").Trim();
            return SingleEntry(databasePath, session, FuncProductType, typeId, name, note);
        }

        public static List<ActivityLogEntry> ProductTypeRecycledEntries(
            string databasePath, UserSession session, string typeId, string name)
        {
            return SingleEntry(databasePath, session, FuncProductType, typeId, name, "Chuyển loại mặt hàng vào thùng rác: " + (name ?? "").Trim());
        }

        public static List<ActivityLogEntry> ProductTypeDeletedEntries(
            string databasePath, UserSession session, string typeId, string name)
        {
            return SingleEntry(databasePath, session, FuncProductType, typeId, name, "Xóa loại mặt hàng: " + (name ?? "").Trim());
        }
    }
}
