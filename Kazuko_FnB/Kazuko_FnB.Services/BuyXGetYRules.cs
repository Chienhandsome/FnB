using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Mua x tặng y theo hóa đơn nhà hàng gốc (KiemTraKhuyenMaiMuaMotTangMot, spec danh-muc-khuyen-mai.md §4.5):
    /// số tặng nằm trong số đã gọi, thể hiện bằng dòng mặt hàng 'KM' có đơn giá âm. Thuần tính toán, không chạm DB.
    /// </summary>
    public static class BuyXGetYRules
    {
        private sealed class Group
        {
            public PromotionRow Header;
            public PromotionDetailRow Detail;
            public PromotionBillLineInput First;
            public decimal Rate;
            public decimal Quantity;
        }

        /// <param name="lines">Dòng bán thường của bill (kể cả dòng trả âm), không gồm dòng tặng và dòng KM.</param>
        /// <param name="rates">% giảm hiệu lực của từng dòng, cùng thứ tự với <paramref name="lines"/>.</param>
        public static List<PromotionDeduction> Compute(
            IList<PromotionBillLineInput> lines,
            IList<decimal> rates,
            IList<ActivePromotionBundle> activePromos)
        {
            var result = new List<PromotionDeduction>();
            if (lines == null || activePromos == null)
                return result;

            for (int p = 0; p < activePromos.Count; p++)
            {
                ActivePromotionBundle bundle = activePromos[p];
                if (bundle == null || bundle.Header.Kind != PromotionKind.BuyXGetY || bundle.Details == null)
                    continue;
                foreach (PromotionDetailRow d in bundle.Details)
                {
                    if (d == null || string.IsNullOrEmpty(d.ProductId) || d.BuyQuantity <= 0m || d.GiftQuantity <= 0m)
                        continue;
                    if (string.IsNullOrEmpty(d.GiftProductId) || Same(d.GiftProductId, d.ProductId))
                        AddSameProduct(result, lines, rates, bundle.Header, d);
                    else
                        AddOtherProduct(result, lines, rates, bundle.Header, d);
                }
            }
            return result;
        }

        private static void AddSameProduct(
            List<PromotionDeduction> result, IList<PromotionBillLineInput> lines, IList<decimal> rates,
            PromotionRow header, PromotionDetailRow d)
        {
            decimal returnedLater = ReturnedAfterWindow(lines, header, d.ProductId);
            foreach (Group g in GroupLines(lines, rates, header, d))
            {
                decimal quantity = g.Quantity + returnedLater;
                int free = (int)(d.GiftQuantity * (int)(quantity / (d.BuyQuantity + d.GiftQuantity)));
                // Gốc: mua 3 tặng 2 gọi 4 được 1, mua 4 tặng 1 gọi 14...: phần dư vượt số mua vẫn được tặng.
                int paidSets = (int)((quantity - free) / d.BuyQuantity);
                int available = (int)(quantity - paidSets * d.BuyQuantity);
                if (available < paidSets * d.GiftQuantity)
                    free = available;
                if (free > 0)
                    result.Add(Make(g.First, g.Rate, free));
            }
        }

        private static void AddOtherProduct(
            List<PromotionDeduction> result, IList<PromotionBillLineInput> lines, IList<decimal> rates,
            PromotionRow header, PromotionDetailRow d)
        {
            decimal bought = 0m;
            foreach (Group g in GroupLines(lines, rates, header, d))
                bought += g.Quantity;
            bought = (int)bought + ReturnedAfterWindow(lines, header, d.ProductId);
            if (bought <= 0m)
                return;
            int free = (int)(bought * d.GiftQuantity / d.BuyQuantity);
            if (free <= 0)
                return;

            // Món tặng phải đang có trên bill; trừ đủ số được tặng, không giới hạn theo số đã gọi (Chiến chốt: y hệt gốc).
            var gift = new List<Group>();
            for (int i = 0; i < lines.Count; i++)
            {
                if (Same(lines[i].ProductId, d.GiftProductId))
                    AddToGroup(gift, lines[i], rates[i], header, d);
            }
            Group first = gift.Find(x => x.Quantity > 0m);
            if (first != null)
                result.Add(Make(first.First, first.Rate, free));
        }

        private static List<Group> GroupLines(
            IList<PromotionBillLineInput> lines, IList<decimal> rates, PromotionRow header, PromotionDetailRow d)
        {
            var groups = new List<Group>();
            for (int i = 0; i < lines.Count; i++)
            {
                if (Same(lines[i].ProductId, d.ProductId) && InWindow(lines[i].TimeCreated, header))
                    AddToGroup(groups, lines[i], rates[i], header, d);
            }
            return groups;
        }

        private static void AddToGroup(
            List<Group> groups, PromotionBillLineInput line, decimal rate, PromotionRow header, PromotionDetailRow d)
        {
            Group g = groups.Find(x => x.First.UnitPrice == line.UnitPrice && x.Rate == rate
                && string.Equals(x.First.ItemName ?? "", line.ItemName ?? "", StringComparison.Ordinal)
                && Same(x.First.UnitId, line.UnitId));
            if (g == null)
            {
                g = new Group { Header = header, Detail = d, First = line, Rate = rate };
                groups.Add(g);
            }
            g.Quantity += line.Quantity;
        }

        private static PromotionDeduction Make(PromotionBillLineInput source, decimal rate, int quantity)
        {
            return new PromotionDeduction
            {
                ItemName = (source.ItemName ?? "") + " (Khuyến mại)",
                UnitId = source.UnitId,
                UnitName = source.UnitName,
                Quantity = quantity,
                UnitPrice = -source.UnitPrice,
                DiscountRate = rate,
                Amount = -quantity * source.UnitPrice * (1m - rate / 100m)
            };
        }

        /// <summary>Số trả lại sau khung giờ khuyến mại (gốc GetSoLuongTra): luôn &lt;= 0.</summary>
        private static decimal ReturnedAfterWindow(IList<PromotionBillLineInput> lines, PromotionRow header, string productId)
        {
            if (!header.TimeFrom.HasValue || !header.TimeTo.HasValue)
                return 0m;
            decimal sum = 0m;
            foreach (PromotionBillLineInput line in lines)
            {
                if (Same(line.ProductId, productId) && line.TimeCreated.HasValue
                    && line.TimeCreated.Value.TimeOfDay > header.TimeTo.Value.TimeOfDay)
                    sum += line.Quantity;
            }
            return Math.Min(sum, 0m);
        }

        /// <summary>Đợt không đặt khung giờ (đợt tạo từ app mới) tính cả ngày.</summary>
        private static bool InWindow(DateTime? created, PromotionRow header)
        {
            if (!created.HasValue || !header.TimeFrom.HasValue || !header.TimeTo.HasValue)
                return true;
            TimeSpan time = new TimeSpan(created.Value.Hour, created.Value.Minute, created.Value.Second);
            return time >= header.TimeFrom.Value.TimeOfDay && time <= header.TimeTo.Value.TimeOfDay;
        }

        private static bool Same(string a, string b)
        {
            return string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
