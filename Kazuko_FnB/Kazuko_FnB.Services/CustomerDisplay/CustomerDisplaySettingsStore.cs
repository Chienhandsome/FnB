using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.CustomerDisplay
{
    /// <summary>
    /// Kho đọc/ghi file customer-display.dat (JSON UTF-8) đặt cạnh DATA.FDB (theo mẫu VietQrAccountStore).
    /// File thiếu hoặc hỏng luôn trả về cấu hình mặc định, không ném ngoại lệ chặn nghiệp vụ.
    /// </summary>
    public sealed class CustomerDisplaySettingsStore
    {
        public const string DefaultFileName = "customer-display.dat";

        private static readonly object FileLock = new object();
        private readonly string _filePath;

        public CustomerDisplaySettingsStore(string databasePath = null)
        {
            _filePath = ResolveFilePath(databasePath);
        }

        public string FilePath
        {
            get { return _filePath; }
        }

        public static string ResolveFilePath(string databasePath)
        {
            if (!string.IsNullOrWhiteSpace(databasePath))
            {
                try
                {
                    string dir = Path.GetDirectoryName(databasePath.Trim());
                    if (!string.IsNullOrEmpty(dir))
                        return Path.Combine(dir, DefaultFileName);
                }
                catch
                {
                }
            }
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DefaultFileName);
        }

        public CustomerDisplaySettings Load()
        {
            lock (FileLock)
            {
                return LoadLocked();
            }
        }

        /// <summary>Lưu toàn bộ cấu hình (gồm cả danh sách thiết bị).</summary>
        public void SaveAll(CustomerDisplaySettings settings)
        {
            CustomerDisplaySettings clean = (settings ?? CustomerDisplaySettings.CreateDefault()).Clone();
            lock (FileLock)
            {
                WriteLocked(clean);
            }
        }

        /// <summary>
        /// Lưu các mục cài đặt (nội dung, màn hình 2, cờ bật web, khóa web) mà vẫn giữ nguyên danh sách thiết bị đang ghép.
        /// Nếu khóa web đổi so với file trên đĩa thì xóa toàn bộ thiết bị cũ.
        /// </summary>
        public CustomerDisplaySettings SaveSettingsPreserveDevices(CustomerDisplaySettings updated)
        {
            CustomerDisplaySettings next = (updated ?? CustomerDisplaySettings.CreateDefault()).Clone();
            lock (FileLock)
            {
                CustomerDisplaySettings existing = LoadLocked();
                bool keyChanged = !string.IsNullOrEmpty(existing.WebAccessKey)
                    && !string.Equals(existing.WebAccessKey, next.WebAccessKey, StringComparison.Ordinal);
                next.WebDevices = keyChanged
                    ? new List<CustomerDisplayStoredDevice>()
                    : existing.WebDevices;
                next.Normalize();
                WriteLocked(next);
                return next.Clone();
            }
        }

        /// <summary>Chỉ cập nhật danh sách thiết bị web đã ghép trong customer-display.dat, giữ nguyên các cài đặt khác.</summary>
        public void SaveDevicesOnly(IList<CustomerDisplayStoredDevice> devices)
        {
            lock (FileLock)
            {
                CustomerDisplaySettings current = LoadLocked();
                var list = new List<CustomerDisplayStoredDevice>();
                if (devices != null)
                {
                    for (int i = 0; i < devices.Count; i++)
                    {
                        if (devices[i] != null)
                            list.Add(devices[i].Clone());
                    }
                }
                current.WebDevices = list;
                current.Normalize();
                WriteLocked(current);
            }
        }

        /// <summary>Đổi khóa truy cập web mới và xóa sạch danh sách thiết bị đã ghép trong một lần ghi.</summary>
        public CustomerDisplaySettings RotateWebAccessKey(string newAccessKey)
        {
            lock (FileLock)
            {
                CustomerDisplaySettings current = LoadLocked();
                current.WebAccessKey = (newAccessKey ?? "").Trim();
                current.WebDevices = new List<CustomerDisplayStoredDevice>();
                current.Normalize();
                WriteLocked(current);
                return current.Clone();
            }
        }

        private CustomerDisplaySettings LoadLocked()
        {
            try
            {
                if (!File.Exists(_filePath))
                    return CustomerDisplaySettings.CreateDefault();
                string raw = File.ReadAllText(_filePath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(raw))
                    return CustomerDisplaySettings.CreateDefault();

                JObject obj = JObject.Parse(raw);
                var s = CustomerDisplaySettings.CreateDefault();
                if (obj["greeting"] != null && obj["greeting"].Type == JTokenType.String)
                    s.Greeting = (string)obj["greeting"];
                if (obj["thankYouMessage"] != null && obj["thankYouMessage"].Type == JTokenType.String)
                    s.ThankYouMessage = (string)obj["thankYouMessage"];
                if (obj["thankYouSeconds"] != null && obj["thankYouSeconds"].Type == JTokenType.Integer)
                    s.ThankYouSeconds = (int)obj["thankYouSeconds"];
                if (obj["showStoreName"] != null && obj["showStoreName"].Type == JTokenType.Boolean)
                    s.ShowStoreName = (bool)obj["showStoreName"];
                if (obj["showAddress"] != null && obj["showAddress"].Type == JTokenType.Boolean)
                    s.ShowAddress = (bool)obj["showAddress"];
                if (obj["showPhone"] != null && obj["showPhone"].Type == JTokenType.Boolean)
                    s.ShowPhone = (bool)obj["showPhone"];
                if (obj["showLogo"] != null && obj["showLogo"].Type == JTokenType.Boolean)
                    s.ShowLogo = (bool)obj["showLogo"];
                if (obj["selectedScreenDevice"] != null && obj["selectedScreenDevice"].Type == JTokenType.String)
                    s.SelectedScreenDevice = (string)obj["selectedScreenDevice"];
                if (obj["webEnabled"] != null && obj["webEnabled"].Type == JTokenType.Boolean)
                    s.WebEnabled = (bool)obj["webEnabled"];
                if (obj["webAccessKey"] != null && obj["webAccessKey"].Type == JTokenType.String)
                    s.WebAccessKey = (string)obj["webAccessKey"];
                if (obj["idlePlaylistEnabled"] != null && obj["idlePlaylistEnabled"].Type == JTokenType.Boolean)
                    s.IdlePlaylistEnabled = (bool)obj["idlePlaylistEnabled"];
                if (obj["idlePlaylistId"] != null && obj["idlePlaylistId"].Type == JTokenType.String)
                    s.IdlePlaylistId = (string)obj["idlePlaylistId"];

                var arr = obj["webDevices"] as JArray;
                if (arr != null)
                {
                    var devices = new List<CustomerDisplayStoredDevice>(arr.Count);
                    for (int i = 0; i < arr.Count; i++)
                    {
                        var item = arr[i] as JObject;
                        if (item == null)
                            continue;
                        devices.Add(new CustomerDisplayStoredDevice
                        {
                            Id = (string)item["id"] ?? "",
                            Name = (string)item["name"] ?? "",
                            Ip = (string)item["ip"] ?? "",
                            TokenHash = (string)item["tokenHash"] ?? "",
                            PairedAt = (string)item["pairedAt"] ?? ""
                        });
                    }
                    s.WebDevices = devices;
                }

                s.Normalize();
                return s;
            }
            catch
            {
                return CustomerDisplaySettings.CreateDefault();
            }
        }

        private void WriteLocked(CustomerDisplaySettings s)
        {
            string dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var devicesArr = new JArray();
            if (s.WebDevices != null)
            {
                for (int i = 0; i < s.WebDevices.Count; i++)
                {
                    CustomerDisplayStoredDevice d = s.WebDevices[i];
                    if (d == null)
                        continue;
                    devicesArr.Add(new JObject
                    {
                        ["id"] = d.Id ?? "",
                        ["name"] = d.Name ?? "",
                        ["ip"] = d.Ip ?? "",
                        ["tokenHash"] = d.TokenHash ?? "",
                        ["pairedAt"] = d.PairedAt ?? ""
                    });
                }
            }

            var root = new JObject
            {
                ["greeting"] = s.Greeting ?? "",
                ["thankYouMessage"] = s.ThankYouMessage ?? "",
                ["thankYouSeconds"] = s.ThankYouSeconds,
                ["showStoreName"] = s.ShowStoreName,
                ["showAddress"] = s.ShowAddress,
                ["showPhone"] = s.ShowPhone,
                ["showLogo"] = s.ShowLogo,
                ["selectedScreenDevice"] = s.SelectedScreenDevice ?? "",
                ["webEnabled"] = s.WebEnabled,
                ["webAccessKey"] = s.WebAccessKey ?? "",
                ["webDevices"] = devicesArr,
                ["idlePlaylistEnabled"] = s.IdlePlaylistEnabled,
                ["idlePlaylistId"] = s.IdlePlaylistId ?? ""
            };

            File.WriteAllText(_filePath, root.ToString(Formatting.Indented), new UTF8Encoding(false));
        }
    }
}
