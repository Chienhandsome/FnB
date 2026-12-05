using System;
using System.Globalization;
using System.Linq;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>Dựng body SaveAndSignHoadon78 (docs/specs/hddt-mobifone/nghiep-vu.md §3, §5). Hàm thuần, không tính lại tiền.</summary>
    public static class MobifoneRequest
    {
        public const string KeyCertSerial = "certSerial";
        /// <summary>Hóa đơn có mã từ máy tính tiền (tài liệu mục 4.4).</summary>
        public const string TypeCmdCashRegister = "206";

        /// <summary>Thuế suất (tài liệu "Mã loại thuế suất"): 0, 5, 8, 10; KCT -1; KKKNT -2.</summary>
        public static string TaxRate(string code)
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
            return EasyXml.PaymentText(m);
        }

        public static JObject Issue(EInvoiceConnection cfg, EInvoiceDocument doc, string amountWords)
        {
            return Envelope(cfg, Invoice(cfg, doc, amountWords));
        }

        /// <summary>Thay thế: tthdon 2, hdon_id_old, thông tin hóa đơn gốc; lý do vào gchu; sdhang = khóa mới.</summary>
        public static JObject Replace(EInvoiceConnection cfg, EInvoiceRecord original, EInvoiceDocument doc, string reason, string amountWords)
        {
            JObject inv = Invoice(cfg, doc, amountWords);
            inv["tthdon"] = 2;
            inv["hdon_id_old"] = original.ProviderInvoiceId;
            inv["lhdclquan"] = 1;
            inv["khmshdclquan"] = (original.TemplateCode ?? "").Trim();
            inv["khhdclquan"] = (original.Symbol ?? "").Trim();
            inv["shdclquan"] = (original.InvoiceNumber ?? "").Trim();
            inv["nlhdclquan"] = original.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            inv["gchu"] = (reason ?? "").Trim();
            return Envelope(cfg, inv);
        }

        private static JObject Envelope(EInvoiceConnection cfg, JObject inv)
        {
            var o = new JObject { ["editmode"] = 1 };
            string serial = EInvoiceProviderShared.Setting(cfg, KeyCertSerial);
            if (serial.Length > 0)
                o["cer_serial"] = serial;
            o["type_cmd"] = TypeCmdCashRegister;
            o["guiCQT"] = "";
            o["is_api"] = "1";
            o["data"] = new JArray(inv);
            return o;
        }

        private static JObject Invoice(EInvoiceConnection cfg, EInvoiceDocument doc, string amountWords)
        {
            EInvoiceBuyer b = doc.Buyer ?? new EInvoiceBuyer { IsWalkIn = true };
            bool walkIn = b.IsWalkIn;
            decimal discount = doc.Lines.Where(EInvoiceProviderShared.IsDiscount).Sum(l => -l.AmountBeforeTax);
            return new JObject
            {
                ["cctbao_id"] = cfg.SymbolId ?? "",
                ["nlap"] = doc.IssueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["sdhang"] = doc.DedupKey ?? "",
                ["dvtte"] = "VND",
                ["tgia"] = 1,
                ["htttoan"] = PaymentText(doc.PaymentMethod),
                ["mnmua"] = walkIn ? "" : EInvoiceProviderShared.Text(b.CustomerCode),
                ["tnmua"] = EInvoiceProviderShared.BuyerName(b),
                ["ten"] = walkIn ? "" : EInvoiceProviderShared.Text(b.CompanyName),
                ["mst"] = walkIn ? "" : EInvoiceProviderShared.Text(b.TaxCode),
                ["dchi"] = walkIn ? "" : EInvoiceProviderShared.Text(b.Address),
                ["email"] = EInvoiceProviderShared.Text(b.Email),
                ["sdtnmua"] = EInvoiceProviderShared.Text(b.Phone),
                ["tgtcthue"] = doc.Subtotal,
                ["tgtthue"] = doc.TaxAmount,
                ["ttcktmai"] = discount,
                ["tgtttbso"] = doc.Total,
                ["tgtttbchu"] = amountWords ?? "",
                ["is_hdcma"] = 1,
                ["details"] = new JArray(new JObject { ["data"] = new JArray(doc.Lines.Select((l, i) => Line(l, i + 1))) })
            };
        }

        /// <summary>Dòng chiết khấu: kmai 3, số dương (như mẫu tài liệu dòng "kmai": "3").</summary>
        private static JObject Line(EInvoiceLine l, int no)
        {
            bool discount = EInvoiceProviderShared.IsDiscount(l);
            decimal sign = discount ? -1m : 1m;
            return new JObject
            {
                ["stt"] = no.ToString(CultureInfo.InvariantCulture),
                ["ma"] = "",
                ["ten"] = l.Name ?? "",
                ["mdvtinh"] = EInvoiceProviderShared.Text(l.Unit),
                ["sluong"] = l.Quantity,
                ["dgia"] = l.UnitPrice * sign,
                ["thtien"] = l.AmountBeforeTax * sign,
                ["tsuat"] = TaxRate(l.TaxCode),
                ["tthue"] = l.TaxAmount * sign,
                ["tgtien"] = l.AmountAfterTax * sign,
                ["kmai"] = discount ? 3 : 1
            };
        }

        /// <summary>Ngày cho GetHoadonFkey: yyyy/MM/dd.</summary>
        public static string FkeyDate(DateTime d)
        {
            return d.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
        }
    }
}
