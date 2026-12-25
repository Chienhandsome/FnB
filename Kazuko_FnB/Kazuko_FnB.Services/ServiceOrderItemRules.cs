using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Một lựa chọn mức giá bán khi khu vực đặt HIENTHILUACHON ('0').</summary>
    public sealed class ServicePriceOption
    {
        public string Label { get; set; }
        public decimal Price { get; set; }
    }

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
            return FilterItems(allItems, groups, groupId, null);
        }

        /// <summary>
        /// Lọc danh sách mặt hàng theo nhóm (gồm nhóm con) và chuỗi tìm kiếm không phân biệt dấu/hoa thường
        /// (khớp tên hoặc mã hàng, dùng chung giữa MenuPickerView desktop và G6 Tìm món cảm ứng).
        /// </summary>
        public static List<ServiceMenuItem> FilterItems(
            IList<ServiceMenuItem> allItems,
            IList<ProductGroupRow> groups,
            string groupId,
            string searchText)
        {
            var result = new List<ServiceMenuItem>();
            if (allItems == null)
                return result;
            string q = string.IsNullOrEmpty(searchText) ? "" : CatalogRepository.Fold(searchText).Trim();
            HashSet<string> allowed = CollectDescendantGroups(groups, groupId);
            for (int i = 0; i < allItems.Count; i++)
            {
                ServiceMenuItem item = allItems[i];
                if (item == null)
                    continue;
                if (allowed != null && !allowed.Contains(item.GroupId ?? ""))
                    continue;
                if (q.Length > 0)
                {
                    bool hit = CatalogRepository.Fold(item.Name ?? "").IndexOf(q, StringComparison.Ordinal) >= 0
                        || CatalogRepository.Fold(item.Code ?? "").IndexOf(q, StringComparison.Ordinal) >= 0
                        || MatchesMilkTeaSizeSearch(item, q);
                    if (!hit)
                        continue;
                }
                result.Add(item);
            }
            return result;
        }

        private static bool MatchesMilkTeaSizeSearch(ServiceMenuItem item, string foldedQuery)
        {
            if (item == null || item.MilkTeaSizes == null || item.MilkTeaSizes.Count == 0)
                return false;
            for (int i = 0; i < item.MilkTeaSizes.Count; i++)
            {
                MilkTeaSizeMenuEntry sz = item.MilkTeaSizes[i];
                if (sz == null)
                    continue;
                if (CatalogRepository.Fold(sz.Name ?? "").IndexOf(foldedQuery, StringComparison.Ordinal) >= 0
                    || CatalogRepository.Fold(sz.Code ?? "").IndexOf(foldedQuery, StringComparison.Ordinal) >= 0
                    || CatalogRepository.Fold(sz.SizeName ?? "").IndexOf(foldedQuery, StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Xác định dòng cha chỉnh sửa được từ một dòng đang chọn (SelectedParentLine của desktop):
        /// quà khuyến mại không cho sửa (trả null); dòng con combo quy về dòng combo cha; dòng thường giữ nguyên.
        /// </summary>
        public static ServiceOrderLine ResolveEditableParentLine(IList<ServiceOrderLine> lines, ServiceOrderLine selectedLine)
        {
            if (selectedLine == null || selectedLine.IsPromoGift || selectedLine.IsMaterialExport)
                return null;
            if (selectedLine.IsComboChild)
            {
                if (lines == null || string.IsNullOrEmpty(selectedLine.ComboParentId))
                    return null;
                for (int i = 0; i < lines.Count; i++)
                {
                    ServiceOrderLine candidate = lines[i];
                    if (candidate != null && string.Equals(candidate.ComboId, selectedLine.ComboParentId, StringComparison.Ordinal))
                        return candidate;
                }
                return null;
            }
            return selectedLine;
        }

        /// <summary>Tìm dòng cha chỉnh sửa được theo Id dòng đang chọn.</summary>
        public static ServiceOrderLine ResolveEditableParentLineById(IList<ServiceOrderLine> lines, string lineId)
        {
            if (lines == null || string.IsNullOrEmpty(lineId))
                return null;
            for (int i = 0; i < lines.Count; i++)
            {
                ServiceOrderLine line = lines[i];
                if (line != null && string.Equals(line.Id, lineId, StringComparison.Ordinal))
                    return ResolveEditableParentLine(lines, line);
            }
            return null;
        }

        /// <summary>
        /// Kiểm tra một dòng hóa đơn có phải mặt hàng combo (combo thường, combo mở, dòng con combo hoặc có dòng con gắn theo ComboId) hay không.
        /// Dùng chung cho chặn chuyển món combo trên POS cảm ứng.
        /// </summary>
        public static bool IsComboLine(IList<ServiceOrderLine> lines, ServiceOrderLine line)
        {
            if (line == null)
                return false;
            if (line.IsComboChild
                || string.Equals(line.ProductTypeId, ProductRules.TypeCombo, StringComparison.Ordinal)
                || string.Equals(line.ProductTypeId, ProductRules.TypeComboOpen, StringComparison.Ordinal))
            {
                return true;
            }
            if (lines != null && !string.IsNullOrEmpty(line.ComboId))
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    ServiceOrderLine other = lines[i];
                    if (other != null && string.Equals(other.ComboParentId, line.ComboId, StringComparison.Ordinal))
                        return true;
                }
            }
            return false;
        }

        /// <summary>Danh sách các mức giá bán khả dụng của mặt hàng theo cấu hình SuDungGia2/3/4.</summary>
        public static List<ServicePriceOption> BuildPriceChoices(ServiceMenuItem item)
        {
            var list = new List<ServicePriceOption>();
            if (item == null)
                return list;
            list.Add(new ServicePriceOption { Label = "Giá chung", Price = item.SellPrice });
            if (SystemConfig.SuDungGia2)
                list.Add(new ServicePriceOption { Label = SystemConfig.DienGiaiGia2, Price = item.SellPrice2 });
            if (SystemConfig.SuDungGia3)
                list.Add(new ServicePriceOption { Label = SystemConfig.DienGiaiGia3, Price = item.SellPrice3 });
            if (SystemConfig.SuDungGia4)
                list.Add(new ServicePriceOption { Label = SystemConfig.DienGiaiGia4, Price = item.SellPrice4 });
            return list;
        }

        /// <summary>Quy đổi % giảm giá 1 dòng sang tiền giảm trên đơn giá (làm tròn 0 chữ số AwayFromZero).</summary>
        public static decimal CalcLineDiscountAmount(decimal unitPrice, decimal discountRate)
        {
            decimal safePrice = unitPrice < 0m ? 0m : unitPrice;
            decimal safeRate = discountRate < 0m ? 0m : (discountRate > 100m ? 100m : discountRate);
            decimal amt = Math.Round(safePrice * safeRate / 100m, 0, MidpointRounding.AwayFromZero);
            return amt < 0m ? 0m : (amt > safePrice ? safePrice : amt);
        }

        /// <summary>Quy đổi tiền giảm trên đơn giá sang % giảm giá 1 dòng (làm tròn 2 chữ số AwayFromZero).</summary>
        public static decimal CalcLineDiscountRate(decimal unitPrice, decimal discountAmount)
        {
            decimal safePrice = unitPrice < 0m ? 0m : unitPrice;
            if (safePrice == 0m)
                return 0m;
            decimal safeAmt = discountAmount < 0m ? 0m : (discountAmount > safePrice ? safePrice : discountAmount);
            decimal rate = Math.Round(safeAmt * 100m / safePrice, 2, MidpointRounding.AwayFromZero);
            return rate < 0m ? 0m : (rate > 100m ? 100m : rate);
        }

        /// <summary>Có bắt buộc nhập lý do khi xóa dòng món không (lưu vết bật và NhapLyDoKhiXoaMon bật).</summary>
        public static bool RequiresDeleteLineReason()
        {
            return SystemConfig.KichHoatLuuVetHoatDong && SystemConfig.NhapLyDoKhiXoaMon;
        }

        /// <summary>Có bắt buộc nhập lý do khi hủy hóa đơn không.</summary>
        public static bool RequiresCancelBillReason()
        {
            return SystemConfig.NhapLyDoKhiHuyHoaDon;
        }

        /// <summary>Đặt số lượng nhỏ hơn hiện tại khi bật mật khẩu giảm đồ phải qua luồng quyền trước, mật khẩu sau.</summary>
        public static bool RequiresReducePasswordForSetQty(decimal currentQty, decimal newQty)
        {
            return newQty < currentQty && TableService.RequiresReducePassword;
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
