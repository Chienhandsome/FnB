using System;
using System.Collections.Generic;
using Kazuko_FnB.Services.CustomerDisplay;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Phần Màn hình phụ web (/cd/*) trên <see cref="RemoteOrderServer"/>:
    /// quản lý cờ bật/tắt trang web, khóa riêng, danh sách thiết bị (lưu bền ở customer-display.dat cạnh DATA.FDB)
    /// và bộ khóa IP riêng cho /cd/*. Không đụng khóa hay phiên của Order từ xa và KDS.
    /// </summary>
    public sealed partial class RemoteOrderServer
    {
        private readonly CustomerDisplayDeviceStore _cdDevices = new CustomerDisplayDeviceStore();
        private readonly RemoteIpLockout _cdLockout = new RemoteIpLockout();
        private volatile bool _cdWebEnabled;
        private string _cdAccessKey = "";
        private CustomerDisplayRouter _cdRouter;

        public event EventHandler CustomerDisplayDevicesChanged;

        private void InitCustomerDisplay()
        {
            _cdDevices.DevicesChanged += delegate { RaiseEvent(CustomerDisplayDevicesChanged); };
        }

        /// <summary>Cập nhật đường dẫn CSDL, cờ bật web và khóa hiện hành của màn hình phụ (không xóa thiết bị đã ghép).</summary>
        public void ConfigureCustomerDisplay(string databasePath, bool webEnabled, string accessKey)
        {
            if (!string.IsNullOrWhiteSpace(databasePath))
                _cdDevices.SetDatabasePath(databasePath);

            lock (_sync)
            {
                _cdWebEnabled = webEnabled;
                _cdAccessKey = (accessKey ?? "").Trim();
            }
        }

        /// <summary>Đổi khóa truy cập web màn hình phụ mới: xóa toàn bộ thiết bị đã ghép và xóa bộ đếm khóa IP riêng.</summary>
        public void RotateCustomerDisplayAccessKey(string newAccessKey)
        {
            lock (_sync)
            {
                _cdAccessKey = (newAccessKey ?? "").Trim();
            }
            _cdDevices.ClearAll();
            _cdLockout.Clear();
        }

        public List<CustomerDisplayDeviceInfo> ListCustomerDisplayDevices()
        {
            return _cdDevices.ListDevices();
        }

        public bool RevokeCustomerDisplayDevice(string deviceId)
        {
            return _cdDevices.Revoke(deviceId);
        }

        private CustomerDisplayRouter CreateCustomerDisplayRouter(string databasePath, string storeName)
        {
            if (!string.IsNullOrWhiteSpace(databasePath))
                _cdDevices.SetDatabasePath(databasePath);

            return new CustomerDisplayRouter(
                databasePath,
                storeName,
                CustomerDisplayHub.Instance,
                () => _cdWebEnabled,
                () => _cdAccessKey,
                _cdDevices,
                _cdLockout);
        }
    }
}
