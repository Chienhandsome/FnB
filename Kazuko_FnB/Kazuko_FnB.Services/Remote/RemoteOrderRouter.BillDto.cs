using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Dựng DTO hóa đơn, quyền người dùng và đối chiếu trạng thái "Chưa gửi bếp" / "Đã gửi bếp" từng dòng
    /// theo cùng khóa nhóm của <see cref="KitchenPrintRules.ComputePendingItems"/>.
    /// </summary>
    internal sealed partial class RemoteOrderRouter
    {
        private object BuildPermissionsDto(TableService svc)
        {
            return new
            {
                canViewPrice = svc.CanViewPrice(),
                canReduceOrDelete = svc.CanReduceOrDelete(),
                canEditUnitPrice = svc.CanEditUnitPrice(),
                canMoveTable = svc.CanMoveTable(),
                canMergeTable = svc.CanMergeTable(),
                canTransferItem = svc.CanTransferItem(),
                canPay = svc.CanPay() && svc.CanViewPrice(),
                requiresReducePassword = TableService.RequiresReducePassword,
                requiresDeleteReason = SystemConfig.KichHoatLuuVetHoatDong && SystemConfig.NhapLyDoKhiXoaMon
            };
        }

        private object BuildEmptyTablePayload(TableService svc, ServiceTableInfo table)
        {
            return new
            {
                table = BuildTableSummaryDto(table),
                bill = (object)null,
                permissions = BuildPermissionsDto(svc),
                promotionWarning = ""
            };
        }

        private static object BuildTableSummaryDto(ServiceTableInfo table)
        {
            return new
            {
                id = table.Id ?? "",
                name = table.Name ?? "",
                areaId = table.AreaId ?? "",
                areaName = table.AreaName ?? "",
                priceLevelId = table.AreaPriceLevelId ?? "1",
                status = MapStatusCode(table.Status),
                statusLabel = ServiceOrderConstants.TableStatusLabel(table.Status)
            };
        }

        private object BuildBillPayload(TableService svc, ServiceTableInfo table, ServiceOrderHeader bill, string promotionWarning)
        {
            bool canViewPrice = svc.CanViewPrice();
            KitchenPrintSettings kSettings = TableService.ReadKitchenSettings();
            bool kitchenEnabled = kSettings.Enabled;

            List<KitchenPendingItem> pendingItems = kitchenEnabled
                ? svc.LoadKitchenPendingItems(bill.Id)
                : new List<KitchenPendingItem>();

            decimal[] pendingQtyByLine = ComputeLinePendingQuantities(bill.Lines, pendingItems, kitchenEnabled, kSettings.IncludeUnitPrice);

            int pendingCount = 0;
            var lineDtos = new List<object>(bill.Lines.Count);
            for (int i = 0; i < bill.Lines.Count; i++)
            {
                ServiceOrderLine l = bill.Lines[i];
                decimal pQty = pendingQtyByLine[i];
                string kitchenStatus = "";
                if (kitchenEnabled)
                    kitchenStatus = pQty > 0m ? "pending" : "sent";
                if (pQty > 0m && !l.IsComboChild)
                    pendingCount++;

                lineDtos.Add(new
                {
                    id = l.Id ?? "",
                    productId = l.ProductId ?? "",
                    itemName = l.ItemName ?? "",
                    unitName = l.UnitName ?? "",
                    qty = l.Quantity,
                    unitPrice = canViewPrice ? (decimal?)l.UnitPrice : null,
                    discountRate = canViewPrice ? (decimal?)l.DiscountRate : null,
                    amount = canViewPrice ? (decimal?)l.Amount : null,
                    note = l.Note ?? "",
                    isComboChild = l.IsComboChild,
                    isPromoGift = l.IsPromoGift,
                    isPromoDiscounted = l.IsPromoDiscounted,
                    promotionLabel = l.PromotionLabel ?? "",
                    editable = !l.IsComboChild && !l.IsMaterialExport && !l.IsPromoGift,
                    kitchenStatus = kitchenStatus,
                    pendingQty = pQty
                });
            }

            return new
            {
                table = BuildTableSummaryDto(table),
                bill = new
                {
                    id = bill.Id ?? "",
                    name = bill.Name ?? "",
                    tableId = bill.TableId ?? table.Id ?? "",
                    tableName = !string.IsNullOrEmpty(bill.TableName) ? bill.TableName : (table.Name ?? ""),
                    areaId = bill.AreaId ?? table.AreaId ?? "",
                    areaName = bill.AreaName ?? table.AreaName ?? "",
                    priceLevelId = bill.PriceLevelId ?? table.AreaPriceLevelId ?? "1",
                    guestCount = bill.GuestCount,
                    startTime = bill.BatDau.ToString("HH:mm", CultureInfo.InvariantCulture),
                    tempPrintCount = bill.TempPrintCount,
                    note = bill.Note ?? "",
                    customerName = bill.CustomerName ?? "",
                    tienHang = canViewPrice ? (decimal?)bill.TienHang : null,
                    tienGiamGia = canViewPrice ? (decimal?)bill.TienGiamGia : null,
                    phiDichVu = canViewPrice ? (decimal?)bill.PhiDichVu : null,
                    tienThue = canViewPrice ? (decimal?)bill.TienThue : null,
                    tongCong = canViewPrice ? (decimal?)bill.TongCong : null,
                    billPromotionName = (canViewPrice && bill.BillDiscountFromPromo) ? (bill.BillPromotionName ?? "") : "",
                    kitchenEnabled = kitchenEnabled,
                    pendingCount = pendingCount,
                    hasKitchenChanges = pendingItems.Count > 0,
                    lines = lineDtos
                },
                permissions = BuildPermissionsDto(svc),
                promotionWarning = promotionWarning ?? ""
            };
        }

        private static decimal[] ComputeLinePendingQuantities(
            List<ServiceOrderLine> lines,
            List<KitchenPendingItem> pendingItems,
            bool kitchenEnabled,
            bool includeUnitPrice)
        {
            var result = new decimal[lines.Count];
            if (!kitchenEnabled || pendingItems == null || pendingItems.Count == 0)
                return result;

            var remaining = new Dictionary<string, decimal>(StringComparer.Ordinal);
            for (int i = 0; i < pendingItems.Count; i++)
            {
                KitchenPendingItem p = pendingItems[i];
                if (p == null || p.Quantity <= 0m)
                    continue;
                string key = BuildKitchenKey(p.Note, p.ItemName, p.DrinkTypeId, p.UnitId, p.UnitPrice, includeUnitPrice);
                decimal cur;
                remaining.TryGetValue(key, out cur);
                remaining[key] = cur + p.Quantity;
            }

            // Phân bổ từ dòng mới nhất trở về trước (hỗ trợ cả chế độ nhập nhiều dòng trùng tên).
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                ServiceOrderLine l = lines[i];
                if (l == null || l.IsMaterialExport)
                    continue;
                if (l.ProductTypeId == ProductRules.TypeCombo || l.ProductTypeId == ProductRules.TypeComboOpen || l.ProductTypeId == ProductRules.TypeHourlyService)
                    continue;
                string key = BuildKitchenKey(l.Note, l.ItemName, l.DrinkTypeId, l.UnitId, l.UnitPrice, includeUnitPrice);
                decimal rem;
                if (remaining.TryGetValue(key, out rem) && rem > 0m)
                {
                    decimal take = Math.Min(l.Quantity, rem);
                    result[i] = take;
                    remaining[key] = rem - take;
                }
            }

            // Dòng cha combo kế thừa trạng thái chờ gửi từ các dòng con của nó.
            for (int i = 0; i < lines.Count; i++)
            {
                ServiceOrderLine parent = lines[i];
                if (parent == null || string.IsNullOrEmpty(parent.ComboId) || parent.IsComboChild)
                    continue;
                if (parent.ProductTypeId != ProductRules.TypeCombo && parent.ProductTypeId != ProductRules.TypeComboOpen)
                    continue;

                decimal maxComboPending = 0m;
                for (int c = 0; c < lines.Count; c++)
                {
                    ServiceOrderLine child = lines[c];
                    if (child == null || !string.Equals(child.ComboParentId, parent.ComboId, StringComparison.Ordinal))
                        continue;
                    if (result[c] > 0m)
                    {
                        decimal ratio = child.ComboQty > 0m ? Math.Ceiling(result[c] / child.ComboQty) : parent.Quantity;
                        if (ratio > maxComboPending)
                            maxComboPending = ratio;
                    }
                }
                if (maxComboPending > 0m)
                    result[i] = Math.Min(parent.Quantity, maxComboPending);
            }

            return result;
        }

        private static string BuildKitchenKey(
            string note,
            string itemName,
            string drinkTypeId,
            string unitId,
            decimal unitPrice,
            bool includeUnitPrice)
        {
            string n = (note ?? "").Trim();
            string name = (itemName ?? "").Trim();
            string dt = string.IsNullOrEmpty(drinkTypeId) ? ServicePrintConstants.DrinkTypeDrink : drinkTypeId.Trim();
            string u = (unitId ?? "").Trim();
            decimal p = includeUnitPrice ? unitPrice : 0m;
            return n + "\u001F" + name + "\u001F" + dt + "\u001F" + u
                + (includeUnitPrice ? ("\u001F" + p.ToString(CultureInfo.InvariantCulture)) : "");
        }
    }
}
