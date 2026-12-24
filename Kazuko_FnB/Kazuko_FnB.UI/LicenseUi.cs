using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>Phần giao diện chung của bản quyền: nối KivaroKey &amp; mốc dùng thử cho LicenseGate, kích hoạt, đọc file key.</summary>
    internal static class LicenseUi
    {
        private const string ProductCode = "KIVARO-FNB";
        private const string ProductDisplayName = "Kivaro FnB";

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

        /// <summary>Cài key bằng KivaroKey.Install rồi LicenseGate.Refresh. Trả true khi thành công.</summary>
        public static bool Activate(IWin32Window owner, string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                Msg.Warning(owner, "Mời bạn nhập mã đăng ký.");
                return false;
            }
            KeyInfo info = Key.Install(code);
            if (!info.Valid)
            {
                Msg.Warning(owner, string.IsNullOrWhiteSpace(info.Reason) ? "Key không đúng." : info.Reason);
                return false;
            }
            LicenseGate.Refresh();
            Msg.Info(owner, "Đăng ký bản quyền thành công.");
            return true;
        }

        /// <summary>Chọn file .lic/.key/.txt (giữ xuống dòng); null = bỏ qua hoặc không đọc được.</summary>
        public static string PickCodeFile(IWin32Window owner)
        {
            using (var open = new OpenFileDialog { Filter = "Tệp key (*.lic;*.key;*.txt)|*.lic;*.key;*.txt" })
            {
                if (open.ShowDialog(owner) != DialogResult.OK)
                    return null;
                try
                {
                    if (new FileInfo(open.FileName).Length <= 8192)
                    {
                        string text = File.ReadAllText(open.FileName, Encoding.UTF8);
                        return text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine).Trim();
                    }
                    Msg.Warning(owner, "Key không đúng. Kiểm tra lại đã chép đủ chưa.");
                }
                catch (IOException ex)
                {
                    Msg.Error(owner, "Không đọc được file: " + ex.Message);
                }
                catch (UnauthorizedAccessException ex)
                {
                    Msg.Error(owner, "Không đọc được file: " + ex.Message);
                }
                return null;
            }
        }
    }
}
