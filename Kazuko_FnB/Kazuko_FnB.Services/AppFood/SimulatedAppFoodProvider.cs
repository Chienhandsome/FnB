using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Newtonsoft.Json;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Bộ giả lập chạy theo polling để kiểm tay mọi tiêu chí khi chưa có hãng thật.
    /// Chỉ bật ở chế độ Tự động khi app chạy với cờ <see cref="AppFoodProviderRegistry.SimulatorFlag"/> (--appfood-gia-lap).
    /// Điều khiển hành vi bằng từ khóa trong Merchant ID (xem <see cref="Guide"/>).
    /// </summary>
    public sealed class SimulatedProvider : ManualProvider
    {
        private const int SlowDelayMs = 30000;
        private const int MaxOrdersPerPoll = 10;
        private const int OrderIntervalSeconds = 60;

        private static int _manualCounter;
        private readonly object _memLock = new object();
        private readonly Dictionary<string, AppFoodOrder> _memOrders = new Dictionary<string, AppFoodOrder>(StringComparer.Ordinal);
        private IList<AppFoodOrder> _knownActiveOrders;
        private Func<bool> _stopCheck;

        public SimulatedProvider(AppFoodPlatform platform) : base(platform) { }

        public override AppFoodSource Source
        {
            get { return AppFoodSource.Simulated; }
        }

        public override bool Supported
        {
            get { return true; }
        }

        public override string Guide
        {
            get
            {
                return "Chế độ giả lập polling (--appfood-gia-lap). Điều khiển bằng từ khóa trong Merchant ID:\r\n"
                    + "• Mặc định: sinh 1 đơn mỗi 60 giây (tối đa 10 đơn/lượt, lấy bù khi tắt app).\r\n"
                    + "• HUY: mỗi lượt trả thêm trạng thái Hủy cho đơn Đã nhận/Đang chuẩn bị cũ nhất.\r\n"
                    + "• LUI: trả trạng thái cũ hơn cho đơn đã tiến (kiểm luật không lùi).\r\n"
                    + "• LOIMANG: lỗi mạng (Unknown, lùi chu kỳ 2× tối đa 5 phút).\r\n"
                    + "• LOITK: lỗi xác thực (AuthError, dừng hỏi tới khi lưu cấu hình).\r\n"
                    + "• CHAM: chờ 30 giây rồi mới trả (kiểm giao diện không đứng).\r\n"
                    + "• LOIDAY: đẩy trạng thái trả Lỗi chắc chắn (Failed).\r\n"
                    + "• KHONGRO: đẩy trạng thái trả Không rõ (Unknown, gắn cờ chờ xác nhận).\r\n"
                    + "• 429: quá hạn mức (chờ 45 giây) · SAITK: Kiểm tra kết nối báo lỗi tài khoản.";
            }
        }

        /// <summary>Cung cấp tập đơn đang hoạt động đã đọc sẵn của lượt hỏi (không gọi DB trong provider).</summary>
        public void SetKnownActiveOrders(IList<AppFoodOrder> activeOrders)
        {
            lock (_memLock)
                _knownActiveOrders = activeOrders;
        }

        /// <summary>Kiểm dừng sớm khi đang mô phỏng độ trễ CHAM và người dùng đóng ứng dụng.</summary>
        public void SetStopCheck(Func<bool> isStopping)
        {
            _stopCheck = isStopping;
        }

        /// <summary>Sinh một đơn mẫu cho nút Chạy giả lập thủ công của P1.</summary>
        public override IList<AppFoodOrder> GetNewOrders()
        {
            int n = Interlocked.Increment(ref _manualCounter);
            DateTime now = DateTime.Now;
            string id = "SIM" + now.ToString("yyMMddHHmmss", CultureInfo.InvariantCulture) + n.ToString("00", CultureInfo.InvariantCulture);
            AppFoodOrder o = BuildSampleOrder(id, now, "Khách mẫu " + n);
            RememberOrder(o);
            return new List<AppFoodOrder> { o };
        }

        public override AppFoodCallResult TestConnection(AppFoodConnection cfg)
        {
            string merchant = MerchantOf(cfg);
            if (merchant.Length == 0)
                return AppFoodCallResult.Fail("Nhập Merchant ID để kiểm tra kết nối giả lập.");
            if (HasKeyword(merchant, "SAITK"))
                return AppFoodCallResult.Auth("Sai thông tin tài khoản giả lập (SAITK).");
            string storeName = StoreNameFor(cfg);
            return AppFoodCallResult.Ok("Kết nối thành công: " + storeName, storeName);
        }

        public override AppFoodFetchResult FetchOrders(AppFoodConnection cfg, string cursor, DateTime now)
        {
            string merchant = MerchantOf(cfg);
            if (HasKeyword(merchant, "CHAM"))
                WaitSlow(SlowDelayMs);
            if (HasKeyword(merchant, "LOITK"))
                return new AppFoodFetchResult { Kind = AppFoodCallKind.AuthError, Message = "Lỗi xác thực tài khoản giả lập (LOITK)." };
            if (HasKeyword(merchant, "LOIMANG"))
                return new AppFoodFetchResult { Kind = AppFoodCallKind.Unknown, Message = "Lỗi mạng giả lập (LOIMANG)." };
            if (HasKeyword(merchant, "429"))
                return new AppFoodFetchResult { Kind = AppFoodCallKind.RateLimited, RetryAfterSeconds = 45, Message = "Quá hạn mức gọi API giả lập (429)." };

            DateTime nowSec = TruncateSeconds(now);
            var orders = new List<AppFoodOrder>();
            DateTime lastTime;
            string newCursor;

            if (!TryParseCursor(cursor, out lastTime))
            {
                AppFoodOrder first = BuildDeterministicOrder(nowSec);
                orders.Add(first);
                RememberOrder(first);
                newCursor = FormatCursor(nowSec);
            }
            else
            {
                DateTime lastSec = TruncateSeconds(lastTime);
                int steps = (int)Math.Floor((nowSec - lastSec).TotalSeconds / OrderIntervalSeconds);
                if (steps > 0)
                {
                    int count = Math.Min(steps, MaxOrdersPerPoll);
                    for (int i = 1; i <= count; i++)
                    {
                        DateTime slot = lastSec.AddSeconds(i * OrderIntervalSeconds);
                        AppFoodOrder o = BuildDeterministicOrder(slot);
                        orders.Add(o);
                        RememberOrder(o);
                    }
                    newCursor = FormatCursor(lastSec.AddSeconds(count * OrderIntervalSeconds));
                }
                else
                {
                    newCursor = FormatCursor(lastSec);
                }
            }

            List<AppFoodOrder> known = SnapshotKnownOrders();
            var includedIds = new HashSet<string>(orders.Select(x => x.PlatformOrderId), StringComparer.Ordinal);

            if (HasKeyword(merchant, "HUY"))
            {
                AppFoodOrder victim = known
                    .Where(o => o.Platform == Platform && o.Source == AppFoodSource.Simulated
                        && (o.Status == AppFoodStatus.Accepted || o.Status == AppFoodStatus.Preparing))
                    .OrderBy(o => o.ReceivedAt)
                    .FirstOrDefault();
                if (victim != null && includedIds.Add(victim.PlatformOrderId))
                {
                    orders.Add(BuildStatusUpdate(victim, AppFoodStatus.Cancelled, "PLATFORM_CANCELLED",
                        "Hãng hủy đơn (giả lập HUY)", "Hãng", nowSec));
                }
            }

            if (HasKeyword(merchant, "LUI"))
            {
                AppFoodOrder target = known
                    .Where(o => o.Platform == Platform && o.Source == AppFoodSource.Simulated
                        && (o.Status == AppFoodStatus.Accepted || o.Status == AppFoodStatus.Preparing || o.Status == AppFoodStatus.Ready))
                    .OrderBy(o => o.ReceivedAt)
                    .FirstOrDefault();
                if (target != null && includedIds.Add(target.PlatformOrderId))
                {
                    orders.Add(BuildStatusUpdate(target, AppFoodStatus.New, "NEW", null, null, null));
                }
            }

            // Lượt hỏi sau xác nhận lại trạng thái cho các đơn còn cờ Chưa xác nhận (AC5).
            foreach (AppFoodOrder unc in known.Where(o => o.Platform == Platform && o.Source == AppFoodSource.Simulated && o.Unconfirmed))
            {
                if (includedIds.Add(unc.PlatformOrderId))
                {
                    orders.Add(BuildStatusUpdate(unc, unc.Status, unc.Status.ToString().ToUpperInvariant(),
                        unc.CancelReason, unc.CancelledBy, unc.PlatformCancelledAt));
                }
            }

            return new AppFoodFetchResult
            {
                Kind = AppFoodCallKind.Success,
                Orders = orders,
                NewCursor = newCursor,
                StoreName = StoreNameFor(cfg)
            };
        }

        public override AppFoodCallResult Confirm(AppFoodConnection cfg, AppFoodOrder order)
        {
            return PushStatus(cfg, order, AppFoodStatus.Accepted);
        }

        public override AppFoodCallResult Reject(AppFoodConnection cfg, AppFoodOrder order, string reason)
        {
            return PushStatus(cfg, order, AppFoodStatus.Rejected);
        }

        public override AppFoodCallResult MarkReady(AppFoodConnection cfg, AppFoodOrder order)
        {
            return PushStatus(cfg, order, AppFoodStatus.Ready);
        }

        public override AppFoodCallResult Complete(AppFoodConnection cfg, AppFoodOrder order)
        {
            return PushStatus(cfg, order, AppFoodStatus.Completed);
        }

        public override AppFoodCallResult Cancel(AppFoodConnection cfg, AppFoodOrder order, string reason)
        {
            return PushStatus(cfg, order, AppFoodStatus.Cancelled);
        }

        private AppFoodCallResult PushStatus(AppFoodConnection cfg, AppFoodOrder order, AppFoodStatus target)
        {
            string merchant = MerchantOf(cfg);
            if (HasKeyword(merchant, "LOIDAY"))
                return AppFoodCallResult.Fail("Hãng từ chối cập nhật trạng thái (giả lập LOIDAY).");
            if (HasKeyword(merchant, "KHONGRO"))
                return AppFoodCallResult.Unclear("Không rõ kết quả đẩy trạng thái lên hãng (giả lập KHONGRO).");
            if (order != null && !string.IsNullOrEmpty(order.PlatformOrderId))
            {
                lock (_memLock)
                {
                    AppFoodOrder mem;
                    if (_memOrders.TryGetValue(order.PlatformOrderId, out mem))
                        mem.Status = target;
                }
            }
            return AppFoodCallResult.Ok("Đã cập nhật trạng thái trên hãng giả lập.");
        }

        private AppFoodOrder BuildDeterministicOrder(DateTime slot)
        {
            string id = "SIM-" + (int)Platform + "-" + slot.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            return BuildSampleOrder(id, slot, "Khách mẫu " + slot.ToString("HH:mm", CultureInfo.InvariantCulture));
        }

        private AppFoodOrder BuildSampleOrder(string platformOrderId, DateTime receivedAt, string customerName)
        {
            var o = new AppFoodOrder
            {
                Id = DbHelper.NewId(),
                Platform = Platform,
                PlatformOrderId = platformOrderId,
                ShortCode = AppFoodRules.ShortCodeFor(platformOrderId),
                ReceivedAt = receivedAt,
                Status = AppFoodStatus.New,
                PlatformStatus = "NEW",
                CustomerName = customerName,
                Phone = "0900000000",
                Address = "Địa chỉ mẫu",
                Source = AppFoodSource.Simulated,
                CreatedBy = "Giả lập"
            };
            o.Lines.Add(new AppFoodOrderLine { PlatformItemName = "Món mẫu A", PlatformItemCode = "SIM-A", Quantity = 2m, UnitPrice = 35000m });
            o.Lines.Add(new AppFoodOrderLine { PlatformItemName = "Món mẫu B", PlatformItemCode = "SIM-B", Quantity = 1m, UnitPrice = 42000m, Note = "Ít đường" });
            o.ItemsTotal = AppFoodRules.ItemsTotal(o.Lines);
            o.ShipFee = 15000m;
            o.CollectedTotal = o.ItemsTotal + o.ShipFee;
            o.RawData = SerializeRaw(o);
            return o;
        }

        private AppFoodOrder BuildStatusUpdate(
            AppFoodOrder source,
            AppFoodStatus status,
            string platformStatus,
            string cancelReason,
            string cancelledBy,
            DateTime? cancelledAt)
        {
            var upd = new AppFoodOrder
            {
                Platform = Platform,
                PlatformOrderId = source.PlatformOrderId,
                ShortCode = source.ShortCode,
                ReceivedAt = source.ReceivedAt,
                Status = status,
                PlatformStatus = platformStatus,
                CancelReason = cancelReason ?? "",
                CancelledBy = cancelledBy ?? "",
                PlatformCancelledAt = cancelledAt,
                Source = AppFoodSource.Simulated
            };
            upd.RawData = SerializeRaw(upd);
            return upd;
        }

        private static string SerializeRaw(AppFoodOrder o)
        {
            var payload = new
            {
                platform = AppFoodText.Platform(o.Platform),
                platformOrderId = o.PlatformOrderId,
                shortCode = o.ShortCode,
                receivedAt = o.ReceivedAt.ToString("o", CultureInfo.InvariantCulture),
                platformStatus = o.PlatformStatus,
                customerName = o.CustomerName,
                phone = o.Phone,
                address = o.Address,
                collectedTotal = o.CollectedTotal,
                cancelReason = string.IsNullOrEmpty(o.CancelReason) ? null : o.CancelReason,
                cancelledBy = string.IsNullOrEmpty(o.CancelledBy) ? null : o.CancelledBy,
                lines = o.Lines.Select(l => new
                {
                    code = l.PlatformItemCode,
                    name = l.PlatformItemName,
                    qty = l.Quantity,
                    price = l.UnitPrice,
                    note = l.Note
                }).ToList()
            };
            return JsonConvert.SerializeObject(payload, Formatting.Indented);
        }

        private void RememberOrder(AppFoodOrder o)
        {
            lock (_memLock)
            {
                if (_memOrders.Count > 200)
                    _memOrders.Clear();
                _memOrders[o.PlatformOrderId] = o;
            }
        }

        private List<AppFoodOrder> SnapshotKnownOrders()
        {
            lock (_memLock)
            {
                if (_knownActiveOrders != null)
                    return new List<AppFoodOrder>(_knownActiveOrders);
                return _memOrders.Values.ToList();
            }
        }

        private void WaitSlow(int totalMs)
        {
            int waited = 0;
            while (waited < totalMs)
            {
                Func<bool> stop = _stopCheck;
                if (stop != null && stop())
                    return;
                int slice = Math.Min(200, totalMs - waited);
                Thread.Sleep(slice);
                waited += slice;
            }
        }

        private static string MerchantOf(AppFoodConnection cfg)
        {
            return cfg == null || cfg.MerchantId == null ? "" : cfg.MerchantId.Trim();
        }

        private static bool HasKeyword(string merchant, string keyword)
        {
            return merchant.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private string StoreNameFor(AppFoodConnection cfg)
        {
            string m = MerchantOf(cfg);
            return "Cửa hàng giả lập " + AppFoodText.Platform(Platform) + (m.Length > 0 ? " (" + m + ")" : "");
        }

        private static DateTime TruncateSeconds(DateTime t)
        {
            return new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, t.Second, t.Kind);
        }

        private static string FormatCursor(DateTime t)
        {
            return t.ToString("o", CultureInfo.InvariantCulture);
        }

        private static bool TryParseCursor(string cursor, out DateTime dt)
        {
            dt = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(cursor))
                return false;
            return DateTime.TryParseExact(cursor.Trim(), "o", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dt)
                || DateTime.TryParse(cursor.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);
        }
    }
}
