using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Dịch vụ nghiệp vụ cho màn "Sử dụng dịch vụ" (docs/specs/su-dung-dich-vu.md §3.1–§3.6, §4, §6.4–§6.6):
    /// tải khu vực/bàn với 7 trạng thái ưu tiên, khóa/nhả bàn nhiều máy trạm, mở bàn, và thao tác dòng món.
    /// Phần thêm/giảm/xóa/sửa dòng nằm ở TableService.Lines.cs.
    /// </summary>
    public sealed partial class TableService
    {
        private readonly UserSession _session;
        private readonly string _databasePath;
        private readonly ServiceOrderRepository _repo;
        private readonly CustomerRepository _customerRepo;
        private readonly ActivityLogger _activityLogger;

        public TableService(UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            if (string.IsNullOrEmpty(session.DatabasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "session");
            _session = session;
            _databasePath = session.DatabasePath;
            HolderMachine = Environment.MachineName;
            _repo = new ServiceOrderRepository(_databasePath);
            _customerRepo = new CustomerRepository(_databasePath);
            _activityLogger = new ActivityLogger(_databasePath, session.UserName, session.UserId);
        }

        public UserSession Session
        {
            get { return _session; }
        }

        /// <summary>Tên máy ghi vào lưu vết hoạt động (rỗng = tên máy desktop; order từ xa gán "Từ xa: &lt;IP&gt;").</summary>
        public string ActivityDevice
        {
            get { return _activityLogger.DefaultDevice; }
            set { _activityLogger.DefaultDevice = value; }
        }

        // ------------------------------------------------------------------ Phân quyền (§4, §6.4 Q5)

        /// <summary>Kiểm quyền theo SFUNCTION.ID. Admin toàn quyền; tài khoản khác chưa cấu hình = không cấp (§6.4 Q5).</summary>
        public static bool HasFunction(UserSession session, string functionId)
        {
            if (session == null)
                return false;
            if (session.IsAdmin)
                return true;
            if (session.Permissions == null || string.IsNullOrEmpty(functionId))
                return false;
            return session.Permissions.ModeById(functionId) != RoleModes.Locked;
        }

        public bool CanViewPrice()
        {
            return HasFunction(_session, ServiceOrderConstants.FuncXemDonGia);
        }

        public bool CanEditUnitPrice()
        {
            return HasFunction(_session, ServiceOrderConstants.FuncSuaDonGia);
        }

        public bool CanEditLineDiscount()
        {
            return HasFunction(_session, ServiceOrderConstants.FuncGiamGiaMatHang);
        }

        public bool CanEditBillDiscount()
        {
            return SystemConfig.ChoPhepNhapGiamGia && HasFunction(_session, ServiceOrderConstants.FuncThayDoiGiamGiaTong);
        }

        public bool CanEditServiceFee()
        {
            return SystemConfig.CoPhiDichVu && HasFunction(_session, ServiceOrderConstants.FuncThayDoiPhiDichVu);
        }

        public bool CanReduceOrDelete(UserSession overrideSession = null)
        {
            return HasFunction(overrideSession ?? _session, ServiceOrderConstants.FuncXoaGiamMon);
        }

        // ------------------------------------------------------------------ Đọc sơ đồ bàn & danh mục

        public List<ServiceAreaInfo> LoadAreas()
        {
            return LoadAreas(false);
        }

        public List<ServiceAreaInfo> LoadAreas(bool includeCounterArea)
        {
            List<ServiceAreaInfo> list = _repo.LoadAreas(_session.UserId, _session.IsAdmin, SystemConfig.PhanQuyenTruyCapTheoKhuVuc);
            if (!includeCounterArea && list != null)
                list.RemoveAll(a => a != null && IsCounterArea(a.Id));
            return list;
        }

        public List<ServiceTableInfo> LoadTables(string areaId = null)
        {
            return LoadTables(areaId, false);
        }

        public List<ServiceTableInfo> LoadTables(string areaId, bool includeCounterArea)
        {
            if (!includeCounterArea && IsCounterArea(areaId))
                return new List<ServiceTableInfo>();
            List<ServiceTableInfo> list = _repo.LoadTables(areaId, HolderId);
            if (!includeCounterArea && list != null)
                list.RemoveAll(t => t != null && IsCounterArea(t.AreaId));
            foreach (ServiceTableInfo t in list)
            {
                t.Status = OrderCalculator.ResolveTableStatus(
                    !string.IsNullOrEmpty(t.ActiveBillId),
                    t.TempPrintCount,
                    t.TableFlag,
                    t.UnderRepairCount,
                    !string.IsNullOrEmpty(t.ReservationBookingId));
            }
            return list;
        }

        /// <summary>
        /// Danh sách bàn đang có hóa đơn chưa thanh toán trong các khu vực mà tài khoản hiện tại được phép truy cập
        /// (dùng cùng nguồn LoadAreas/LoadTables và luật phân quyền khu vực như sơ đồ bàn).
        /// </summary>
        public List<ServiceTableInfo> LoadOpenBillsForCurrentUser()
        {
            List<ServiceAreaInfo> allowedAreas = LoadAreas();
            var allowedAreaIds = new HashSet<string>(StringComparer.Ordinal);
            if (allowedAreas != null)
            {
                for (int i = 0; i < allowedAreas.Count; i++)
                {
                    if (allowedAreas[i] != null && !string.IsNullOrEmpty(allowedAreas[i].Id))
                        allowedAreaIds.Add(allowedAreas[i].Id);
                }
            }
            var result = new List<ServiceTableInfo>();
            if (allowedAreaIds.Count == 0)
                return result;

            List<ServiceTableInfo> allTables = LoadTables();
            if (allTables == null)
                return result;
            for (int i = 0; i < allTables.Count; i++)
            {
                ServiceTableInfo tb = allTables[i];
                if (tb != null && !string.IsNullOrEmpty(tb.ActiveBillId) && allowedAreaIds.Contains(tb.AreaId ?? ""))
                    result.Add(tb);
            }
            result.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            return result;
        }

        public List<ProductGroupRow> LoadMenuGroups()
        {
            return _repo.LoadMenuGroups();
        }

        public List<ImageRecord> LoadMenuImages()
        {
            return LoadMenuImages(LoadMenuGroups());
        }

        public List<ImageRecord> LoadMenuImages(IEnumerable<ProductGroupRow> groups)
        {
            if (groups == null)
                return new List<ImageRecord>();
            var ids = new List<string>();
            foreach (ProductGroupRow g in groups)
            {
                if (g != null && !string.IsNullOrEmpty(g.ImageId))
                    ids.Add(g.ImageId);
            }
            if (ids.Count == 0)
                return new List<ImageRecord>();
            try
            {
                return new ImageRepository(_databasePath).LoadByIds(ids);
            }
            catch (DataAccessException)
            {
                return new List<ImageRecord>();
            }
        }

        public List<ServiceMenuItem> LoadMenuItems()
        {
            return _repo.LoadMenuItems(SystemConfig.SapXepThuTuTheo == 1);
        }

        public List<CustomerLookupItem> LoadCustomers()
        {
            return _customerRepo.LoadLookup();
        }

        public List<LookupItem> LoadUnits()
        {
            return _repo.LoadUnits();
        }

        public ServiceOrderHeader LoadBill(string billId)
        {
            if (string.IsNullOrEmpty(billId))
                return null;
            decimal roundStep = SystemConfig.LamTronTien;
            return DbHelper.Read(_databasePath, conn =>
            {
                ServiceOrderHeader bill = ServiceOrderRepository.LoadBillIn(conn, null, billId);
                PopulatePromotionLabelsIn(conn, null, bill, roundStep);
                return bill;
            });
        }

        // ------------------------------------------------------------------ Mở bàn (§3.3, P3, P7, §6.5)

        /// <summary>
        /// Mở hóa đơn mới trên bàn trống:
        /// - Chưa chọn bàn -> "Mời bạn chọn bàn trước khi mở bàn".
        /// - Nhiều máy trạm bị giữ -> chặn.
        /// - Bàn đang sửa chữa (TSUACHUA chưa xong) và chưa xác nhận -> trả NeedsConfirmation (P7).
        /// - Bàn đã có bill -> "Bàn này đang có khách".
        /// - Sinh số hóa đơn qua InvoiceNumberRepository trong cùng transaction; KHÔNG ghi DBAN.TDONHANGID (P3, giữ trigger).
        /// - Thêm món mặc định khu vực nếu SuDungMatHangMacDinh = 30.
        /// - Ghi lưu vết MoBan khi KichHoatLuuVetHoatDong = 30.
        /// </summary>
        public ServiceOpResult OpenTable(string tableId, bool confirmUnderRepair = false, string bookingId = null)
        {
            if (string.IsNullOrEmpty(tableId))
                return ServiceOpResult.Fail(ServiceOrderConstants.SelectTableFirst);
            if (LicenseGate.IsBlocked)
                return ServiceOpResult.Fail(LicenseGate.BlockedMessage);

            ServiceTableInfo table = _repo.LoadTable(tableId, HolderId);
            if (table == null)
                return ServiceOpResult.Fail("Bàn không còn tồn tại.");

            if (!string.IsNullOrEmpty(table.ActiveBillId))
                return ServiceOpResult.Fail(ServiceOrderConstants.TableOccupied);
            if (UsesHolds && table.IsLockedByOther)
                return ServiceOpResult.Fail(ServiceOrderConstants.TableLockedByOther(table.Name, table.LockedByAccount));

            if (table.UnderRepairCount > 0 && !confirmUnderRepair)
                return ServiceOpResult.Confirm(ServiceOrderConstants.UnderRepairWarning(table.Name));

            ServiceOpResult outcome = null;
            _repo.RunInTransaction((conn, tx) =>
            {
                outcome = OpenTableIn(conn, tx, table, bookingId, false);
            });

            if (outcome != null && outcome.Ok)
                _currentHeldTableId = tableId;
            return outcome ?? ServiceOpResult.Fail("Không thể mở bàn.");
        }

        private ServiceOpResult OpenTableIn(
            FbConnection conn,
            FbTransaction tx,
            ServiceTableInfo table,
            string bookingId,
            bool skipPreLock)
        {
            decimal roundStep = SystemConfig.LamTronTien;
            InvoiceCycleMode cycleMode = InvoiceNumberFormat.NormalizeMode(SystemConfig.SoHoaDonQuayVongTheo);
            int shiftMinutes = SystemConfig.TuDongDoiGioVaoVeTruoc;
            decimal defaultFeeRate = SystemConfig.CoPhiDichVu ? SystemConfig.MacDinhPhiDichVu : 0m;
            decimal defaultTaxRate = SystemConfig.CoThueSuat ? SystemConfig.MacDinhThueSuat : 0m;
            decimal defaultDiscountRate = SystemConfig.MacDinhGiamGia;
            bool addDefaults = SystemConfig.SuDungMatHangMacDinh;
            bool allowNegativeStock = false; // am-kho-theo-kho: xét cờ từng kho trong hàm kiểm tồn

            // Khóa bàn rồi mới kiểm lại: hai máy cùng mở một bàn trống thì máy sau thấy bill của máy trước.
            if (!skipPreLock)
                WriteLocks.TakeTablesIn(conn, tx, new[] { table.Id });
            if (ServiceOrderRepository.HasActiveBillOnTableIn(conn, tx, table.Id))
                return ServiceOpResult.Fail(ServiceOrderConstants.TableOccupied);
            string held = LockTablesIn(conn, tx, true, table.Id);
            if (held != null)
                return ServiceOpResult.Fail(held);
            if (UsesHolds)
                ServiceOrderRepository.HoldTableIn(conn, tx, table.Id, HolderId);

            DateTime serverNow = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
            DateTime billDate = serverNow.Date;
            DateTime startTime = OrderCalculator.ComputeStartTime(serverNow, shiftMinutes);

            int soHd;
            string billName;
            InvoiceNumberRepository.AllocateNextInTransaction(conn, tx, cycleMode, billDate, _session.UserId, out soHd, out billName);

            string storeId = ServiceOrderRepository.ResolveDefaultStoreIdIn(conn, tx,
                _session.CurrentStore != null ? _session.CurrentStore.Id : null);
            string warehouseId = ServiceOrderRepository.ResolveWarehouseIdIn(conn, tx, table.AreaWarehouseId);

            var header = new ServiceOrderHeader
            {
                Id = DbHelper.NewId(),
                Name = billName,
                SoHd = soHd,
                Ngay = billDate,
                BatDau = startTime,
                TableId = table.Id,
                TableName = table.Name,
                AreaId = table.AreaId,
                AreaName = table.AreaName,
                WarehouseId = warehouseId,
                PriceLevelId = table.AreaPriceLevelId,
                StoreId = storeId,
                GuestCount = 1,
                BookingId = bookingId,
                TileGiamGia = defaultDiscountRate,
                TilePhiDichVu = defaultFeeRate,
                TileThue = defaultTaxRate
            };

            ServiceOrderRepository.InsertBillHeaderIn(conn, tx, header, _session.UserId, serverNow);

            string promoWarning = null;
            // Thêm mặt hàng mặc định theo khu vực nếu bật cấu hình (§3.3).
            if (addDefaults && !string.IsNullOrEmpty(table.AreaId))
            {
                List<AreaDefaultItem> defaults = ServiceOrderRepository.LoadAreaDefaultItemsIn(conn, tx, table.AreaId);
                foreach (AreaDefaultItem def in defaults)
                {
                    ServiceMenuItem prod = ServiceOrderRepository.LoadProductIn(conn, tx, def.ProductId);
                    if (prod == null || prod.Status != 30 || prod.TempLocked || prod.ProductTypeId == ProductRules.TypeHourlyService)
                        continue;
                    if (!allowNegativeStock)
                    {
                        string stockErr = CheckStockForAdditionIn(conn, tx, header, prod, def.Quantity, warehouseId, null);
                        if (stockErr != null)
                            continue;
                    }
                    decimal price = OrderCalculator.ResolveAreaPrice(prod, table.AreaPriceLevelId);
                    AddLineCoreIn(conn, tx, header, prod, def.Quantity, price, prod.Name, prod.UnitId, "", null, serverNow);
                }
                promoWarning = ApplyPromotionsAndRecalcIn(conn, tx, header, roundStep, serverNow, allowNegativeStock);
            }

            _activityLogger.WriteBatch(conn, tx, new[]
            {
                new ActivityLogRequest
                {
                    FunctionName = ActivityConstants.FuncSuDungDichVu,
                    Kind = ActivityKind.MoBan,
                    BillId = header.Id,
                    TableName = table.Name,
                    Note = "Mở hóa đơn trên bàn " + table.Name,
                    Time = serverNow
                }
            });

            ServiceOrderHeader loaded = ServiceOrderRepository.LoadBillIn(conn, tx, header.Id);
            PopulatePromotionLabelsIn(conn, tx, loaded, roundStep);
            return ServiceOpResult.Success(loaded, promoWarning);
        }
    }
}
