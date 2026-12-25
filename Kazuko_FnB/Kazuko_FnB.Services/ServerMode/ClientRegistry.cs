using System;
using System.Collections.Generic;
using System.IO;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.Remote;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>
    /// Danh sách máy con, chỉ dùng ở máy chủ. "CSDL đang dùng" là dữ liệu mà các máy con mở; ghi trong mọi tệp _MAYCON của
    /// thư mục dữ liệu, nên máy con đang trỏ vào tệp cũ vẫn tìm được tệp mới.
    /// </summary>
    public static class ClientRegistry
    {
        /// <summary>CSDL mà các máy con đang dùng; null khi máy này không làm máy chủ hoặc chưa ghép máy nào.</summary>
        public static string ActiveDatabase()
        {
            ServedData served = KazukoConnection.Served;
            if (served == null)
                return null;
            foreach (string path in ClientStore.DatabasesWithClients(served.Folder))
                if (string.Equals(new ClientRepository(path).GetSetting(SharedSettingNames.Database), Path.GetFileName(path),
                    StringComparison.OrdinalIgnoreCase))
                    return path;
            return null;
        }

        /// <summary>Các máy đang được dùng (không gồm máy đã gỡ).</summary>
        public static List<ClientMachine> Load()
        {
            string active = ActiveDatabase();
            return active == null
                ? new List<ClientMachine>()
                : new ClientRepository(active).LoadMachines().FindAll(m => !m.Removed);
        }

        public static void Rename(string id, string displayName)
        {
            new ClientRepository(ActiveDatabase()).Rename(id, displayName);
        }

        public static void Remove(string id)
        {
            new ClientRepository(ActiveDatabase()).Remove(id);
            RefreshShared();
        }

        /// <summary>Ghép xong: thêm vào danh sách của dữ liệu máy chủ đang mở.</summary>
        internal static void Add(string databasePath, string id, string machineName)
        {
            Prepare(databasePath);
            new ClientRepository(databasePath).Pair(id, machineName, SharedShop.AppVersion);
            SharedShop.SetHasClients(true);
        }

        /// <summary>
        /// Máy chủ vừa đăng nhập: ghi phiên bản cho máy con so. Trả về số máy con đang dùng dữ liệu KHÁC dữ liệu vừa mở
        /// (0 = không phải hỏi gì).
        /// </summary>
        public static int Announce(string databasePath)
        {
            SharedShop.SetHasClients(false);
            if (KazukoConnection.Served == null)
                return 0;
            string active = ActiveDatabase();
            if (active == null)
                return 0;
            new ClientRepository(active).SetSetting(SharedSettingNames.Version, SharedShop.AppVersion);
            int count = Load().Count;
            bool same = DatabaseMaintenanceService.PathsEqual(active, databasePath);
            SharedShop.SetHasClients(count > 0 && same);
            new VietQrAccountStore(active).Share();
            SharedLicence.Publish(active);
            return same ? 0 : count;
        }

        public static bool CanMoveTo(string databasePath)
        {
            return KazukoConnection.IsServed(databasePath);
        }

        /// <summary>Chuyển mọi máy con sang <paramref name="databasePath"/>; chưa có máy con nào thì không làm gì.</summary>
        public static void MoveTo(string databasePath)
        {
            string from = ActiveDatabase();
            if (from == null)
                return;
            if (!CanMoveTo(databasePath))
                throw new DataAccessException("Dữ liệu này nằm ngoài thư mục của máy chủ nên máy con không mở được.", null);
            List<ClientMachine> machines = new ClientRepository(from).LoadMachines();
            ClientStore.EnsureCreated(databasePath);
            var target = new ClientRepository(databasePath);
            target.ReplaceMachines(machines);
            target.SetSetting(SharedSettingNames.Version, SharedShop.AppVersion);
            target.SetSetting(SharedSettingNames.VietQr, new ClientRepository(from).GetSetting(SharedSettingNames.VietQr));
            SharedLicence.Publish(databasePath);
            // Tệp đích trước, các tệp cũ sau: hỏng giữa chừng thì máy con vẫn có một chỗ đúng để vào.
            target.SetSetting(SharedSettingNames.Database, Path.GetFileName(databasePath));
            foreach (string path in ClientStore.DatabasesWithClients(KazukoConnection.Served.Folder))
                if (!DatabaseMaintenanceService.PathsEqual(path, databasePath))
                    new ClientRepository(path).SetSetting(SharedSettingNames.Database, Path.GetFileName(databasePath));
        }

        internal static void RefreshShared()
        {
            string active = ActiveDatabase();
            if (active != null)
                SharedLicence.Publish(active);
            SharedShop.SetHasClients(active != null && DatabaseMaintenanceService.PathsEqual(active, AppSession.DatabasePath)
                && Load().Count > 0);
        }

        private static void Prepare(string databasePath)
        {
            string active = ActiveDatabase();
            ClientStore.EnsureCreated(databasePath);
            if (active != null && !DatabaseMaintenanceService.PathsEqual(active, databasePath))
            {
                MoveTo(databasePath);
                return;
            }
            var repo = new ClientRepository(databasePath);
            repo.SetSetting(SharedSettingNames.Version, SharedShop.AppVersion);
            repo.SetSetting(SharedSettingNames.Database, Path.GetFileName(databasePath));
            new VietQrAccountStore(databasePath).Share();
            SharedLicence.Publish(databasePath);
        }
    }
}
