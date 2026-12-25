using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Luật nghiệp vụ thuần cho chức năng "Trả đồ" ở Điều chỉnh hóa đơn
    /// (docs/specs/quan-ly-ban-hang-dieu-chinh-hoa-don.md §2.3, §7):
    /// - Loại trừ KM tự động ('KM'), dòng xuất vật tư (XUATVATTU = 30), dịch vụ theo giờ ('7'), dòng con combo.
    /// - Gộp theo (mặt hàng, đơn giá, % giảm, đơn vị tính) với SLORDER = Σ SLXUATCHUAQUYDOI &gt; 0.
    /// - Bảo toàn bất biến SLTRALAI + SLSUDUNG = SLORDER; nhập vượt khoảng [0, SLORDER] thì đặt SLTRALAI = 0.
    /// - Tạo dòng SL âm (-SLTRALAI) giữ nguyên đơn giá và % giảm gốc.
    /// </summary>
    public static class ReturnItemRules
    {
        public const string ReturnNote = "Trả đồ";

        public static List<ReturnableItemRow> BuildReturnableGroups(IEnumerable<ServiceOrderLine> lines)
        {
            var result = new List<ReturnableItemRow>();
            if (lines == null)
                return result;

            IList<ServiceOrderLine> allLines = lines as IList<ServiceOrderLine> ?? new List<ServiceOrderLine>(lines);
            var byKey = new Dictionary<string, ReturnableItemRow>(StringComparer.Ordinal);
            var order = new List<string>();

            for (int i = 0; i < allLines.Count; i++)
            {
                ServiceOrderLine line = allLines[i];
                if (line == null)
                    continue;
                if (line.IsMaterialExport || line.IsComboChild)
                    continue;
                if (string.Equals(line.ProductId, "KM", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (string.Equals(line.ProductTypeId, ProductRules.TypeHourlyService, StringComparison.Ordinal))
                    continue;

                List<ServiceOrderLine> toppings = MilkTeaLineRules.ToppingsOf(line, allLines);
                string topSig = MilkTeaLineRules.ToppingSignature(toppings);
                string key = BuildGroupKey(
                    line.ProductId,
                    line.ProductTypeId,
                    line.ItemName,
                    line.UnitPrice,
                    line.DiscountRate,
                    line.UnitId,
                    topSig);

                ReturnableItemRow group;
                if (!byKey.TryGetValue(key, out group))
                {
                    string baseName = line.ItemName ?? "";
                    string suffix = topSig.Length > 0 ? MilkTeaLineRules.FormatToppingsSuffix(toppings) : "";
                    group = new ReturnableItemRow
                    {
                        GroupKey = key,
                        ProductId = line.ProductId ?? "",
                        ProductGroupId = line.ProductGroupId ?? "",
                        ProductTypeId = line.ProductTypeId ?? "0",
                        DrinkTypeId = line.DrinkTypeId ?? "1",
                        ItemName = baseName,
                        DisplayName = suffix.Length > 0 ? baseName + " " + suffix : baseName,
                        ToppingSignature = topSig,
                        UnitId = line.UnitId ?? "",
                        UnitName = line.UnitName ?? "",
                        WarehouseId = line.WarehouseId ?? "",
                        UnitPrice = line.UnitPrice,
                        CostPrice = line.CostPrice,
                        DiscountRate = line.DiscountRate,
                        OrderQty = 0m
                    };
                    PopulateToppingSpecs(group.Toppings, toppings);
                    byKey[key] = group;
                    order.Add(key);
                }
                else if (group.Toppings.Count == 0 && toppings.Count > 0)
                {
                    PopulateToppingSpecs(group.Toppings, toppings);
                }
                group.OrderQty += line.Quantity;
            }

            foreach (string key in order)
            {
                ReturnableItemRow g = byKey[key];
                if (g.OrderQty > 0m)
                {
                    g.UsedQty = g.OrderQty;
                    g.ReturnQty = 0m;
                    result.Add(g);
                }
            }
            return result;
        }

        private static void PopulateToppingSpecs(List<ReturnableToppingSpec> target, List<ServiceOrderLine> toppings)
        {
            if (target == null || toppings == null || toppings.Count == 0)
                return;
            for (int i = 0; i < toppings.Count; i++)
            {
                ServiceOrderLine ch = toppings[i];
                if (ch == null || string.IsNullOrEmpty(ch.ProductId) || ch.ComboQty <= 0m)
                    continue;
                target.Add(new ReturnableToppingSpec
                {
                    ProductId = ch.ProductId,
                    ProductTypeId = ch.ProductTypeId ?? "0",
                    DrinkTypeId = ch.DrinkTypeId ?? "1",
                    ItemName = ch.ItemName ?? "",
                    UnitId = ch.UnitId,
                    UnitName = ch.UnitName ?? "",
                    WarehouseId = ch.WarehouseId,
                    ComboQty = ch.ComboQty
                });
            }
        }

        /// <summary>
        /// Cập nhật khi người dùng nhập cột SL trả lại (SLTRALAI):
        /// nhập &lt; 0 hoặc &gt; SLORDER thì đưa về 0; luôn giữ SLTRALAI + SLSUDUNG = SLORDER (§2.3).
        /// </summary>
        public static void ApplyReturnQty(ReturnableItemRow row, decimal enteredReturnQty)
        {
            if (row == null)
                return;
            if (enteredReturnQty < 0m || enteredReturnQty > row.OrderQty)
            {
                row.ReturnQty = 0m;
                row.UsedQty = row.OrderQty;
                return;
            }
            row.ReturnQty = enteredReturnQty;
            row.UsedQty = row.OrderQty - enteredReturnQty;
        }

        /// <summary>
        /// Cập nhật khi người dùng nhập cột SL sử dụng (SLSUDUNG):
        /// nhập &lt; 0 hoặc &gt; SLORDER thì đặt SLSUDUNG = SLORDER, SLTRALAI = 0; luôn giữ SLTRALAI + SLSUDUNG = SLORDER (§2.3).
        /// </summary>
        public static void ApplyUsedQty(ReturnableItemRow row, decimal enteredUsedQty)
        {
            if (row == null)
                return;
            if (enteredUsedQty < 0m || enteredUsedQty > row.OrderQty)
            {
                row.UsedQty = row.OrderQty;
                row.ReturnQty = 0m;
                return;
            }
            row.UsedQty = enteredUsedQty;
            row.ReturnQty = row.OrderQty - enteredUsedQty;
        }

        /// <summary>
        /// Tạo dòng SL âm (-SLTRALAI) giữ nguyên đơn giá và % giảm gốc để gắn vào hóa đơn trong bộ nhớ (§2.3, §7).
        /// </summary>
        public static ServiceOrderLine CreateReturnLine(string orderId, ReturnableItemRow group, decimal returnQty, string newLineId, string newComboId)
        {
            if (group == null)
                throw new ArgumentNullException("group");
            if (returnQty <= 0m)
                throw new ArgumentOutOfRangeException("returnQty", "Số lượng trả phải lớn hơn 0.");

            var line = new ServiceOrderLine
            {
                Id = newLineId,
                OrderId = orderId ?? "",
                ProductId = group.ProductId ?? "",
                ProductGroupId = group.ProductGroupId ?? "",
                ProductTypeId = group.ProductTypeId ?? "0",
                DrinkTypeId = group.DrinkTypeId ?? "1",
                ItemName = group.ItemName ?? "",
                UnitId = group.UnitId,
                UnitName = group.UnitName ?? "",
                WarehouseId = group.WarehouseId,
                Quantity = -returnQty,
                UnitPrice = group.UnitPrice,
                CostPrice = group.CostPrice,
                DiscountRate = group.DiscountRate,
                DiscountAmount = 0m,
                DiscountByMoney = false,
                Note = ReturnNote,
                ComboId = newComboId ?? "",
                ComboParentId = "",
                ComboQty = 0m
            };
            OrderCalculator.RecalcLine(line);
            return line;
        }

        /// <summary>Tạo khóa gộp nhóm trả đồ theo (mặt hàng, [tên nếu món mở], đơn giá, % giảm, ĐVT).</summary>
        public static string BuildGroupKey(
            string productId,
            string productTypeId,
            string itemName,
            decimal unitPrice,
            decimal discountRate,
            string unitId)
        {
            return BuildGroupKey(productId, productTypeId, itemName, unitPrice, discountRate, unitId, null);
        }

        /// <summary>
        /// Tạo khóa gộp nhóm trả đồ; thêm <paramref name="toppingSignature"/> khi khác rỗng (món thường giữ y hệt khóa cũ).
        /// </summary>
        public static string BuildGroupKey(
            string productId,
            string productTypeId,
            string itemName,
            decimal unitPrice,
            decimal discountRate,
            string unitId,
            string toppingSignature)
        {
            bool isOpen = string.IsNullOrEmpty(productId)
                || string.Equals(productTypeId, ProductRules.TypeOpen, StringComparison.Ordinal);
            string baseKey = string.Format(
                CultureInfo.InvariantCulture,
                "{0}\u001F{1}\u001F{2}\u001F{3}\u001F{4}",
                productId ?? "",
                isOpen ? (itemName ?? "") : "",
                unitPrice,
                discountRate,
                unitId ?? "");
            if (!string.IsNullOrEmpty(toppingSignature))
                return baseKey + "\u001F" + toppingSignature;
            return baseKey;
        }

        /// <summary>Thông báo khi số lượng trả lại vượt quá số lượng đã gọi còn lại.</summary>
        public static string FormatReturnQtyExceeded(decimal returnQty, decimal orderQty)
        {
            return string.Format(
                "Số lượng trả lại ({0}) vượt quá số lượng gọi ({1})",
                NumberInput.FormatForDisplay(returnQty, 2, true),
                NumberInput.FormatForDisplay(orderQty, 2, true));
        }

        /// <summary>Tạo câu nội dung lưu vết Trả đồ theo §2.3: "Trả lại 'x', số lượng: n đơn giá: p".</summary>
        public static string FormatReturnLogNote(string itemName, decimal returnQty, decimal unitPrice)
        {
            string qtyText = returnQty == Math.Truncate(returnQty)
                ? returnQty.ToString("0", CultureInfo.InvariantCulture)
                : returnQty.ToString("0.##", CultureInfo.InvariantCulture);
            return string.Format("Trả lại '{0}', số lượng: {1} đơn giá: {2}",
                itemName ?? "", qtyText, SalesManageConstants.FormatMoneyVi(unitPrice));
        }
    }
}
