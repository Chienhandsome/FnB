using System;
using System.Collections.Generic;
using Kazuko_FnB.Services.Remote;

namespace Kazuko_FnB.Services.CustomerDisplay
{
    /// <summary>Thông tin thiết bị web màn hình phụ lưu bền trong customer-display.dat (chỉ lưu băm SHA-256 của token).</summary>
    public sealed class CustomerDisplayStoredDevice
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Ip { get; set; }
        public string TokenHash { get; set; }
        public string PairedAt { get; set; }

        public CustomerDisplayStoredDevice Clone()
        {
            return new CustomerDisplayStoredDevice
            {
                Id = (Id ?? "").Trim(),
                Name = (Name ?? "").Trim(),
                Ip = (Ip ?? "").Trim(),
                TokenHash = (TokenHash ?? "").Trim(),
                PairedAt = (PairedAt ?? "").Trim()
            };
        }
    }

    /// <summary>
    /// Cấu hình màn hình phụ lưu JSON UTF-8 ở file customer-display.dat cạnh DATA.FDB
    /// (docs/specs/man-hinh-phu/nghiep-vu.md §1.2, §4). Không thêm khóa SCONFIG.
    /// </summary>
    public sealed class CustomerDisplaySettings
    {
        public const string DefaultGreeting = "Xin kính chào quý khách!";
        public const string DefaultThankYouMessage = "Cảm ơn quý khách, hẹn gặp lại!";
        public const int DefaultThankYouSeconds = 5;
        public const int MinThankYouSeconds = 0;
        public const int MaxThankYouSeconds = 30;
        public const int MaxMessageLength = 80;

        public string Greeting { get; set; }
        public string ThankYouMessage { get; set; }
        public int ThankYouSeconds { get; set; }
        public bool ShowStoreName { get; set; }
        public bool ShowAddress { get; set; }
        public bool ShowPhone { get; set; }
        public bool ShowLogo { get; set; }

        /// <summary>Tên thiết bị màn hình Windows (Screen.DeviceName) được chọn cho cửa sổ màn 2; rỗng = màn phụ đầu tiên.</summary>
        public string SelectedScreenDevice { get; set; }

        /// <summary>Bật/tắt nhóm đường dẫn trang web màn hình phụ /cd/* trên máy chủ LAN.</summary>
        public bool WebEnabled { get; set; }

        /// <summary>Khóa truy cập riêng 16 ký tự cho /cd/?k=... (khác khóa Order từ xa và KDS).</summary>
        public string WebAccessKey { get; set; }

        /// <summary>Danh sách thiết bị web đã ghép (chỉ lưu băm SHA-256 của token).</summary>
        public List<CustomerDisplayStoredDevice> WebDevices { get; set; }

        /// <summary>Khi ở trạng thái Chờ, chiếu danh sách phát dùng chung từ TV quảng cáo (mặc định tắt).</summary>
        public bool IdlePlaylistEnabled { get; set; }

        /// <summary>Mã danh sách phát (TvPlaylist.Id) dùng chiếu lúc rảnh trên màn hình phụ.</summary>
        public string IdlePlaylistId { get; set; }

        public CustomerDisplaySettings()
        {
            Greeting = DefaultGreeting;
            ThankYouMessage = DefaultThankYouMessage;
            ThankYouSeconds = DefaultThankYouSeconds;
            ShowStoreName = true;
            ShowAddress = true;
            ShowPhone = true;
            ShowLogo = true;
            SelectedScreenDevice = "";
            WebEnabled = false;
            WebAccessKey = "";
            WebDevices = new List<CustomerDisplayStoredDevice>();
            IdlePlaylistEnabled = false;
            IdlePlaylistId = "";
        }

        public static CustomerDisplaySettings CreateDefault()
        {
            return new CustomerDisplaySettings();
        }

        public static string NormalizeMessage(string raw, string fallback)
        {
            string text = raw == null ? (fallback ?? "") : raw.Trim();
            if (text.Length > MaxMessageLength)
                text = text.Substring(0, MaxMessageLength);
            return text;
        }

        public static int ClampThankYouSeconds(int seconds)
        {
            if (seconds < MinThankYouSeconds)
                return MinThankYouSeconds;
            if (seconds > MaxThankYouSeconds)
                return MaxThankYouSeconds;
            return seconds;
        }

        public void Normalize()
        {
            Greeting = NormalizeMessage(Greeting, DefaultGreeting);
            ThankYouMessage = NormalizeMessage(ThankYouMessage, DefaultThankYouMessage);
            ThankYouSeconds = ClampThankYouSeconds(ThankYouSeconds);
            SelectedScreenDevice = (SelectedScreenDevice ?? "").Trim();
            WebAccessKey = (WebAccessKey ?? "").Trim();
            IdlePlaylistId = (IdlePlaylistId ?? "").Trim();

            var cleanDevices = new List<CustomerDisplayStoredDevice>();
            if (WebDevices != null)
            {
                var seenIds = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < WebDevices.Count; i++)
                {
                    CustomerDisplayStoredDevice d = WebDevices[i];
                    if (d == null)
                        continue;
                    string id = (d.Id ?? "").Trim();
                    string hash = (d.TokenHash ?? "").Trim();
                    if (id.Length == 0 || hash.Length == 0 || !seenIds.Add(id))
                        continue;
                    cleanDevices.Add(d.Clone());
                }
            }
            WebDevices = cleanDevices;
        }

        /// <summary>Sinh khóa web màn hình phụ mới nếu chưa có; trả true nếu vừa sinh mới.</summary>
        public bool EnsureWebAccessKey()
        {
            if (!string.IsNullOrWhiteSpace(WebAccessKey))
                return false;
            WebAccessKey = RemoteOrderSettings.GenerateAccessKey();
            return true;
        }

        public CustomerDisplaySettings Clone()
        {
            var copy = new CustomerDisplaySettings
            {
                Greeting = Greeting,
                ThankYouMessage = ThankYouMessage,
                ThankYouSeconds = ThankYouSeconds,
                ShowStoreName = ShowStoreName,
                ShowAddress = ShowAddress,
                ShowPhone = ShowPhone,
                ShowLogo = ShowLogo,
                SelectedScreenDevice = SelectedScreenDevice,
                WebEnabled = WebEnabled,
                WebAccessKey = WebAccessKey,
                WebDevices = new List<CustomerDisplayStoredDevice>(),
                IdlePlaylistEnabled = IdlePlaylistEnabled,
                IdlePlaylistId = IdlePlaylistId
            };
            if (WebDevices != null)
            {
                for (int i = 0; i < WebDevices.Count; i++)
                {
                    if (WebDevices[i] != null)
                        copy.WebDevices.Add(WebDevices[i].Clone());
                }
            }
            copy.Normalize();
            return copy;
        }
    }
}
