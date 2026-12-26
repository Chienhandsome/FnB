using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Luật bù trừ thuần (không SQL, không WinForms) biến danh sách chênh lệch thô từ
    /// <see cref="KitchenPrintRules.ComputePendingItems"/> thành danh sách GỬI BẾP
    /// (docs/specs/tra-mon-bao-bep.md):
    /// - Dòng "Trả đồ" âm trừ vào dòng thô dương chưa gửi cùng khóa món K trước (ghi chú rỗng trước, rồi dòng sau cùng).
    /// - Phần trả còn lại hủy món đã gửi theo ghi chú bếp còn giữ (ghi chú rỗng trước, rồi ghi chú gửi sau cùng),
    ///   ưu tiên ghi chú cùng bộ topping với dòng trả trước khi sang ghi chú khác cùng K.
    /// - Dòng âm thường của ghi chú X: nếu bếp giữ ít hơn ở X (món đó đã trả rồi) thì phần dư bù vào dòng dương
    ///   chưa gửi cùng K, còn dư nữa mới chuyển sang ghi chú khác bếp đang giữ.
    /// - Gắn <see cref="KitchenPendingItem.RecordRows"/> để TINCHEBIEN vẫn ghi theo dòng thô, không lệch lần gửi sau.
    /// - <see cref="CancelOnly"/> lọc riêng phần hủy ròng theo (TenHang, LoaiDo, DonVi).
    /// </summary>
    public static partial class KitchenReturnRules
    {
        private const decimal QtyEpsilon = 0.0001m;

        public static bool IsReturnNote(string note)
        {
            return string.Equals((note ?? "").Trim(), ReturnItemRules.ReturnNote, StringComparison.Ordinal);
        }

        public static string BuildItemKey(
            string itemName,
            string drinkTypeId,
            string unitId,
            decimal unitPrice,
            bool includeUnitPrice)
        {
            string name = (itemName ?? "").Trim();
            string dt = string.IsNullOrEmpty(drinkTypeId) ? ServicePrintConstants.DrinkTypeDrink : drinkTypeId.Trim();
            string unit = (unitId ?? "").Trim();
            decimal price = includeUnitPrice ? unitPrice : 0m;
            return name + "\u001F" + dt + "\u001F" + unit
                + (includeUnitPrice ? ("\u001F" + price.ToString(CultureInfo.InvariantCulture)) : "");
        }

        public static string BuildCancelNetKey(string itemName, string drinkTypeId, string unitId)
        {
            string name = (itemName ?? "").Trim();
            string dt = string.IsNullOrEmpty(drinkTypeId) ? ServicePrintConstants.DrinkTypeDrink : drinkTypeId.Trim();
            string unit = (unitId ?? "").Trim();
            return name + "\u001F" + dt + "\u001F" + unit;
        }

        /// <summary>Chép một <see cref="KitchenPendingItem"/> kèm bản sao <see cref="KitchenPendingItem.RecordRows"/>.</summary>
        public static KitchenPendingItem ClonePendingItem(KitchenPendingItem src)
        {
            if (src == null)
                return null;
            List<KitchenPendingItem> copiedRecords = null;
            if (src.RecordRows != null)
            {
                copiedRecords = new List<KitchenPendingItem>(src.RecordRows.Count);
                for (int i = 0; i < src.RecordRows.Count; i++)
                {
                    if (src.RecordRows[i] != null)
                        copiedRecords.Add(CloneLeaf(src.RecordRows[i], src.RecordRows[i].Quantity, src.RecordRows[i].Note));
                }
            }
            KitchenPendingItem copy = CloneLeaf(src, src.Quantity, src.Note);
            copy.RecordRows = copiedRecords;
            return copy;
        }

        /// <summary>
        /// Biến danh sách chênh lệch thô thành danh sách GỬI BẾP đã bù trừ trả đồ và gán ghi chú hủy.
        /// Không thay đổi danh sách đầu vào.
        /// </summary>
        public static List<KitchenPendingItem> Reconcile(
            IList<KitchenPendingItem> rawPending,
            IList<KitchenRawLine> printedLines,
            bool includeUnitPrice,
            IList<ServiceOrderLine> billOrderLines = null)
        {
            var result = new List<KitchenPendingItem>();
            if (rawPending == null || rawPending.Count == 0)
                return result;

            Dictionary<string, Queue<ReturnSlice>> returnSlicesByK = BuildReturnSlices(billOrderLines, includeUnitPrice);
            Dictionary<string, List<HeldLot>> heldByK = ReconstructKitchenHeldState(
                printedLines, includeUnitPrice, returnSlicesByK);

            var rawByK = new Dictionary<string, List<KitchenPendingItem>>(StringComparer.Ordinal);
            var keyOrder = new List<string>();
            for (int i = 0; i < rawPending.Count; i++)
            {
                KitchenPendingItem item = rawPending[i];
                if (item == null || !IsSignificantQty(item.Quantity))
                    continue;
                string k = BuildItemKey(item.ItemName, item.DrinkTypeId, item.UnitId, item.UnitPrice, includeUnitPrice);
                List<KitchenPendingItem> bucket;
                if (!rawByK.TryGetValue(k, out bucket))
                {
                    bucket = new List<KitchenPendingItem>();
                    rawByK[k] = bucket;
                    keyOrder.Add(k);
                }
                bucket.Add(item);
            }

            for (int ki = 0; ki < keyOrder.Count; ki++)
            {
                string k = keyOrder[ki];
                List<KitchenPendingItem> bucket = rawByK[k];
                List<HeldLot> heldLots;
                if (!heldByK.TryGetValue(k, out heldLots))
                    heldLots = new List<HeldLot>();

                ReconcileBucket(k, bucket, heldLots, returnSlicesByK, result);
            }

            return result;
        }

        /// <summary>
        /// Lấy riêng phần hủy từ danh sách đã bù trừ, tính ròng theo (TenHang, LoaiDo, DonVi) bỏ qua ghi chú và đơn giá:
        /// số được hủy = max(0, -(tổng mọi dòng gửi của món đó)). Cắt bớt dòng âm và RecordRows tương ứng.
        /// </summary>
        public static List<KitchenPendingItem> CancelOnly(IList<KitchenPendingItem> items)
        {
            var result = new List<KitchenPendingItem>();
            if (items == null || items.Count == 0)
                return result;

            var netByKey = new Dictionary<string, decimal>(StringComparer.Ordinal);
            for (int i = 0; i < items.Count; i++)
            {
                KitchenPendingItem it = items[i];
                if (it == null)
                    continue;
                string key = BuildCancelNetKey(it.ItemName, it.DrinkTypeId, it.UnitId);
                decimal cur;
                netByKey.TryGetValue(key, out cur);
                netByKey[key] = cur + it.Quantity;
            }

            var allowedByKey = new Dictionary<string, decimal>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, decimal> kv in netByKey)
            {
                decimal allowed = kv.Value < 0m ? -kv.Value : 0m;
                allowedByKey[kv.Key] = IsSignificantQty(allowed) ? allowed : 0m;
            }

            for (int i = 0; i < items.Count; i++)
            {
                KitchenPendingItem it = items[i];
                if (it == null || it.Quantity >= -QtyEpsilon)
                    continue;
                string key = BuildCancelNetKey(it.ItemName, it.DrinkTypeId, it.UnitId);
                decimal allowed;
                if (!allowedByKey.TryGetValue(key, out allowed) || allowed <= QtyEpsilon)
                    continue;

                decimal itemAbs = -it.Quantity;
                decimal take = Math.Min(itemAbs, allowed);
                allowedByKey[key] = allowed - take;
                if (!IsSignificantQty(take))
                    continue;

                if (Math.Abs(itemAbs - take) <= QtyEpsilon)
                    result.Add(ClonePendingItem(it));
                else
                    result.Add(TrimNegativeItem(it, take));
            }

            return result;
        }

        /// <summary>
        /// Phần hủy khi hủy cả hóa đơn: coi hóa đơn không còn món nào rồi bù trừ như bình thường.
        /// Dòng hóa đơn chỉ còn dùng để biết nhóm hàng (chọn trạm), nên lấy với số lượng 0.
        /// </summary>
        public static List<KitchenPendingItem> CancelAllSent(
            IList<KitchenRawLine> billLines,
            IList<KitchenRawLine> printedLines,
            bool includeUnitPrice,
            IList<ServiceOrderLine> billOrderLines)
        {
            var emptied = new List<KitchenRawLine>();
            for (int i = 0; billLines != null && i < billLines.Count; i++)
            {
                KitchenRawLine r = billLines[i];
                if (r == null)
                    continue;
                emptied.Add(new KitchenRawLine
                {
                    ProductId = r.ProductId,
                    ItemName = r.ItemName,
                    Note = r.Note,
                    UnitId = r.UnitId,
                    UnitName = r.UnitName,
                    DrinkTypeId = r.DrinkTypeId,
                    GroupId = r.GroupId,
                    UnitPrice = r.UnitPrice,
                    Quantity = 0m
                });
            }
            List<KitchenPendingItem> raw = KitchenPrintRules.ComputePendingItems(emptied, printedLines, includeUnitPrice);
            return CancelOnly(Reconcile(raw, printedLines, includeUnitPrice, billOrderLines));
        }

        private static void ReconcileBucket(
            string itemKey,
            List<KitchenPendingItem> bucket,
            List<HeldLot> heldLots,
            Dictionary<string, Queue<ReturnSlice>> returnSlicesByK,
            List<KitchenPendingItem> output)
        {
            var positives = new List<PendingPositive>();
            var returns = new List<KitchenPendingItem>();
            var normalNegs = new List<KitchenPendingItem>();

            for (int i = 0; i < bucket.Count; i++)
            {
                KitchenPendingItem item = bucket[i];
                if (item.Quantity > QtyEpsilon)
                    positives.Add(new PendingPositive { Raw = item, Note = (item.Note ?? "").Trim(), RemainingQty = item.Quantity });
                else if (IsReturnNote(item.Note))
                    returns.Add(item);
                else
                    normalNegs.Add(item);
            }

            var cancelsOut = new List<KitchenPendingItem>();

            for (int i = 0; i < returns.Count; i++)
            {
                KitchenPendingItem retItem = returns[i];
                List<ConsumedReturnSlice> slices = ConsumeReturnSlices(returnSlicesByK, itemKey, -retItem.Quantity);
                for (int s = 0; s < slices.Count; s++)
                {
                    decimal rem = slices[s].Qty;
                    string toppingKey = slices[s].ToppingKey;

                    if (positives.Count > 0 && rem > QtyEpsilon)
                        OffsetPendingPositives(positives, toppingKey, retItem, ref rem);

                    if (heldLots.Count > 0 && rem > QtyEpsilon)
                    {
                        DeductFromLots(heldLots, toppingKey, ref rem, delegate (string targetNote, decimal taken)
                        {
                            AddCancelOutput(cancelsOut, retItem, targetNote, taken, retItem);
                        });
                    }

                    if (rem > QtyEpsilon)
                        AddCancelOutput(cancelsOut, retItem, "", rem, retItem);
                }
            }

            for (int i = 0; i < normalNegs.Count; i++)
            {
                KitchenPendingItem negItem = normalNegs[i];
                string noteX = (negItem.Note ?? "").Trim();
                decimal rem = -negItem.Quantity;

                decimal matchedSelf = DeductExactNoteFromLots(heldLots, noteX, ref rem);
                if (matchedSelf > QtyEpsilon)
                    AddCancelOutput(cancelsOut, negItem, noteX, matchedSelf, negItem);

                if (rem > QtyEpsilon && positives.Count > 0)
                    OffsetPendingPositives(positives, null, negItem, ref rem);

                if (rem > QtyEpsilon && heldLots.Count > 0)
                {
                    DeductFromLots(heldLots, null, ref rem, delegate (string targetNote, decimal taken)
                    {
                        AddCancelOutput(cancelsOut, negItem, targetNote, taken, negItem);
                    });
                }

                if (rem > QtyEpsilon)
                    AddCancelOutput(cancelsOut, negItem, noteX, rem, negItem);
            }

            for (int i = 0; i < positives.Count; i++)
            {
                PendingPositive pos = positives[i];
                if (!IsSignificantQty(pos.RemainingQty))
                    continue;
                KitchenPendingItem outPos = CloneLeaf(pos.Raw, pos.RemainingQty, pos.Note);
                if (pos.OffsetRows.Count > 0)
                {
                    outPos.RecordRows = new List<KitchenPendingItem> { CloneLeaf(pos.Raw, pos.Raw.Quantity, pos.Note) };
                    outPos.RecordRows.AddRange(pos.OffsetRows);
                }
                output.Add(outPos);
            }

            for (int i = 0; i < cancelsOut.Count; i++)
            {
                KitchenPendingItem c = cancelsOut[i];
                if (!IsSignificantQty(c.Quantity))
                    continue;
                if (c.RecordRows != null
                    && c.RecordRows.Count == 1
                    && Math.Abs(c.RecordRows[0].Quantity - c.Quantity) <= QtyEpsilon
                    && string.Equals((c.RecordRows[0].Note ?? "").Trim(), (c.Note ?? "").Trim(), StringComparison.Ordinal))
                {
                    c.RecordRows = null;
                }
                output.Add(c);
            }
        }

        private static KitchenPendingItem TrimNegativeItem(KitchenPendingItem src, decimal keepAbs)
        {
            KitchenPendingItem trimmed = CloneLeaf(src, -keepAbs, src.Note);
            if (src.RecordRows == null || src.RecordRows.Count == 0)
                return trimmed;

            var keptRows = new List<KitchenPendingItem>();
            decimal need = keepAbs;
            for (int i = 0; i < src.RecordRows.Count && need > QtyEpsilon; i++)
            {
                KitchenPendingItem rr = src.RecordRows[i];
                if (rr == null || rr.Quantity >= -QtyEpsilon)
                    continue;
                decimal take = Math.Min(-rr.Quantity, need);
                if (take > QtyEpsilon)
                {
                    keptRows.Add(CloneLeaf(rr, -take, rr.Note));
                    need -= take;
                }
            }
            trimmed.RecordRows = keptRows.Count > 0 ? keptRows : null;
            return trimmed;
        }

        private static KitchenPendingItem CloneLeaf(KitchenPendingItem src, decimal quantity, string note)
        {
            return new KitchenPendingItem
            {
                ProductId = src.ProductId,
                ItemName = src.ItemName,
                Note = (note ?? "").Trim(),
                UnitId = src.UnitId,
                UnitName = src.UnitName,
                DrinkTypeId = src.DrinkTypeId,
                GroupId = src.GroupId,
                UnitPrice = src.UnitPrice,
                BillUnitPrice = src.BillUnitPrice,
                Quantity = quantity,
                RecordRows = null
            };
        }

        private static bool IsSignificantQty(decimal qty)
        {
            return Math.Abs(100m * qty) > 1m;
        }

        private sealed class ReturnSlice
        {
            public decimal RemainingQty;
            /// <summary>Bộ topping của dòng trả; null khi không biết dòng trả nào.</summary>
            public string ToppingKey;
        }

        private sealed class ConsumedReturnSlice
        {
            public decimal Qty;
            /// <summary>Bộ topping của dòng trả; null khi không biết dòng trả nào.</summary>
            public string ToppingKey;
        }

        private sealed class IndexedRawLine
        {
            public KitchenRawLine Line;
            public int OrigIndex;
        }

        private sealed class HeldLot
        {
            public string Note;
            public decimal Qty;
        }

        private sealed class PendingPositive
        {
            public KitchenPendingItem Raw;
            public string Note;
            public decimal RemainingQty;
            /// <summary>Các dòng thô âm đã bù vào dòng này (ghi TINCHEBIEN cùng lúc).</summary>
            public readonly List<KitchenPendingItem> OffsetRows = new List<KitchenPendingItem>();
        }
    }
}
