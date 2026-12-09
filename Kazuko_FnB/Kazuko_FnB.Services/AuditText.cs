using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Hằng tên chức năng và hàm dựng câu lưu vết (TLUUVET.NOTE) theo quy ước động từ đầu câu
    /// của docs/specs/luu-vet-mo-rong/nghiep-vu.md §3.
    /// Tuyệt đối không đưa mật khẩu, mã bí mật, token hay số tài khoản ngân hàng vào câu lưu vết.
    /// </summary>
    public static partial class AuditText
    {
        public const int MaxTextLength = 255;

        public const string FuncUserAccount = "Tài khoản người dùng";
        public const string FuncRole = "Phân quyền";
        public const string FuncLogin = "Đăng nhập";
        public const string FuncProduct = ProductText.FunctionName;
        public const string FuncEInvoice = "Hóa đơn điện tử";

        /// <summary>Cắt chuỗi ghi lưu vết cho vừa cột VARCHAR(255) (TLUUVET.BAN, NOTE, TENHANG).</summary>
        public static string Clip(string text)
        {
            string s = text ?? "";
            return s.Length > MaxTextLength ? s.Substring(0, MaxTextLength) : s;
        }

        public static string ResolveAccount(UserSession session)
        {
            UserSession current = session ?? AppSession.Current;
            if (current == null)
                return "";
            if (!string.IsNullOrEmpty(current.UserName))
                return current.UserName;
            return current.DisplayName ?? "";
        }

        public static string ResolveUserId(UserSession session)
        {
            UserSession current = session ?? AppSession.Current;
            return current == null ? (AppSession.UserId ?? "") : (current.UserId ?? "");
        }

        public static string FormatPrice(decimal price)
        {
            return NumberInput.FormatForDisplay(price, 2, true);
        }

        public static string FormatInvoiceRef(string symbol, string invoiceNumber)
        {
            string sym = (symbol ?? "").Trim();
            string num = (invoiceNumber ?? "").Trim();
            if (sym.Length > 0 && num.Length > 0)
                return sym + "/" + num;
            if (num.Length > 0)
                return num;
            return sym;
        }

        public static string EInvoiceObjectName(string billNumber, string symbol, string invoiceNumber)
        {
            string invRef = FormatInvoiceRef(symbol, invoiceNumber);
            if (invRef.Length > 0)
                return Clip(invRef);
            return Clip((billNumber ?? "").Trim());
        }

        // ------------------------------------------------------------------ Dựng câu NOTE

        public static string UserSaved(bool isNew, string userName)
        {
            string name = (userName ?? "").Trim();
            return Clip((isNew ? "Thêm mới tài khoản: " : "Cập nhật tài khoản: ") + name);
        }

        public static string UserDeleted(string userName)
        {
            return Clip("Xóa tài khoản: " + (userName ?? "").Trim());
        }

        public static string PasswordChanged(string userName)
        {
            return Clip("Đổi mật khẩu tài khoản: " + (userName ?? "").Trim());
        }

        public static string RoleModesChanged(string groupName, int functionCount)
        {
            return Clip(string.Format(
                CultureInfo.InvariantCulture,
                "Cập nhật phân quyền nhóm: {0} ({1} chức năng)",
                (groupName ?? "").Trim(),
                functionCount));
        }

        public static string RoleReportsChanged(string groupName, int reportCount)
        {
            return Clip(string.Format(
                CultureInfo.InvariantCulture,
                "Cập nhật phân quyền báo cáo nhóm: {0} ({1} báo cáo)",
                (groupName ?? "").Trim(),
                reportCount));
        }

        public static string LoginSucceeded()
        {
            return "Đăng nhập thành công";
        }

        public static string LoginWrongPassword(string typedUserName)
        {
            string name = (typedUserName ?? "").Trim();
            return Clip("Đăng nhập sai mật khẩu: " + (name.Length > 0 ? name : "(trống)"));
        }

        public static string LoginRejected(string userName, string reason)
        {
            string name = (userName ?? "").Trim();
            string why = (reason ?? "").Trim();
            if (why.Length == 0)
                return Clip("Đăng nhập bị từ chối: " + name);
            return Clip("Đăng nhập bị từ chối: " + name + " (" + why + ")");
        }

        public static string ProductSaved(bool isNew, string productName)
        {
            string name = (productName ?? "").Trim();
            return Clip((isNew ? "Thêm mới mặt hàng: " : "Cập nhật mặt hàng: ") + name);
        }

        public static string ProductDeleted(string productName)
        {
            return Clip("Xóa mặt hàng: " + (productName ?? "").Trim());
        }

        public static string ProductPriceChanged(string productName, decimal oldPrice, decimal newPrice)
        {
            string name = (productName ?? "").Trim();
            return Clip("Đổi giá bán mặt hàng: " + name + " " + FormatPrice(oldPrice) + " -> " + FormatPrice(newPrice));
        }

        public static string ProductRecipeImported(string productName, int materialCount)
        {
            return Clip(string.Format(
                CultureInfo.InvariantCulture,
                "Cập nhật định lượng mặt hàng: {0} ({1} nguyên liệu)",
                (productName ?? "").Trim(),
                materialCount));
        }

        public static string EInvoiceIssued(string billNumber, string symbol, string invoiceNumber)
        {
            string bill = (billNumber ?? "").Trim();
            string invRef = FormatInvoiceRef(symbol, invoiceNumber);
            if (invRef.Length == 0)
                return Clip("Thêm mới hóa đơn điện tử: " + bill);
            return Clip("Thêm mới hóa đơn điện tử: " + bill + " -> " + invRef);
        }

        public static string EInvoiceReplaced(
            string billNumber,
            string oldSymbol,
            string oldInvoiceNumber,
            string newSymbol,
            string newInvoiceNumber)
        {
            string bill = (billNumber ?? "").Trim();
            string oldRef = FormatInvoiceRef(oldSymbol, oldInvoiceNumber);
            string newRef = FormatInvoiceRef(newSymbol, newInvoiceNumber);
            if (oldRef.Length > 0 && newRef.Length > 0)
                return Clip("Cập nhật thay thế hóa đơn điện tử: " + bill + " (" + oldRef + " -> " + newRef + ")");
            if (newRef.Length > 0)
                return Clip("Cập nhật thay thế hóa đơn điện tử: " + bill + " -> " + newRef);
            return Clip("Cập nhật thay thế hóa đơn điện tử: " + bill);
        }

        public static string EInvoiceCancelled(string billNumber, string symbol, string invoiceNumber, string reason)
        {
            string bill = (billNumber ?? "").Trim();
            string invRef = FormatInvoiceRef(symbol, invoiceNumber);
            string why = (reason ?? "").Trim();
            string target = invRef.Length > 0 ? bill + " (" + invRef + ")" : bill;
            if (why.Length > 0)
                return Clip("Hủy hóa đơn điện tử: " + target + " - " + why);
            return Clip("Hủy hóa đơn điện tử: " + target);
        }

        // ------------------------------------------------------------------ Dựng danh sách ActivityLogEntry cho repository

        public static List<ActivityLogEntry> PrepareEntries(
            string databasePath,
            UserSession session,
            params ActivityLogRequest[] requests)
        {
            if (string.IsNullOrEmpty(databasePath) || requests == null || requests.Length == 0)
                return new List<ActivityLogEntry>();
            var logger = new ActivityLogger(databasePath, ResolveAccount(session), ResolveUserId(session));
            return logger.PrepareEntries(requests);
        }

        public static List<ActivityLogEntry> UserSavedEntries(
            UserSession session,
            bool isNew,
            string userId,
            string userName,
            bool passwordChanged)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return new List<ActivityLogEntry>();
            string name = (userName ?? "").Trim();
            var reqs = new List<ActivityLogRequest>
            {
                new ActivityLogRequest
                {
                    FunctionName = FuncUserAccount,
                    Kind = ActivityKind.Khac,
                    BillId = userId ?? "",
                    TableName = Clip(name),
                    Note = UserSaved(isNew, name)
                }
            };
            if (!isNew && passwordChanged)
            {
                reqs.Add(new ActivityLogRequest
                {
                    FunctionName = FuncUserAccount,
                    Kind = ActivityKind.Khac,
                    BillId = userId ?? "",
                    TableName = Clip(name),
                    Note = PasswordChanged(name)
                });
            }
            return PrepareEntries(session.DatabasePath, session, reqs.ToArray());
        }

        public static List<ActivityLogEntry> UserDeletedEntries(UserSession session, string userId, string userName)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return new List<ActivityLogEntry>();
            string name = (userName ?? "").Trim();
            return PrepareEntries(session.DatabasePath, session, new ActivityLogRequest
            {
                FunctionName = FuncUserAccount,
                Kind = ActivityKind.Khac,
                BillId = userId ?? "",
                TableName = Clip(name),
                Note = UserDeleted(name)
            });
        }

        public static List<ActivityLogEntry> PasswordChangedEntries(UserSession session, string userId, string userName)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return new List<ActivityLogEntry>();
            string name = (userName ?? "").Trim();
            return PrepareEntries(session.DatabasePath, session, new ActivityLogRequest
            {
                FunctionName = FuncUserAccount,
                Kind = ActivityKind.Khac,
                BillId = userId ?? "",
                TableName = Clip(name),
                Note = PasswordChanged(name)
            });
        }

        public static List<ActivityLogEntry> RoleModesChangedEntries(
            string databasePath,
            UserSession session,
            string groupId,
            string groupName,
            int functionCount)
        {
            string name = (groupName ?? "").Trim();
            return PrepareEntries(databasePath, session, new ActivityLogRequest
            {
                FunctionName = FuncRole,
                Kind = ActivityKind.Khac,
                BillId = groupId ?? "",
                TableName = Clip(name),
                Note = RoleModesChanged(name, functionCount)
            });
        }

        public static List<ActivityLogEntry> RoleReportsChangedEntries(
            string databasePath,
            UserSession session,
            string groupId,
            string groupName,
            int reportCount)
        {
            string name = (groupName ?? "").Trim();
            return PrepareEntries(databasePath, session, new ActivityLogRequest
            {
                FunctionName = FuncRole,
                Kind = ActivityKind.Khac,
                BillId = groupId ?? "",
                TableName = Clip(name),
                Note = RoleReportsChanged(name, reportCount)
            });
        }

        public static List<ActivityLogEntry> ProductSavedEntries(
            UserSession session,
            bool isNew,
            string productId,
            string productName,
            decimal oldSellPrice,
            decimal newSellPrice)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return new List<ActivityLogEntry>();
            string name = (productName ?? "").Trim();
            string clippedName = Clip(name);
            var reqs = new List<ActivityLogRequest>
            {
                new ActivityLogRequest
                {
                    FunctionName = FuncProduct,
                    Kind = ActivityKind.Khac,
                    BillId = productId ?? "",
                    TableName = clippedName,
                    Note = ProductSaved(isNew, name),
                    ItemName = clippedName,
                    UnitPrice = newSellPrice
                }
            };
            if (!isNew && oldSellPrice != newSellPrice)
            {
                reqs.Add(new ActivityLogRequest
                {
                    FunctionName = FuncProduct,
                    Kind = ActivityKind.Khac,
                    BillId = productId ?? "",
                    TableName = clippedName,
                    Note = ProductPriceChanged(name, oldSellPrice, newSellPrice),
                    ItemName = clippedName,
                    UnitPrice = newSellPrice
                });
            }
            return PrepareEntries(session.DatabasePath, session, reqs.ToArray());
        }

        public static List<ActivityLogEntry> ProductDeletedEntries(UserSession session, string productId, string productName)
        {
            if (session == null)
                return new List<ActivityLogEntry>();
            return ProductDeletedEntries(session.DatabasePath, session, productId, productName);
        }

        public static List<ActivityLogEntry> ProductDeletedEntries(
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
                Note = ProductDeleted(name),
                ItemName = clippedName
            });
        }
    }
}
