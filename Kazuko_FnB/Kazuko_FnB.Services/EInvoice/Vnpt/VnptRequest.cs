using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Dựng nội dung gửi VNPT từ hóa đơn đã tính tiền (docs/specs/hddt-vnpt/nghiep-vu.md §3, §5).
    /// Hàm thuần: không gọi mạng, không tính lại tiền.
    /// </summary>
    internal static class VnptRequest
    {
        public const string WalkInName = "Khách lẻ";

        /// <summary>Body create-and-publish: một hóa đơn.</summary>
        public static JObject Issue(EInvoiceConnection cfg, EInvoiceDocument doc, string amountWords)
        {
            JObject o = Envelope(cfg);
            o["HDons"] = new JArray(Invoice(doc, amountWords));
            return o;
        }

        /// <summary>Body invoice-adjustment/save-and-publish, TCHDon = 1 (thay thế).</summary>
        public static JObject Replace(EInvoiceConnection cfg, EInvoiceRecord original, EInvoiceDocument doc, string reason, string amountWords)
        {
            JObject o = Envelope(cfg);
            o["TCHDon"] = 1;
            o["Fkey"] = original.DedupKey ?? "";
            o["NLHDCLQuan"] = original.CreatedAt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            o["LDDCTThe"] = (reason ?? "").Trim();
            o["HDon"] = Invoice(doc, amountWords);
            return o;
        }

        /// <summary>Body phát hành lại / tra / tải theo danh sách Fkey.</summary>
        public static JObject Publish(EInvoiceConnection cfg, string fkey)
        {
            return new JObject
            {
                ["type_cert"] = CertType(cfg),
                ["serial_number"] = (cfg.Get(VnptEInvoiceProvider.KeyCertSerial) ?? "").Trim(),
                ["fkeyList"] = new JArray(fkey ?? "")
            };
        }

        public static string CertType(EInvoiceConnection cfg)
        {
            string t = (cfg.Get(VnptEInvoiceProvider.KeyCertType) ?? "").Trim().ToUpperInvariant();
            return t == "ESEAL" ? "ESEAL" : "HSM";
        }

        private static JObject Envelope(EInvoiceConnection cfg)
        {
            var o = new JObject
            {
                ["type_cert"] = CertType(cfg),
                ["serial_number"] = (cfg.Get(VnptEInvoiceProvider.KeyCertSerial) ?? "").Trim()
            };
            int template;
            string tc = (cfg.TemplateCode ?? "").Trim();
            if (int.TryParse(tc, NumberStyles.Integer, CultureInfo.InvariantCulture, out template))
                o["KHMSHDon"] = template;
            else
                o["KHMSHDon"] = tc;
            o["KHHDon"] = (cfg.Symbol ?? "").Trim();
            return o;
        }

        internal static JObject Invoice(EInvoiceDocument doc, string amountWords)
        {
            return new JObject
            {
                ["NLap"] = doc.IssueDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                ["Fkey"] = doc.DedupKey ?? "",
                ["NMua"] = Buyer(doc),
                ["HHDVu"] = new JArray(doc.Lines.Select(Line)),
                ["TToan"] = Totals(doc, amountWords),
                ["THTTLTSuat"] = RateSummary(doc)
            };
        }

        private static JObject Buyer(EInvoiceDocument doc)
        {
            EInvoiceBuyer b = doc.Buyer ?? new EInvoiceBuyer { IsWalkIn = true };
            string name = b.IsWalkIn || string.IsNullOrWhiteSpace(b.BuyerName) ? (b.IsWalkIn ? WalkInName : b.DisplayName) : b.BuyerName.Trim();
            return new JObject
            {
                ["HVTNMHang"] = name,
                ["Ten"] = Text(b.IsWalkIn ? null : b.CompanyName),
                ["MST"] = Text(b.IsWalkIn ? null : b.TaxCode),
                ["DChi"] = Text(b.IsWalkIn ? null : b.Address),
                ["MKHang"] = Text(b.CustomerCode),
                ["SDThoai"] = Text(b.Phone),
                ["DCTDTu"] = Text(b.Email),
                ["CCCDan"] = Text(b.CitizenId),
                ["MDVQHNSach"] = Text(b.BudgetUnitCode),
                ["HTTToan"] = PaymentCode(doc.PaymentMethod),
                ["DVTTe"] = string.IsNullOrEmpty(doc.Currency) ? "VND" : doc.Currency,
                ["TGia"] = 1
            };
        }

        public static string PaymentCode(EInvoicePaymentMethod m)
        {
            switch (m)
            {
                case EInvoicePaymentMethod.Cash: return "TM";
                case EInvoicePaymentMethod.Transfer: return "CK";
                default: return "TM/CK";
            }
        }

        /// <summary>
        /// TChat: 1 hàng, 2 khuyến mại, 3 chiết khấu thương mại. Dòng chiết khấu gửi số dương, VNPT tự trừ.
        /// Dòng "chiết khấu" dương (chênh lệch làm tròn làm tổng tăng, nghiep-vu §5.1) gửi như dòng hàng để tổng vẫn khớp.
        /// </summary>
        internal static bool IsDiscount(EInvoiceLine l)
        {
            return l.Kind == EInvoiceLineKind.Discount && l.AmountAfterTax < 0m;
        }

        private static JObject Line(EInvoiceLine l)
        {
            bool discount = IsDiscount(l);
            EInvoiceLineKind kind = l.Kind == EInvoiceLineKind.Discount && !discount ? EInvoiceLineKind.Goods : l.Kind;
            return new JObject
            {
                ["STT"] = l.No,
                ["TChat"] = ((int)kind).ToString(CultureInfo.InvariantCulture),
                ["MHHDVu"] = Text(l.Code),
                ["THHDVu"] = l.Name ?? "",
                ["DVTinh"] = Text(l.Unit),
                ["SLuong"] = l.Quantity,
                ["DGia"] = discount ? Math.Abs(l.UnitPrice) : l.UnitPrice,
                ["TLCKhau"] = 0,
                ["STCKhau"] = 0,
                ["ThTien"] = discount ? Math.Abs(l.AmountBeforeTax) : l.AmountBeforeTax,
                ["TSuat"] = l.TaxCode ?? "",
                ["TThue"] = discount ? Math.Abs(l.TaxAmount) : l.TaxAmount
            };
        }

        private static JObject Totals(EInvoiceDocument doc, string amountWords)
        {
            decimal discount = doc.Lines.Where(IsDiscount).Sum(l => Math.Abs(l.AmountBeforeTax));
            return new JObject
            {
                ["TSuat"] = doc.TaxCode ?? "",
                ["TTCKTMai"] = discount,
                ["TgTCThue"] = doc.Subtotal,
                ["TgTThue"] = doc.TaxAmount,
                ["TgTTTBSo"] = doc.Total,
                ["TgTTTBChu"] = amountWords ?? ""
            };
        }

        /// <summary>Một phần tử mỗi thuế suất; tiền lấy có dấu (dòng chiết khấu đã âm) để khớp tổng hóa đơn.</summary>
        private static JArray RateSummary(EInvoiceDocument doc)
        {
            var arr = new JArray();
            foreach (IGrouping<string, EInvoiceLine> g in doc.Lines.GroupBy(l => l.TaxCode ?? ""))
            {
                arr.Add(new JObject
                {
                    ["TSuat"] = g.Key,
                    ["ThTien"] = g.Sum(l => l.AmountBeforeTax),
                    ["TThue"] = g.Sum(l => l.TaxAmount)
                });
            }
            return arr;
        }

        private static string Text(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? "" : s.Trim();
        }
    }
}
