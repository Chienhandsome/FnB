using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Lưu vết danh mục Tỉnh thành.</summary>
    public static partial class AuditText
    {
        public const string FuncProvince = "Tỉnh thành";

        public static List<ActivityLogEntry> ProvinceSavedEntries(
            string databasePath, UserSession session, bool isNew, string provinceId, string name)
        {
            string note = (isNew ? "Thêm mới tỉnh thành: " : "Cập nhật tỉnh thành: ") + (name ?? "").Trim();
            return SingleEntry(databasePath, session, FuncProvince, provinceId, name, note);
        }

        public static List<ActivityLogEntry> ProvinceRecycledEntries(
            string databasePath, UserSession session, string provinceId, string name)
        {
            return SingleEntry(databasePath, session, FuncProvince, provinceId, name, "Chuyển tỉnh thành vào thùng rác: " + (name ?? "").Trim());
        }

        public static List<ActivityLogEntry> ProvinceDeletedEntries(
            string databasePath, UserSession session, string provinceId, string name)
        {
            return SingleEntry(databasePath, session, FuncProvince, provinceId, name, "Xóa tỉnh thành: " + (name ?? "").Trim());
        }
    }
}
