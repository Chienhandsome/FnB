using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Lưu vết danh mục Mục đích đặt.</summary>
    public static partial class AuditText
    {
        public const string FuncBookingPurpose = "Mục đích đặt";

        public static List<ActivityLogEntry> BookingPurposeSavedEntries(
            string databasePath, UserSession session, bool isNew, string purposeId, string name)
        {
            string note = (isNew ? "Thêm mới mục đích đặt: " : "Cập nhật mục đích đặt: ") + (name ?? "").Trim();
            return SingleEntry(databasePath, session, FuncBookingPurpose, purposeId, name, note);
        }

        public static List<ActivityLogEntry> BookingPurposeRecycledEntries(
            string databasePath, UserSession session, string purposeId, string name)
        {
            return SingleEntry(databasePath, session, FuncBookingPurpose, purposeId, name, "Chuyển mục đích đặt vào thùng rác: " + (name ?? "").Trim());
        }

        public static List<ActivityLogEntry> BookingPurposeDeletedEntries(
            string databasePath, UserSession session, string purposeId, string name)
        {
            return SingleEntry(databasePath, session, FuncBookingPurpose, purposeId, name, "Xóa mục đích đặt: " + (name ?? "").Trim());
        }
    }
}
