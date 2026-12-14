using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Luật thuần của Tách bàn (docs/specs/tach-ban.md §2, §3): dòng nào tách được, gom lựa chọn, có phải tách hết.</summary>
    public static class TableSplitRules
    {
        /// <summary>Lý do dòng không tách được; null nếu tách được (cùng luật Chuyển mặt hàng).</summary>
        public static string NotSplittableReason(ServiceOrderLine line)
        {
            if (line == null || line.IsMaterialExport)
                return SplitTableText.LineNotSplittable;
            if (line.IsComboChild)
                return SplitTableText.ReasonComboChild;
            if (line.IsPromoGift)
                return SplitTableText.ReasonPromoGift;
            if (line.Quantity <= 0m)
                return SplitTableText.ReasonNegative;
            return null;
        }

        /// <summary>Gom lựa chọn theo dòng (bỏ SL &lt;= 0), giữ thứ tự xuất hiện.</summary>
        public static List<SplitLinePick> Normalize(IEnumerable<SplitLinePick> picks)
        {
            var order = new List<string>();
            var sums = new Dictionary<string, decimal>(StringComparer.Ordinal);
            if (picks != null)
            {
                foreach (SplitLinePick p in picks)
                {
                    if (p == null || string.IsNullOrEmpty(p.LineId) || p.Quantity <= 0m)
                        continue;
                    if (!sums.ContainsKey(p.LineId))
                    {
                        sums[p.LineId] = 0m;
                        order.Add(p.LineId);
                    }
                    sums[p.LineId] += p.Quantity;
                }
            }
            var list = new List<SplitLinePick>(order.Count);
            foreach (string id in order)
                list.Add(new SplitLinePick { LineId = id, Quantity = sums[id] });
            return list;
        }

        /// <summary>
        /// Tách hết: mọi dòng tách được đều tách đủ SL và bill không còn dòng nào khác ở lại
        /// (trừ dòng con combo đi theo cha, hàng tặng tính lại, dòng xuất nguyên liệu).
        /// </summary>
        public static bool IsSplitAll(ServiceOrderHeader bill, IList<SplitLinePick> picks)
        {
            if (bill == null || bill.Lines == null || picks == null || picks.Count == 0)
                return false;
            foreach (ServiceOrderLine line in bill.Lines)
            {
                if (line.IsComboChild || line.IsPromoGift || line.IsMaterialExport)
                    continue;
                SplitLinePick pick = null;
                foreach (SplitLinePick p in picks)
                {
                    if (string.Equals(p.LineId, line.Id, StringComparison.Ordinal))
                    {
                        pick = p;
                        break;
                    }
                }
                if (pick == null || line.Quantity <= 0m || pick.Quantity < line.Quantity)
                    return false;
            }
            return true;
        }

        /// <summary>Phần tiền hàng (sau giảm dòng) của dòng đi theo SL tách.</summary>
        public static decimal MovedAmount(ServiceOrderLine line, decimal moveQty)
        {
            if (line == null || line.Quantity == 0m)
                return 0m;
            return line.Amount * moveQty / line.Quantity;
        }
    }
}
