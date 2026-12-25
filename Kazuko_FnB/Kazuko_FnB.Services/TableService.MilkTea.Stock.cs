using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.Services
{
    public sealed partial class TableService
    {
        // ------------------------------------------------------------------ Kiểm tồn kho cho ly trà sữa và topping (§4–§5)

        /// <summary>
        /// Kiểm tồn khi tăng số lượng dòng (IncreaseLineQty / SetLineQty tăng):
        /// với món thường hoặc combo thường gọi nguyên <see cref="CheckStockForAdditionIn"/>;
        /// với dòng ly có topping cộng dồn nhu cầu của ly và mọi topping rồi mới so tồn.
        /// </summary>
        private static string CheckStockForLineIncreaseIn(
            FbConnection conn,
            FbTransaction tx,
            ServiceOrderHeader header,
            ServiceOrderLine line,
            decimal delta,
            string warehouseId)
        {
            if (line == null || string.IsNullOrEmpty(line.ProductId) || delta <= 0m)
                return null;

            ServiceMenuItem prod = ServiceOrderRepository.LoadProductIn(conn, tx, line.ProductId);
            if (prod == null)
                return null;

            List<ServiceOrderLine> toppingLines = MilkTeaLineRules.ToppingsOf(line, header.Lines);
            if (toppingLines.Count == 0)
                return CheckStockForAdditionIn(conn, tx, header, prod, delta, warehouseId, null);

            var toppings = new List<ResolvedCupTopping>(toppingLines.Count);
            for (int i = 0; i < toppingLines.Count; i++)
            {
                ServiceOrderLine ch = toppingLines[i];
                if (ch == null || string.IsNullOrEmpty(ch.ProductId) || ch.ComboQty <= 0m)
                    continue;
                ServiceMenuItem topProd = ServiceOrderRepository.LoadProductIn(conn, tx, ch.ProductId);
                if (topProd != null)
                {
                    toppings.Add(new ResolvedCupTopping
                    {
                        Product = topProd,
                        Quantity = (int)Math.Round(ch.ComboQty, 0, MidpointRounding.AwayFromZero)
                    });
                }
            }
            return CheckStockForCupAdditionIn(conn, tx, header, prod, delta, toppings, warehouseId);
        }

        private static string CheckStockForCupAdditionIn(
            FbConnection conn,
            FbTransaction tx,
            ServiceOrderHeader header,
            ServiceMenuItem sizeProduct,
            decimal addCupQty,
            IList<ResolvedCupTopping> toppings,
            string warehouseId)
        {
            if (sizeProduct == null || string.IsNullOrEmpty(warehouseId) || addCupQty <= 0m)
                return null;
            if (!FeatureGate.Has(FeaturePart.Kho) || WarehouseRepository.AllowsNegativeStockIn(conn, tx, warehouseId))
                return null;

            var addedNeeded = new Dictionary<string, decimal>(StringComparer.Ordinal);
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            CollectCupTrackedDemandIn(conn, tx, sizeProduct, addCupQty, toppings, addedNeeded, names);
            if (addedNeeded.Count == 0)
                return null;

            Dictionary<string, decimal> existingDemand = CollectBillTrackedDemandIn(conn, tx, header, null, null);
            foreach (KeyValuePair<string, decimal> kv in addedNeeded)
            {
                decimal existingQty;
                existingDemand.TryGetValue(kv.Key, out existingQty);
                decimal totalRequired = kv.Value + existingQty;
                decimal available = ServiceOrderRepository.GetStockBalanceIn(conn, tx, kv.Key, warehouseId, header.Id);
                if (available < totalRequired)
                    return ServiceOrderConstants.InsufficientStock(names[kv.Key], available, totalRequired);
            }
            return null;
        }

        /// <summary>Kiểm tồn cho EditCup: chỉ kiểm các mặt hàng theo dõi tồn có nhu cầu tăng so với ly cũ.</summary>
        private static string CheckStockForCupEditIn(
            FbConnection conn,
            FbTransaction tx,
            ServiceOrderHeader header,
            ServiceOrderLine oldLine,
            ServiceMenuItem newSizeProduct,
            decimal newCupQty,
            IList<ResolvedCupTopping> newToppings,
            string warehouseId)
        {
            if (newSizeProduct == null || string.IsNullOrEmpty(warehouseId) || newCupQty <= 0m)
                return null;
            if (!FeatureGate.Has(FeaturePart.Kho) || WarehouseRepository.AllowsNegativeStockIn(conn, tx, warehouseId))
                return null;

            var newDemand = new Dictionary<string, decimal>(StringComparer.Ordinal);
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            CollectCupTrackedDemandIn(conn, tx, newSizeProduct, newCupQty, newToppings, newDemand, names);
            if (newDemand.Count == 0)
                return null;

            var oldDemand = new Dictionary<string, decimal>(StringComparer.Ordinal);
            var oldNames = new Dictionary<string, string>(StringComparer.Ordinal);
            if (oldLine != null && !string.IsNullOrEmpty(oldLine.ProductId) && oldLine.Quantity > 0m)
            {
                ServiceMenuItem oldSize = ServiceOrderRepository.LoadProductIn(conn, tx, oldLine.ProductId);
                CollectTrackedDemandIn(conn, tx, oldSize, oldLine.Quantity, null, oldDemand, oldNames, 0);
                List<ServiceOrderLine> oldChildren = MilkTeaLineRules.ToppingsOf(oldLine, header.Lines);
                for (int i = 0; i < oldChildren.Count; i++)
                {
                    ServiceOrderLine ch = oldChildren[i];
                    if (ch == null || string.IsNullOrEmpty(ch.ProductId) || ch.Quantity <= 0m)
                        continue;
                    ServiceMenuItem oldTop = ServiceOrderRepository.LoadProductIn(conn, tx, ch.ProductId);
                    CollectTrackedDemandIn(conn, tx, oldTop, ch.Quantity, null, oldDemand, oldNames, 0);
                }
            }

            Dictionary<string, decimal> otherLinesDemand = CollectBillTrackedDemandIn(
                conn, tx, header, oldLine != null ? oldLine.Id : null, oldLine != null ? oldLine.ComboId : null);

            foreach (KeyValuePair<string, decimal> kv in newDemand)
            {
                decimal prevQty;
                oldDemand.TryGetValue(kv.Key, out prevQty);
                if (kv.Value <= prevQty)
                    continue; // Chỉ kiểm tồn cho phần tăng thêm.

                decimal otherQty;
                otherLinesDemand.TryGetValue(kv.Key, out otherQty);
                decimal totalRequired = kv.Value + otherQty;
                decimal available = ServiceOrderRepository.GetStockBalanceIn(conn, tx, kv.Key, warehouseId, header.Id);
                if (available < totalRequired)
                    return ServiceOrderConstants.InsufficientStock(names[kv.Key], available, totalRequired);
            }
            return null;
        }

        private static void CollectCupTrackedDemandIn(
            FbConnection conn,
            FbTransaction tx,
            ServiceMenuItem sizeProduct,
            decimal cupQty,
            IList<ResolvedCupTopping> toppings,
            Dictionary<string, decimal> needed,
            Dictionary<string, string> names)
        {
            CollectTrackedDemandIn(conn, tx, sizeProduct, cupQty, null, needed, names, 0);
            if (toppings == null)
                return;
            for (int i = 0; i < toppings.Count; i++)
            {
                ResolvedCupTopping top = toppings[i];
                if (top == null || top.Product == null || top.Quantity <= 0)
                    continue;
                CollectTrackedDemandIn(conn, tx, top.Product, cupQty * top.Quantity, null, needed, names, 0);
            }
        }

        /// <summary>
        /// Tổng nhu cầu tồn kho hiện có trên hóa đơn (gom ròng theo mặt hàng, bỏ qua cha combo để không tính trùng dòng con),
        /// có thể loại trừ dòng ly đang sửa cùng các dòng con của nó.
        /// </summary>
        private static Dictionary<string, decimal> CollectBillTrackedDemandIn(
            FbConnection conn,
            FbTransaction tx,
            ServiceOrderHeader header,
            string excludeParentLineId,
            string excludeComboId)
        {
            var result = new Dictionary<string, decimal>(StringComparer.Ordinal);
            if (header == null || header.Lines == null)
                return result;

            var netQtyByProduct = new Dictionary<string, decimal>(StringComparer.Ordinal);
            for (int i = 0; i < header.Lines.Count; i++)
            {
                ServiceOrderLine l = header.Lines[i];
                if (l == null || l.IsMaterialExport || l.IsPromoGift || string.IsNullOrEmpty(l.ProductId))
                    continue;
                if (!string.IsNullOrEmpty(excludeParentLineId) && string.Equals(l.Id, excludeParentLineId, StringComparison.Ordinal))
                    continue;
                if (!string.IsNullOrEmpty(excludeComboId) && string.Equals(l.ComboParentId, excludeComboId, StringComparison.Ordinal))
                    continue;
                if (!l.IsComboChild && (l.ProductTypeId == ProductRules.TypeCombo || l.ProductTypeId == ProductRules.TypeComboOpen))
                    continue; // Dòng con combo đã có mặt riêng trong header.Lines.

                decimal cur;
                netQtyByProduct.TryGetValue(l.ProductId, out cur);
                netQtyByProduct[l.ProductId] = cur + l.Quantity;
            }

            var dummyNames = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, decimal> kv in netQtyByProduct)
            {
                if (kv.Value <= 0m)
                    continue;
                ServiceMenuItem prod = ServiceOrderRepository.LoadProductIn(conn, tx, kv.Key);
                CollectTrackedDemandIn(conn, tx, prod, kv.Value, null, result, dummyNames, 0);
            }
            return result;
        }
    }
}
