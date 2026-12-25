using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>
    /// Máy con có được vào dữ liệu của máy chủ không: đã ghép, chưa bị gỡ, cùng phiên bản, máy chủ không bảo trì, key còn chỗ
    /// (may-chu-may-con/ket-noi.md §3, §5, §6). Mọi hàm trả null khi được vào, ngược lại trả câu báo.
    /// </summary>
    public static class ClientGate
    {
        public const string NotPaired = "Máy này chưa ghép với máy chủ nào. Hãy ghép ở mục Cơ sở dữ liệu của màn đăng nhập.";
        public const string Removed = "Máy này đã bị gỡ khỏi máy chủ. Muốn dùng lại thì ghép lại ở mục Cơ sở dữ liệu của màn đăng nhập.";
        public const string Paused = "Máy chủ đang bảo trì dữ liệu. Hãy thử lại sau ít phút.";
        private const string Moved = "Máy chủ vừa chuyển sang dữ liệu khác.";
        private const int ReachTimeoutMs = 2000;

        /// <summary>
        /// Bước trước khi đăng nhập: tìm máy chủ, đi theo dữ liệu quán đang dùng. <paramref name="databasePath"/> là đường dẫn
        /// để đăng nhập.
        /// </summary>
        public static string Prepare(out string databasePath)
        {
            databasePath = null;
            ServerLink link = KazukoConnection.Link;
            if (link == null)
                return NotPaired;
            if (!FindServer(link))
                return "Không kết nối được tới máy chủ " + link.MachineName + ". Hãy kiểm tra máy chủ đang bật và mạng, rồi thử lại.";
            try
            {
                for (int i = 0; i < 2; i++)
                {
                    string error = Judge(link, Read(link, true));
                    if (error != Moved)
                    {
                        databasePath = link.DatabasePath;
                        return error;
                    }
                    link = link.WithDatabase(Read(link, false).Database);
                    KazukoConnection.Join(link);
                    TrySave(link);
                }
                return Paused;
            }
            catch (DataAccessException ex)
            {
                return UserError.Text(ex);
            }
        }

        /// <summary>LoginService gọi cho mọi đường dẫn ở máy khác, nên không vào được bằng đường vòng.</summary>
        public static string Check(string databasePath)
        {
            if (!DataLocation.IsRemotePath(databasePath))
            {
                ServerClock.Reset();
                return null;
            }
            ServerLink link = KazukoConnection.Link;
            if (link == null || !string.Equals(link.DatabasePath, databasePath.Trim(), StringComparison.OrdinalIgnoreCase))
                return NotPaired;
            return Judge(link, Read(link, false));
        }

        internal static SharedShopState Read(ServerLink link, bool touch)
        {
            SharedShopState state = new ClientRepository(link.DatabasePath).ReadState(link.ClientId, SharedShop.AppVersion, touch);
            ServerClock.Follow(state.ServerNow);
            SharedLicence.Follow(state);
            return state;
        }

        internal static string Judge(ServerLink link, SharedShopState state)
        {
            if (state.Me == null || state.Me.Removed)
                return Removed;
            if (state.Paused)
                return Paused;
            string version = CompareVersions(SharedShop.AppVersion, state.ServerVersion);
            if (version != null)
                return version;
            return state.Database.Length > 0 && !string.Equals(state.Database, link.Database, StringComparison.OrdinalIgnoreCase)
                ? Moved
                : SharedLicence.WhyOutside(state);
        }

        /// <summary>null khi hai máy cùng phiên bản.</summary>
        public static string CompareVersions(string client, string server)
        {
            if (string.IsNullOrEmpty(server) || string.Equals(client, server, StringComparison.Ordinal))
                return null;
            Version c, s;
            bool clientOlder = !Version.TryParse(client, out c) || !Version.TryParse(server, out s) || c < s;
            return "Máy này dùng bản " + client + ", máy chủ dùng bản " + server + ". Hãy cập nhật "
                + (clientOlder ? "máy này lên bản " + server : "máy chủ lên bản " + client) + " rồi mở lại.";
        }

        /// <summary>Thử địa chỉ đã lưu, không được thì hỏi mạng xem tên máy chủ đang ở địa chỉ nào.</summary>
        internal static bool FindServer(ServerLink link)
        {
            if (CanReach(link.Address, link.Port, ReachTimeoutMs))
                return true;
            foreach (IPAddress ip in Resolve(link.MachineName))
            {
                string address = ip.ToString();
                if (address == link.Address || !CanReach(address, link.Port, ReachTimeoutMs))
                    continue;
                link.Address = address;
                KazukoConnection.ReleaseIdle();
                TrySave(link);
                return true;
            }
            return false;
        }

        internal static IPAddress[] Resolve(string name)
        {
            try
            {
                return Array.FindAll(Dns.GetHostAddresses(name), a => a.AddressFamily == AddressFamily.InterNetwork);
            }
            catch (Exception ex) when (ex is SocketException || ex is ArgumentException)
            {
                return new IPAddress[0];
            }
        }

        internal static bool CanReach(string address, int port, int timeoutMs)
        {
            using (var client = new TcpClient(AddressFamily.InterNetwork))
            {
                try
                {
                    return client.ConnectAsync(address, port).Wait(timeoutMs);
                }
                catch (Exception ex) when (ex is AggregateException || ex is SocketException || ex is ArgumentException)
                {
                    return false;
                }
            }
        }

        private static void TrySave(ServerLink link)
        {
            try
            {
                ClientModeStore.Save(link);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                UserError.WriteLog(ex); // chỉ mất phần ghi nhớ, lần sau tìm lại
            }
        }
    }
}
