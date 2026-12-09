using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Phần KDS trên <see cref="RemoteOrderServer"/>: quản lý khóa KDS riêng, danh sách thiết bị KDS
    /// (lưu bền ở kds-devices.dat) và bộ khóa IP riêng cho ghép KDS.
    /// Đổi khóa KDS không đụng khóa/phiên của Order từ xa và ngược lại.
    /// </summary>
    public sealed partial class RemoteOrderServer
    {
        private readonly KdsDeviceStore _kdsDevices = new KdsDeviceStore();
        private readonly RemoteIpLockout _kdsLockout = new RemoteIpLockout();
        private string _kdsAccessKey = "";
        private KdsRouter _kdsRouter;

        public event EventHandler KdsDevicesChanged;

        private void InitKds()
        {
            _kdsDevices.DevicesChanged += delegate { RaiseEvent(KdsDevicesChanged); };
        }

        /// <summary>Cập nhật khóa KDS hiện hành khi khởi động/nạp cấu hình (không xóa thiết bị đã ghép).</summary>
        public void SetKdsAccessKey(string kdsAccessKey)
        {
            lock (_sync)
            {
                _kdsAccessKey = (kdsAccessKey ?? "").Trim();
            }
        }

        /// <summary>Đổi khóa KDS mới: xóa toàn bộ thiết bị KDS đã ghép và xóa bộ đếm khóa IP KDS.</summary>
        public void UpdateKdsAccessKey(string newKdsAccessKey)
        {
            lock (_sync)
            {
                _kdsAccessKey = (newKdsAccessKey ?? "").Trim();
            }
            _kdsDevices.ClearAll();
            _kdsLockout.Clear();
        }

        public List<KdsDeviceInfo> ListKdsDevices()
        {
            return _kdsDevices.ListDevices();
        }

        public bool RevokeKdsDevice(string deviceId)
        {
            return _kdsDevices.Revoke(deviceId);
        }

        private KdsRouter CreateKdsRouter(string databasePath, string storeName)
        {
            return new KdsRouter(
                databasePath,
                storeName,
                () => _kdsAccessKey,
                _kdsDevices,
                _kdsLockout);
        }
    }
}
