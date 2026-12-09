using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    public sealed class AppFoodResult
    {
        public bool Ok { get; set; }
        public string Message { get; set; }
        /// <summary>Có khi nhập trùng mã đơn: ID đơn cũ để mở lên.</summary>
        public string ExistingOrderId { get; set; }
        public AppFoodOrder Order { get; set; }

        public static AppFoodResult Fail(string message)
        {
            return new AppFoodResult { Message = message };
        }
    }

    /// <summary>
    /// Nghiệp vụ AppFood (docs/specs/appfood/nghiep-vu.md). Chỉ ghi vào file AppFood riêng; đọc DATA.FDB để chọn mặt hàng.
    /// Không tạo bill, không đổi tồn kho, không ghi thu chi hay công nợ (AC12).
    /// </summary>
    public sealed class AppFoodService
    {
        private readonly UserSession _session;
        private readonly AppFoodRepository _repo;
        private readonly AppFoodProductReader _products;
        private List<AppFoodProduct> _productCache;

        public AppFoodService(UserSession session)
        {
            if (session == null || string.IsNullOrWhiteSpace(session.DatabasePath))
                throw new ArgumentException("Thiếu phiên đăng nhập hoặc đường dẫn CSDL.", "session");
            _session = session;
            _repo = new AppFoodRepository(AppFoodStore.EnsureCreated(session.DatabasePath));
            _products = new AppFoodProductReader(session.DatabasePath);
        }

        /// <summary>Số đơn Mới, không tạo file AppFood nếu chưa có (dùng cho chuông báo ở khung chính, mỗi lần quét).</summary>
        public static int CountNewIfExists(string databasePath, out DateTime? oldest)
        {
            oldest = null;
            try
            {
                string path = AppFoodStore.PathFor(databasePath);
                return System.IO.File.Exists(path) ? new AppFoodRepository(path).CountNew(out oldest) : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public string UserName
        {
            get { return string.IsNullOrEmpty(_session.DisplayName) ? _session.UserName : _session.DisplayName; }
        }

        public bool IsAdmin
        {
            get { return _session.IsAdmin; }
        }

        // ------------------------------------------------------------------ Nền tảng bật/tắt

        /// <summary>Nền tảng chưa có dòng cấu hình thì coi là bật (chế độ thủ công); chỉ tắt khi quản trị viên tắt.</summary>
        public List<AppFoodPlatform> EnabledPlatforms()
        {
            List<AppFoodConnection> conns = _repo.LoadConnections();
            var result = new List<AppFoodPlatform>();
            foreach (AppFoodPlatform p in Enum.GetValues(typeof(AppFoodPlatform)))
            {
                AppFoodConnection c = Find(conns, p);
                if (c == null || c.Enabled)
                    result.Add(p);
            }
            return result;
        }

        public List<AppFoodConnection> LoadConnections()
        {
            List<AppFoodConnection> saved = _repo.LoadConnections();
            var list = new List<AppFoodConnection>();
            foreach (AppFoodPlatform p in Enum.GetValues(typeof(AppFoodPlatform)))
            {
                AppFoodConnection c = Find(saved, p);
                list.Add(c ?? new AppFoodConnection { Platform = p, StoreId = "", Enabled = true, NewOrderWarnMinutes = AppFoodRules.DefaultWarnMinutes });
            }
            return list;
        }

        public AppFoodResult SaveConnection(AppFoodConnection c)
        {
            if (!_session.IsAdmin)
                return AppFoodResult.Fail("Chỉ quản trị viên được đổi cấu hình AppFood.");
            if (c.NewOrderWarnMinutes < 1 || c.NewOrderWarnMinutes > 120)
                return AppFoodResult.Fail("Thời gian cảnh báo đơn mới phải từ 1 đến 120 phút.");
            c.StoreId = c.StoreId ?? "";
            c.ModifiedBy = UserName;
            _repo.SaveConnection(c);
            _repo.AddLog(c.Platform, "", "", "Cấu hình", (c.Enabled ? "Bật" : "Tắt") + ", cảnh báo " + c.NewOrderWarnMinutes + " phút", UserName);
            string platformName = AppFoodText.Platform(c.Platform);
            TryAudit("", platformName, AuditText.AppFoodConnectionSaved(platformName, c.Enabled, c.NewOrderWarnMinutes));
            return new AppFoodResult { Ok = true };
        }

        /// <summary>Số phút cảnh báo đơn Mới của nền tảng (mặc định 3).</summary>
        public int WarnMinutes(AppFoodPlatform platform)
        {
            AppFoodConnection c = Find(_repo.LoadConnections(), platform);
            return c != null && c.NewOrderWarnMinutes > 0 ? c.NewOrderWarnMinutes : AppFoodRules.DefaultWarnMinutes;
        }

        private static AppFoodConnection Find(List<AppFoodConnection> list, AppFoodPlatform p)
        {
            return list.FirstOrDefault(x => x.Platform == p);
        }

        // ------------------------------------------------------------------ Đơn

        public List<AppFoodOrder> ListOrders(AppFoodFilter filter)
        {
            return _repo.ListOrders(filter);
        }

        public AppFoodOrder GetOrder(string id)
        {
            return _repo.GetOrder(id);
        }

        public List<AppFoodLogEntry> ListLogs(string orderId)
        {
            return _repo.ListLogs(orderId);
        }

        public int CountNew(out DateTime? oldest)
        {
            return _repo.CountNew(out oldest);
        }

        public List<AppFoodProduct> Products()
        {
            if (_productCache == null)
                _productCache = _products.LoadProducts();
            return _productCache;
        }

        /// <summary>Nhập tay một đơn. Trùng (nền tảng, mã đơn) thì không lưu và trả ID đơn cũ.</summary>
        public AppFoodResult CreateOrder(AppFoodOrder order)
        {
            return Create(order, AppFoodSource.Manual);
        }

        /// <summary>Sinh một đơn mẫu và lưu (AC16: chỉ khi phiên đã mở khóa nhà phát triển).</summary>
        public AppFoodResult CreateSimulated(AppFoodPlatform platform)
        {
            if (!DeveloperGate.IsUnlocked(_session))
                return AppFoodResult.Fail("Giả lập chỉ dùng được khi đã mở khóa nhà phát triển.");
            IAppFoodProvider provider = new SimulatedProvider(platform);
            IList<AppFoodOrder> orders = provider.GetNewOrders();
            return orders.Count == 0 ? AppFoodResult.Fail("Không có đơn mẫu.") : Create(orders[0], provider.Source);
        }

        private AppFoodResult Create(AppFoodOrder order, AppFoodSource source)
        {
            if (!EnabledPlatforms().Contains(order.Platform))
                return AppFoodResult.Fail("Nền tảng " + AppFoodText.Platform(order.Platform) + " đang tắt.");
            order.PlatformOrderId = (order.PlatformOrderId ?? "").Trim();
            string error = AppFoodRules.ValidateNewOrder(order);
            if (error != null)
                return AppFoodResult.Fail(error);

            string existing = _repo.FindOrderId(order.Platform, order.PlatformOrderId);
            if (existing != null)
                return new AppFoodResult { Message = "Mã đơn này đã có ở " + AppFoodText.Platform(order.Platform) + ".", ExistingOrderId = existing };

            order.Id = string.IsNullOrEmpty(order.Id) ? DbHelper.NewId() : order.Id;
            order.Status = AppFoodStatus.New;
            order.Source = source;
            order.CreatedBy = UserName;
            order.StoreId = order.StoreId ?? (_session.CurrentStore == null ? "" : _session.CurrentStore.Id);
            if (order.ReceivedAt == DateTime.MinValue)
                order.ReceivedAt = DateTime.Now;
            if (string.IsNullOrEmpty(order.ShortCode))
                order.ShortCode = AppFoodRules.ShortCodeFor(order.PlatformOrderId);
            order.ItemsTotal = AppFoodRules.ItemsTotal(order.Lines);
            ApplyMappings(order);
            try
            {
                _repo.InsertOrder(order, UserName);
            }
            catch (Exception ex)
            {
                if (!AppFoodRepository.IsUniqueViolation(ex))
                    throw;
                return new AppFoodResult { Message = "Mã đơn này đã có ở " + AppFoodText.Platform(order.Platform) + ".", ExistingOrderId = _repo.FindOrderId(order.Platform, order.PlatformOrderId) };
            }
            string platformName = AppFoodText.Platform(order.Platform);
            TryAudit(order.Id, platformName + " " + order.PlatformOrderId,
                AuditText.AppFoodOrderCreated(platformName, order.PlatformOrderId));
            return new AppFoodResult { Ok = true, Order = order };
        }

        /// <summary>Điền mặt hàng POS cho dòng chưa ánh xạ nếu (nền tảng, khóa món) đã có ánh xạ.</summary>
        private void ApplyMappings(AppFoodOrder order)
        {
            foreach (AppFoodOrderLine l in order.Lines)
            {
                if (l.IsMapped)
                    continue;
                AppFoodMapping m = _repo.FindMapping(order.Platform, AppFoodRules.MappingKey(l.PlatformItemCode, l.PlatformItemName));
                if (m == null)
                    continue;
                AppFoodProduct p = Products().FirstOrDefault(x => x.Id == m.ProductId);
                if (p == null)
                    continue;
                Fill(l, p, string.IsNullOrEmpty(m.UnitId) ? p.UnitId : m.UnitId);
            }
        }

        public static void Fill(AppFoodOrderLine l, AppFoodProduct p, string unitId)
        {
            l.ProductId = p.Id;
            l.UnitId = unitId;
            l.UnitName = unitId == p.UnitId ? p.UnitName : "";
            l.DrinkTypeId = p.DrinkTypeId;
        }

        /// <summary>Chuyển trạng thái theo bảng (AC5). Báo lỗi nếu sai bảng, thiếu lý do, hoặc đơn vừa bị người khác đổi.</summary>
        public AppFoodResult ChangeStatus(string orderId, AppFoodStatus to, string reason, string cancelledBy)
        {
            AppFoodOrder o = _repo.GetOrder(orderId);
            if (o == null)
                return AppFoodResult.Fail("Không tìm thấy đơn.");
            if (!AppFoodRules.CanChange(o.Status, to))
                return AppFoodResult.Fail("Không thể chuyển từ \"" + AppFoodText.Status(o.Status) + "\" sang \"" + AppFoodText.Status(to) + "\".");
            reason = (reason ?? "").Trim();
            if (AppFoodRules.NeedsReason(to) && reason.Length == 0)
                return AppFoodResult.Fail("Nhập lý do.");
            AppFoodStatus from = o.Status;
            if (!_repo.UpdateStatus(orderId, from, to, AppFoodRules.NeedsReason(to) ? reason : null,
                    AppFoodRules.NeedsReason(to) ? (string.IsNullOrEmpty(cancelledBy) ? "Quán" : cancelledBy) : null, UserName))
                return AppFoodResult.Fail("Đơn vừa được đổi trạng thái ở máy khác. Tải lại danh sách.");
            o.Status = to;
            string platformName = AppFoodText.Platform(o.Platform);
            string note = (to == AppFoodStatus.Cancelled || to == AppFoodStatus.Rejected)
                ? AuditText.AppFoodOrderCancelled(platformName, o.PlatformOrderId, AppFoodText.Status(to), reason)
                : AuditText.AppFoodOrderStatusChanged(platformName, o.PlatformOrderId, AppFoodText.Status(from), AppFoodText.Status(to));
            TryAudit(o.Id, platformName + " " + o.PlatformOrderId, note);
            return new AppFoodResult { Ok = true, Order = o };
        }

        public void LogPrint(AppFoodOrder o, string result)
        {
            _repo.AddLog(o.Platform, o.PlatformOrderId, o.Id, "In phiếu chế biến", result, UserName);
        }

        // ------------------------------------------------------------------ Ánh xạ món

        public List<AppFoodMapping> ListMappings(AppFoodPlatform? platform)
        {
            List<AppFoodMapping> list = _repo.ListMappings(platform);
            Dictionary<string, AppFoodProduct> byId = Products().ToDictionary(x => x.Id, x => x);
            foreach (AppFoodMapping m in list)
            {
                AppFoodProduct p;
                m.ProductName = byId.TryGetValue(m.ProductId ?? "", out p) ? p.Name : "(mặt hàng đã xóa hoặc ngừng bán)";
            }
            return list;
        }

        /// <summary>Món hãng có trong đơn mà chưa có ánh xạ (món đã ánh xạ sau này không còn hiện, dù đơn cũ vẫn chưa gán).</summary>
        public List<AppFoodMapping> ListUnmapped(AppFoodPlatform? platform)
        {
            var mapped = new HashSet<string>(_repo.ListMappings(platform).Select(m => (int)m.Platform + "|" + m.PlatformItemCode));
            return _repo.ListUnmapped(platform).Where(m => !mapped.Contains((int)m.Platform + "|" + m.PlatformItemCode)).ToList();
        }

        /// <summary>Ghi nhớ ánh xạ cho các đơn sau; không đổi dòng của đơn cũ (AC8).</summary>
        public void RememberMapping(AppFoodPlatform platform, AppFoodOrderLine line)
        {
            if (!line.IsMapped)
                return;
            string key = AppFoodRules.MappingKey(line.PlatformItemCode, line.PlatformItemName);
            _repo.SaveMapping(new AppFoodMapping
            {
                Platform = platform,
                PlatformItemCode = key,
                PlatformItemName = line.PlatformItemName,
                ProductId = line.ProductId,
                UnitId = line.UnitId
            });
            string platformName = AppFoodText.Platform(platform);
            string itemLabel = string.IsNullOrWhiteSpace(line.PlatformItemName) ? key : line.PlatformItemName;
            TryAudit("", platformName + " - " + itemLabel, AuditText.AppFoodMappingSaved(platformName, itemLabel));
        }

        public AppFoodResult SaveMapping(AppFoodMapping m)
        {
            if (string.IsNullOrWhiteSpace(m.PlatformItemCode) || string.IsNullOrWhiteSpace(m.ProductId))
                return AppFoodResult.Fail("Nhập mã (hoặc tên) món hãng và chọn mặt hàng POS.");
            m.PlatformItemCode = AppFoodRules.MappingKey(m.PlatformItemCode, m.PlatformItemName);
            _repo.SaveMapping(m);
            string platformName = AppFoodText.Platform(m.Platform);
            string itemLabel = string.IsNullOrWhiteSpace(m.PlatformItemName) ? m.PlatformItemCode : m.PlatformItemName;
            TryAudit(m.Id ?? "", platformName + " - " + itemLabel, AuditText.AppFoodMappingSaved(platformName, itemLabel));
            return new AppFoodResult { Ok = true };
        }

        public AppFoodResult DeleteMapping(string id)
        {
            if (!_session.IsAdmin)
                return AppFoodResult.Fail("Chỉ quản trị viên được xóa ánh xạ.");
            AppFoodMapping existing = _repo.ListMappings(null).FirstOrDefault(x => x.Id == id);
            _repo.DeleteMapping(id);
            string platformName = existing != null ? AppFoodText.Platform(existing.Platform) : "";
            string itemLabel = existing == null
                ? (id ?? "")
                : (string.IsNullOrWhiteSpace(existing.PlatformItemName) ? existing.PlatformItemCode : existing.PlatformItemName);
            TryAudit(id ?? "", platformName.Length > 0 ? platformName + " - " + itemLabel : itemLabel,
                AuditText.AppFoodMappingDeleted(platformName, itemLabel));
            return new AppFoodResult { Ok = true };
        }

        private void TryAudit(string targetId, string targetName, string note)
        {
            // Lưu vết sau khi lưu: không cùng transaction vì dữ liệu AppFood nằm ở file CSDL phụ (_APPFOOD.FDB) khác DATA.FDB.
            try
            {
                if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                    return;
                var logger = new ActivityLogger(
                    _session.DatabasePath,
                    AuditText.ResolveAccount(_session),
                    AuditText.ResolveUserId(_session));
                logger.Write(
                    AuditText.FuncAppFood,
                    ActivityKind.Khac,
                    targetId ?? "",
                    AuditText.Clip((targetName ?? "").Trim()),
                    AuditText.Clip(note));
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("AppFood audit log failed: " + ex.Message);
            }
        }

        /// <summary>Bản đồ DMATHANG.ID -> DNHOMMATHANGID phục vụ phân tuyến trạm chế biến cho đơn AppFood.</summary>
        public Dictionary<string, string> LoadProductGroupMap()
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (AppFoodProduct p in Products())
            {
                if (!string.IsNullOrEmpty(p.Id))
                    map[p.Id] = p.GroupId ?? "";
            }
            return map;
        }
    }
}
