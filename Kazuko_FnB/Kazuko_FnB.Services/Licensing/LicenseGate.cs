using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.Services
{
    /// <summary>Trạng thái bản quyền của ứng dụng theo bảng theo-kivaro/nghiep-vu.md §2.</summary>
    public enum AppLicenseState
    {
        Licensed,
        Trial,
        Blocked
    }

    /// <summary>
    /// Trạng thái bản quyền và chặn nghiệp vụ khi bị khóa hoặc hết dùng thử (docs/specs/theo-kivaro/nghiep-vu.md §2).
    /// UI nạp nguồn dữ liệu lúc khởi động bằng <see cref="Configure"/>; chưa nạp (selftest) thì không chặn.
    /// An toàn đa luồng, nhớ kết quả giữa các lần hỏi và tự đọc lại khi sang ngày mới hoặc gọi <see cref="Refresh"/>.
    /// </summary>
    public static class LicenseGate
    {
        public const string BlockedMessage =
            "Phần mềm đang khóa. Vui lòng đăng ký để dùng tiếp.";
        public const string TrialExpiredReason = "Đã hết 7 ngày dùng thử.";
        private const string ExpiredKeyReason = "Key đã hết hạn.";

        private static readonly object Sync = new object();
        private static Func<KeyInfo> _loadKey;
        private static Func<int> _getTrialDaysLeft;
        private static Func<DateTime> _clockToday;
        private static bool _configured;
        private static bool _loaded;
        private static DateTime _loadedDay;
        private static KeyInfo _cachedKey;
        private static int _cachedTrialDays = TrialRules.TrialDays;
        private static HashSet<string> _grantedParts; // null = đủ chức năng; chỉ thay cả tập, không sửa tại chỗ
        private static bool _packaged; // key có ghi gói; đi cùng _grantedParts

        public static void Configure(
            Func<KeyInfo> loadKey,
            Func<int> getTrialDaysLeft,
            Func<DateTime> clockToday = null)
        {
            lock (Sync)
            {
                _loadKey = loadKey;
                _getTrialDaysLeft = getTrialDaysLeft;
                _clockToday = clockToday;
                _configured = loadKey != null && getTrialDaysLeft != null;
                _loaded = false;
                _loadedDay = DateTime.MinValue;
                _cachedKey = null;
                _cachedTrialDays = TrialRules.TrialDays;
                _grantedParts = null;
                _packaged = false;
            }
            PrintTemplateRepository.IsConfigOff = FeatureMap.ForcesConfigOff;
        }

        /// <summary>Hàm quyết định trạng thái thuần theo đúng thứ tự bảng nghiep-vu.md §2.</summary>
        public static AppLicenseState Evaluate(KeyInfo key, int trialDaysLeft)
        {
            if (key != null && key.Valid)
                return AppLicenseState.Licensed;
            if (key != null && key.Locked)
                return AppLicenseState.Blocked;
            if (trialDaysLeft > 0)
                return AppLicenseState.Trial;
            return AppLicenseState.Blocked;
        }

        /// <summary>Lý do khóa: KeyInfo.Reason khi key Locked hoặc hết hạn; hết thử chưa có key thì "Đã hết 7 ngày dùng thử."</summary>
        public static string ResolveBlockReason(KeyInfo key, int trialDaysLeft)
        {
            if (Evaluate(key, trialDaysLeft) != AppLicenseState.Blocked)
                return "";
            if (key != null && key.Locked && !string.IsNullOrWhiteSpace(key.Reason))
                return key.Reason;
            if (key != null && string.Equals(key.Reason, ExpiredKeyReason, StringComparison.Ordinal))
                return key.Reason;
            return TrialExpiredReason;
        }

        /// <summary>Chuỗi hiển thị thanh trạng thái: "Đã kích hoạt, hạn dd/MM/yyyy" / "Dùng thử, còn N ngày" / "Đã khóa".</summary>
        public static string FormatStatusText(KeyInfo key, int trialDaysLeft)
        {
            AppLicenseState state = Evaluate(key, trialDaysLeft);
            if (state == AppLicenseState.Licensed)
            {
                if (key != null && key.ExpiresUtc.HasValue)
                {
                    DateTime local = DateTime.SpecifyKind(key.ExpiresUtc.Value, DateTimeKind.Utc).ToLocalTime();
                    return "Đã kích hoạt, hạn " + local.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                }
                return "Đã kích hoạt";
            }
            if (state == AppLicenseState.Trial)
                return "Dùng thử, còn " + trialDaysLeft + " ngày";
            return "Đã khóa";
        }

        /// <summary>Đọc lại key và số ngày dùng thử ngay lập tức.</summary>
        public static void Refresh()
        {
            lock (Sync)
            {
                if (!_configured)
                    return;
                ReloadLocked(CurrentDay());
            }
        }

        /// <summary>Thông tin key hiện tại đã đọc trên máy; null nếu chưa Configure.</summary>
        public static KeyInfo Current
        {
            get
            {
                lock (Sync)
                {
                    if (!_configured)
                        return null;
                    EnsureLoadedLocked();
                    return _cachedKey;
                }
            }
        }

        /// <summary>Các phần gói đang dùng cho phép; null = đủ chức năng (docs/specs/ban-theo-goi). Hỏi qua FeatureGate.</summary>
        internal static HashSet<string> GrantedParts
        {
            get
            {
                lock (Sync)
                {
                    if (!_configured)
                        return null;
                    EnsureLoadedLocked();
                    return _grantedParts;
                }
            }
        }

        /// <summary>Gói đang dùng, đọc một lần để cả thao tác theo cùng một gói. Hỏi qua FeatureSet.Current().</summary>
        internal static FeatureSet CurrentFeatures()
        {
            lock (Sync)
            {
                if (!_configured)
                    return new FeatureSet(null, false);
                EnsureLoadedLocked();
                return new FeatureSet(_grantedParts, _packaged);
            }
        }

        /// <summary>Số ngày dùng thử còn lại hiện tại.</summary>
        public static int TrialDaysLeft
        {
            get
            {
                lock (Sync)
                {
                    if (!_configured)
                        return TrialRules.TrialDays;
                    EnsureLoadedLocked();
                    return _cachedTrialDays;
                }
            }
        }

        /// <summary>Trạng thái hiện tại của ứng dụng.</summary>
        public static AppLicenseState State
        {
            get
            {
                lock (Sync)
                {
                    if (!_configured)
                        return AppLicenseState.Trial;
                    EnsureLoadedLocked();
                    return Evaluate(_cachedKey, _cachedTrialDays);
                }
            }
        }

        /// <summary>Lý do khóa hiện tại; rỗng nếu không bị khóa.</summary>
        public static string BlockReason
        {
            get
            {
                lock (Sync)
                {
                    if (!_configured)
                        return "";
                    EnsureLoadedLocked();
                    return ResolveBlockReason(_cachedKey, _cachedTrialDays);
                }
            }
        }

        /// <summary>Chuỗi trạng thái hiện tại cho thanh trạng thái.</summary>
        public static string StatusText()
        {
            lock (Sync)
            {
                if (!_configured)
                    return FormatStatusText(null, TrialRules.TrialDays);
                EnsureLoadedLocked();
                return FormatStatusText(_cachedKey, _cachedTrialDays);
            }
        }

        public static bool IsBlocked
        {
            get
            {
                if (!IsEnforced)
                    return false;
                lock (Sync)
                {
                    if (!_configured)
                        return false;
                    EnsureLoadedLocked();
                    return Evaluate(_cachedKey, _cachedTrialDays) == AppLicenseState.Blocked;
                }
            }
        }

        /// <summary>Bản Debug mặc định không chặn, để máy lập trình không cần key.</summary>
        public static bool IsEnforced
        {
            get
            {
#if DEBUG
                return Environment.GetEnvironmentVariable("KAZUKO_LICENSE_ENFORCE") == "1";
#else
                return true;
#endif
            }
        }

        private static DateTime CurrentDay()
        {
            return (_clockToday != null ? _clockToday() : DateTime.Today).Date;
        }

        private static void EnsureLoadedLocked()
        {
            DateTime today = CurrentDay();
            if (_loaded && _loadedDay == today)
                return;
            ReloadLocked(today);
        }

        private static void ReloadLocked(DateTime today)
        {
            _cachedKey = _loadKey != null ? _loadKey() : null;
            _cachedTrialDays = _getTrialDaysLeft != null ? _getTrialDaysLeft() : TrialRules.TrialDays;
            _loadedDay = today;
            _loaded = true;
            UpdateGrantedPartsLocked();
        }

        private static void UpdateGrantedPartsLocked()
        {
            // Đang khóa: màn khóa đã che hết, giữ nguyên gói cũ để mở khóa xong menu không nhảy qua lại.
            if (Evaluate(_cachedKey, _cachedTrialDays) == AppLicenseState.Blocked)
                return;
            HashSet<string> next = FeatureGate.Resolve(_cachedKey);
            _packaged = _cachedKey != null && _cachedKey.IsPackaged;
            if (FeatureGate.Same(_grantedParts, next))
                return;
            _grantedParts = next;
            FeatureGate.NotifyChanged();
        }
    }
}
