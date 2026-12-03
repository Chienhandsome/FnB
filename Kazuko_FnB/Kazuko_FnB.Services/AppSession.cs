using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Phiên đăng nhập hiện tại cho các màn hình/dialog (không cần truyền tay qua nhiều lớp).
    /// Đặt khi mở khung chính; xóa khi đóng.
    /// </summary>
    public static class AppSession
    {
        public static UserSession Current { get; set; }

        public static string DatabasePath
        {
            get { return Current == null ? null : Current.DatabasePath; }
        }

        public static string UserId
        {
            get { return Current == null ? null : Current.UserId; }
        }

        /// <summary>
        /// Quyền và phạm vi cửa hàng cho các tab liên quan dưới lưới. Không có phiên (lệnh dựng màn thử): toàn quyền.
        /// </summary>
        public static DetailAccess DetailAccessOf(UserSession session)
        {
            if (session == null)
                return DetailAccess.Full();
            var stores = new List<string>();
            if (session.Stores != null)
            {
                foreach (StoreRecord store in session.Stores)
                    stores.Add(store.Id);
            }
            return new DetailAccess
            {
                IsAdmin = session.IsAdmin,
                UserId = session.UserId,
                StoreIds = stores,
                CanView = name => Can(session, name, RoleModes.View)
            };
        }

        /// <summary>Có cờ quyền <paramref name="bit"/> trên chức năng <paramref name="functionName"/>? Chưa đăng nhập = không.</summary>
        public static bool Can(string functionName, int bit)
        {
            return Can(Current, functionName, bit);
        }

        /// <summary>Có cờ quyền <paramref name="bit"/> trên chức năng <paramref name="functionName"/> của đúng phiên <paramref name="session"/>?</summary>
        public static bool Can(UserSession session, string functionName, int bit)
        {
            if (session == null)
                return false;
            if (session.IsAdmin)
                return true;
            return session.Permissions != null && session.Permissions.Can(functionName, bit);
        }
    }
}
