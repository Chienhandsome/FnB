using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Hãng giao đồ ăn (docs/specs/appfood/nghiep-vu.md). Mã lưu ở cột NENTANG của file AppFood.</summary>
    public enum AppFoodPlatform
    {
        GrabFood = 1,
        ShopeeFood = 2,
        XanhSmNgon = 3,
        BeFood = 4
    }

    /// <summary>Trạng thái đơn (nghiep-vu.md §2). Giá trị số là giá trị lưu trong file.</summary>
    public enum AppFoodStatus
    {
        New = 1,
        Accepted = 2,
        Preparing = 3,
        Ready = 4,
        Completed = 5,
        Rejected = 6,
        Cancelled = 7
    }

    /// <summary>Nguồn đơn: nhập tay, giả lập (dev), hoặc hãng (P2).</summary>
    public enum AppFoodSource
    {
        Manual = 1,
        Simulated = 2,
        Platform = 3
    }

    /// <summary>Bộ lọc nhanh 4 nút trên lưới tab Đơn hàng (docs/specs/hddt-appfood-kzpos §3.4).</summary>
    public enum AppFoodQuickFilter
    {
        All = 0,
        Pending = 1,
        Accepted = 2,
        Cancelled = 3
    }

    /// <summary>Trạng thái kết nối tự động của một nền tảng (lưu ở AF_KETNOI.TTKETNOI).</summary>
    public enum AppFoodConnState
    {
        WaitingConfig = 0,
        Running = 1,
        Disconnected = 2,
        AuthError = 3,
        Unsupported = 4
    }

    /// <summary>Phân loại kết quả gọi hãng (docs/specs/appfood-polling/nghiep-vu.md §2, §6).</summary>
    public enum AppFoodCallKind
    {
        Success = 0,
        Failed = 1,
        Unknown = 2,
        AuthError = 3,
        RateLimited = 4
    }

    public sealed class AppFoodCallResult
    {
        public AppFoodCallKind Kind { get; set; }
        public string Message { get; set; }
        public int RetryAfterSeconds { get; set; }
        public string StoreName { get; set; }

        public static AppFoodCallResult Ok(string message = null, string storeName = null)
        {
            return new AppFoodCallResult { Kind = AppFoodCallKind.Success, Message = message, StoreName = storeName };
        }

        public static AppFoodCallResult Fail(string message)
        {
            return new AppFoodCallResult { Kind = AppFoodCallKind.Failed, Message = message };
        }

        public static AppFoodCallResult Unclear(string message)
        {
            return new AppFoodCallResult { Kind = AppFoodCallKind.Unknown, Message = message };
        }

        public static AppFoodCallResult Auth(string message)
        {
            return new AppFoodCallResult { Kind = AppFoodCallKind.AuthError, Message = message };
        }

        public static AppFoodCallResult RateLimit(string message, int retryAfterSeconds)
        {
            return new AppFoodCallResult { Kind = AppFoodCallKind.RateLimited, Message = message, RetryAfterSeconds = retryAfterSeconds };
        }
    }

    public sealed class AppFoodFetchResult
    {
        public AppFoodCallKind Kind { get; set; }
        public string Message { get; set; }
        public List<AppFoodOrder> Orders { get; set; }
        public string NewCursor { get; set; }
        public int RetryAfterSeconds { get; set; }
        public string StoreName { get; set; }

        public AppFoodFetchResult()
        {
            Orders = new List<AppFoodOrder>();
        }
    }

    /// <summary>Một ô cấu hình riêng của hãng; tab Cấu hình tự dựng theo danh sách này.</summary>
    public sealed class AppFoodProviderField
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public bool Required { get; set; }
        public bool Secret { get; set; }
        public string Placeholder { get; set; }
    }

    public static class AppFoodText
    {
        public static string Platform(AppFoodPlatform p)
        {
            switch (p)
            {
                case AppFoodPlatform.GrabFood: return "GrabFood";
                case AppFoodPlatform.ShopeeFood: return "ShopeeFood";
                case AppFoodPlatform.XanhSmNgon: return "Xanh SM Ngon";
                case AppFoodPlatform.BeFood: return "beFood";
                default: return p.ToString();
            }
        }

        public static string Status(AppFoodStatus s)
        {
            switch (s)
            {
                case AppFoodStatus.New: return "Mới";
                case AppFoodStatus.Accepted: return "Đã nhận";
                case AppFoodStatus.Preparing: return "Đang chuẩn bị";
                case AppFoodStatus.Ready: return "Sẵn sàng";
                case AppFoodStatus.Completed: return "Hoàn tất";
                case AppFoodStatus.Rejected: return "Từ chối";
                case AppFoodStatus.Cancelled: return "Hủy";
                default: return s.ToString();
            }
        }

        public static string Source(AppFoodSource s)
        {
            switch (s)
            {
                case AppFoodSource.Manual: return "Thủ công";
                case AppFoodSource.Simulated: return "Giả lập";
                default: return "Hãng";
            }
        }

        public static string ConnState(AppFoodConnState s)
        {
            switch (s)
            {
                case AppFoodConnState.WaitingConfig: return "Chờ cấu hình";
                case AppFoodConnState.Running: return "Đang chạy";
                case AppFoodConnState.Disconnected: return "Mất kết nối";
                case AppFoodConnState.AuthError: return "Lỗi tài khoản";
                case AppFoodConnState.Unsupported: return "Chưa hỗ trợ";
                default: return s.ToString();
            }
        }
    }

    public sealed class AppFoodOrder
    {
        public string Id { get; set; }
        public AppFoodPlatform Platform { get; set; }
        /// <summary>Mã đơn trên hãng; duy nhất trong cùng nền tảng.</summary>
        public string PlatformOrderId { get; set; }
        public string ShortCode { get; set; }
        public string StoreId { get; set; }
        public DateTime ReceivedAt { get; set; }
        public DateTime? PickupAt { get; set; }
        public AppFoodStatus Status { get; set; }
        public string CustomerName { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string CustomerNote { get; set; }
        /// <summary>true = khách tự lấy; false = giao.</summary>
        public bool SelfPickup { get; set; }
        public decimal ItemsTotal { get; set; }
        public decimal ShipFee { get; set; }
        public decimal PlatformDiscount { get; set; }
        public decimal Commission { get; set; }
        /// <summary>Tổng hãng thu hộ: nhập tay, không làm tròn theo LamTronTien.</summary>
        public decimal CollectedTotal { get; set; }
        public string CancelReason { get; set; }
        public string CancelledBy { get; set; }
        public AppFoodSource Source { get; set; }
        public string CreatedBy { get; set; }
        public string RawData { get; set; }
        /// <summary>Cờ đã đổi trạng thái trong app nhưng chưa xác nhận được với hãng (CHUAXACNHAN).</summary>
        public bool Unconfirmed { get; set; }
        /// <summary>Trạng thái gốc hãng trả về (TRANGTHAIGOC).</summary>
        public string PlatformStatus { get; set; }
        /// <summary>Thời điểm hãng hủy đơn (GIOHANGHUY).</summary>
        public DateTime? PlatformCancelledAt { get; set; }
        public List<AppFoodOrderLine> Lines { get; set; }
        /// <summary>Số dòng món; chỉ điền khi lấy danh sách (không kèm dòng).</summary>
        public int LineCount { get; set; }
        /// <summary>Số dòng chưa ánh xạ mặt hàng POS; điền khi lấy danh sách để hiển thị đếm lùi tự nhận.</summary>
        public int UnmappedLineCount { get; set; }

        public AppFoodOrder()
        {
            Lines = new List<AppFoodOrderLine>();
        }

        public bool IsFinal
        {
            get { return Status == AppFoodStatus.Completed || Status == AppFoodStatus.Rejected || Status == AppFoodStatus.Cancelled; }
        }
    }

    public sealed class AppFoodOrderLine
    {
        public string Id { get; set; }
        public string PlatformItemName { get; set; }
        public string PlatformItemCode { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public string Note { get; set; }
        /// <summary>Mặt hàng POS đã ánh xạ (DMATHANG.ID); rỗng nếu chưa.</summary>
        public string ProductId { get; set; }
        public string UnitId { get; set; }
        public string UnitName { get; set; }
        /// <summary>Loại đồ (DLOAIDOID: 0 ăn, 1 uống...) của mặt hàng POS; rỗng khi chưa ánh xạ.</summary>
        public string DrinkTypeId { get; set; }

        public decimal Amount
        {
            get { return Quantity * UnitPrice; }
        }

        public bool IsMapped
        {
            get { return !string.IsNullOrEmpty(ProductId); }
        }
    }

    public sealed class AppFoodMapping
    {
        public string Id { get; set; }
        public AppFoodPlatform Platform { get; set; }
        public string PlatformItemCode { get; set; }
        public string PlatformItemName { get; set; }
        public string ProductId { get; set; }
        public string ProductName { get; set; }
        public string UnitId { get; set; }
        /// <summary>Số dòng đơn đã dùng món này (chỉ có khi lấy danh sách món chưa ánh xạ).</summary>
        public int UsedCount { get; set; }
        /// <summary>true nếu mặt hàng POS đã gán là combo (DLOAIMATHANGID = '4' hoặc '5').</summary>
        public bool IsCombo { get; set; }
    }

    public sealed class AppFoodConnection
    {
        public AppFoodPlatform Platform { get; set; }
        public string StoreId { get; set; }
        public bool Enabled { get; set; }
        /// <summary>true = tự động (polling); false = thủ công.</summary>
        public bool Automatic { get; set; }
        public int NewOrderWarnMinutes { get; set; }
        public string ModifiedBy { get; set; }

        public string AccountName { get; set; }
        public string MerchantId { get; set; }
        public string ClientId { get; set; }
        /// <summary>Chuỗi rõ trong bộ nhớ; chỉ mã hóa DPAPI khi ghi xuống DB.</summary>
        public string ClientSecret { get; set; }
        /// <summary>Các ô cấu hình riêng theo Fields của hãng.</summary>
        public Dictionary<string, string> Settings { get; set; }
        public int PollSeconds { get; set; }
        public bool AutoAccept { get; set; }
        public int AutoAcceptSeconds { get; set; }
        public string SyncCursor { get; set; }
        public AppFoodConnState ConnState { get; set; }
        public string LastError { get; set; }
        public DateTime? LastOkAt { get; set; }
        public DateTime? DisconnectedSince { get; set; }
        /// <summary>Cửa hàng nhận đơn của nền tảng (CUAHANGNHANDONID, chỉ dùng khi chia cửa hàng; §3.5).</summary>
        public string ReceiveStoreId { get; set; }

        public AppFoodConnection()
        {
            Settings = new Dictionary<string, string>(StringComparer.Ordinal);
            PollSeconds = 20;
            AutoAcceptSeconds = 30;
        }

        public string Get(string key)
        {
            if (string.IsNullOrEmpty(key) || Settings == null)
                return null;
            string v;
            return Settings.TryGetValue(key, out v) ? v : null;
        }
    }

    public sealed class AppFoodLogEntry
    {
        public DateTime Time { get; set; }
        public AppFoodPlatform Platform { get; set; }
        public string PlatformOrderId { get; set; }
        public string Action { get; set; }
        public string Result { get; set; }
        public string User { get; set; }
    }

    /// <summary>Mặt hàng POS để chọn khi nhập đơn hoặc ánh xạ.</summary>
    public sealed class AppFoodProduct
    {
        public string Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public string UnitId { get; set; }
        public string UnitName { get; set; }
        public string DrinkTypeId { get; set; }
        public string GroupId { get; set; }
        /// <summary>Loại mặt hàng POS (DLOAIMATHANGID): '4' = Combo, '5' = Combo mở.</summary>
        public string ProductTypeId { get; set; }

        public bool IsCombo
        {
            get { return ProductTypeId == ProductTypeIds.Combo || ProductTypeId == ProductTypeIds.ComboOpen; }
        }

        public override string ToString()
        {
            return Name;
        }
    }

    public sealed class AppFoodFilter
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public AppFoodPlatform? Platform { get; set; }
        public AppFoodStatus? Status { get; set; }
        /// <summary>true = chỉ đơn chưa kết thúc (Mới/Đã nhận/Đang chuẩn bị/Sẵn sàng), bỏ qua Status.</summary>
        public bool ActiveOnly { get; set; }
        /// <summary>Lọc nhanh 4 nút trên lưới (cùng áp với ActiveOnly/Status).</summary>
        public AppFoodQuickFilter QuickFilter { get; set; }
        public string Keyword { get; set; }
    }
}
