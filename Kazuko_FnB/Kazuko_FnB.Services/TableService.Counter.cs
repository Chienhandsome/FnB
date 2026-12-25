using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Nghiệp vụ bán tại quầy của bản Kivaro Trà Sữa (docs/specs/kivaro-tra-sua/nghiep-vu.md §7):
    /// - Mở đơn + thêm món đầu tiên (ly trà sữa hoặc món thường) trong MỘT giao dịch bằng OpenTableIn / AddCupIn / AddItemIn.
    /// - Món đầu lỗi thì rollback hoàn toàn, không để lại đơn trống và không tốn số hóa đơn.
    /// - Hai máy tranh một chỗ: khóa bằng WriteLocks.TakeTablesIn, chỗ đã bị lấy thì tự thử chỗ kế tiếp theo tên.
    /// - Đọc danh sách "Đơn đang chờ" và định dạng số đơn "#027" dùng chung với <see cref="CupLabelBuilder"/>.
    /// </summary>
    public sealed partial class TableService
    {
        private sealed class CounterOrderRollbackException : Exception
        {
            public ServiceOpResult Result { get; private set; }

            public CounterOrderRollbackException(ServiceOpResult result)
                : base(result != null ? result.ErrorMessage : "Rollback counter order.")
            {
                Result = result;
            }
        }

        public static bool IsCounterArea(string areaId)
        {
            return string.Equals((areaId ?? "").Trim(), MilkTeaConstants.CounterAreaId, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Định dạng số đơn gọi khách "#027" dùng chung một hàm duy nhất với tem ly.</summary>
        public static string FormatCounterOrderNo(string billName)
        {
            return CupLabelBuilder.FormatCounterOrderNumber(billName);
        }

        /// <summary>Tiêu đề hiển thị đơn tại quầy thay cho tên bàn (vd. "Đơn #027").</summary>
        public static string FormatCounterOrderTitle(string billName)
        {
            return "Đơn " + FormatCounterOrderNo(billName);
        }

        public bool HasCounterArea()
        {
            return _repo.CounterAreaExists();
        }

        public string GetCounterPriceLevelId()
        {
            return _repo.LoadCounterAreaPriceLevelId();
        }

        public ServiceTableInfo LoadCounterTable(string tableId)
        {
            if (string.IsNullOrEmpty(tableId))
                return null;
            return _repo.LoadTable(tableId, HolderId);
        }

        /// <summary>Danh sách các đơn chưa thanh toán tại khu vực Tại quầy, mới nhất trước.</summary>
        public List<CounterOpenOrder> LoadCounterOpenOrders()
        {
            List<CounterOpenOrder> list = _repo.LoadCounterOpenOrders();
            if (list.Count == 0)
                return list;

            HashSet<string> sizeIds = LoadDeclaredMilkTeaSizeIds();
            Dictionary<string, List<ServiceOrderLine>> linesByBill = _repo.LoadCounterOpenOrderLines();
            for (int i = 0; i < list.Count; i++)
            {
                list[i].OrderNo = FormatCounterOrderNo(list[i].BillName);
                List<ServiceOrderLine> lines;
                if (linesByBill.TryGetValue(list[i].BillId, out lines))
                    list[i].CupCount = MilkTeaLineRules.CountCups(lines, sizeIds);
            }
            return list;
        }

        /// <summary>
        /// Lấy chỗ trống đầu tiên tại quầy theo tên, mở đơn và thêm ly trà sữa đầu tiên trong MỘT giao dịch.
        /// Nếu ly lỗi (hết hàng, thiếu tồn, tạm khóa, lựa chọn không hợp lệ) thì hoàn tác toàn bộ.
        /// </summary>
        public ServiceOpResult OpenCounterOrderWithItem(
            MilkTeaCupChoice choice,
            Action testHookAfterParentInsert = null,
            Action testHookAfterPickSeats = null)
        {
            if (choice == null || choice.Size == null || string.IsNullOrWhiteSpace(choice.Size.ProductId))
                return ServiceOpResult.Fail("Hãy chọn size cho ly.");
            if (choice.CupCount <= 0m)
                return ServiceOpResult.Fail("Số ly phải lớn hơn 0, hãy nhập lại.");

            // Đọc tệp phụ _TRASUA.FDB TRƯỚC khi mở giao dịch CSDL chính.
            MilkTeaCatalogSnapshot catalog = LoadMilkTeaCatalogSnapshot();
            return OpenCounterOrderCore((conn, tx, bill, seat) =>
                AddCupIn(conn, tx, bill.Id, seat.Id, choice, catalog, testHookAfterParentInsert),
                testHookAfterPickSeats);
        }

        /// <summary>
        /// Lấy chỗ trống đầu tiên tại quầy theo tên, mở đơn và thêm món thường đầu tiên trong MỘT giao dịch.
        /// Cùng tham số với <see cref="AddItem"/> (bỏ billId và tableId).
        /// </summary>
        public ServiceOpResult OpenCounterOrderWithItem(
            string productId,
            decimal quantity,
            decimal? overridePrice = null,
            string overrideName = null,
            string overrideUnitId = null,
            string note = "",
            List<ServiceRecipeComponent> openComboComponents = null,
            Action testHookAfterPickSeats = null)
        {
            if (string.IsNullOrEmpty(productId))
                return ServiceOpResult.Fail(ServiceOrderConstants.SelectProductFirst);
            if (quantity <= 0m)
                return ServiceOpResult.Fail(ServiceOrderConstants.EnterQuantity);

            return OpenCounterOrderCore((conn, tx, bill, seat) =>
                AddItemIn(conn, tx, bill.Id, seat.Id, productId, quantity,
                    overridePrice, overrideName, overrideUnitId, note, openComboComponents),
                testHookAfterPickSeats);
        }

        internal ServiceOpResult OpenCounterOrderCore(
            Func<FbConnection, FbTransaction, ServiceOrderHeader, ServiceTableInfo, ServiceOpResult> addFirstItemIn,
            Action testHookAfterPickSeats = null)
        {
            if (LicenseGate.IsBlocked)
                return ServiceOpResult.Fail(LicenseGate.BlockedMessage);
            if (!_repo.CounterAreaExists())
                return ServiceOpResult.Fail(CounterOrderConstants.MissingCounterArea);

            List<ServiceTableInfo> allSeats = LoadTables(MilkTeaConstants.CounterAreaId, includeCounterArea: true);
            int totalSeats = allSeats != null ? allSeats.Count : 0;
            if (totalSeats == 0)
                return ServiceOpResult.Fail(CounterOrderConstants.FullCounterMessage(0));

            var candidates = new List<ServiceTableInfo>(totalSeats);
            for (int i = 0; i < allSeats.Count; i++)
            {
                ServiceTableInfo seat = allSeats[i];
                if (seat == null)
                    continue;
                if (!string.IsNullOrEmpty(seat.ActiveBillId))
                    continue;
                if (UsesHolds && seat.IsLockedByOther)
                    continue;
                candidates.Add(seat);
            }

            if (candidates.Count == 0)
                return ServiceOpResult.Fail(CounterOrderConstants.FullCounterMessage(totalSeats));

            if (testHookAfterPickSeats != null)
                testHookAfterPickSeats();

            for (int i = 0; i < candidates.Count; i++)
            {
                ServiceTableInfo seat = candidates[i];
                bool slotTaken = false;
                ServiceOpResult attempt = null;
                try
                {
                    _repo.RunInTransaction((conn, tx) =>
                    {
                        WriteLocks.TakeTablesIn(conn, tx, new[] { seat.Id });
                        if (ServiceOrderRepository.HasActiveBillOnTableIn(conn, tx, seat.Id))
                        {
                            slotTaken = true;
                            return;
                        }
                        if (UsesHolds)
                        {
                            string lockedBy;
                            if (ServiceOrderRepository.IsTableLockedByOtherIn(conn, tx, seat.Id, HolderId, out lockedBy))
                            {
                                slotTaken = true;
                                return;
                            }
                        }

                        ServiceOpResult openRes = OpenTableIn(conn, tx, seat, null, skipPreLock: true);
                        if (openRes == null || !openRes.Ok || openRes.Bill == null)
                        {
                            if (openRes != null && string.Equals(openRes.ErrorMessage, ServiceOrderConstants.TableOccupied, StringComparison.Ordinal))
                            {
                                slotTaken = true;
                                return;
                            }
                            throw new CounterOrderRollbackException(openRes ?? ServiceOpResult.Fail("Không thể mở đơn tại quầy."));
                        }

                        ServiceOpResult addRes = addFirstItemIn(conn, tx, openRes.Bill, seat);
                        if (addRes == null || !addRes.Ok)
                            throw new CounterOrderRollbackException(addRes ?? ServiceOpResult.Fail("Không thể thêm mặt hàng vào đơn tại quầy."));

                        attempt = addRes;
                    });
                }
                catch (CounterOrderRollbackException rollback)
                {
                    return rollback.Result;
                }

                if (slotTaken)
                    continue;

                if (attempt != null && attempt.Ok)
                {
                    _currentHeldTableId = seat.Id;
                    return attempt;
                }
            }

            return ServiceOpResult.Fail(CounterOrderConstants.FullCounterMessage(totalSeats));
        }
    }
}
