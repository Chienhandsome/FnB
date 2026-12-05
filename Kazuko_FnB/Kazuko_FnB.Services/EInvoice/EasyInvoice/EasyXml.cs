using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Xml;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Dựng XmlData EasyInvoice (docs/specs/hddt-easyinvoice/nghiep-vu.md §3, §5) bằng XmlWriter. Hàm thuần, không tính lại tiền.
    /// Dòng chiết khấu: Feature 3, số dương (tài liệu phụ lục "Chiết khấu thương mại": ghi số tiền dương, tổng = hàng − chiết khấu).
    /// </summary>
    public static class EasyXml
    {
        public const string KeyStoreCode = "storeCode";

        /// <summary>Hóa đơn mới: &lt;Invoices&gt;&lt;Inv&gt;&lt;Invoice&gt;…</summary>
        public static string Issue(EInvoiceConnection cfg, EInvoiceDocument doc, string amountWords)
        {
            return Write(w =>
            {
                w.WriteStartElement("Invoices");
                w.WriteStartElement("Inv");
                w.WriteStartElement("Invoice");
                Body(w, cfg, doc, amountWords);
                w.WriteEndElement();
                w.WriteEndElement();
                w.WriteEndElement();
            });
        }

        /// <summary>Hóa đơn thay thế: một gốc &lt;ReplaceInv&gt; (tài liệu mục 5).</summary>
        public static string Replace(EInvoiceConnection cfg, EInvoiceDocument doc, string amountWords)
        {
            return Write(w =>
            {
                w.WriteStartElement("ReplaceInv");
                Body(w, cfg, doc, amountWords);
                w.WriteEndElement();
            });
        }

        /// <summary>Thuế suất EasyInvoice: 0, 5, 8, 10; KCT -1; KKKNT -2.</summary>
        public static string VatRate(string code)
        {
            switch (code)
            {
                case EInvoiceTaxCodes.NotSubject: return "-1";
                case EInvoiceTaxCodes.NotDeclared: return "-2";
                default: return EInvoiceProviderShared.Money(EInvoiceTaxCodes.Percent(code));
            }
        }

        public static string PaymentText(EInvoicePaymentMethod m)
        {
            switch (m)
            {
                case EInvoicePaymentMethod.Cash: return "Tiền mặt";
                case EInvoicePaymentMethod.Transfer: return "Chuyển khoản";
                default: return "Tiền mặt/Chuyển khoản";
            }
        }

        private static string Write(System.Action<XmlWriter> build)
        {
            var sb = new StringBuilder();
            var settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false };
            using (XmlWriter w = XmlWriter.Create(sb, settings))
                build(w);
            return sb.ToString();
        }

        private static void Body(XmlWriter w, EInvoiceConnection cfg, EInvoiceDocument doc, string amountWords)
        {
            EInvoiceBuyer b = doc.Buyer ?? new EInvoiceBuyer { IsWalkIn = true };
            bool walkIn = b.IsWalkIn;
            w.WriteElementString("Ikey", doc.DedupKey ?? "");
            string store = EInvoiceProviderShared.Setting(cfg, KeyStoreCode);
            if (store.Length > 0)
                w.WriteElementString("StoreCode", store);
            w.WriteElementString("CusCode", walkIn ? "" : EInvoiceProviderShared.Text(b.CustomerCode));
            w.WriteElementString("Buyer", EInvoiceProviderShared.BuyerName(b));
            w.WriteElementString("CusName", walkIn ? "" : EInvoiceProviderShared.Text(b.CompanyName));
            w.WriteElementString("Email", EInvoiceProviderShared.Text(b.Email));
            w.WriteElementString("CusAddress", walkIn ? "" : EInvoiceProviderShared.Text(b.Address));
            w.WriteElementString("CusPhone", EInvoiceProviderShared.Text(b.Phone));
            w.WriteElementString("CusTaxCode", walkIn ? "" : EInvoiceProviderShared.Text(b.TaxCode));
            w.WriteElementString("CusIdentification", EInvoiceProviderShared.Text(b.CitizenId));
            w.WriteElementString("PaymentMethod", PaymentText(doc.PaymentMethod));
            w.WriteElementString("ArisingDate", doc.IssueDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
            w.WriteElementString("ExchangeRate", "1");
            w.WriteElementString("CurrencyUnit", "VND");
            w.WriteStartElement("Products");
            int no = 1;
            foreach (EInvoiceLine l in doc.Lines)
                Product(w, l, no++);
            w.WriteEndElement();
            Totals(w, doc, amountWords);
        }

        private static void Product(XmlWriter w, EInvoiceLine l, int no)
        {
            bool discount = EInvoiceProviderShared.IsDiscount(l);
            decimal sign = discount ? -1m : 1m;
            w.WriteStartElement("Product");
            w.WriteElementString("No", no.ToString(CultureInfo.InvariantCulture));
            w.WriteElementString("Feature", discount ? "3" : "1");
            w.WriteElementString("ProdName", l.Name ?? "");
            w.WriteElementString("ProdUnit", EInvoiceProviderShared.Text(l.Unit));
            w.WriteElementString("ProdQuantity", EInvoiceProviderShared.Money(l.Quantity));
            w.WriteElementString("ProdPrice", EInvoiceProviderShared.Money(l.UnitPrice * sign));
            w.WriteElementString("Total", EInvoiceProviderShared.Money(l.AmountBeforeTax * sign));
            w.WriteElementString("VATRate", VatRate(l.TaxCode));
            w.WriteElementString("VATAmount", EInvoiceProviderShared.Money(l.TaxAmount * sign));
            w.WriteElementString("Amount", EInvoiceProviderShared.Money(l.AmountAfterTax * sign));
            w.WriteEndElement();
        }

        /// <summary>Tổng hóa đơn và tổng theo thuế suất (đã trừ chiết khấu), lấy nguyên từ bộ tính tiền.</summary>
        private static void Totals(XmlWriter w, EInvoiceDocument doc, string amountWords)
        {
            decimal discount = doc.Lines.Where(EInvoiceProviderShared.IsDiscount).Sum(l => -l.AmountBeforeTax);
            w.WriteElementString("Total", EInvoiceProviderShared.Money(doc.Subtotal));
            w.WriteElementString("VATRate", VatRate(doc.TaxCode));
            w.WriteElementString("VATAmount", EInvoiceProviderShared.Money(doc.TaxAmount));
            w.WriteElementString("Amount", EInvoiceProviderShared.Money(doc.Total));
            w.WriteElementString("DiscountAmount", EInvoiceProviderShared.Money(discount));
            foreach (IGrouping<string, EInvoiceLine> g in doc.Lines.GroupBy(l => l.TaxCode ?? ""))
            {
                string gross, vat, amount;
                if (!RateTags(g.Key, out gross, out vat, out amount))
                    continue;
                w.WriteElementString(gross, EInvoiceProviderShared.Money(g.Sum(l => l.AmountBeforeTax)));
                if (vat != null)
                    w.WriteElementString(vat, EInvoiceProviderShared.Money(g.Sum(l => l.TaxAmount)));
                if (amount != null)
                    w.WriteElementString(amount, EInvoiceProviderShared.Money(g.Sum(l => l.AmountAfterTax)));
            }
            w.WriteElementString("AmountInWords", amountWords ?? "");
        }

        private static readonly Dictionary<string, string> Suffix = new Dictionary<string, string>
        {
            { "0", "0" }, { "5", "5" }, { "8", "8" }, { "10", "10" }
        };

        private static bool RateTags(string code, out string gross, out string vat, out string amount)
        {
            string s;
            if (Suffix.TryGetValue(code, out s))
            {
                gross = "GrossValue" + s;
                vat = "VatAmount" + s;
                amount = "Amount" + s;
                return true;
            }
            if (code == EInvoiceTaxCodes.NotDeclared)
            {
                gross = "GrossValueNDeclared";
                vat = "VatAmountNDeclared";
                amount = "AmountNDeclared";
                return true;
            }
            gross = code == EInvoiceTaxCodes.NotSubject ? "GrossValue" : null;
            vat = null;
            amount = null;
            return gross != null;
        }
    }
}
