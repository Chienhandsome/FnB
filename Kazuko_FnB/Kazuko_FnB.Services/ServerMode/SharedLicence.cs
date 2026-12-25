using System;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Newtonsoft.Json;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>
    /// Key của quán nhiều máy (may-chu-may-con/ket-noi.md §6): chỉ máy chủ có key. Máy chủ chép key vào _MAYCON.FDB, máy con
    /// đọc ra, tự kiểm chữ ký, hạn dùng và số máy con.
    /// </summary>
    public static class SharedLicence
    {
        /// <summary>Đang dùng thử thì ghép được chừng này máy con.</summary>
        public const int TrialClients = 2;
        public const string NotPublished = "Máy chủ chưa chuyển thông tin key cho máy này. Hãy mở phần mềm ở máy chủ, đăng nhập, rồi thử lại.";
        public const string RegisterAtServer = "Máy này dùng chung key của máy chủ. Hãy đăng ký ở máy chủ.";
        private const string DateFormat = "yyyy-MM-dd";
        private const string StateKey = "key", StateTrial = "trial", StateBlocked = "blocked";

        private static KivaroKey _key;
        private static volatile ServerLicence _seen;

        /// <summary>Nội dung một dòng trong MC_THIETLAP. Tên thuộc tính là tên trong dữ liệu đã lưu, không đổi.</summary>
        private sealed class Copy
        {
            public string Machine { get; set; }
            public string State { get; set; }

            /// <summary>Ngày đầu tiên hết dùng thử.</summary>
            public string TrialEnd { get; set; }
            public string Reason { get; set; }
            public string Key { get; set; }
        }

        /// <summary>Program đặt lúc mở app.</summary>
        public static void Configure(KivaroKey key)
        {
            _key = key;
        }

        /// <summary>Key của máy chủ theo lần hỏi gần nhất; null khi chưa hỏi lần nào.</summary>
        public static ServerLicence Seen
        {
            get { return _seen; }
        }

        // ------------------------------------------------------------------ máy chủ

        /// <summary>Số máy con được ghép theo key của máy này.</summary>
        public static int Allowed()
        {
            if (!LicenseGate.IsEnforced)
                return int.MaxValue;
            switch (LicenseGate.State)
            {
                case AppLicenseState.Licensed:
                    KeyInfo key = LicenseGate.Current;
                    return key == null ? 0 : key.Clients;
                case AppLicenseState.Trial:
                    return TrialClients;
                default:
                    return 0;
            }
        }

        /// <summary>Câu báo khi không ghép thêm được máy nữa; null = còn lượt.</summary>
        public static string WhyFull(int paired)
        {
            int allowed = Allowed();
            if (paired < allowed)
                return null;
            if (allowed == 0)
                return LicenseGate.State == AppLicenseState.Blocked
                    ? LicenseGate.BlockedMessage
                    : "Key hiện tại chỉ dùng cho một máy. Hãy liên hệ Kivaro để mua thêm máy con.";
            return LicenseGate.State == AppLicenseState.Trial
                ? "Bản dùng thử ghép được tối đa " + allowed + " máy con."
                : "Key cho dùng " + allowed + " máy con và đã ghép đủ. Hãy gỡ một máy, hoặc liên hệ Kivaro để mua thêm.";
        }

        /// <summary>Chép key đang dùng ở máy chủ cho máy con; không đổi gì thì không ghi.</summary>
        internal static void Publish(string databasePath)
        {
            if (_key == null)
                return;
            var repo = new ClientRepository(databasePath);
            string text = JsonConvert.SerializeObject(MakeCopy());
            if (repo.GetSetting(SharedSettingNames.License) != text)
                repo.SetSetting(SharedSettingNames.License, text);
        }

        /// <summary>
        /// Máy chủ bị khóa trước khi kịp đăng nhập: vẫn phải báo cho máy con. Chưa đăng nhập thì chưa biết chắc ngày dùng thử
        /// nên chỉ chép khi đang khóa.
        /// </summary>
        public static void PublishIfBlocked()
        {
            if (LicenseGate.State != AppLicenseState.Blocked)
                return;
            string active = ClientRegistry.ActiveDatabase();
            if (active != null)
                Publish(active);
        }

        private static Copy MakeCopy()
        {
            var copy = new Copy { Machine = KivaroKey.MachineCode() };
            switch (LicenseGate.State)
            {
                case AppLicenseState.Licensed:
                    copy.State = StateKey;
                    copy.Key = _key.KeyText();
                    break;
                case AppLicenseState.Trial:
                    copy.State = StateTrial;
                    copy.TrialEnd = DateTime.Today.AddDays(LicenseGate.TrialDaysLeft).ToString(DateFormat, CultureInfo.InvariantCulture);
                    break;
                default:
                    copy.State = StateBlocked;
                    copy.Reason = LicenseGate.BlockReason;
                    break;
            }
            return copy;
        }

        // ------------------------------------------------------------------ máy con

        /// <summary>Máy con vừa đọc trạng thái máy chủ: kiểm key, có đổi thì báo cho lớp chặn nghiệp vụ.</summary>
        internal static void Follow(SharedShopState state)
        {
            ServerLicence now = Judge(state.License, state.ServerNow);
            ServerLicence before = _seen;
            _seen = now;
            if (now != null && !now.SameAs(before))
                LicenseGate.Refresh();
        }

        /// <summary>null khi máy chủ chưa chép key.</summary>
        internal static ServerLicence Judge(string text, DateTime serverNow)
        {
            if (string.IsNullOrEmpty(text) || _key == null)
                return null;
            Copy copy;
            try
            {
                copy = JsonConvert.DeserializeObject<Copy>(text);
            }
            catch (JsonException)
            {
                return Blocked("Không đọc được key của máy chủ.");
            }
            if (copy == null)
                return null;
            if (copy.State == StateKey)
            {
                KeyInfo key = _key.VerifyFor(copy.Key, serverNow.ToUniversalTime(), copy.Machine);
                return key.Valid ? new ServerLicence(key, 0, key.Clients) : Blocked(key.Reason);
            }
            if (copy.State != StateTrial)
                return Blocked(copy.Reason);
            DateTime end;
            int left = DateTime.TryParseExact(copy.TrialEnd, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out end)
                ? (end - serverNow.Date).Days
                : 0;
            return left > 0 && left <= TrialRules.TrialDays
                ? new ServerLicence(new KeyInfo(), left, TrialClients)
                : Blocked(LicenseGate.TrialExpiredReason);
        }

        private static ServerLicence Blocked(string reason)
        {
            return new ServerLicence(new KeyInfo { Locked = true, Reason = "Máy chủ: " + reason }, 0, 0);
        }

        /// <summary>Máy này còn nằm trong số máy của key không; null = được dùng.</summary>
        internal static string WhyOutside(SharedShopState state)
        {
            if (!LicenseGate.IsEnforced)
                return null;
            ServerLicence licence = _seen;
            if (string.IsNullOrEmpty(state.License) || licence == null)
                return NotPublished;
            // Máy chủ bị khóa thì màn khóa lo, để chữ đang nhập không mất.
            if (licence.Key.Locked || state.PairedBefore < licence.Clients)
                return null;
            return licence.Clients == 0
                ? "Key của máy chủ chỉ dùng cho một máy. Hãy liên hệ Kivaro để mua thêm máy con."
                : "Key của máy chủ chỉ cho dùng " + licence.Clients + " máy con và máy này ghép sau cùng. Hãy gỡ bớt máy ở máy chủ, hoặc liên hệ Kivaro để mua thêm.";
        }
    }

    /// <summary>Key của máy chủ sau khi máy con đã kiểm.</summary>
    public sealed class ServerLicence
    {
        public KeyInfo Key { get; private set; }
        public int TrialDaysLeft { get; private set; }
        public int Clients { get; private set; }

        internal ServerLicence(KeyInfo key, int trialDaysLeft, int clients)
        {
            Key = key;
            TrialDaysLeft = trialDaysLeft;
            Clients = clients;
        }

        internal bool SameAs(ServerLicence other)
        {
            return other != null && Key.Valid == other.Key.Valid && Key.Locked == other.Key.Locked && Key.Reason == other.Key.Reason
                && Key.Features == other.Key.Features && Key.Customer == other.Key.Customer && Key.ExpiresUtc == other.Key.ExpiresUtc
                && TrialDaysLeft == other.TrialDaysLeft && Clients == other.Clients;
        }
    }
}
