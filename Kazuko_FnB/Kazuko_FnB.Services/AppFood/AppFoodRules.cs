using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Luật thuần của AppFood (không SQL, không WinForms): bảng chuyển trạng thái, quá hạn, tiền hàng, ánh xạ, phiếu bếp.</summary>
    public static class AppFoodRules
    {
        public const int DefaultWarnMinutes = 3;

        /// <summary>Các trạng thái được chuyển tới từ <paramref name="from"/> (nghiep-vu.md §2). Trạng thái cuối: rỗng.</summary>
        public static AppFoodStatus[] NextStatuses(AppFoodStatus from)
        {
            switch (from)
            {
                case AppFoodStatus.New: return new[] { AppFoodStatus.Accepted, AppFoodStatus.Rejected };
                case AppFoodStatus.Accepted: return new[] { AppFoodStatus.Preparing, AppFoodStatus.Cancelled };
                case AppFoodStatus.Preparing: return new[] { AppFoodStatus.Ready, AppFoodStatus.Cancelled };
                case AppFoodStatus.Ready: return new[] { AppFoodStatus.Completed, AppFoodStatus.Cancelled };
                default: return new AppFoodStatus[0];
            }
        }

        public static bool CanChange(AppFoodStatus from, AppFoodStatus to)
        {
            return Array.IndexOf(NextStatuses(from), to) >= 0;
        }

        /// <summary>Từ chối và Hủy bắt buộc có lý do.</summary>
        public static bool NeedsReason(AppFoodStatus to)
        {
            return to == AppFoodStatus.Rejected || to == AppFoodStatus.Cancelled;
        }

        /// <summary>
        /// true nếu bộ lọc Trạng thái chi tiết hiện tại loại trừ hoàn toàn mọi trạng thái thuộc nút lọc nhanh
        /// (khi đó bấm nút lọc nhanh tự đặt Trạng thái chi tiết về Tất cả; các trường hợp còn lại hai lọc cùng áp).
        /// </summary>
        public static bool DetailedFilterExcludesQuickFilter(bool activeOnly, AppFoodStatus? status, AppFoodQuickFilter quick)
        {
            if (quick == AppFoodQuickFilter.All)
                return false;
            if (!activeOnly && !status.HasValue)
                return false;
            if (quick == AppFoodQuickFilter.Pending)
                return !activeOnly && status.Value != AppFoodStatus.New;
            if (quick == AppFoodQuickFilter.Accepted)
            {
                if (activeOnly)
                    return false;
                AppFoodStatus s = status.Value;
                return s != AppFoodStatus.Accepted && s != AppFoodStatus.Preparing
                    && s != AppFoodStatus.Ready && s != AppFoodStatus.Completed;
            }
            if (quick == AppFoodQuickFilter.Cancelled)
            {
                if (activeOnly)
                    return true;
                return status.Value != AppFoodStatus.Rejected && status.Value != AppFoodStatus.Cancelled;
            }
            return false;
        }

        /// <summary>Đơn Mới quá hạn cảnh báo thì tô đỏ (nghiep-vu.md §2).</summary>
        public static bool IsOverdue(AppFoodOrder o, DateTime now, int warnMinutes)
        {
            if (o == null || o.Status != AppFoodStatus.New)
                return false;
            int limit = warnMinutes > 0 ? warnMinutes : DefaultWarnMinutes;
            return now - o.ReceivedAt > TimeSpan.FromMinutes(limit);
        }

        /// <summary>Tiền hàng = tổng (số lượng × đơn giá) các dòng. Không làm tròn theo LamTronTien (hãng quyết định số thu).</summary>
        public static decimal ItemsTotal(IEnumerable<AppFoodOrderLine> lines)
        {
            decimal sum = 0m;
            foreach (AppFoodOrderLine l in lines)
                sum += l.Quantity * l.UnitPrice;
            return Math.Round(sum, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>Khóa ánh xạ của một dòng: mã món hãng nếu có, không thì tên món (không phân biệt hoa thường).</summary>
        public static string MappingKey(string platformItemCode, string platformItemName)
        {
            string code = (platformItemCode ?? "").Trim();
            if (code.Length > 0)
                return code;
            return (platformItemName ?? "").Trim().ToLowerInvariant();
        }

        public static string ShortCodeFor(string platformOrderId)
        {
            string id = (platformOrderId ?? "").Trim().ToUpperInvariant();
            return id.Length <= 4 ? id : id.Substring(id.Length - 4);
        }

        /// <summary>Lỗi nhập đơn (null nếu hợp lệ).</summary>
        public static string ValidateNewOrder(AppFoodOrder o)
        {
            if (string.IsNullOrWhiteSpace(o.PlatformOrderId))
                return "Nhập mã đơn trên hãng.";
            if (o.Lines == null || o.Lines.Count == 0)
                return "Đơn chưa có món nào.";
            foreach (AppFoodOrderLine l in o.Lines)
            {
                if (string.IsNullOrWhiteSpace(l.PlatformItemName))
                    return "Có dòng chưa nhập tên món.";
                if (l.Quantity <= 0m)
                    return "Số lượng của món \"" + l.PlatformItemName + "\" phải lớn hơn 0.";
                if (l.UnitPrice < 0m)
                    return "Đơn giá của món \"" + l.PlatformItemName + "\" không được âm.";
            }
            if (o.ShipFee < 0m || o.PlatformDiscount < 0m || o.Commission < 0m || o.CollectedTotal < 0m)
                return "Phí ship, giảm giá, hoa hồng và tổng hãng thu hộ không được âm.";
            return null;
        }

        /// <summary>
        /// Dòng của đơn thành mục phiếu bếp theo trạm chế biến. Dòng đã ánh xạ lấy GroupId từ mặt hàng POS;
        /// nếu ánh xạ tới mặt hàng combo có dòng con trong <paramref name="comboChildrenMap"/> thì tách ra từng dòng con như bán tại quầy (§3.2).
        /// Dòng chưa ánh xạ có GroupId rỗng (sẽ không in vì chưa rõ trạm).
        /// </summary>
        public static List<KitchenPendingItem> KitchenItems(
            AppFoodOrder o,
            IDictionary<string, string> productGroupMap = null,
            IDictionary<string, List<AppFoodComboChild>> comboChildrenMap = null)
        {
            return BuildKitchenItems(o, productGroupMap, comboChildrenMap, 1m);
        }

        /// <summary>Dòng số lượng âm để in phiếu hủy cho bếp khi hãng hủy đơn đã nhận (appfood-polling/nghiep-vu.md §4).</summary>
        public static List<KitchenPendingItem> KitchenCancelItems(
            AppFoodOrder o,
            IDictionary<string, string> productGroupMap = null,
            IDictionary<string, List<AppFoodComboChild>> comboChildrenMap = null)
        {
            return BuildKitchenItems(o, productGroupMap, comboChildrenMap, -1m);
        }

        private static List<KitchenPendingItem> BuildKitchenItems(
            AppFoodOrder o,
            IDictionary<string, string> productGroupMap,
            IDictionary<string, List<AppFoodComboChild>> comboChildrenMap,
            decimal sign)
        {
            var list = new List<KitchenPendingItem>();
            if (o == null || o.Lines == null)
                return list;

            foreach (AppFoodOrderLine l in o.Lines)
            {
                if (l == null)
                    continue;

                List<AppFoodComboChild> comboChildren;
                if (comboChildrenMap != null
                    && !string.IsNullOrEmpty(l.ProductId)
                    && comboChildrenMap.TryGetValue(l.ProductId, out comboChildren)
                    && comboChildren != null
                    && comboChildren.Count > 0)
                {
                    foreach (AppFoodComboChild child in comboChildren)
                    {
                        if (child == null || child.Quantity <= 0m)
                            continue;
                        list.Add(new KitchenPendingItem
                        {
                            ProductId = string.IsNullOrEmpty(child.ProductId) ? null : child.ProductId,
                            ItemName = child.ItemName ?? "",
                            Note = l.Note ?? "",
                            UnitId = child.UnitId ?? "",
                            UnitName = child.UnitName ?? "",
                            DrinkTypeId = string.IsNullOrEmpty(child.DrinkTypeId) ? ServicePrintConstants.DrinkTypeDrink : child.DrinkTypeId,
                            GroupId = child.GroupId ?? "",
                            UnitPrice = 0m,
                            Quantity = sign * l.Quantity * child.Quantity
                        });
                    }
                    continue;
                }

                string groupId = "";
                if (productGroupMap != null && !string.IsNullOrEmpty(l.ProductId))
                {
                    string g;
                    if (productGroupMap.TryGetValue(l.ProductId, out g))
                        groupId = g ?? "";
                }
                list.Add(new KitchenPendingItem
                {
                    ProductId = string.IsNullOrEmpty(l.ProductId) ? null : l.ProductId,
                    ItemName = l.PlatformItemName,
                    Note = l.Note ?? "",
                    UnitId = l.UnitId ?? "",
                    UnitName = l.UnitName ?? "",
                    DrinkTypeId = string.IsNullOrEmpty(l.DrinkTypeId) ? ServicePrintConstants.DrinkTypeDrink : l.DrinkTypeId,
                    GroupId = groupId,
                    UnitPrice = 0m,
                    Quantity = sign * l.Quantity
                });
            }
            return list;
        }
    }
}
