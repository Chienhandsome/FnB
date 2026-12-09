using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Luật nghiệp vụ thuần (không DB, không mạng, đồng hồ truyền vào làm tham số) cho màn hình bếp KDS
    /// (docs/specs/kds/nghiep-vu.md §1, §3, §4, §5, §6).
    /// </summary>
    public static partial class KdsRules
    {
        private const decimal QtyEpsilon = 0.0001m;

        // ------------------------------------------------------------------ Chế độ trạm (§1)

        public static KitchenDisplayMode NormalizeDisplayMode(int raw)
        {
            if (raw == (int)KitchenDisplayMode.Screen)
                return KitchenDisplayMode.Screen;
            if (raw == (int)KitchenDisplayMode.PaperAndScreen)
                return KitchenDisplayMode.PaperAndScreen;
            return KitchenDisplayMode.Paper;
        }

        public static bool UsesScreen(KitchenDisplayMode mode)
        {
            return mode == KitchenDisplayMode.Screen || mode == KitchenDisplayMode.PaperAndScreen;
        }

        public static bool UsesPaper(KitchenDisplayMode mode)
        {
            return mode == KitchenDisplayMode.Paper || mode == KitchenDisplayMode.PaperAndScreen;
        }

        public static bool IsScreenOnly(KitchenDisplayMode mode)
        {
            return mode == KitchenDisplayMode.Screen;
        }

        /// <summary>Nhãn cột "Nhận món" trong danh mục trạm chế biến (giao-dien.md §1).</summary>
        public static string StationModeLabel(KitchenDisplayMode mode)
        {
            switch (mode)
            {
                case KitchenDisplayMode.Screen: return "Màn hình";
                case KitchenDisplayMode.PaperAndScreen: return "In + Màn hình";
                default: return "In giấy";
            }
        }

        /// <summary>Nhãn cột "Gửi tới" trong hộp In chế biến F10 (giao-dien.md §1).</summary>
        public static string SendTargetLabel(KitchenDisplayMode mode)
        {
            switch (mode)
            {
                case KitchenDisplayMode.Screen: return "Màn hình";
                case KitchenDisplayMode.PaperAndScreen: return "Cả hai";
                default: return "Máy in";
            }
        }

        /// <summary>Lọc các trạm đang dùng có bật hiển thị màn hình bếp (Screen hoặc PaperAndScreen).</summary>
        public static List<KitchenStation> SelectScreenStations(IList<KitchenStation> stations)
        {
            var result = new List<KitchenStation>();
            if (stations == null)
                return result;
            for (int i = 0; i < stations.Count; i++)
            {
                KitchenStation st = stations[i];
                if (st != null && st.Active && UsesScreen(st.DisplayMode))
                    result.Add(st);
            }
            return result;
        }

        // ------------------------------------------------------------------ Trạng thái & chuyển bước (§4)

        public static bool IsActiveStatus(KdsItemStatus status)
        {
            return status == KdsItemStatus.Waiting
                || status == KdsItemStatus.Preparing
                || status == KdsItemStatus.Cooking;
        }

        /// <summary>Bước kế khi chạm thẻ món (nghiep-vu.md §4): Waiting → Preparing → Cooking → Done; Done/Cancelled → null.</summary>
        public static KdsItemStatus? NextStep(KdsItemStatus current)
        {
            switch (current)
            {
                case KdsItemStatus.Waiting: return KdsItemStatus.Preparing;
                case KdsItemStatus.Preparing: return KdsItemStatus.Cooking;
                case KdsItemStatus.Cooking: return KdsItemStatus.Done;
                default: return null;
            }
        }

        /// <summary>Nút "Xong ngay": cho phép từ Đang chờ / Chuẩn bị / Đang chế biến sang Xong.</summary>
        public static bool CanCompleteImmediately(KdsItemStatus current)
        {
            return IsActiveStatus(current);
        }

        /// <summary>Nút "Trả lại" từ danh sách Đã xong về Đang chế biến.</summary>
        public static bool CanReturnToCooking(KdsItemStatus current)
        {
            return current == KdsItemStatus.Done;
        }

        /// <summary>Hoàn tác trong cửa sổ 10 giây sau một lần đổi trạng thái hợp lệ.</summary>
        public static bool CanUndo(
            KdsItemStatus current,
            KdsItemStatus previous,
            DateTime changedAt,
            DateTime now,
            int undoWindowSeconds = KdsConstants.DefaultUndoWindowSeconds)
        {
            if (current == previous)
                return false;
            if (now < changedAt || (now - changedAt).TotalSeconds > undoWindowSeconds)
                return false;

            KdsItemStatus? step = NextStep(previous);
            if (step.HasValue && step.Value == current)
                return true;
            if (CanCompleteImmediately(previous) && current == KdsItemStatus.Done)
                return true;
            if (previous == KdsItemStatus.Done && current == KdsItemStatus.Cooking)
                return true;
            return false;
        }

        /// <summary>Trạng thái sau khi bếp bấm "Đã nhận hủy": hủy hết số lượng → Hủy, hủy một phần → giữ trạng thái hiện tại.</summary>
        public static KdsItemStatus ResolveStatusAfterConfirmCancel(KdsItem item)
        {
            if (item == null)
                return KdsItemStatus.Cancelled;
            return item.CancelledQuantity + QtyEpsilon >= item.Quantity
                ? KdsItemStatus.Cancelled
                : item.Status;
        }

        /// <summary>Sắp thứ tự thẻ món trên màn: món hủy chưa xác nhận lên đầu, còn lại cũ trước theo giờ gửi.</summary>
        public static List<KdsItem> SortForDisplay(IEnumerable<KdsItem> items)
        {
            var list = new List<KdsItem>();
            if (items == null)
                return list;
            foreach (KdsItem it in items)
            {
                if (it != null)
                    list.Add(it);
            }
            list.Sort((a, b) =>
            {
                int cancelCmp = b.CancelUnconfirmed.CompareTo(a.CancelUnconfirmed);
                if (cancelCmp != 0)
                    return cancelCmp;
                int timeCmp = a.SentAt.CompareTo(b.SentAt);
                if (timeCmp != 0)
                    return timeCmp;
                return string.CompareOrdinal(a.Id ?? "", b.Id ?? "");
            });
            return list;
        }

        // ------------------------------------------------------------------ Nhãn chỗ (§2, §3)

        public static string FormatTableLocation(string tableName, string areaName)
        {
            string t = (tableName ?? "").Trim();
            string a = (areaName ?? "").Trim();
            if (t.Length > 0 && a.Length > 0)
                return t + " - " + a;
            return t.Length > 0 ? t : a;
        }

        public static string FormatAppFoodLocation(AppFoodPlatform platform, string shortCode, string platformOrderId)
        {
            string platformName = AppFoodText.Platform(platform);
            string code = (shortCode ?? "").Trim();
            if (code.Length == 0)
                code = AppFoodRules.ShortCodeFor(platformOrderId);
            code = code.TrimStart('#').Trim();
            return code.Length > 0 ? (platformName + " #" + code) : platformName;
        }

        // ------------------------------------------------------------------ Dọn dẹp (§6)

        public static bool IsVisibleInDoneList(
            KdsItem item,
            DateTime now,
            int doneRetentionMinutes = KdsConstants.DefaultDoneRetentionMinutes)
        {
            if (item == null || item.Status != KdsItemStatus.Done || item.CancelUnconfirmed)
                return false;
            return (now - item.UpdatedAt) <= TimeSpan.FromMinutes(doneRetentionMinutes);
        }

        public static bool ShouldAutoComplete(
            KdsItem item,
            DateTime now,
            int staleAfterHours = KdsConstants.DefaultStaleHours)
        {
            if (item == null || !IsActiveStatus(item.Status))
                return false;
            return (now - item.SentAt) > TimeSpan.FromHours(staleAfterHours);
        }

        public static bool ShouldDelete(
            KdsItem item,
            DateTime now,
            int deleteAfterDays = KdsConstants.DefaultDeleteDays)
        {
            if (item == null)
                return false;
            return (now - item.SentAt) > TimeSpan.FromDays(deleteAfterDays);
        }

        // ------------------------------------------------------------------ Dựng dòng KDS từ AppFood (§3 mục 3)

        public static List<KdsItem> BuildAppFoodKdsItems(
            AppFoodOrder order,
            IDictionary<string, string> productGroupMap,
            KitchenStationSnapshot stationSnap,
            DateTime now,
            string sentBy,
            string device)
        {
            var items = new List<KdsItem>();
            if (order == null || order.Lines == null || order.Lines.Count == 0 || stationSnap == null || stationSnap.HasError)
                return items;

            string location = FormatAppFoodLocation(order.Platform, order.ShortCode, order.PlatformOrderId);
            for (int i = 0; i < order.Lines.Count; i++)
            {
                AppFoodOrderLine line = order.Lines[i];
                if (line == null || !line.IsMapped || line.Quantity <= QtyEpsilon)
                    continue;

                string groupId = null;
                if (productGroupMap != null && !string.IsNullOrEmpty(line.ProductId))
                    productGroupMap.TryGetValue(line.ProductId, out groupId);

                KitchenStation station = stationSnap.ResolveActiveStation(groupId);
                if (station == null || !UsesScreen(station.DisplayMode))
                    continue;

                items.Add(new KdsItem
                {
                    StationId = station.Id,
                    Source = KdsSource.AppFood,
                    OrderId = order.Id ?? "",
                    OrderCode = order.PlatformOrderId ?? "",
                    LocationLabel = location,
                    ProductId = line.ProductId ?? "",
                    ItemName = (line.PlatformItemName ?? "").Trim(),
                    UnitName = (line.UnitName ?? "").Trim(),
                    Quantity = line.Quantity,
                    Note = (line.Note ?? "").Trim(),
                    Status = KdsItemStatus.Waiting,
                    CancelledQuantity = 0m,
                    CancelUnconfirmed = false,
                    SentAt = now,
                    UpdatedAt = now,
                    SentBy = sentBy ?? "",
                    Device = device ?? ""
                });
            }
            return items;
        }
    }
}
