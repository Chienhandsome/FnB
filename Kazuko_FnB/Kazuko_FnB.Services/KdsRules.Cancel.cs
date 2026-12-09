using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Luật thuần phân bổ trừ hủy (§5) và chuyển/tách món chưa Xong của <see cref="KdsRules"/>.
    /// </summary>
    public static partial class KdsRules
    {
        /// <summary>
        /// Phân bổ số lượng âm (từ F10) vào các dòng KDS của cùng bill và cùng trạm (mới nhất trước):
        /// - Khớp cùng trạm, cùng mặt hàng/tên + ĐVT + ghi chú.
        /// - Đang chờ: trừ thẳng số lượng; về 0 thì xóa khỏi màn.
        /// - Đã Chuẩn bị / Đang chế biến / Xong: cộng vào SLHUY và bật HUYCHUAXN.
        /// </summary>
        public static List<KdsCancelMutation> PlanCancelAllocations(
            IList<KdsItem> existingItems,
            string stationId,
            IList<KdsCancelRequest> requests)
        {
            var result = new List<KdsCancelMutation>();
            if (existingItems == null || existingItems.Count == 0 || requests == null || requests.Count == 0)
                return result;

            var states = new List<WorkingCancelState>(existingItems.Count);
            for (int i = 0; i < existingItems.Count; i++)
            {
                KdsItem it = existingItems[i];
                if (it == null || string.IsNullOrEmpty(it.Id) || it.Status == KdsItemStatus.Cancelled)
                    continue;
                states.Add(new WorkingCancelState
                {
                    Item = it,
                    Quantity = it.Quantity,
                    CancelledQuantity = it.CancelledQuantity
                });
            }

            // Mới nhất trước theo GIOGUI DESC, PHIENBAN DESC, ID DESC.
            states.Sort((a, b) =>
            {
                int t = b.Item.SentAt.CompareTo(a.Item.SentAt);
                if (t != 0)
                    return t;
                int v = b.Item.Version.CompareTo(a.Item.Version);
                if (v != 0)
                    return v;
                return string.CompareOrdinal(b.Item.Id ?? "", a.Item.Id ?? "");
            });

            for (int r = 0; r < requests.Count; r++)
            {
                KdsCancelRequest req = requests[r];
                if (req == null || req.Quantity <= QtyEpsilon)
                    continue;

                decimal remainingToCancel = req.Quantity;
                for (int i = 0; i < states.Count && remainingToCancel > QtyEpsilon; i++)
                {
                    WorkingCancelState st = states[i];
                    if (st.Deleted)
                        continue;
                    if (!MatchesItem(st.Item, stationId, req.ProductId, req.ItemName, req.UnitName, req.Note))
                        continue;

                    if (st.Item.Status == KdsItemStatus.Waiting)
                    {
                        if (st.Quantity <= QtyEpsilon)
                            continue;
                        decimal take = Math.Min(st.Quantity, remainingToCancel);
                        st.Quantity -= take;
                        remainingToCancel -= take;
                        st.Touched = true;
                        if (st.Quantity <= QtyEpsilon)
                        {
                            st.Quantity = 0m;
                            st.Deleted = true;
                        }
                    }
                    else
                    {
                        decimal avail = st.Quantity - st.CancelledQuantity;
                        if (avail <= QtyEpsilon)
                            continue;
                        decimal take = Math.Min(avail, remainingToCancel);
                        st.CancelledQuantity += take;
                        remainingToCancel -= take;
                        st.Touched = true;
                        st.MarkedCancelPending = true;
                    }
                }
            }

            for (int i = 0; i < states.Count; i++)
            {
                WorkingCancelState st = states[i];
                if (!st.Touched)
                    continue;

                if (st.Deleted)
                {
                    result.Add(new KdsCancelMutation
                    {
                        ItemId = st.Item.Id,
                        Kind = KdsCancelMutationKind.Delete
                    });
                }
                else if (st.MarkedCancelPending)
                {
                    result.Add(new KdsCancelMutation
                    {
                        ItemId = st.Item.Id,
                        Kind = KdsCancelMutationKind.MarkCancelPending,
                        NewQuantity = st.Quantity,
                        NewCancelledQuantity = st.CancelledQuantity
                    });
                }
                else
                {
                    result.Add(new KdsCancelMutation
                    {
                        ItemId = st.Item.Id,
                        Kind = KdsCancelMutationKind.ReduceQuantity,
                        NewQuantity = st.Quantity
                    });
                }
            }
            return result;
        }

        /// <summary>
        /// Lập kế hoạch hủy toàn bộ món của một đơn:
        /// - Hủy cả bill bàn (<paramref name="includeDone"/> = false): chỉ hủy các món chưa Xong (Waiting/Preparing/Cooking).
        /// - Hủy đơn AppFood sau khi đã nhận (<paramref name="includeDone"/> = true): hủy mọi món chưa ở trạng thái Hủy.
        /// Đang chờ → xóa thẳng; đã Chuẩn bị trở đi → SLHUY = SOLUONG + bật HUYCHUAXN.
        /// </summary>
        public static List<KdsCancelMutation> PlanCancelOrder(IList<KdsItem> existingItems, bool includeDone)
        {
            var result = new List<KdsCancelMutation>();
            if (existingItems == null || existingItems.Count == 0)
                return result;

            for (int i = 0; i < existingItems.Count; i++)
            {
                KdsItem it = existingItems[i];
                if (it == null || string.IsNullOrEmpty(it.Id) || it.Status == KdsItemStatus.Cancelled)
                    continue;
                if (!includeDone && it.Status == KdsItemStatus.Done)
                    continue;

                if (it.Status == KdsItemStatus.Waiting)
                {
                    result.Add(new KdsCancelMutation
                    {
                        ItemId = it.Id,
                        Kind = KdsCancelMutationKind.Delete
                    });
                }
                else if (it.Quantity - it.CancelledQuantity > QtyEpsilon)
                {
                    result.Add(new KdsCancelMutation
                    {
                        ItemId = it.Id,
                        Kind = KdsCancelMutationKind.MarkCancelPending,
                        NewQuantity = it.Quantity,
                        NewCancelledQuantity = it.Quantity
                    });
                }
            }
            return result;
        }

        /// <summary>
        /// Lập kế hoạch chuyển hoặc tách các món chưa Xong sang hóa đơn đích khi dùng Chuyển mặt hàng.
        /// Chỉ đụng dòng chưa bị hủy dở (SLHUY = 0), mới nhất trước.
        /// </summary>
        public static List<KdsItemTransferAction> PlanItemTransfers(
            IList<KdsItem> sourceActiveItems,
            IList<KdsItemTransferRequest> requests)
        {
            var actions = new List<KdsItemTransferAction>();
            if (sourceActiveItems == null || sourceActiveItems.Count == 0 || requests == null || requests.Count == 0)
                return actions;

            var remainingByRow = new decimal[sourceActiveItems.Count];
            var movedWhole = new bool[sourceActiveItems.Count];
            for (int i = 0; i < sourceActiveItems.Count; i++)
            {
                KdsItem it = sourceActiveItems[i];
                remainingByRow[i] = (it != null && IsActiveStatus(it.Status) && it.CancelledQuantity <= QtyEpsilon)
                    ? it.Quantity
                    : 0m;
            }

            for (int r = 0; r < requests.Count; r++)
            {
                KdsItemTransferRequest req = requests[r];
                if (req == null || req.Quantity <= QtyEpsilon)
                    continue;

                decimal left = req.Quantity;
                for (int i = 0; i < sourceActiveItems.Count && left > QtyEpsilon; i++)
                {
                    KdsItem it = sourceActiveItems[i];
                    if (it == null || movedWhole[i] || remainingByRow[i] <= QtyEpsilon)
                        continue;
                    if (!MatchesItem(it, null, req.ProductId, req.ItemName, req.UnitName, req.Note))
                        continue;

                    decimal take = Math.Min(remainingByRow[i], left);
                    remainingByRow[i] -= take;
                    left -= take;

                    if (remainingByRow[i] <= QtyEpsilon)
                    {
                        movedWhole[i] = true;
                        actions.Add(new KdsItemTransferAction
                        {
                            ItemId = it.Id,
                            MoveWholeRow = true
                        });
                    }
                    else
                    {
                        actions.Add(new KdsItemTransferAction
                        {
                            ItemId = it.Id,
                            MoveWholeRow = false,
                            RemainingSourceQuantity = remainingByRow[i],
                            SplitTargetItem = new KdsItem
                            {
                                StationId = it.StationId,
                                Source = it.Source,
                                ProductId = it.ProductId,
                                ItemName = it.ItemName,
                                UnitName = it.UnitName,
                                Quantity = take,
                                Note = it.Note,
                                Status = it.Status,
                                CancelledQuantity = 0m,
                                CancelUnconfirmed = false,
                                SentAt = it.SentAt,
                                SentBy = it.SentBy,
                                Device = it.Device
                            }
                        });
                    }
                }
            }
            return actions;
        }

        private static bool MatchesItem(
            KdsItem kds,
            string stationId,
            string productId,
            string itemName,
            string unitName,
            string note)
        {
            if (kds == null)
                return false;
            if (!string.IsNullOrEmpty(stationId)
                && !string.Equals(kds.StationId ?? "", stationId, StringComparison.Ordinal))
            {
                return false;
            }

            string kdsProd = (kds.ProductId ?? "").Trim();
            string reqProd = (productId ?? "").Trim();
            if (kdsProd.Length > 0 && reqProd.Length > 0
                && !string.Equals(kdsProd, reqProd, StringComparison.Ordinal))
            {
                return false;
            }

            if (!string.Equals((kds.ItemName ?? "").Trim(), (itemName ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                return false;
            if (!string.Equals((kds.UnitName ?? "").Trim(), (unitName ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                return false;
            if (!string.Equals((kds.Note ?? "").Trim(), (note ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                return false;

            return true;
        }

        private sealed class WorkingCancelState
        {
            public KdsItem Item;
            public decimal Quantity;
            public decimal CancelledQuantity;
            public bool Deleted;
            public bool MarkedCancelPending;
            public bool Touched;
        }
    }
}
