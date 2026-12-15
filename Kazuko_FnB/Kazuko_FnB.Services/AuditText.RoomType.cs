using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Lưu vết danh mục Loại phòng.</summary>
    public static partial class AuditText
    {
        public const string FuncRoomType = "Danh mục loại phòng";

        public static List<ActivityLogEntry> RoomTypeSavedEntries(
            string databasePath, UserSession session, bool isNew, string roomTypeId, string name)
        {
            string note = (isNew ? "Thêm mới loại phòng: " : "Cập nhật loại phòng: ") + (name ?? "").Trim();
            return SingleEntry(databasePath, session, FuncRoomType, roomTypeId, name, note);
        }

        public static List<ActivityLogEntry> RoomTypeRecycledEntries(
            string databasePath, UserSession session, string roomTypeId, string name)
        {
            return SingleEntry(databasePath, session, FuncRoomType, roomTypeId, name, "Chuyển loại phòng vào thùng rác: " + (name ?? "").Trim());
        }

        public static List<ActivityLogEntry> RoomTypeDeletedEntries(
            string databasePath, UserSession session, string roomTypeId, string name)
        {
            return SingleEntry(databasePath, session, FuncRoomType, roomTypeId, name, "Xóa loại phòng: " + (name ?? "").Trim());
        }
    }
}
