using System;
using System.Collections.Generic;
using System.Linq;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Nhánh nhiều thuế suất của <see cref="EInvoiceCalculator"/> (docs/specs/tram-che-bien/hddt-nhieu-thue-suat.md §1–§6).
    /// Chỉ chạy khi bill có ít nhất một dòng hàng có thuế suất riêng theo nhóm (<see cref="EInvoiceBillLine.GroupTaxRate"/>).
    /// </summary>
    public static partial class EInvoiceCalculator
    {
        private sealed class TaxGroup
        {
            public string TaxCode;
            public bool AddTax;
            public decimal Rate;
            public int FirstIndex;
            public readonly List<Raw> ItemRaws = new List<Raw>();
            public readonly List<int> ItemOrder = new List<int>();
            public decimal GoodsAmount;
            public decimal ServiceFee;
            public decimal Discount;
            public decimal AllocatedTax;

            public decimal BaseB
            {
                get { return GoodsAmount + ServiceFee + Discount; }
            }
        }

        private static bool HasAnyGroupTaxRate(EInvoiceBillInfo bill)
        {
            if (bill == null || bill.Lines == null)
                return false;
            for (int i = 0; i < bill.Lines.Count; i++)
            {
                EInvoiceBillLine l = bill.Lines[i];
                if (l == null || (l.Quantity == 0m && l.Amount == 0m))
                    continue;
                if (l.GroupTaxRate.HasValue)
                    return true;
            }
            return false;
        }

        private static EInvoiceDocument BuildMultiRate(
            EInvoiceBillInfo bill,
            string defaultTaxCode,
            EInvoiceBuyer buyer,
            string storeName,
            string dedupKey)
        {
            var groupMap = new Dictionary<string, TaxGroup>(StringComparer.Ordinal);
            var groups = new List<TaxGroup>();
            decimal totalA = 0m;
            int itemCount = 0;

            foreach (EInvoiceBillLine l in bill.Lines)
            {
                if (l == null || (l.Quantity == 0m && l.Amount == 0m))
                    continue;

                bool addTax = l.GroupTaxRate.HasValue || bill.TileThue > 0m;
                string taxCode;
                decimal rate;
                if (addTax)
                {
                    rate = l.GroupTaxRate.HasValue ? l.GroupTaxRate.Value : bill.TileThue;
                    taxCode = EInvoiceTaxCodes.FromBillRate(rate);
                    if (taxCode == null)
                        throw InvalidAddTaxRateException(l, rate);
                }
                else
                {
                    if (!EInvoiceTaxCodes.IsValid(defaultTaxCode))
                        throw new EInvoiceException("Chưa chọn thuế suất mặc định trong cấu hình kết nối.");
                    taxCode = defaultTaxCode;
                    rate = EInvoiceTaxCodes.Percent(defaultTaxCode);
                }

                string key = taxCode + "|" + (addTax ? "1" : "0");
                TaxGroup g;
                if (!groupMap.TryGetValue(key, out g))
                {
                    g = new TaxGroup
                    {
                        TaxCode = taxCode,
                        AddTax = addTax,
                        Rate = rate,
                        FirstIndex = groups.Count
                    };
                    groupMap[key] = g;
                    groups.Add(g);
                }

                g.ItemRaws.Add(new Raw
                {
                    Kind = l.Amount == 0m ? EInvoiceLineKind.Promotion : EInvoiceLineKind.Goods,
                    Code = l.Code,
                    Name = string.IsNullOrWhiteSpace(l.Name) ? "Hàng hóa" : l.Name.Trim(),
                    Unit = l.Unit,
                    Quantity = l.Quantity,
                    Amount = l.Amount
                });
                g.ItemOrder.Add(itemCount++);
                g.GoodsAmount += l.Amount;
                totalA += l.Amount;
            }

            if (groups.Count == 0)
                throw new EInvoiceException("Bill không có dòng hàng.");

            // §3: Sắp xếp nhóm theo A_g giảm dần (ổn định theo thứ tự xuất hiện); nhóm lớn nhất là g* = groups[0].
            groups.Sort((a, b) =>
            {
                int cmp = b.GoodsAmount.CompareTo(a.GoodsAmount);
                return cmp != 0 ? cmp : a.FirstIndex.CompareTo(b.FirstIndex);
            });

            AllocateGroupFeesAndDiscounts(bill, groups, totalA);
            AllocateAddTaxGroupTotals(bill.TienThue, groups);

            var doc = new EInvoiceDocument
            {
                BillId = bill.Id,
                BillNumber = bill.BillNumber,
                DedupKey = dedupKey,
                IssueDate = ServerClock.Today,
                StoreName = storeName,
                Buyer = buyer ?? new EInvoiceBuyer { IsWalkIn = true },
                PaymentMethod = PaymentOf(bill),
                TaxCode = groups[0].TaxCode,
                TaxFromBill = true
            };

            EmitMultiRateLines(doc, groups, itemCount);

            doc.HasMultipleTaxRates = doc.Lines
                .Select(l => l.TaxCode ?? "")
                .Distinct(StringComparer.Ordinal)
                .Count() > 1;
            doc.Subtotal = doc.Lines.Sum(l => l.AmountBeforeTax);
            doc.TaxAmount = doc.Lines.Sum(l => l.TaxAmount);
            doc.Total = doc.Lines.Sum(l => l.AmountAfterTax);
            if (doc.Total != bill.TongCong)
            {
                throw new EInvoiceException("Không tính được hóa đơn khớp tổng bill (" + doc.Total.ToString("N0") +
                    " khác " + bill.TongCong.ToString("N0") + ").");
            }
            return doc;
        }

        private static EInvoiceException InvalidAddTaxRateException(EInvoiceBillLine line, decimal rate)
        {
            string rateText = rate.ToString("0.##");
            if (line.GroupTaxRate.HasValue)
            {
                if (!string.IsNullOrWhiteSpace(line.GroupName))
                {
                    return new EInvoiceException("Thuế suất " + rateText + "% của nhóm \"" + line.GroupName.Trim() +
                        "\" không hợp lệ cho hóa đơn điện tử (chỉ nhận 0, 5, 8, 10%).");
                }
                string itemName = string.IsNullOrWhiteSpace(line.Name) ? "Hàng hóa" : line.Name.Trim();
                return new EInvoiceException("Thuế suất " + rateText + "% của mặt hàng \"" + itemName +
                    "\" không hợp lệ cho hóa đơn điện tử (chỉ nhận 0, 5, 8, 10%).");
            }
            return new EInvoiceException("Thuế suất " + rateText +
                "% của bill không hợp lệ cho hóa đơn điện tử (chỉ nhận 0, 5, 8, 10%).");
        }

        // §4: Tách Phí dịch vụ và Chiết khấu thương mại theo tỉ lệ A_g / A; phần lệch làm tròn vào g* (groups[0]).
        private static void AllocateGroupFeesAndDiscounts(EInvoiceBillInfo bill, List<TaxGroup> groups, decimal totalA)
        {
            if (bill.PhiDichVu != 0m)
            {
                if (totalA == 0m)
                {
                    groups[0].ServiceFee = bill.PhiDichVu;
                }
                else
                {
                    decimal allocated = 0m;
                    for (int i = 1; i < groups.Count; i++)
                    {
                        decimal fee = Round(bill.PhiDichVu * groups[i].GoodsAmount / totalA);
                        groups[i].ServiceFee = fee;
                        allocated += fee;
                    }
                    groups[0].ServiceFee = bill.PhiDichVu - allocated;
                }
            }

            decimal sum = totalA + bill.PhiDichVu - bill.TienGiamGia;
            decimal expected = bill.TongCong - bill.TienThue;
            decimal totalDiscount = -bill.TienGiamGia + (expected - sum);
            if (totalDiscount != 0m)
            {
                if (totalA == 0m)
                {
                    groups[0].Discount = totalDiscount;
                }
                else
                {
                    decimal allocated = 0m;
                    for (int i = 1; i < groups.Count; i++)
                    {
                        decimal disc = Round(totalDiscount * groups[i].GoodsAmount / totalA);
                        groups[i].Discount = disc;
                        allocated += disc;
                    }
                    groups[0].Discount = totalDiscount - allocated;
                }
            }
        }

        // §5: Chia TIENTHUE cho các nhóm cộng thuế theo trọng số b_g * r_g; phần lệch vào nhóm cộng thuế lớn nhất.
        private static void AllocateAddTaxGroupTotals(decimal billTax, List<TaxGroup> groups)
        {
            List<TaxGroup> addGroups = groups.Where(g => g.AddTax).ToList();
            if (addGroups.Count == 0)
                return;

            decimal sumBR = 0m;
            for (int i = 0; i < addGroups.Count; i++)
                sumBR += addGroups[i].BaseB * addGroups[i].Rate;

            if (sumBR == 0m)
            {
                addGroups[0].AllocatedTax = billTax;
                return;
            }

            // Chọn nhóm cộng thuế lớn nhất có thuế suất > 0 để nhận phần lệch làm tròn (tránh gán tiền thuế vào dòng 0%).
            int remainderIdx = 0;
            for (int i = 0; i < addGroups.Count; i++)
            {
                if (addGroups[i].Rate > 0m)
                {
                    remainderIdx = i;
                    break;
                }
            }

            decimal allocated = 0m;
            for (int i = 0; i < addGroups.Count; i++)
            {
                if (i == remainderIdx)
                    continue;
                decimal tg = Round(billTax * (addGroups[i].BaseB * addGroups[i].Rate) / sumBR);
                addGroups[i].AllocatedTax = tg;
                allocated += tg;
            }
            addGroups[remainderIdx].AllocatedTax = billTax - allocated;
        }

        private static void EmitMultiRateLines(EInvoiceDocument doc, List<TaxGroup> groups, int itemCount)
        {
            var orderedItems = new EInvoiceLine[itemCount];
            var feeLines = new List<EInvoiceLine>();
            var discountLines = new List<EInvoiceLine>();

            for (int gIdx = 0; gIdx < groups.Count; gIdx++)
            {
                TaxGroup g = groups[gIdx];
                var groupRaws = new List<Raw>(g.ItemRaws.Count + 2);
                groupRaws.AddRange(g.ItemRaws);
                int feeIdx = -1;
                int discIdx = -1;
                if (g.ServiceFee != 0m)
                {
                    feeIdx = groupRaws.Count;
                    groupRaws.Add(new Raw
                    {
                        Kind = EInvoiceLineKind.Goods,
                        Name = ServiceFeeLineName,
                        Quantity = 1m,
                        Amount = g.ServiceFee
                    });
                }
                if (g.Discount != 0m)
                {
                    discIdx = groupRaws.Count;
                    groupRaws.Add(new Raw
                    {
                        Kind = EInvoiceLineKind.Discount,
                        Name = DiscountLineName,
                        Quantity = 0m,
                        Amount = g.Discount
                    });
                }

                decimal[] taxes = g.AddTax
                    ? AllocateBillTax(groupRaws, g.AllocatedTax)
                    : SplitIncludedTax(groupRaws, g.Rate);

                for (int i = 0; i < groupRaws.Count; i++)
                {
                    EInvoiceLine line = BuildLine(groupRaws[i], g.TaxCode, g.AddTax, taxes[i]);
                    if (i < g.ItemRaws.Count)
                        orderedItems[g.ItemOrder[i]] = line;
                    else if (i == feeIdx)
                        feeLines.Add(line);
                    else if (i == discIdx)
                        discountLines.Add(line);
                }
            }

            int no = 1;
            for (int i = 0; i < orderedItems.Length; i++)
            {
                if (orderedItems[i] == null)
                    continue;
                orderedItems[i].No = no++;
                doc.Lines.Add(orderedItems[i]);
            }
            for (int i = 0; i < feeLines.Count; i++)
            {
                feeLines[i].No = no++;
                doc.Lines.Add(feeLines[i]);
            }
            for (int i = 0; i < discountLines.Count; i++)
            {
                discountLines[i].No = no++;
                doc.Lines.Add(discountLines[i]);
            }
        }

        private static EInvoiceLine BuildLine(Raw r, string taxCode, bool addTax, decimal tax)
        {
            decimal pre = addTax ? r.Amount : r.Amount - tax;
            decimal after = pre + tax;
            return new EInvoiceLine
            {
                Kind = r.Kind,
                Code = r.Code,
                Name = r.Name,
                Unit = r.Unit,
                Quantity = r.Quantity,
                UnitPrice = r.Quantity != 0m ? Math.Round(pre / r.Quantity, 4, MidpointRounding.AwayFromZero) : pre,
                AmountBeforeTax = pre,
                TaxCode = taxCode,
                TaxAmount = tax,
                AmountAfterTax = after
            };
        }
    }
}
