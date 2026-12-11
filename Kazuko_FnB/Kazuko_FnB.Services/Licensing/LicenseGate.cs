using System;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Trạng thái bản quyền và chặn tạo mới khi hết dùng thử (docs/specs/kich-hoat-ban-quyen).
    /// UI nạp nguồn dữ liệu lúc khởi động bằng <see cref="Configure"/>; chưa nạp (selftest) thì không chặn.
    /// </summary>
    public static class LicenseGate
    {
        public const string BlockedMessage =
            "Phần mềm đã hết hạn dùng thử. Vui lòng đăng ký bản quyền để tạo mới.";

        private static readonly object Sync = new object();
        private static Func<string> _machineCode;
        private static Func<string> _loadCode;
        private static Func<string, bool> _saveCode;
        private static Func<DateTime> _installDate;
        private static Func<DateTime> _today;
        private static LicenseInfo _current;
        private static bool _loaded;

        public static void Configure(Func<string> machineCode, Func<string> loadCode, Func<string, bool> saveCode,
            Func<DateTime> installDate, Func<DateTime> today)
        {
            lock (Sync)
            {
                _machineCode = machineCode;
                _loadCode = loadCode;
                _saveCode = saveCode;
                _installDate = installDate;
                _today = today;
                _loaded = false;
            }
        }

        /// <summary>Bản quyền đang hiệu lực trên máy này; null = chưa đăng ký.</summary>
        public static LicenseInfo Current
        {
            get
            {
                lock (Sync)
                {
                    if (!_loaded && _loadCode != null)
                    {
                        LicenseInfo info;
                        _current = Check(_loadCode(), out info) == LicenseStatus.Valid ? info : null;
                        _loaded = true;
                    }
                    return _current;
                }
            }
        }

        public static int DaysLeft(DateTime fallbackInstallDate)
        {
            return _installDate == null
                ? TrialRules.DaysLeft(fallbackInstallDate, DateTime.Today)
                : TrialRules.DaysLeft(_installDate(), _today());
        }

        public static string StatusText(DateTime installDate)
        {
            if (Current != null)
                return "Đăng ký bản quyền: Đã đăng ký";
            int days = DaysLeft(installDate);
            return days > 0
                ? "Đăng ký bản quyền: Dùng thử, còn " + days + " ngày"
                : "Đăng ký bản quyền: Đã hết hạn dùng thử";
        }

        public static bool IsBlocked
        {
            get
            {
                if (!Enforced || _installDate == null || LicenseKeys.PublicKey.Length == 0)
                    return false;
                return Current == null && DaysLeft(DateTime.Today) <= 0;
            }
        }

        private static bool Enforced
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

        public static LicenseStatus Activate(string code)
        {
            LicenseInfo info;
            LicenseStatus status = Check(code, out info);
            if (status != LicenseStatus.Valid)
                return status;
            if (_saveCode == null || !_saveCode(code))
                return LicenseStatus.SaveFailed;
            lock (Sync)
            {
                _current = info;
                _loaded = true;
            }
            return LicenseStatus.Valid;
        }

        private static LicenseStatus Check(string code, out LicenseInfo info)
        {
            info = LicenseCodec.Read(code, LicenseKeys.PublicKey);
            if (info == null)
                return LicenseStatus.Invalid;
            string machine = _machineCode == null ? "" : _machineCode();
            return machine.Length > 0 && info.MachineCode == machine
                ? LicenseStatus.Valid
                : LicenseStatus.OtherMachine;
        }
    }
}
