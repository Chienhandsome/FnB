using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Lớp giao tiếp với một hãng giao đồ ăn (docs/specs/appfood-polling/nghiep-vu.md §2).
    /// Hiện chưa có lớp nối thật của từng hãng; chỉ có <see cref="ManualProvider"/> và <see cref="SimulatedProvider"/>.
    /// </summary>
    public interface IAppFoodProvider
    {
        AppFoodPlatform Platform { get; }
        AppFoodSource Source { get; }
        /// <summary>true nếu có lớp nối hỗ trợ chế độ Tự động (hoặc giả lập khi bật cờ --appfood-gia-lap).</summary>
        bool Supported { get; }
        /// <summary>Hướng dẫn ngắn hiển thị trên tab Cấu hình.</summary>
        string Guide { get; }
        /// <summary>Các ô cấu hình riêng của hãng (nếu có).</summary>
        IList<AppFoodProviderField> Fields { get; }

        /// <summary>Lấy đơn mới thủ công (P1 nút Chạy giả lập).</summary>
        IList<AppFoodOrder> GetNewOrders();

        AppFoodCallResult TestConnection(AppFoodConnection cfg);
        AppFoodFetchResult FetchOrders(AppFoodConnection cfg, string cursor, DateTime now);
        AppFoodCallResult Confirm(AppFoodConnection cfg, AppFoodOrder order);
        AppFoodCallResult Reject(AppFoodConnection cfg, AppFoodOrder order, string reason);
        AppFoodCallResult MarkReady(AppFoodConnection cfg, AppFoodOrder order);
        AppFoodCallResult Complete(AppFoodConnection cfg, AppFoodOrder order);
        AppFoodCallResult Cancel(AppFoodConnection cfg, AppFoodOrder order, string reason);
    }

    /// <summary>Không gọi mạng: đơn do người dùng nhập; hàm đẩy trạng thái trả Success không làm gì (giữ hành vi P1).</summary>
    public class ManualProvider : IAppFoodProvider
    {
        private static readonly IList<AppFoodProviderField> NoFields = new List<AppFoodProviderField>().AsReadOnly();

        public ManualProvider(AppFoodPlatform platform)
        {
            Platform = platform;
        }

        public AppFoodPlatform Platform { get; private set; }

        public virtual AppFoodSource Source
        {
            get { return AppFoodSource.Manual; }
        }

        public virtual bool Supported
        {
            get { return false; }
        }

        public virtual string Guide
        {
            get { return "Chưa hỗ trợ chế độ Tự động — chờ hãng cung cấp tài liệu."; }
        }

        public virtual IList<AppFoodProviderField> Fields
        {
            get { return NoFields; }
        }

        public virtual IList<AppFoodOrder> GetNewOrders()
        {
            return new List<AppFoodOrder>();
        }

        public virtual AppFoodCallResult TestConnection(AppFoodConnection cfg)
        {
            return AppFoodCallResult.Fail("Nền tảng " + AppFoodText.Platform(Platform) + " chưa hỗ trợ kết nối tự động.");
        }

        public virtual AppFoodFetchResult FetchOrders(AppFoodConnection cfg, string cursor, DateTime now)
        {
            return new AppFoodFetchResult
            {
                Kind = AppFoodCallKind.Failed,
                Message = "Nền tảng " + AppFoodText.Platform(Platform) + " chưa hỗ trợ hỏi đơn tự động."
            };
        }

        public virtual AppFoodCallResult Confirm(AppFoodConnection cfg, AppFoodOrder order) { return AppFoodCallResult.Ok(); }
        public virtual AppFoodCallResult Reject(AppFoodConnection cfg, AppFoodOrder order, string reason) { return AppFoodCallResult.Ok(); }
        public virtual AppFoodCallResult MarkReady(AppFoodConnection cfg, AppFoodOrder order) { return AppFoodCallResult.Ok(); }
        public virtual AppFoodCallResult Complete(AppFoodConnection cfg, AppFoodOrder order) { return AppFoodCallResult.Ok(); }
        public virtual AppFoodCallResult Cancel(AppFoodConnection cfg, AppFoodOrder order, string reason) { return AppFoodCallResult.Ok(); }
    }

    /// <summary>
    /// Danh sách nhà cung cấp AppFood. Bộ giả lập polling chỉ chọn được khi chạy app với cờ <see cref="SimulatorFlag"/>.
    /// </summary>
    public static class AppFoodProviderRegistry
    {
        public const string SimulatorFlag = "--appfood-gia-lap";

        private static readonly Dictionary<AppFoodPlatform, IAppFoodProvider> ManualMap = CreateManual();
        private static readonly Dictionary<AppFoodPlatform, SimulatedProvider> SimMap = CreateSimulated();

        public static bool SimulatorEnabled { get; set; }

        public static IAppFoodProvider Get(AppFoodPlatform platform)
        {
            if (SimulatorEnabled)
            {
                SimulatedProvider sim;
                if (SimMap.TryGetValue(platform, out sim))
                    return sim;
            }
            IAppFoodProvider man;
            return ManualMap.TryGetValue(platform, out man) ? man : new ManualProvider(platform);
        }

        private static Dictionary<AppFoodPlatform, IAppFoodProvider> CreateManual()
        {
            var d = new Dictionary<AppFoodPlatform, IAppFoodProvider>();
            foreach (AppFoodPlatform p in Enum.GetValues(typeof(AppFoodPlatform)))
                d[p] = new ManualProvider(p);
            return d;
        }

        private static Dictionary<AppFoodPlatform, SimulatedProvider> CreateSimulated()
        {
            var d = new Dictionary<AppFoodPlatform, SimulatedProvider>();
            foreach (AppFoodPlatform p in Enum.GetValues(typeof(AppFoodPlatform)))
                d[p] = new SimulatedProvider(p);
            return d;
        }
    }
}
