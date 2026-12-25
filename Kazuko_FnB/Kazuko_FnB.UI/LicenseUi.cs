using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.UI
{
    /// <summary>Phần giao diện chung của bản quyền: nối KivaroKey &amp; mốc dùng thử cho LicenseGate, câu báo dùng chung.</summary>
    internal static class LicenseUi
    {
        private const string ProductCode = AppBrand.ProductCode;
        public const string ProductDisplayName = AppBrand.Name;

        private static readonly object StateLock = new object();
        private static KivaroKey _key;
        private static string _databasePath;
        private static string _userId;
        private static bool _loggedIn;
        private static UserSession _session;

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

        /// <summary>
        /// Máy này đang dùng key của máy chủ (máy con). Chưa đăng nhập thì theo lựa chọn dữ liệu đã lưu; chưa hỏi được máy chủ
        /// thì chưa khóa, bước đăng nhập sẽ hỏi.
        /// </summary>
        public static bool IsClient
        {
            get
            {
                lock (StateLock)
                    if (_loggedIn)
                        return DataLocation.IsRemotePath(_databasePath);
                AppSettings settings = LicenseMonitor.Settings;
                return settings != null && settings.UseServer && KazukoConnection.Link != null;
            }
        }

        public static void Configure()
        {
            KivaroKey key = Key;
            SharedLicence.Configure(key);
            LicenseGate.Configure(
                delegate { return IsClient ? (SharedLicence.Seen == null ? null : SharedLicence.Seen.Key) : key.Current(); },
                delegate { return IsClient ? (SharedLicence.Seen == null ? TrialRules.TrialDays : SharedLicence.Seen.TrialDaysLeft) : ReadTrialDaysLeft(); });
        }

        /// <summary>Gọi ngay sau khi đăng nhập thành công (desktop và cảm ứng, cả đăng nhập tay và tự động).</summary>
        public static void OnLoggedIn(UserSession session)
        {
            lock (StateLock)
            {
                _databasePath = session != null ? session.DatabasePath : null;
                _userId = session != null ? session.UserId : null;
                _loggedIn = true;
                _session = session;
            }
            LicenseGate.Refresh();
            FillShopInfo(false);
        }

        public static void OnLoggedOut()
        {
            lock (StateLock)
                _session = null;
        }

        /// <summary>
        /// Đổ thông tin khai báo vào Cấu hình của CSDL đang đăng nhập. Chưa đăng nhập hoặc không có quyền thì lần
        /// đăng nhập sau làm; lỗi không được chặn đăng nhập hay việc gửi khai báo.
        /// </summary>
        public static void FillShopInfo(bool justSent)
        {
            UserSession session;
            lock (StateLock)
                session = _session;
            KivaroKey key = Key;
            if (session == null || IsClient || !key.Registered)
                return;
            try
            {
                ShopInfoFiller.Apply(session, key.Sent, justSent);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("Chưa điền được thông tin cửa hàng: " + ex.Message);
            }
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
