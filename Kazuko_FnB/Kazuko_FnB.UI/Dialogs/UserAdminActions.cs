using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Xóa, ghi nhóm và tài khoản người dùng (kèm kiểm tra, câu hỏi); dùng chung desktop và cảm ứng.</summary>
    internal static class UserAdminActions
    {
        public const string DiscardQuestion = "Dữ liệu của bạn đã thay đổi, bạn có muốn hủy bỏ các thay đổi để thực hiện tiếp không?";

        public static bool TryDeleteGroup(IWin32Window owner, UserSession session, GroupRow g)
        {
            try
            {
                var groups = new GroupRepository(session.DatabasePath);
                int n = groups.CountReferences(g.Id);
                if (n > 0)
                {
                    Msg.Warning(owner, ReferenceChecker.BlockedMessage("nhóm người dùng", g.Name, n));
                    return false;
                }
                if (!Msg.Confirm(owner, "Bạn có chắc chắn muốn xóa nhóm người dùng '" + g.Name + "' không?"))
                    return false;
                groups.Delete(g.Id, name => AuditText.UserGroupDeletedEntries(session.DatabasePath, session, g.Id, name));
                return true;
            }
            catch (DataAccessException ex)
            {
                Msg.Error(owner, "Không xóa được: " + UserError.Text(ex));
                return false;
            }
        }

        public static bool TryDeleteUser(IWin32Window owner, UserSession session, UserRow u)
        {
            try
            {
                var users = new UserAdminRepository(session.DatabasePath);
                int n = users.CountReferences(u.Id);
                if (n > 0)
                {
                    Msg.Warning(owner, ReferenceChecker.BlockedMessage("tài khoản", u.UserName, n));
                    return false;
                }
                if (!Msg.Confirm(owner, "Bạn có chắc chắn muốn xóa tài khoản '" + u.UserName + "' không?"))
                    return false;
                users.Delete(u.Id, AuditText.UserDeletedEntries(session, u.Id, u.UserName));
                return true;
            }
            catch (DataAccessException ex)
            {
                Msg.Error(owner, "Không xóa được: " + UserError.Text(ex));
                return false;
            }
        }

        /// <summary>Ghi nhóm; trả ID đã ghi, null nếu không ghi.</summary>
        public static string TrySaveGroup(IWin32Window owner, UserSession session, GroupRow row)
        {
            try
            {
                var groups = new GroupRepository(session.DatabasePath);
                if (groups.IsNameTaken(row.Name, row.Id))
                {
                    Msg.Warning(owner, "Tên nhóm người dùng '" + row.Name + "' đã tồn tại.");
                    return null;
                }
                bool isNew = string.IsNullOrEmpty(row.Id);
                return groups.Save(row, AppSession.UserId,
                    id => AuditText.UserGroupSavedEntries(session.DatabasePath, session, isNew, id, row.Name));
            }
            catch (DataAccessException ex)
            {
                Msg.Error(owner, "Không ghi được dữ liệu: " + UserError.Text(ex));
                return null;
            }
        }

        /// <summary>Ghi tài khoản (current = null là thêm mới); trả ID đã ghi, null nếu không ghi.</summary>
        public static string TrySaveUser(IWin32Window owner, UserSession session, UserRow current, UserRow row, List<string> storeIds)
        {
            try
            {
                var users = new UserAdminRepository(session.DatabasePath);
                if (users.IsTaken("USERNAME", row.UserName, row.Id))
                {
                    Msg.Warning(owner, "Tài khoản '" + row.UserName.Trim() + "' đã tồn tại.");
                    return null;
                }
                if (users.IsTaken("NAME", row.Name, row.Id))
                {
                    Msg.Warning(owner, "Họ và tên '" + row.Name.Trim() + "' đã tồn tại.");
                    return null;
                }
                if (storeIds.Count == 0 &&
                    !Msg.Confirm(owner, "Bạn chưa phân quyền cho người dùng vào cửa hàng nào, bạn có muốn tiếp tục không?"))
                    return null;

                bool isNew = current == null;
                bool passwordChanged = !isNew && !string.Equals(current.Password ?? "", row.Password ?? "", StringComparison.Ordinal);
                return users.Save(row, storeIds, AppSession.UserId,
                    delegate (string savedId)
                    {
                        return AuditText.UserSavedEntries(session, isNew, savedId, row.UserName, passwordChanged);
                    });
            }
            catch (DataAccessException ex)
            {
                Msg.Error(owner, "Không ghi được dữ liệu: " + UserError.Text(ex));
                return null;
            }
        }
    }
}
