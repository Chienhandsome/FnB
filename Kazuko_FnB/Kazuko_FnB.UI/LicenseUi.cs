using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>Phần giao diện chung của bản quyền: nối KivaroKey &amp; mốc dùng thử cho LicenseGate, câu báo dùng chung.</summary>
    internal static class LicenseUi
    {
        private const string ProductCode = "KIVARO-FNB";
        public const string ProductDisplayName = "Kivaro FnB";

        private static readonly object StateLock = new object();
        private static KivaroKey _key;
        private static string _databasePath;
        private static string _userId;
        private static bool _loggedIn;

        public static KivaroKey Key
        {
            get
            {
                lock (StateLock)
                {
                    if (_key == null)
                        _key = new KivaroKey(ProductCode, ProductDisplayName, Application.ProductVersion, AppPaths.DefaultRoot);
                    return _key;
                }
            }
        }

        public static void Configure()
        {
            KivaroKey key = Key;
            LicenseGate.Configure(
                delegate { return key.Current(); },
                ReadTrialDaysLeft);
        }

        /// <summary>Gọi ngay sau khi đăng nhập thành công (desktop và cảm ứng, cả đăng nhập tay và tự động).</summary>
        public static void OnLoggedIn(UserSession session)
        {
            lock (StateLock)
            {
                _databasePath = session != null ? session.DatabasePath : null;
                _userId = session != null ? session.UserId : null;
                _loggedIn = true;
            }
            LicenseGate.Refresh();
        }

        /// <summary>
        /// LicenseGate gọi một lần mỗi ngày (hoặc khi Refresh):
        /// trước lần đăng nhập đầu chỉ đọc không tạo mốc; sau đăng nhập hợp nhất và ghi bù cả 3 nơi.
        /// </summary>
        private static int ReadTrialDaysLeft()
        {
            string dbPath;
            string userId;
            bool loggedIn;
            lock (StateLock)
            {
                dbPath = _databasePath;
                userId = _userId;
                loggedIn = _loggedIn;
            }

            DateTime today = DateTime.Today;
            if (!loggedIn)
            {
                TrialStamp existing = TrialStore.ReadOnly(
                    today,
                    TrialStore.FileSlot(AppPaths.DefaultRoot),
                    TrialStore.RegistrySlot());
                return TrialRules.DaysLeft(existing, today);
            }

            TrialStamp synced = TrialStore.Sync(
                today,
                true,
                TrialStore.FileSlot(AppPaths.DefaultRoot),
                TrialStore.RegistrySlot(),
                TrialStore.DatabaseSlot(dbPath, userId));
            return TrialRules.DaysLeft(synced, today);
        }

        /// <summary>Cho các màn ghi thẳng xuống repository: bị khóa thì báo và trả true.</summary>
        public static bool BlocksNew(IWin32Window owner)
        {
            if (!LicenseGate.IsBlocked)
                return false;
            Msg.Warning(owner, LicenseGate.BlockedMessage);
            return true;
        }

        /// <summary>" (Điện thoại …, Zalo …, Email …)" theo số Kivaro đặt trên trang quản lý; chưa có thì rỗng.</summary>
        public static string ContactText()
        {
            KivaroKey key = Key;
            var parts = new List<string>();
            if (key.ContactPhone.Length > 0)
                parts.Add("Điện thoại " + key.ContactPhone);
            if (key.ContactZalo.Length > 0)
                parts.Add("Zalo " + key.ContactZalo);
            if (key.ContactEmail.Length > 0)
                parts.Add("Email " + key.ContactEmail);
            return parts.Count == 0 ? "" : " (" + string.Join(", ", parts) + ")";
        }
    }
}
