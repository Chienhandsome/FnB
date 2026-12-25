using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>Quán có dùng chung dữ liệu nhiều máy không, và việc nào chỉ máy chủ được làm (nghiep-vu.md §7).</summary>
    public static class SharedShop
    {
        public const string ServerOnlyMessage = "Chỉ làm được ở máy chủ.";
        private const int SharedTableRefreshMs = 5000;

        private static volatile bool _hasClients;

        /// <summary>Số phiên bản của app đang chạy; Program đặt lúc mở app.</summary>
        public static string AppVersion { get; set; } = "";

        /// <summary>Máy này là máy con, hoặc là máy chủ đang có máy con.</summary>
        public static bool IsShared
        {
            get { return IsClient || (_hasClients && KazukoConnection.IsServed(AppSession.DatabasePath)); }
        }

        /// <summary>Phiên đang đăng nhập dùng dữ liệu của máy chủ khác.</summary>
        public static bool IsClient
        {
            get { return DataLocation.IsRemotePath(AppSession.DatabasePath); }
        }

        public static int TableRefreshMs
        {
            get { return IsShared ? SharedTableRefreshMs : ServiceOrderConstants.TableMapRefreshIntervalMs; }
        }

        internal static void SetHasClients(bool value)
        {
            _hasClients = value;
        }

        /// <summary>null = được làm; ngược lại là câu báo.</summary>
        public static string ServerOnly(string databasePath)
        {
            return DataLocation.IsRemotePath(databasePath) ? ServerOnlyMessage : null;
        }

        public static string ServerOnly(UserSession session)
        {
            return ServerOnly(session == null ? null : session.DatabasePath);
        }
    }
}
