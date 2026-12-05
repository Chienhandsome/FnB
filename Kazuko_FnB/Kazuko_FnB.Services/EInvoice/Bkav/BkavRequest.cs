using System.Globalization;
using System.Linq;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>Dựng CommandObject Bkav (docs/specs/hddt-bkav/nghiep-vu.md §3, §5). Hàm thuần, không tính lại tiền.</summary>
    internal static class BkavRequest
    {
        public const int CmdCreate = 110;
        public const int CmdReplace = 120;
        public const int CmdSignHsm = 205;
        public const int CmdDetail = 800;
        public const int CmdPdf = 808;
        public const int CmdTaxStatus = 850;
        public const int CmdCompany = 904;

        public static JArray Create(EInvoiceConnection cfg, EInvoiceDocument doc)
        {
            return new JArray(Item(cfg, doc, null, null));
        }

        public static JArray Replace(EInvoiceConnection cfg, EInvoiceRecord original, EInvoiceDocument doc, string reason)
        {
            return new JArray(Item(cfg, doc, OriginalIdentify(original), (reason ?? "").Trim()));
        }

        /// <summary>"[Mẫu số]_[Ký hiệu]_[Số 7 chữ số]" của hóa đơn bị thay thế.</summary>
        public static string OriginalIdentify(EInvoiceRecord original)
        {
            return "[" + (original.TemplateCode ?? "").Trim() + "]_[" + (original.Symbol ?? "").Trim() + "]_["
                + EInvoiceProviderShared.SevenDigits(original.InvoiceNumber) + "]";
        }

        public static int PayMethod(EInvoicePaymentMethod m)
        {
            switch (m)
            {
                case EInvoicePaymentMethod.Cash: return 1;
                case EInvoicePaymentMethod.Transfer: return 2;
                default: return 3;
            }
        }

        /// <summary>TaxRateID theo bảng Bkav: 0% → 1, 5% → 2, 10% → 3, KCT → 4, KKKNT → 5, 8% → 9.</summary>
        public static int TaxRateId(string code)
        {
            switch (code)
            {
                case "0": return 1;
                case "5": return 2;
                case "10": return 3;
                case EInvoiceTaxCodes.NotSubject: return 4;
                case EInvoiceTaxCodes.NotDeclared: return 5;
                case "8": return 9;
                default: return 0;
            }
        }

        public static decimal TaxRate(string code)
        {
            switch (code)
            {
                case EInvoiceTaxCodes.NotSubject: return -1m;
                case EInvoiceTaxCodes.NotDeclared: return -2m;
                default: return EInvoiceTaxCodes.Percent(code);
            }
        }

        private static JObject Item(EInvoiceConnection cfg, EInvoiceDocument doc, string original, string reason)
        {
            EInvoiceBuyer b = doc.Buyer ?? new EInvoiceBuyer { IsWalkIn = true };
            bool walkIn = b.IsWalkIn;
            var inv = new JObject
            {
                ["InvoiceTypeID"] = 1,
                ["InvoiceDate"] = doc.IssueDate.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                ["BuyerName"] = EInvoiceProviderShared.BuyerName(b),
                ["BuyerTaxCode"] = walkIn ? "" : EInvoiceProviderShared.Text(b.TaxCode),
                ["BuyerUnitName"] = walkIn ? "" : EInvoiceProviderShared.Text(b.CompanyName),
                ["BuyerAddress"] = walkIn ? "" : EInvoiceProviderShared.Text(b.Address),
                ["BuyerBankAccount"] = "",
                ["PayMethodID"] = PayMethod(doc.PaymentMethod),
                ["ReceiveTypeID"] = 1,
                ["ReceiverEmail"] = EInvoiceProviderShared.Text(b.Email),
                ["ReceiverMobile"] = "",
                ["ReceiverAddress"] = "",
                ["ReceiverName"] = "",
                ["Note"] = "",
                ["BillCode"] = doc.BillNumber ?? "",
                ["CurrencyID"] = "VND",
                ["ExchangeRate"] = 1,
                ["InvoiceForm"] = EInvoiceProviderShared.TemplateCode(cfg),
                ["InvoiceSerial"] = EInvoiceProviderShared.Symbol(cfg),
                ["InvoiceNo"] = 0,
                ["MaCuaCQT"] = "",
                ["CCCD"] = EInvoiceProviderShared.Text(b.CitizenId),
                ["FiscalCodes"] = EInvoiceProviderShared.Text(b.BudgetUnitCode)
            };
            if (original != null)
            {
                inv["OriginalInvoiceIdentify"] = original;
                inv["Reason"] = reason ?? "";
            }
            return new JObject
            {
                ["Invoice"] = inv,
                ["ListInvoiceDetailsWS"] = new JArray(doc.Lines.Select(Line)),
                ["ListInvoiceAttachFileWS"] = new JArray(),
                ["PartnerInvoiceID"] = 0,
                ["PartnerInvoiceStringID"] = doc.DedupKey ?? ""
            };
        }

        /// <summary>Dòng chiết khấu: IsDiscount = true, số dương. Dòng "Phí dịch vụ" của bộ tính tiền: ItemTypeID 3 (spec §3).</summary>
        private static JObject Line(EInvoiceLine l)
        {
            bool discount = EInvoiceProviderShared.IsDiscount(l);
            decimal sign = discount ? -1m : 1m;
            return new JObject
            {
                ["ItemName"] = l.Name ?? "",
                ["UnitName"] = EInvoiceProviderShared.Text(l.Unit),
                ["Qty"] = l.Quantity,
                ["Price"] = l.UnitPrice * sign,
                ["Amount"] = l.AmountBeforeTax * sign,
                ["TaxRateID"] = TaxRateId(l.TaxCode),
                ["TaxRate"] = TaxRate(l.TaxCode),
                ["TaxAmount"] = l.TaxAmount * sign,
                ["IsDiscount"] = discount,
                ["ItemTypeID"] = l.Name == EInvoiceCalculator.ServiceFeeLineName ? 3 : 0
            };
        }
    }
}
