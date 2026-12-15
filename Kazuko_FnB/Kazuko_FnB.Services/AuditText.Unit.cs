using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Lưu vết danh mục Đơn vị tính.</summary>
    public static partial class AuditText
    {
        public const string FuncUnit = "Đơn vị tính";

        public static List<ActivityLogEntry> UnitSavedEntries(
            string databasePath, UserSession session, bool isNew, string unitId, string name)
        {
            string note = (isNew ? "Thêm mới đơn vị tính: " : "Cập nhật đơn vị tính: ") + (name ?? "").Trim();
            return SingleEntry(databasePath, session, FuncUnit, unitId, name, note);
        }

        public static List<ActivityLogEntry> UnitRecycledEntries(
            string databasePath, UserSession session, string unitId, string name)
        {
            return SingleEntry(databasePath, session, FuncUnit, unitId, name, "Chuyển đơn vị tính vào thùng rác: " + (name ?? "").Trim());
        }

        public static List<ActivityLogEntry> UnitDeletedEntries(
            string databasePath, UserSession session, string unitId, string name)
        {
            return SingleEntry(databasePath, session, FuncUnit, unitId, name, "Xóa đơn vị tính: " + (name ?? "").Trim());
        }
    }
}
