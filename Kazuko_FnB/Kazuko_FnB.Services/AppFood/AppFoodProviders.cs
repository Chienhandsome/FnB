using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Lớp giao tiếp với một hãng (docs/specs/appfood/nghiep-vu.md §6). P1 chỉ có <see cref="ManualProvider"/> và
    /// <see cref="SimulatedProvider"/>; lớp nối thật của từng hãng thêm ở P2, không sửa giao diện này.
    /// </summary>
    public interface IAppFoodProvider
    {
        AppFoodPlatform Platform { get; }
        AppFoodSource Source { get; }
        /// <summary>Lấy đơn mới từ hãng. Thủ công: luôn rỗng (đơn do người dùng nhập).</summary>
        IList<AppFoodOrder> GetNewOrders();
        void Confirm(AppFoodOrder order);
        void Reject(AppFoodOrder order, string reason);
        void MarkReady(AppFoodOrder order);
        void Complete(AppFoodOrder order);
        void Cancel(AppFoodOrder order, string reason);
    }

    /// <summary>Không gọi mạng: đơn do người dùng nhập, việc đổi trạng thái chỉ ghi trong phần mềm.</summary>
    public class ManualProvider : IAppFoodProvider
    {
        public ManualProvider(AppFoodPlatform platform)
        {
            Platform = platform;
        }

        public AppFoodPlatform Platform { get; private set; }

        public virtual AppFoodSource Source
        {
            get { return AppFoodSource.Manual; }
        }

        public virtual IList<AppFoodOrder> GetNewOrders()
        {
            return new List<AppFoodOrder>();
        }

        public void Confirm(AppFoodOrder order) { }
        public void Reject(AppFoodOrder order, string reason) { }
        public void MarkReady(AppFoodOrder order) { }
        public void Complete(AppFoodOrder order) { }
        public void Cancel(AppFoodOrder order, string reason) { }
    }

    /// <summary>
    /// Chỉ để dev/test và demo (AC16): sinh đơn mẫu, không gọi mạng. Chỉ được dùng khi phiên đã mở khóa
    /// <see cref="DeveloperGate"/>; <see cref="AppFoodService"/> kiểm trước khi gọi.
    /// </summary>
    public sealed class SimulatedProvider : ManualProvider
    {
        private static int _counter;

        public SimulatedProvider(AppFoodPlatform platform) : base(platform) { }

        public override AppFoodSource Source
        {
            get { return AppFoodSource.Simulated; }
        }

        /// <summary>Mỗi lần gọi sinh một đơn mẫu (mã đơn không trùng trong phiên chạy).</summary>
        public override IList<AppFoodOrder> GetNewOrders()
        {
            int n = System.Threading.Interlocked.Increment(ref _counter);
            string id = "SIM" + DateTime.Now.ToString("yyMMddHHmmss") + n.ToString("00");
            var o = new AppFoodOrder
            {
                Id = DbHelper.NewId(),
                Platform = Platform,
                PlatformOrderId = id,
                ShortCode = AppFoodRules.ShortCodeFor(id),
                ReceivedAt = DateTime.Now,
                Status = AppFoodStatus.New,
                CustomerName = "Khách mẫu " + n,
                Phone = "0900000000",
                Address = "Địa chỉ mẫu",
                Source = AppFoodSource.Simulated
            };
            o.Lines.Add(new AppFoodOrderLine { PlatformItemName = "Món mẫu A", PlatformItemCode = "SIM-A", Quantity = 2m, UnitPrice = 35000m });
            o.Lines.Add(new AppFoodOrderLine { PlatformItemName = "Món mẫu B", PlatformItemCode = "SIM-B", Quantity = 1m, UnitPrice = 42000m, Note = "Ít đường" });
            o.ItemsTotal = AppFoodRules.ItemsTotal(o.Lines);
            o.ShipFee = 15000m;
            o.CollectedTotal = o.ItemsTotal + o.ShipFee;
            return new List<AppFoodOrder> { o };
        }
    }
}
