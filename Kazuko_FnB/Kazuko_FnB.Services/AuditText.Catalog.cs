using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Hàm dựng câu lưu vết và ActivityLogEntry cho nhóm danh mục Đợt 2b:
    /// khách hàng, nhóm khách, tài khoản ngân hàng / VietQR, lý do thu chi,
    /// khu vực, bàn/phòng, nhóm hàng, nhóm người dùng.
    /// </summary>
    public static partial class AuditText
    {
        public const string FuncCustomer = CustomerText.FunctionName;
        public const string FuncCustomerGroup = "Nhóm khách hàng";
        public const string FuncBankAccount = VoucherConstants.FunctionBankAccountCatalog;
        public const string FuncCashReason = VoucherConstants.FunctionReasonCatalog;
        public const string FuncArea = "Khu vực bàn";
        public const string FuncRoom = RoomRules.FunctionName;
        public const string FuncProductGroup = "Nhóm hàng";
        public const string FuncUserGroup = "Nhóm người dùng";

        // ------------------------------------------------------------------ Che số tài khoản ngân hàng

        /// <summary>Che số tài khoản ngân hàng: chỉ giữ tối đa 4 chữ số cuối dạng "…1234".</summary>
        public static string MaskAccountNumber(string accountNo)
        {
            string raw = (accountNo ?? "").Trim();
            if (raw.Length == 0)
                return "";
            var digits = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                if (raw[i] >= '0' && raw[i] <= '9')
                    digits.Append(raw[i]);
            }
            if (digits.Length > 0)
            {
                string d = digits.ToString();
                string tail = d.Length > 4 ? d.Substring(d.Length - 4) : d;
                return "\u2026" + tail;
            }
            string rawTail = raw.Length > 4 ? raw.Substring(raw.Length - 4) : raw;
            return "\u2026" + rawTail;
        }

        /// <summary>
        /// Che mọi chuỗi số dài từ 5 chữ số trở lên (kể cả ngăn cách bởi dấu cách/gạch/chấm)
        /// trong tên tài khoản ngân hàng thành "…&lt;4 số cuối&gt;" để không lộ đầy đủ STK.
        /// </summary>
        public static string MaskBankAccountText(string text)
        {
            string s = (text ?? "").Trim();
            if (s.Length == 0)
                return "";

            var result = new StringBuilder(s.Length);
            int i = 0;
            while (i < s.Length)
            {
                if (!IsAsciiDigit(s[i]))
                {
                    result.Append(s[i]);
                    i++;
                    continue;
                }

                int start = i;
                int lastDigitIndex = i;
                var digits = new StringBuilder();
                while (i < s.Length)
                {
                    char c = s[i];
                    if (IsAsciiDigit(c))
                    {
                        digits.Append(c);
                        lastDigitIndex = i;
                        i++;
                    }
                    else if ((c == ' ' || c == '-' || c == '.') && i + 1 < s.Length && IsAsciiDigit(s[i + 1]))
                    {
                        i++;
                    }
                    else
                    {
                        break;
                    }
                }

                if (digits.Length >= 5)
                {
                    string d = digits.ToString();
                    result.Append('\u2026');
                    result.Append(d, d.Length - 4, 4);
                }
                else
                {
                    result.Append(s, start, lastDigitIndex - start + 1);
                }
                i = lastDigitIndex + 1;
            }
            return result.ToString();
        }

        private static bool IsAsciiDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        // ------------------------------------------------------------------ Dựng câu NOTE (Danh mục)

        public static string CustomerSaved(bool isNew, string name, string code)
        {
            return Clip((isNew ? "Thêm mới khách hàng: " : "Cập nhật khách hàng: ") + FormatNameWithCode(name, code));
        }

        public static string CustomerDeleted(string name, string code)
        {
            return Clip("Xóa khách hàng: " + FormatNameWithCode(name, code));
        }

        public static string CustomerGroupSaved(bool isNew, string name)
        {
            return Clip((isNew ? "Thêm mới nhóm khách hàng: " : "Cập nhật nhóm khách hàng: ") + (name ?? "").Trim());
        }

        public static string CustomerGroupDeleted(string name)
        {
            return Clip("Xóa nhóm khách hàng: " + (name ?? "").Trim());
        }

        public static string BankAccountSaved(bool isNew, string name)
        {
            string masked = MaskBankAccountText(name);
            return Clip((isNew ? "Thêm mới tài khoản ngân hàng: " : "Cập nhật tài khoản ngân hàng: ") + masked);
        }

        public static string BankAccountDeleted(string name)
        {
            return Clip("Xóa tài khoản ngân hàng: " + MaskBankAccountText(name));
        }

        public static string VietQrAccountsSaved(int count, IList<string> maskedSummaries)
        {
            if (count <= 0)
                return "Cập nhật tài khoản VietQR: xóa toàn bộ tài khoản";
            string detail = maskedSummaries != null && maskedSummaries.Count > 0
                ? " (" + string.Join(", ", maskedSummaries) + ")"
                : "";
            return Clip(string.Format(
                CultureInfo.InvariantCulture,
                "Cập nhật tài khoản VietQR: {0} tài khoản{1}",
                count,
                detail));
        }

        public static string CashReasonSaved(bool isNew, string name)
        {
            return Clip((isNew ? "Thêm mới lý do thu chi: " : "Cập nhật lý do thu chi: ") + (name ?? "").Trim());
        }

        public static string CashReasonDeleted(string name)
        {
            return Clip("Xóa lý do thu chi: " + (name ?? "").Trim());
        }

        public static string AreaSaved(bool isNew, string name)
        {
            return Clip((isNew ? "Thêm mới khu vực: " : "Cập nhật khu vực: ") + (name ?? "").Trim());
        }

        public static string AreaDeleted(string name)
        {
            return Clip("Xóa khu vực: " + (name ?? "").Trim());
        }

        public static string RoomSaved(bool isNew, string name)
        {
            return Clip((isNew ? "Thêm mới bàn: " : "Cập nhật bàn: ") + (name ?? "").Trim());
        }

        public static string RoomDeleted(string name)
        {
            return Clip("Xóa bàn: " + (name ?? "").Trim());
        }

        public static string RoomsQuickAdded(IList<string> roomNames)
        {
            int count = roomNames == null ? 0 : roomNames.Count;
            if (count <= 0)
                return "Thêm mới nhanh bàn";
            if (count == 1)
                return Clip("Thêm mới nhanh 1 bàn: " + (roomNames[0] ?? "").Trim());
            return Clip(string.Format(
                CultureInfo.InvariantCulture,
                "Thêm mới nhanh {0} bàn: {1} .. {2}",
                count,
                (roomNames[0] ?? "").Trim(),
                (roomNames[count - 1] ?? "").Trim()));
        }

        public static string ProductGroupSaved(bool isNew, string name)
        {
            return Clip((isNew ? "Thêm mới nhóm hàng: " : "Cập nhật nhóm hàng: ") + (name ?? "").Trim());
        }

        public static string ProductGroupDeleted(string name)
        {
            return Clip("Xóa nhóm hàng: " + (name ?? "").Trim());
        }

        public static string UserGroupSaved(bool isNew, string name)
        {
            return Clip((isNew ? "Thêm mới nhóm người dùng: " : "Cập nhật nhóm người dùng: ") + (name ?? "").Trim());
        }

        public static string UserGroupDeleted(string name)
        {
            return Clip("Xóa nhóm người dùng: " + (name ?? "").Trim());
        }

        // ------------------------------------------------------------------ Dựng ActivityLogEntry (Danh mục)

        public static List<ActivityLogEntry> CustomerSavedEntries(
            string databasePath,
            UserSession session,
            bool isNew,
            string customerId,
            string name,
            string code)
        {
            return SingleEntry(databasePath, session, FuncCustomer, customerId, FormatNameWithCode(name, code), CustomerSaved(isNew, name, code));
        }

        public static List<ActivityLogEntry> CustomerDeletedEntries(
            string databasePath,
            UserSession session,
            string customerId,
            string name,
            string code)
        {
            return SingleEntry(databasePath, session, FuncCustomer, customerId, FormatNameWithCode(name, code), CustomerDeleted(name, code));
        }

        public static List<ActivityLogEntry> CustomerGroupSavedEntries(
            string databasePath,
            UserSession session,
            bool isNew,
            string groupId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncCustomerGroup, groupId, name, CustomerGroupSaved(isNew, name));
        }

        public static List<ActivityLogEntry> CustomerGroupDeletedEntries(
            string databasePath,
            UserSession session,
            string groupId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncCustomerGroup, groupId, name, CustomerGroupDeleted(name));
        }

        public static List<ActivityLogEntry> BankAccountSavedEntries(
            string databasePath,
            UserSession session,
            bool isNew,
            string accountId,
            string name)
        {
            string masked = MaskBankAccountText(name);
            return SingleEntry(databasePath, session, FuncBankAccount, accountId, masked, BankAccountSaved(isNew, name));
        }

        public static List<ActivityLogEntry> BankAccountDeletedEntries(
            string databasePath,
            UserSession session,
            string accountId,
            string name)
        {
            string masked = MaskBankAccountText(name);
            return SingleEntry(databasePath, session, FuncBankAccount, accountId, masked, BankAccountDeleted(name));
        }

        public static List<ActivityLogEntry> CashReasonSavedEntries(
            string databasePath,
            UserSession session,
            bool isNew,
            string reasonId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncCashReason, reasonId, name, CashReasonSaved(isNew, name));
        }

        public static List<ActivityLogEntry> CashReasonDeletedEntries(
            string databasePath,
            UserSession session,
            string reasonId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncCashReason, reasonId, name, CashReasonDeleted(name));
        }

        public static List<ActivityLogEntry> AreaSavedEntries(
            string databasePath,
            UserSession session,
            bool isNew,
            string areaId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncArea, areaId, name, AreaSaved(isNew, name));
        }

        public static List<ActivityLogEntry> AreaDeletedEntries(
            string databasePath,
            UserSession session,
            string areaId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncArea, areaId, name, AreaDeleted(name));
        }

        public static List<ActivityLogEntry> RoomSavedEntries(
            string databasePath,
            UserSession session,
            bool isNew,
            string roomId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncRoom, roomId, name, RoomSaved(isNew, name));
        }

        public static List<ActivityLogEntry> RoomDeletedEntries(
            string databasePath,
            UserSession session,
            string roomId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncRoom, roomId, name, RoomDeleted(name));
        }

        public static List<ActivityLogEntry> RoomsQuickAddedEntries(
            string databasePath,
            UserSession session,
            string areaName,
            IList<string> roomNames)
        {
            string target = (areaName ?? "").Trim();
            if (target.Length == 0 && roomNames != null && roomNames.Count > 0)
                target = roomNames[0];
            return SingleEntry(databasePath, session, FuncRoom, "", target, RoomsQuickAdded(roomNames));
        }

        public static List<ActivityLogEntry> ProductGroupSavedEntries(
            string databasePath,
            UserSession session,
            bool isNew,
            string groupId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncProductGroup, groupId, name, ProductGroupSaved(isNew, name));
        }

        public static List<ActivityLogEntry> ProductGroupDeletedEntries(
            string databasePath,
            UserSession session,
            string groupId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncProductGroup, groupId, name, ProductGroupDeleted(name));
        }

        public static List<ActivityLogEntry> UserGroupSavedEntries(
            string databasePath,
            UserSession session,
            bool isNew,
            string groupId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncUserGroup, groupId, name, UserGroupSaved(isNew, name));
        }

        public static List<ActivityLogEntry> UserGroupDeletedEntries(
            string databasePath,
            UserSession session,
            string groupId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncUserGroup, groupId, name, UserGroupDeleted(name));
        }

        // ------------------------------------------------------------------ Dùng chung cho các partial

        private static string FormatNameWithCode(string name, string code)
        {
            string n = (name ?? "").Trim();
            string c = (code ?? "").Trim();
            if (n.Length > 0 && c.Length > 0)
                return n + " (" + c + ")";
            return n.Length > 0 ? n : c;
        }

        private static List<ActivityLogEntry> SingleEntry(
            string databasePath,
            UserSession session,
            string functionName,
            string billId,
            string tableName,
            string note)
        {
            string db = !string.IsNullOrEmpty(databasePath)
                ? databasePath
                : (session != null ? session.DatabasePath : "");
            if (string.IsNullOrEmpty(db))
                return new List<ActivityLogEntry>();
            return PrepareEntries(db, session, new ActivityLogRequest
            {
                FunctionName = functionName ?? "",
                Kind = ActivityKind.Khac,
                BillId = billId ?? "",
                TableName = Clip((tableName ?? "").Trim()),
                Note = Clip(note)
            });
        }
    }
}
