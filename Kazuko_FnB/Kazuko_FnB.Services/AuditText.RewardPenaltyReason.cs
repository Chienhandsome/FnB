using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Lưu vết danh mục Lý do thưởng phạt.</summary>
    public static partial class AuditText
    {
        public const string FuncRewardPenaltyReason = "Lý do thưởng phạt";

        public static List<ActivityLogEntry> RewardPenaltyReasonSavedEntries(
            string databasePath, UserSession session, bool isNew, string reasonId, string name)
        {
            string note = (isNew ? "Thêm mới lý do thưởng phạt: " : "Cập nhật lý do thưởng phạt: ") + (name ?? "").Trim();
            return SingleEntry(databasePath, session, FuncRewardPenaltyReason, reasonId, name, note);
        }

        public static List<ActivityLogEntry> RewardPenaltyReasonRecycledEntries(
            string databasePath, UserSession session, string reasonId, string name)
        {
            return SingleEntry(databasePath, session, FuncRewardPenaltyReason, reasonId, name, "Chuyển lý do thưởng phạt vào thùng rác: " + (name ?? "").Trim());
        }

        public static List<ActivityLogEntry> RewardPenaltyReasonDeletedEntries(
            string databasePath, UserSession session, string reasonId, string name)
        {
            return SingleEntry(databasePath, session, FuncRewardPenaltyReason, reasonId, name, "Xóa lý do thưởng phạt: " + (name ?? "").Trim());
        }
    }
}
