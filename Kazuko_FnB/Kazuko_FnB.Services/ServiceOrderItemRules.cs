using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Kiểu hộp thoại cần hỏi người dùng trước khi gọi TableService.AddItem.</summary>
    public enum ServiceAddItemPromptKind
    {
        None = 0,
        OpenItem = 1,
        PriceByTime = 2,
        PriceChoice = 3
    }

    /// <summary>Kết quả phân tích luật trước khi thêm mặt hàng vào hóa đơn (dùng chung cho desktop và POS cảm ứng).</summary>
    public sealed class ServiceAddItemPlan
    {
        public bool CanProceed { get; set; }
        public string BlockMessage { get; set; }
        public ServiceAddItemPromptKind PromptKind { get; set; }
        public bool AskQuantity { get; set; }
        public decimal DefaultPrice { get; set; }

        public static ServiceAddItemPlan Block(string message)
        {
            return new ServiceAddItemPlan { CanProceed = false, BlockMessage = message };
        }
    }

    /// <summary>
    /// Quy tắc nghiệp vụ trước khi thêm mặt hàng và lọc nhóm/định dạng dòng dùng chung giữa
    /// màn desktop (ServiceOrderView) và màn POS cảm ứng (TouchOrderForm). Không đụng DB hay UI.
    /// </summary>
    public static class ServiceOrderItemRules
    {
        /// <summary>
        /// Kiểm tra điều kiện chặn và xác định loại thông tin cần nhập trước khi gọi TableService.AddItem:
        /// - Chưa có bill/bàn -> chặn (SelectTableFirst).
        /// - Chưa chọn món -> chặn (SelectProductFirst).
        /// - Món tạm khóa -> chặn ngay (ProductTempLocked), không bật hộp nhập giá/SL.
        /// - Dịch vụ theo giờ -> chặn ngay (HourlyServiceNotSupported).
        /// - Loại mở -> nhập tên và giá; Theo thời giá -> nhập đơn giá; Khu vực giá '0' và bật giá 2/3/4 -> chọn mức giá.
        /// - Khi checkAskQuantity = true và bật cấu hình nhập số lượng -> yêu cầu nhập số lượng trước khi thêm.
        /// </summary>
        public static ServiceAddItemPlan PlanAddItem(
            bool hasBill,
            ServiceMenuItem item,
            string areaPriceLevelId,
            bool checkAskQuantity)
        {
            if (!hasBill)
                return ServiceAddItemPlan.Block(ServiceOrderConstants.SelectTableFirst);
            if (item == null)
                return ServiceAddItemPlan.Block(ServiceOrderConstants.SelectProductFirst);
            if (item.TempLocked)
                return ServiceAddItemPlan.Block(ServiceOrderConstants.ProductTempLocked);
            if (item.ProductTypeId == ProductRules.TypeHourlyService)
                return ServiceAddItemPlan.Block(ServiceOrderConstants.HourlyServiceNotSupported);

            ServiceAddItemPromptKind prompt = ServiceAddItemPromptKind.None;
            if (item.ProductTypeId == ProductRules.TypeOpen)
            {
                prompt = ServiceAddItemPromptKind.OpenItem;
            }
            else if (item.PriceByTime)
            {
                prompt = ServiceAddItemPromptKind.PriceByTime;
            }
            else if (string.Equals(areaPriceLevelId, "0", StringComparison.Ordinal)
                && (SystemConfig.SuDungGia2 || SystemConfig.SuDungGia3 || SystemConfig.SuDungGia4))
            {
                prompt = ServiceAddItemPromptKind.PriceChoice;
            }

            return new ServiceAddItemPlan
            {
                CanProceed = true,
                PromptKind = prompt,
                AskQuantity = checkAskQuantity && SystemConfig.NhapSoLuongKhiChonMatHang,
                DefaultPrice = OrderCalculator.ResolveAreaPrice(item, areaPriceLevelId)
            };
        }

        /// <summary>Tập ID nhóm đang chọn và mọi nhóm con của nó; null nếu groupId rỗng (chọn tất cả).</summary>
        public static HashSet<string> CollectDescendantGroups(IList<ProductGroupRow> groups, string groupId)
        {
            if (string.IsNullOrEmpty(groupId))
                return null;
            var set = new HashSet<string>(StringComparer.Ordinal) { groupId };
            if (groups == null)
                return set;
            bool added = true;
            while (added)
            {
                added = false;
                for (int i = 0; i < groups.Count; i++)
                {
                    ProductGroupRow g = groups[i];
                    if (g != null && !string.IsNullOrEmpty(g.ParentId) && set.Contains(g.ParentId) && set.Add(g.Id))
                        added = true;
                }
            }
            return set;
        }

        /// <summary>Lọc danh sách mặt hàng theo nhóm (bao gồm nhóm con).</summary>
        public static List<ServiceMenuItem> FilterItemsByGroup(
            IList<ServiceMenuItem> allItems,
            IList<ProductGroupRow> groups,
            string groupId)
        {
            var result = new List<ServiceMenuItem>();
            if (allItems == null)
                return result;
            HashSet<string> allowed = CollectDescendantGroups(groups, groupId);
            for (int i = 0; i < allItems.Count; i++)
            {
                ServiceMenuItem item = allItems[i];
                if (item == null)
                    continue;
                if (allowed != null && !allowed.Contains(item.GroupId ?? ""))
                    continue;
                result.Add(item);
            }
            return result;
        }

        /// <summary>Tên hiển thị của một dòng hóa đơn (khớp quy ước desktop cho dòng con combo và quà KM).</summary>
        public static string FormatLineDisplayName(ServiceOrderLine line)
        {
            if (line == null)
                return "";
            if (line.IsComboChild)
                return "   ↳ " + line.ItemName;
            if (line.IsPromoGift)
                return "[KM] " + line.ItemName;
            return line.ItemName ?? "";
        }

        /// <summary>Ghi chú hiển thị của một dòng hóa đơn (kèm nhãn khuyến mại nếu có).</summary>
        public static string FormatLineNote(ServiceOrderLine line)
        {
            if (line == null)
                return "";
            if (line.IsPromoGift)
                return !string.IsNullOrEmpty(line.Note) ? line.Note : (!string.IsNullOrEmpty(line.PromotionLabel) ? line.PromotionLabel : "KM");
            if (line.IsPromoDiscounted)
            {
                string tag = !string.IsNullOrEmpty(line.PromotionLabel) ? line.PromotionLabel : "KM";
                string userNote = (line.Note ?? "").Trim();
                if (userNote.Length == 0)
                    return tag;
                if (userNote.IndexOf(tag, StringComparison.OrdinalIgnoreCase) >= 0)
                    return userNote;
                return tag + " | " + userNote;
            }
            return line.Note ?? "";
        }
    }
}
