using System;
using System.Collections.Generic;
using System.Linq;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Lỗi nghiệp vụ HĐĐT hiện thẳng cho người dùng.</summary>
    public sealed class EInvoiceException : Exception
    {
        public EInvoiceException(string message) : base(message)
        {
        }
    }

    /// <summary>
    /// Tính tiền, thuế hóa đơn điện tử từ bill (docs/specs/hoa-don-dien-tu/nghiep-vu.md §5). Hàm thuần, không I/O.
    /// Bất biến: tổng thanh toán hóa đơn = TDONHANG.TONGCONG.
    /// </summary>
    public static partial class EInvoiceCalculator
    {
        public const string DiscountLineName = "Chiết khấu thương mại";
        public const string ServiceFeeLineName = "Phí dịch vụ";

        private sealed class Raw
        {
            public EInvoiceLineKind Kind;
            public string Code;
            public string Name;
            public string Unit;
            public decimal Quantity;
            public decimal Amount;
        }

        public static EInvoiceDocument Build(EInvoiceBillInfo bill, string defaultTaxCode, EInvoiceBuyer buyer, string storeName, string dedupKey)
        {
            if (bill == null)
                throw new EInvoiceException("Không tìm thấy bill.");
            if (bill.TongCong <= 0m)
                throw new EInvoiceException("Bill có tổng tiền bằng 0, không xuất hóa đơn điện tử.");

            if (HasAnyGroupTaxRate(bill))
                return BuildMultiRate(bill, defaultTaxCode, buyer, storeName, dedupKey);

            bool taxFromBill = bill.TileThue > 0m;
            string taxCode;
            if (taxFromBill)
            {
                taxCode = EInvoiceTaxCodes.FromBillRate(bill.TileThue);
                if (taxCode == null)
                    throw new EInvoiceException("Thuế suất " + bill.TileThue.ToString("0.##") +
                        "% của bill không hợp lệ cho hóa đơn điện tử (chỉ nhận 0, 5, 8, 10%).");
            }
            else
            {
                taxCode = defaultTaxCode;
                if (!EInvoiceTaxCodes.IsValid(taxCode))
                    throw new EInvoiceException("Chưa chọn thuế suất mặc định trong cấu hình kết nối.");
            }

            List<Raw> raws = BuildRawLines(bill, taxFromBill);
            var doc = new EInvoiceDocument
            {
                BillId = bill.Id,
                BillNumber = bill.BillNumber,
                DedupKey = dedupKey,
                IssueDate = ServerClock.Today,
                StoreName = storeName,
                Buyer = buyer ?? new EInvoiceBuyer { IsWalkIn = true },
                PaymentMethod = PaymentOf(bill),
                TaxCode = taxCode,
                TaxFromBill = taxFromBill
            };

            decimal[] taxes = taxFromBill
                ? AllocateBillTax(raws, bill.TienThue)
                : SplitIncludedTax(raws, EInvoiceTaxCodes.Percent(taxCode));

            int no = 1;
            for (int i = 0; i < raws.Count; i++)
            {
                Raw r = raws[i];
                decimal pre = taxFromBill ? r.Amount : r.Amount - taxes[i];
                decimal after = pre + taxes[i];
                doc.Lines.Add(new EInvoiceLine
                {
                    No = no++,
                    Kind = r.Kind,
                    Code = r.Code,
                    Name = r.Name,
                    Unit = r.Unit,
                    Quantity = r.Quantity,
                    UnitPrice = r.Quantity != 0m ? Math.Round(pre / r.Quantity, 4, MidpointRounding.AwayFromZero) : pre,
                    AmountBeforeTax = pre,
                    TaxCode = taxCode,
                    TaxAmount = taxes[i],
                    AmountAfterTax = after
                });
            }
            doc.Subtotal = doc.Lines.Sum(l => l.AmountBeforeTax);
            doc.TaxAmount = doc.Lines.Sum(l => l.TaxAmount);
            doc.Total = doc.Lines.Sum(l => l.AmountAfterTax);
            if (doc.Total != bill.TongCong)
                throw new EInvoiceException("Không tính được hóa đơn khớp tổng bill (" + doc.Total.ToString("N0") +
                    " khác " + bill.TongCong.ToString("N0") + ").");
            return doc;
        }

        /// <summary>Tiền mặt → "Tiền mặt"; chuyển khoản/thẻ → "Chuyển khoản"; còn lại → "Tiền mặt/Chuyển khoản" (§5.3).</summary>
        public static EInvoicePaymentMethod PaymentOf(EInvoiceBillInfo bill)
        {
            bool cash = bill.TienMat > 0m;
            bool transfer = bill.ChuyenKhoan + bill.The > 0m;
            if (cash && !transfer && bill.TienMat >= bill.TongCong)
                return EInvoicePaymentMethod.Cash;
            if (transfer && !cash && bill.ChuyenKhoan + bill.The >= bill.TongCong)
                return EInvoicePaymentMethod.Transfer;
            return EInvoicePaymentMethod.Mixed;
        }

        /// <summary>Làm tròn đến đồng, nửa lên.</summary>
        public static decimal Round(decimal v)
        {
            return Math.Round(v, 0, MidpointRounding.AwayFromZero);
        }

        // Dòng theo giá bill: hàng, phí dịch vụ, chiết khấu (giảm giá tổng + chênh lệch làm tròn).
        private static List<Raw> BuildRawLines(EInvoiceBillInfo bill, bool taxFromBill)
        {
            var raws = new List<Raw>();
            foreach (EInvoiceBillLine l in bill.Lines)
            {
                if (l.Quantity == 0m && l.Amount == 0m)
                    continue;
                raws.Add(new Raw
                {
                    Kind = l.Amount == 0m ? EInvoiceLineKind.Promotion : EInvoiceLineKind.Goods,
                    Code = l.Code,
                    Name = string.IsNullOrWhiteSpace(l.Name) ? "Hàng hóa" : l.Name.Trim(),
                    Unit = l.Unit,
                    Quantity = l.Quantity,
                    Amount = l.Amount
                });
            }
            if (bill.PhiDichVu != 0m)
                raws.Add(new Raw { Kind = EInvoiceLineKind.Goods, Name = ServiceFeeLineName, Quantity = 1m, Amount = bill.PhiDichVu });

            decimal sum = raws.Sum(r => r.Amount) - bill.TienGiamGia;
            decimal expected = taxFromBill ? bill.TongCong - bill.TienThue : bill.TongCong;
            decimal discount = -bill.TienGiamGia + (expected - sum);
            if (discount != 0m)
                raws.Add(new Raw { Kind = EInvoiceLineKind.Discount, Name = DiscountLineName, Quantity = 0m, Amount = discount });
            if (raws.Count == 0)
                throw new EInvoiceException("Bill không có dòng hàng.");
            return raws;
        }

        // Giá đã gồm thuế: tách thuế từng dòng (§5.2).
        private static decimal[] SplitIncludedTax(List<Raw> raws, decimal percent)
        {
            var taxes = new decimal[raws.Count];
            if (percent == 0m)
                return taxes;
            for (int i = 0; i < raws.Count; i++)
            {
                decimal pre = Round(raws[i].Amount / (1m + percent / 100m));
                taxes[i] = raws[i].Amount - pre;
            }
            return taxes;
        }

        // Bill đã cộng thuế: chia TIENTHUE theo tỉ lệ tiền dòng, phần lẻ vào dòng có tiền lớn nhất (§5.2).
        private static decimal[] AllocateBillTax(List<Raw> raws, decimal billTax)
        {
            var taxes = new decimal[raws.Count];
            decimal sum = raws.Sum(r => r.Amount);
            int largest = 0;
            for (int i = 1; i < raws.Count; i++)
            {
                if (raws[i].Amount > raws[largest].Amount)
                    largest = i;
            }
            if (sum != 0m)
            {
                for (int i = 0; i < raws.Count; i++)
                    taxes[i] = Round(billTax * raws[i].Amount / sum);
            }
            taxes[largest] += billTax - taxes.Sum();
            return taxes;
        }
    }
}
