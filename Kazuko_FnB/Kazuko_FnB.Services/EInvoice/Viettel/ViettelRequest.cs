using System;
using System.Linq;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Dựng JSON createInvoice của Viettel (docs/specs/hddt-viettel/nghiep-vu.md §3, §5). Hàm thuần, không tính lại tiền:
    /// gửi validation = 0 để SInvoice giữ nguyên số tiền (tài liệu mục 7.2, lưu ý "validation").
    /// </summary>
    public static class ViettelRequest
    {
        private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

        /// <summary>Ngày giờ Việt Nam → mili giây Unix.</summary>
        public static long Millis(DateTime vietnamTime)
        {
            return new DateTimeOffset(DateTime.SpecifyKind(vietnamTime, DateTimeKind.Unspecified), VietnamOffset).ToUnixTimeMilliseconds();
        }

        /// <summary>Thuế suất theo bảng mã tài liệu mục 6.6: KCT (không thuế) → -2; KKKNT (không kê khai) → -1.</summary>
        public static decimal TaxPercentage(string code)
        {
            switch (code)
            {
                case EInvoiceTaxCodes.NotSubject: return -2m;
                case EInvoiceTaxCodes.NotDeclared: return -1m;
                default: return EInvoiceTaxCodes.Percent(code);
            }
        }

        public static string PaymentName(EInvoicePaymentMethod m)
        {
            switch (m)
            {
                case EInvoicePaymentMethod.Cash: return "TM";
                case EInvoicePaymentMethod.Transfer: return "CK";
                default: return "TM/CK";
            }
        }

        public static JObject Issue(EInvoiceConnection cfg, EInvoiceDocument doc, string amountWords)
        {
            return Invoice(cfg, doc, amountWords);
        }

        /// <summary>Thay thế: adjustmentType 3 + thông tin hóa đơn gốc; transactionUuid mới (khóa mới).</summary>
        public static JObject Replace(EInvoiceConnection cfg, EInvoiceRecord original, EInvoiceDocument doc, string reason, string amountWords)
        {
            JObject o = Invoice(cfg, doc, amountWords);
            var g = (JObject)o["generalInvoiceInfo"];
            g["adjustmentType"] = "3";
            g["originalInvoiceId"] = (original.Symbol ?? "").Trim() + (original.InvoiceNumber ?? "").Trim();
            g["originalInvoiceIssueDate"] = Millis(original.CreatedAt);
            g["originalTemplateCode"] = string.IsNullOrWhiteSpace(original.TemplateCode) ? EInvoiceProviderShared.TemplateCode(cfg) : original.TemplateCode.Trim();
            g["originalInvoiceType"] = "1";
            g["adjustedNote"] = (reason ?? "").Trim();
            g["additionalReferenceDesc"] = "Thay thế";
            g["additionalReferenceDate"] = Millis(doc.IssueDate);
            return o;
        }

        private static JObject Invoice(EInvoiceConnection cfg, EInvoiceDocument doc, string amountWords)
        {
            EInvoiceBuyer b = doc.Buyer ?? new EInvoiceBuyer { IsWalkIn = true };
            bool walkIn = b.IsWalkIn;
            string taxCode = EInvoiceProviderShared.Setting(cfg, UnsupportedEInvoiceProvider.KeyTaxCode);
            var general = new JObject
            {
                ["invoiceType"] = "1",
                ["templateCode"] = EInvoiceProviderShared.TemplateCode(cfg),
                ["invoiceSeries"] = EInvoiceProviderShared.Symbol(cfg),
                ["invoiceIssuedDate"] = Millis(doc.IssueDate),
                ["currencyCode"] = "VND",
                ["exchangeRate"] = 1,
                ["adjustmentType"] = "1",
                ["paymentStatus"] = true,
                ["cusGetInvoiceRight"] = true,
                ["transactionUuid"] = ViettelClient.TransactionUuid(doc.DedupKey, taxCode),
                ["validation"] = 0
            };
            var buyer = new JObject
            {
                ["buyerName"] = EInvoiceProviderShared.BuyerName(b),
                ["buyerLegalName"] = walkIn ? "" : EInvoiceProviderShared.Text(b.CompanyName),
                ["buyerTaxCode"] = walkIn ? "" : EInvoiceProviderShared.Text(b.TaxCode),
                ["buyerAddressLine"] = walkIn ? "" : EInvoiceProviderShared.Text(b.Address),
                ["buyerEmail"] = EInvoiceProviderShared.Text(b.Email),
                ["buyerPhoneNumber"] = EInvoiceProviderShared.Text(b.Phone),
                ["buyerIdNo"] = EInvoiceProviderShared.Text(b.CitizenId),
                ["buyerBudgetCode"] = EInvoiceProviderShared.Text(b.BudgetUnitCode),
                ["buyerNotGetInvoice"] = walkIn ? 1 : 0
            };
            decimal discount = doc.Lines.Where(EInvoiceProviderShared.IsDiscount).Sum(l => -l.AmountBeforeTax);
            return new JObject
            {
                ["generalInvoiceInfo"] = general,
                ["buyerInfo"] = buyer,
                ["payments"] = new JArray(new JObject { ["paymentMethodName"] = PaymentName(doc.PaymentMethod) }),
                ["itemInfo"] = new JArray(doc.Lines.Select((l, i) => Item(l, i + 1))),
                ["taxBreakdowns"] = new JArray(doc.Lines.GroupBy(l => l.TaxCode ?? "").Select(g => new JObject
                {
                    ["taxPercentage"] = TaxPercentage(g.Key),
                    ["taxableAmount"] = g.Sum(l => l.AmountBeforeTax),
                    ["taxAmount"] = g.Sum(l => l.TaxAmount)
                })),
                ["summarizeInfo"] = new JObject
                {
                    ["totalAmountWithoutTax"] = doc.Subtotal,
                    ["totalTaxAmount"] = doc.TaxAmount,
                    ["totalAmountWithTax"] = doc.Total,
                    ["totalAmountWithTaxInWords"] = amountWords ?? "",
                    ["discountAmount"] = discount
                }
            };
        }

        /// <summary>Dòng chiết khấu: selection 3, số dương, isIncreaseItem false (tài liệu mục 6.6).</summary>
        private static JObject Item(EInvoiceLine l, int no)
        {
            bool discount = EInvoiceProviderShared.IsDiscount(l);
            decimal sign = discount ? -1m : 1m;
            var o = new JObject
            {
                ["lineNumber"] = no,
                ["selection"] = discount ? 3 : 1,
                ["itemName"] = l.Name ?? "",
                ["unitName"] = EInvoiceProviderShared.Text(l.Unit),
                ["itemTotalAmountWithoutTax"] = l.AmountBeforeTax * sign,
                ["taxPercentage"] = TaxPercentage(l.TaxCode),
                ["taxAmount"] = l.TaxAmount * sign,
                ["itemTotalAmountWithTax"] = l.AmountAfterTax * sign,
                ["isIncreaseItem"] = !discount
            };
            if (!discount)
            {
                o["quantity"] = l.Quantity;
                o["unitPrice"] = l.UnitPrice;
            }
            return o;
        }
    }
}
