using System;
using System.Collections.Generic;
using System.Diagnostics;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Dịch vụ nghiệp vụ KDS theo trạm chế biến (docs/specs/kds/nghiep-vu.md §2–§6).
    /// Điều phối ghi món từ F10/Order từ xa và AppFood, xử lý hủy/giảm, đổi nhãn khi chuyển/gộp bàn,
    /// đổi trạng thái món và dọn dẹp dữ liệu cũ. Mọi thao tác chỉ ghi vào file phụ DATA_TRAM.FDB.
    /// </summary>
    public sealed class KdsService
    {
        private readonly string _databasePath;
        private readonly KdsRepository _repo;

        public KdsService(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL.", "databasePath");
            _databasePath = databasePath;
            _repo = new KdsRepository(databasePath);
        }

        // ------------------------------------------------------------------ Ghi món & hủy từ F10 / Gửi bếp

        /// <summary>
        /// Ghi một batch F10 (nguồn Bàn) lên KDS cho trạm có chế độ Màn hình hoặc In + Màn hình:
        /// - Dòng số lượng dương → thêm mới vào TR_KDS_MON trong một giao dịch.
        /// - Dòng số lượng âm → trừ hủy theo §5.
        /// Không nuốt ngoại lệ để bộ điều phối F10 bắt và báo một lần "Không gửi được lên màn hình bếp: …".
        /// </summary>
        public void SendTableBatch(
            KitchenPrintPlan plan,
            KitchenPrintBatch batch,
            string sentBy,
            string device = null,
            DateTime? now = null)
        {
            if (plan == null || batch == null || batch.Items == null || batch.Items.Count == 0)
                return;
            if (!KdsRules.UsesScreen(batch.DisplayMode) || string.IsNullOrWhiteSpace(batch.StationId))
                return;

            DateTime ts = now ?? DbHelper.Now();
            string location = KdsRules.FormatTableLocation(plan.TableName, plan.AreaName);
            string safeSentBy = sentBy ?? "";
            string safeDevice = string.IsNullOrWhiteSpace(device) ? Environment.MachineName : device;

            var toInsert = new List<KdsItem>();
            var toCancel = new List<KdsCancelRequest>();
            for (int i = 0; i < batch.Items.Count; i++)
            {
                KitchenPendingItem item = batch.Items[i];
                if (item == null || item.Quantity == 0m)
                    continue;

                if (item.Quantity > 0m)
                {
                    toInsert.Add(new KdsItem
                    {
                        StationId = batch.StationId,
                        Source = KdsSource.Table,
                        OrderId = plan.BillId ?? "",
                        OrderCode = plan.BillName ?? "",
                        LocationLabel = location,
                        ProductId = item.ProductId ?? "",
                        ItemName = (item.ItemName ?? "").Trim(),
                        UnitName = (item.UnitName ?? "").Trim(),
                        Quantity = item.Quantity,
                        Note = (item.Note ?? "").Trim(),
                        Status = KdsItemStatus.Waiting,
                        CancelledQuantity = 0m,
                        CancelUnconfirmed = false,
                        SentAt = ts,
                        UpdatedAt = ts,
                        SentBy = safeSentBy,
                        Device = safeDevice
                    });
                }
                else
                {
                    toCancel.Add(new KdsCancelRequest
                    {
                        ProductId = item.ProductId ?? "",
                        ItemName = item.ItemName ?? "",
                        UnitName = item.UnitName ?? "",
                        Note = item.Note ?? "",
                        Quantity = Math.Abs(item.Quantity)
                    });
                }
            }

            if (toInsert.Count > 0)
                _repo.InsertBatch(toInsert);

            if (toCancel.Count > 0 && !string.IsNullOrWhiteSpace(plan.BillId))
            {
                _repo.ApplyCancel(
                    plan.BillId,
                    batch.StationId,
                    KdsSource.Table,
                    existing => KdsRules.PlanCancelAllocations(existing, batch.StationId, toCancel),
                    ts,
                    safeDevice);
            }
        }

        // ------------------------------------------------------------------ Ghi món & hủy từ AppFood

        /// <summary>Ghi các dòng đã ánh xạ của đơn AppFood sang các trạm đang dùng có bật màn hình (§3 mục 3).</summary>
        public int SendAppFoodOrder(
            AppFoodOrder order,
            IDictionary<string, string> productGroupMap,
            string sentBy,
            string device = null,
            DateTime? now = null)
        {
            if (order == null || order.Lines == null || order.Lines.Count == 0)
                return 0;
            if (!KitchenStationStore.Exists(_databasePath))
                return 0;

            KitchenStationSnapshot snap = KitchenStationCache.GetSnapshot(_databasePath);
            if (snap.HasError)
                return 0;

            DateTime ts = now ?? DbHelper.Now();
            string safeDevice = string.IsNullOrWhiteSpace(device) ? Environment.MachineName : device;
            List<KdsItem> items = KdsRules.BuildAppFoodKdsItems(order, productGroupMap, snap, ts, sentBy, safeDevice);
            if (items.Count == 0)
                return 0;

            _repo.InsertBatch(items);
            return items.Count;
        }

        /// <summary>Hủy toàn bộ món trên KDS của một đơn AppFood đã nhận (theo §5).</summary>
        public int CancelAppFoodOrder(AppFoodOrder order, string device = null, DateTime? now = null)
        {
            if (order == null || string.IsNullOrWhiteSpace(order.Id))
                return 0;

            DateTime ts = now ?? DbHelper.Now();
            string safeDevice = string.IsNullOrWhiteSpace(device) ? Environment.MachineName : device;
            return _repo.ApplyCancel(
                order.Id,
                null,
                KdsSource.AppFood,
                existing => KdsRules.PlanCancelOrder(existing, true),
                ts,
                safeDevice);
        }

        // ------------------------------------------------------------------ Chuyển bàn / gộp bàn / chuyển món / hủy bill

        /// <summary>Đổi nhãn chỗ và TDONHANGID (khi gộp bàn) cho các món chưa Xong của bill bàn (§5).</summary>
        public int RenameTableOrder(
            string oldBillId,
            string newBillId,
            string newBillName,
            string newTableName,
            string newAreaName,
            DateTime? now = null)
        {
            if (string.IsNullOrWhiteSpace(oldBillId))
                return 0;
            string label = KdsRules.FormatTableLocation(newTableName, newAreaName);
            return _repo.UpdateOrderLocation(oldBillId, newBillId, newBillName, label, now ?? DbHelper.Now());
        }

        /// <summary>Chuyển hoặc tách các món chưa Xong sang hóa đơn đích khi dùng Chuyển mặt hàng.</summary>
        public int TransferTableItems(
            string sourceBillId,
            string targetBillId,
            string targetBillName,
            string targetTableName,
            string targetAreaName,
            IList<KdsItemTransferRequest> movedItems,
            DateTime? now = null)
        {
            if (string.IsNullOrWhiteSpace(sourceBillId) || string.IsNullOrWhiteSpace(targetBillId)
                || movedItems == null || movedItems.Count == 0)
            {
                return 0;
            }
            string label = KdsRules.FormatTableLocation(targetTableName, targetAreaName);
            return _repo.ApplyItemTransfers(
                sourceBillId,
                targetBillId,
                targetBillName,
                label,
                existing => KdsRules.PlanItemTransfers(existing, movedItems),
                now ?? DbHelper.Now());
        }

        /// <summary>Hủy cả bill trên bàn: xử lý như hủy từng món còn chưa Xong (§5).</summary>
        public int CancelTableBill(string billId, string device = null, DateTime? now = null)
        {
            if (string.IsNullOrWhiteSpace(billId))
                return 0;

            DateTime ts = now ?? DbHelper.Now();
            string safeDevice = string.IsNullOrWhiteSpace(device) ? Environment.MachineName : device;
            return _repo.ApplyCancel(
                billId,
                null,
                KdsSource.Table,
                existing => KdsRules.PlanCancelOrder(existing, false),
                ts,
                safeDevice);
        }

        // ------------------------------------------------------------------ Đọc & đổi trạng thái (phục vụ màn KDS đợt 2)

        public List<KdsItem> LoadStationItems(string stationId, long afterVersion, out long currentVersion)
        {
            return _repo.LoadByStation(stationId, afterVersion, out currentVersion);
        }

        public List<KdsItem> LoadStationDisplayItems(string stationId, out long currentVersion, DateTime? now = null)
        {
            DateTime ts = now ?? DbHelper.Now();
            DateTime doneSince = ts.AddMinutes(-KdsConstants.DefaultDoneRetentionMinutes);
            List<KdsItem> raw = _repo.LoadActiveAndRecentDoneByStation(stationId, doneSince, out currentVersion);
            return KdsRules.SortForDisplay(raw);
        }

        public bool AdvanceStatus(string itemId, KdsItemStatus currentStatus, string device, DateTime? now = null)
        {
            KdsItemStatus? next = KdsRules.NextStep(currentStatus);
            if (!next.HasValue)
                return false;
            return _repo.TryUpdateStatus(itemId, currentStatus, next.Value, now ?? DbHelper.Now(), device);
        }

        public bool CompleteImmediately(string itemId, KdsItemStatus currentStatus, string device, DateTime? now = null)
        {
            if (!KdsRules.CanCompleteImmediately(currentStatus))
                return false;
            return _repo.TryUpdateStatus(itemId, currentStatus, KdsItemStatus.Done, now ?? DbHelper.Now(), device);
        }

        public bool ReturnToCooking(string itemId, string device, DateTime? now = null)
        {
            return _repo.TryUpdateStatus(itemId, KdsItemStatus.Done, KdsItemStatus.Cooking, now ?? DbHelper.Now(), device);
        }

        public bool UndoStatus(string itemId, KdsItemStatus currentStatus, KdsItemStatus previousStatus, string device, DateTime? now = null)
        {
            DateTime ts = now ?? DbHelper.Now();
            KdsItem existing = _repo.LoadById(itemId);
            if (existing == null || existing.Status != currentStatus)
                return false;
            if (!KdsRules.CanUndo(currentStatus, previousStatus, existing.UpdatedAt, ts))
                return false;
            return _repo.TryUpdateStatus(itemId, currentStatus, previousStatus, ts, device);
        }

        public bool ConfirmCancel(string itemId, string device, DateTime? now = null)
        {
            return _repo.ConfirmCancel(itemId, KdsRules.ResolveStatusAfterConfirmCancel, now ?? DbHelper.Now(), device);
        }

        // ------------------------------------------------------------------ Dọn dẹp (§6)

        public KdsCleanupResult Cleanup(DateTime? now = null)
        {
            return _repo.Cleanup(
                now ?? DbHelper.Now(),
                TimeSpan.FromHours(KdsConstants.DefaultStaleHours),
                TimeSpan.FromDays(KdsConstants.DefaultDeleteDays));
        }

        /// <summary>Chạy dọn dẹp nếu file phụ đã tồn tại (không tạo file mới, lỗi chỉ ghi Trace).</summary>
        public static KdsCleanupResult RunCleanupIfExists(string databasePath, DateTime? now = null)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || SharedShop.ServerOnly(databasePath) != null
                || !KitchenStationStore.Exists(databasePath))
                return new KdsCleanupResult();
            try
            {
                return new KdsService(databasePath).Cleanup(now);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("KDS cleanup failed: " + ex.Message);
                return new KdsCleanupResult();
            }
        }

        // ------------------------------------------------------------------ Lời gọi an toàn sau khi nghiệp vụ chính đã commit

        public static void TryRenameTableOrder(
            string databasePath,
            string oldBillId,
            string newBillId,
            string newBillName,
            string newTableName,
            string newAreaName)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || string.IsNullOrWhiteSpace(oldBillId)
                || !KitchenStationStore.Exists(databasePath))
            {
                return;
            }
            try
            {
                new KdsService(databasePath).RenameTableOrder(oldBillId, newBillId, newBillName, newTableName, newAreaName);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("KDS rename table order failed: " + ex.Message);
            }
        }

        public static void TryTransferTableItems(
            string databasePath,
            string sourceBillId,
            string targetBillId,
            string targetBillName,
            string targetTableName,
            string targetAreaName,
            IList<KdsItemTransferRequest> movedItems)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || movedItems == null || movedItems.Count == 0
                || !KitchenStationStore.Exists(databasePath))
            {
                return;
            }
            try
            {
                new KdsService(databasePath).TransferTableItems(
                    sourceBillId, targetBillId, targetBillName, targetTableName, targetAreaName, movedItems);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("KDS transfer items failed: " + ex.Message);
            }
        }

        public static void TryCancelTableBill(string databasePath, string billId, string device)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || string.IsNullOrWhiteSpace(billId)
                || !KitchenStationStore.Exists(databasePath))
            {
                return;
            }
            try
            {
                new KdsService(databasePath).CancelTableBill(billId, device);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("KDS cancel table bill failed: " + ex.Message);
            }
        }

        public static void TrySendAppFoodOrder(
            string databasePath,
            AppFoodOrder order,
            IDictionary<string, string> productGroupMap,
            string sentBy,
            string device = null)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || order == null || !KitchenStationStore.Exists(databasePath))
                return;
            try
            {
                new KdsService(databasePath).SendAppFoodOrder(order, productGroupMap, sentBy, device);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("KDS send AppFood order failed: " + ex.Message);
            }
        }

        public static void TryCancelAppFoodOrder(string databasePath, AppFoodOrder order, string device = null)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || order == null || !KitchenStationStore.Exists(databasePath))
                return;
            try
            {
                new KdsService(databasePath).CancelAppFoodOrder(order, device);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("KDS cancel AppFood order failed: " + ex.Message);
            }
        }
    }
}
