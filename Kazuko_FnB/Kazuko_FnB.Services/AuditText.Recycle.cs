using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Lưu vết chuyển vào thùng rác (nhóm 1, 2, khách hàng, cách đặt bàn, ghi chú món):
    /// cùng mẫu <see cref="BookingPurposeRecycledEntries"/> ("Chuyển &lt;tên danh mục&gt; vào thùng rác: &lt;tên&gt;").
    /// Xóa vĩnh viễn vẫn dùng các hàm <c>*DeletedEntries</c>.
    /// </summary>
    public static partial class AuditText
    {
        // ------------------------------------------------------------------ Dựng câu NOTE

        public static string ProductRecycled(string productName)
        {
            return Clip("Chuyển mặt hàng vào thùng rác: " + (productName ?? "").Trim());
        }

        public static string CustomerRecycled(string name, string code)
        {
            return Clip("Chuyển khách hàng vào thùng rác: " + FormatNameWithCode(name, code));
        }

        public static string RoomRecycled(string name)
        {
            return Clip("Chuyển bàn vào thùng rác: " + (name ?? "").Trim());
        }

        public static string CashReasonRecycled(string name)
        {
            return Clip("Chuyển lý do thu chi vào thùng rác: " + (name ?? "").Trim());
        }

        public static string BankAccountRecycled(string name)
        {
            return Clip("Chuyển tài khoản ngân hàng vào thùng rác: " + MaskBankAccountText(name));
        }

        public static string BookingMethodRecycled(string name)
        {
            return Clip("Chuyển cách đặt bàn vào thùng rác: " + (name ?? "").Trim());
        }

        public static string LineNoteRecycled(string name)
        {
            return Clip("Chuyển ghi chú món vào thùng rác: " + (name ?? "").Trim());
        }

        // ------------------------------------------------------------------ Dựng ActivityLogEntry

        public static List<ActivityLogEntry> ProductRecycledEntries(UserSession session, string productId, string productName)
        {
            if (session == null)
                return new List<ActivityLogEntry>();
            return ProductRecycledEntries(session.DatabasePath, session, productId, productName);
        }

        public static List<ActivityLogEntry> ProductRecycledEntries(
            string databasePath,
            UserSession session,
            string productId,
            string productName)
        {
            string name = (productName ?? "").Trim();
            string clippedName = Clip(name);
            return PrepareEntries(databasePath, session, new ActivityLogRequest
            {
                FunctionName = FuncProduct,
                Kind = ActivityKind.Khac,
                BillId = productId ?? "",
                TableName = clippedName,
                Note = ProductRecycled(name),
                ItemName = clippedName
            });
        }

        public static List<ActivityLogEntry> CustomerRecycledEntries(
            string databasePath,
            UserSession session,
            string customerId,
            string name,
            string code)
        {
            return SingleEntry(databasePath, session, FuncCustomer, customerId, FormatNameWithCode(name, code), CustomerRecycled(name, code));
        }

        public static List<ActivityLogEntry> RoomRecycledEntries(
            string databasePath,
            UserSession session,
            string roomId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncRoom, roomId, name, RoomRecycled(name));
        }

        public static List<ActivityLogEntry> CashReasonRecycledEntries(
            string databasePath,
            UserSession session,
            string reasonId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncCashReason, reasonId, name, CashReasonRecycled(name));
        }

        public static List<ActivityLogEntry> BankAccountRecycledEntries(
            string databasePath,
            UserSession session,
            string accountId,
            string name)
        {
            string masked = MaskBankAccountText(name);
            return SingleEntry(databasePath, session, FuncBankAccount, accountId, masked, BankAccountRecycled(name));
        }

        public static List<ActivityLogEntry> BookingMethodRecycledEntries(
            string databasePath,
            UserSession session,
            string methodId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncBookingMethod, methodId, name, BookingMethodRecycled(name));
        }

        public static List<ActivityLogEntry> LineNoteRecycledEntries(
            string databasePath,
            UserSession session,
            string noteId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncLineNote, noteId, name, LineNoteRecycled(name));
        }
    }
}
