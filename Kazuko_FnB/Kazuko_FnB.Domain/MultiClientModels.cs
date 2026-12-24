using System;

namespace Kazuko_FnB.Domain
{
    /// <summary>Người giữ bàn ghi trong DBAN.TAIKHOANGIU: "tài khoản @ máy" (may-chu-may-con/nghiep-vu.md §3).</summary>
    public static class TableHolder
    {
        private const string Separator = " @ ";
        private const string PhoneStation = "điện thoại";
        private const string PhoneDevicePrefix = "Từ xa";

        public static string Make(string userName, string machine)
        {
            string user = (userName ?? "").Trim();
            string station = (machine ?? "").Trim();
            return station.Length == 0 ? user : user + Separator + station;
        }

        /// <summary>Tên máy của điện thoại order, lấy từ tên ghi lưu vết "Từ xa: 192.168.1.20".</summary>
        public static string PhoneMachine(string activityDevice)
        {
            string text = (activityDevice ?? "").Trim();
            if (text.StartsWith(PhoneDevicePrefix, StringComparison.OrdinalIgnoreCase))
                text = text.Substring(PhoneDevicePrefix.Length).TrimStart(':', ' ');
            return text.Length == 0 ? PhoneStation : PhoneStation + " " + text;
        }

        public static bool IsSame(string holder, string other)
        {
            return string.Equals((holder ?? "").Trim(), (other ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>"thungan @ QUAY-2" thành "thungan (máy QUAY-2)"; chỉ có tài khoản (app gốc, bản cũ) thì giữ nguyên.</summary>
        public static string Display(string holder)
        {
            string text = (holder ?? "").Trim();
            int at = text.LastIndexOf(Separator, StringComparison.Ordinal);
            if (at <= 0)
                return text;
            string station = text.Substring(at + Separator.Length);
            if (!station.StartsWith(PhoneStation, StringComparison.OrdinalIgnoreCase))
                station = "máy " + station;
            return text.Substring(0, at) + " (" + station + ")";
        }

        public static string BusyMessage(string tableName, string holder)
        {
            string name = (tableName ?? "").Trim();
            if (name.Length == 0)
                name = "Bàn này";
            else if (!name.StartsWith("bàn", StringComparison.OrdinalIgnoreCase))
                name = "Bàn " + name;
            return name + " đang được thao tác bởi " + Display(holder);
        }
    }

    /// <summary>Phiếu kho, thu chi: máy khác đã sửa sau lúc mình mở thì không ghi đè (nghiep-vu.md §2).</summary>
    public static class StaleEdit
    {
        public const string Message = "Phiếu vừa được máy khác sửa. Mời mở lại.";

        /// <summary>So giờ sửa cuối; lệch dưới 1 ms là do CSDL làm tròn, coi như bằng nhau.</summary>
        public static bool IsStale(DateTime? loaded, DateTime? current)
        {
            if (loaded.HasValue != current.HasValue)
                return true;
            return loaded.HasValue && Math.Abs((loaded.Value - current.Value).TotalMilliseconds) >= 1d;
        }
    }
}
