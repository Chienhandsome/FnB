using System;
using System.Diagnostics;
using System.Threading;
using Kazuko_FnB.Services.Remote;

namespace Kazuko_FnB.Services.CustomerDisplay
{
    /// <summary>
    /// Trung tâm trạng thái màn hình phụ dùng chung cho cửa sổ màn hình 2 và trang web LAN /cd/*
    /// (docs/specs/man-hinh-phu/nghiep-vu.md §2). Thread-safe, không phụ thuộc WinForms hay HttpListener.
    /// </summary>
    public sealed class CustomerDisplayHub : IDisposable
    {
        private static readonly CustomerDisplayHub _instance = new CustomerDisplayHub();
        public static CustomerDisplayHub Instance { get { return _instance; } }

        private readonly object _sync = new object();
        private readonly Func<DateTime> _clock;
        private readonly bool _enableAutoTimer;

        private long _version = 1;
        private CustomerDisplayMode _mode = CustomerDisplayMode.Idle;
        private DateTime _updatedAt;
        private CustomerDisplayStoreInfo _store = new CustomerDisplayStoreInfo();
        private CustomerDisplayContentOptions _content = CustomerDisplayContentOptions.FromSettings(null);
        private CustomerDisplayThemeColors _theme = CustomerDisplayThemeColors.CreateFallback();
        private CustomerDisplayBillSnapshot _bill;
        private decimal _paidAmount;

        private byte[] _logoBytes;
        private string _logoContentType = "image/png";
        private long _logoVersion;

        private string _cachedQrPayload = "";
        private byte[] _cachedQrPng;

        private Timer _thanksTimer;
        private long _thanksToken;
        private string _databasePath = "";

        public event EventHandler Changed;

        public CustomerDisplayHub(Func<DateTime> clock = null, bool enableAutoTimer = true)
        {
            _clock = clock ?? (() => DateTime.Now);
            _enableAutoTimer = enableAutoTimer;
            _updatedAt = _clock();
        }

        public long Version
        {
            get
            {
                lock (_sync)
                    return _version;
            }
        }

        public string DatabasePath
        {
            get
            {
                lock (_sync)
                    return _databasePath ?? "";
            }
        }

        public void SetDatabasePath(string databasePath)
        {
            lock (_sync)
            {
                _databasePath = (databasePath ?? "").Trim();
            }
        }

        public CustomerDisplayState GetState()
        {
            lock (_sync)
            {
                return new CustomerDisplayState
                {
                    Version = _version,
                    Mode = _mode,
                    UpdatedAt = _updatedAt,
                    Store = _store.Clone(),
                    Content = _content.Clone(),
                    Theme = _theme.Clone(),
                    Bill = _bill != null ? _bill.Clone() : null,
                    PaidAmount = _paidAmount,
                    PaidAmountText = CustomerDisplaySnapshotBuilder.FormatVnd(_paidAmount)
                };
            }
        }

        public byte[] GetLogo(out string contentType)
        {
            lock (_sync)
            {
                contentType = _logoContentType ?? "image/png";
                return _logoBytes;
            }
        }

        public byte[] GetCurrentQrPng()
        {
            string payload;
            lock (_sync)
            {
                if (_mode != CustomerDisplayMode.Bill || _bill == null || _bill.VietQr == null)
                    return null;
                payload = _bill.VietQr.Payload ?? "";
                if (payload.Length == 0)
                    return null;
                if (string.Equals(_cachedQrPayload, payload, StringComparison.Ordinal) && _cachedQrPng != null)
                    return _cachedQrPng;
            }

            try
            {
                byte[] png = QrPngEncoder.RenderPng(payload, 320, 4);
                lock (_sync)
                {
                    if (_mode == CustomerDisplayMode.Bill
                        && _bill != null
                        && _bill.VietQr != null
                        && string.Equals(_bill.VietQr.Payload ?? "", payload, StringComparison.Ordinal))
                    {
                        _cachedQrPayload = payload;
                        _cachedQrPng = png;
                    }
                }
                return png;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("CustomerDisplayHub QR render failed: " + ex.Message);
                return null;
            }
        }

        /// <summary>Cập nhật thông tin quán, cài đặt nội dung, bảng màu và ảnh logo.</summary>
        public void Configure(
            CustomerDisplayStoreInfo store,
            CustomerDisplaySettings settings,
            CustomerDisplayThemeColors theme,
            byte[] logoBytes,
            bool updateLogo = true)
        {
            lock (_sync)
            {
                if (store != null)
                {
                    _store = store.Clone();
                }
                if (settings != null)
                {
                    _content = CustomerDisplayContentOptions.FromSettings(settings);
                }
                if (theme != null)
                {
                    _theme = theme.Clone();
                }
                if (updateLogo)
                {
                    bool changed = !BytesEqual(_logoBytes, logoBytes);
                    _logoBytes = (logoBytes != null && logoBytes.Length > 0) ? logoBytes : null;
                    _logoContentType = _logoBytes != null
                        ? RemoteOrderRouter.DetectImageContentType(_logoBytes)
                        : "image/png";
                    if (changed)
                        _logoVersion++;
                }
                _store.HasLogo = _logoBytes != null && _logoBytes.Length > 0;
                _store.LogoVersion = _logoVersion;
                BumpLocked();
            }
            RaiseChanged();
        }

        public void UpdateTheme(CustomerDisplayThemeColors theme)
        {
            if (theme == null)
                return;
            lock (_sync)
            {
                _theme = theme.Clone();
                BumpLocked();
            }
            RaiseChanged();
        }

        public void UpdateContentOptions(CustomerDisplaySettings settings)
        {
            if (settings == null)
                return;
            lock (_sync)
            {
                _content = CustomerDisplayContentOptions.FromSettings(settings);
                BumpLocked();
            }
            RaiseChanged();
        }

        public void ShowBill(CustomerDisplayBillSnapshot bill)
        {
            if (bill == null)
            {
                ShowIdle();
                return;
            }

            lock (_sync)
            {
                CancelThanksTimerLocked();
                _mode = CustomerDisplayMode.Bill;
                _bill = bill.Clone();
                _paidAmount = 0m;
                ClearQrCacheLocked();
                BumpLocked();
            }
            RaiseChanged();
        }

        /// <summary>Cập nhật lại số phải trả và VietQR khi thu ngân đổi Chuyển khoản / Tài khoản / Khách hàng trong hộp thanh toán.</summary>
        public void UpdateTransfer(decimal? netDue, decimal? oldDebt, CustomerDisplayVietQr vietQr)
        {
            bool changed = false;
            lock (_sync)
            {
                if (_mode != CustomerDisplayMode.Bill || _bill == null)
                    return;

                if (netDue.HasValue && _bill.TongCong != netDue.Value)
                {
                    _bill.TongCong = netDue.Value;
                    _bill.TongCongText = CustomerDisplaySnapshotBuilder.FormatVnd(netDue.Value);
                    changed = true;
                }
                if (oldDebt.HasValue && _bill.NoCu != oldDebt.Value)
                {
                    _bill.NoCu = oldDebt.Value;
                    _bill.NoCuText = CustomerDisplaySnapshotBuilder.FormatVnd(oldDebt.Value);
                    changed = true;
                }

                bool qrSame = (_bill.VietQr == null && vietQr == null)
                    || (_bill.VietQr != null && _bill.VietQr.SameAs(vietQr));
                if (!qrSame)
                {
                    _bill.VietQr = vietQr != null ? vietQr.Clone() : null;
                    ClearQrCacheLocked();
                    changed = true;
                }

                if (changed)
                    BumpLocked();
            }
            if (changed)
                RaiseChanged();
        }

        public void ShowThanks(decimal paidAmount)
        {
            int delaySeconds;
            long token;
            lock (_sync)
            {
                CancelThanksTimerLocked();
                delaySeconds = CustomerDisplaySettings.ClampThankYouSeconds(_content.ThankYouSeconds);
                _bill = null;
                ClearQrCacheLocked();

                if (delaySeconds <= 0)
                {
                    _mode = CustomerDisplayMode.Idle;
                    _paidAmount = 0m;
                    BumpLocked();
                    token = 0;
                }
                else
                {
                    _mode = CustomerDisplayMode.ThankYou;
                    _paidAmount = Math.Max(0m, paidAmount);
                    BumpLocked();
                    _thanksToken++;
                    token = _thanksToken;
                    if (_enableAutoTimer)
                    {
                        long captured = token;
                        _thanksTimer = new Timer(
                            delegate { OnThanksTimerElapsed(captured); },
                            null,
                            delaySeconds * 1000,
                            Timeout.Infinite);
                    }
                }
            }
            RaiseChanged();
        }

        public void ShowIdle()
        {
            bool changed;
            lock (_sync)
            {
                CancelThanksTimerLocked();
                changed = _mode != CustomerDisplayMode.Idle || _bill != null || _paidAmount != 0m;
                _mode = CustomerDisplayMode.Idle;
                _bill = null;
                _paidAmount = 0m;
                ClearQrCacheLocked();
                if (changed)
                    BumpLocked();
            }
            if (changed)
                RaiseChanged();
        }

        /// <summary>Cho phép kiểm thử hoặc gọi chuyển từ Cảm ơn về Chờ theo phiên bản hẹn giờ.</summary>
        private void OnThanksTimerElapsed(long expectedToken)
        {
            bool changed = false;
            lock (_sync)
            {
                if (_mode != CustomerDisplayMode.ThankYou || _thanksToken != expectedToken)
                    return;
                CancelThanksTimerLocked();
                _mode = CustomerDisplayMode.Idle;
                _paidAmount = 0m;
                BumpLocked();
                changed = true;
            }
            if (changed)
                RaiseChanged();
        }

        private void BumpLocked()
        {
            _version++;
            _updatedAt = _clock();
        }

        private void ClearQrCacheLocked()
        {
            _cachedQrPayload = "";
            _cachedQrPng = null;
        }

        private void CancelThanksTimerLocked()
        {
            _thanksToken++;
            Timer t = _thanksTimer;
            _thanksTimer = null;
            if (t != null)
            {
                try { t.Dispose(); }
                catch { }
            }
        }

        private void RaiseChanged()
        {
            EventHandler h = Changed;
            if (h != null)
            {
                try { h(this, EventArgs.Empty); }
                catch (Exception ex) { Trace.TraceWarning("CustomerDisplayHub.Changed error: " + ex.Message); }
            }
        }

        private static bool BytesEqual(byte[] a, byte[] b)
        {
            if (ReferenceEquals(a, b))
                return true;
            if (a == null || b == null || a.Length != b.Length)
                return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                    return false;
            }
            return true;
        }

        public void Dispose()
        {
            lock (_sync)
            {
                CancelThanksTimerLocked();
            }
        }
    }
}
